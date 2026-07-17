using FeedForge.Application.Feeds;
using FeedForge.Application.Ingest;
using FeedForge.Infrastructure;
using FeedForge.Infrastructure.Persistence;
using FeedForge.Infrastructure.Storage;
using Hangfire;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = builder.Configuration.GetValue("MAX_UPLOAD_BYTES", 524_288_000L);
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = builder.Configuration.GetValue("MAX_UPLOAD_BYTES", 524_288_000L);
});

builder.Services.AddFeedForgeInfrastructure(builder.Configuration);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await SeedData.InitializeAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHangfireDashboard("/hangfire");

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/v1/feeds/{feedId:guid}/rss.xml", async (
    Guid feedId,
    string? token,
    HttpRequest request,
    FeedRssService rssService,
    CancellationToken cancellationToken) =>
{
    var selfLink = $"{request.Scheme}://{request.Host}/api/v1/feeds/{feedId}/rss.xml";
    if (!string.IsNullOrWhiteSpace(token))
    {
        selfLink += $"?token={Uri.EscapeDataString(token)}";
    }

    var result = await rssService.GetRssAsync(feedId, token, selfLink, cancellationToken);
    if (result is null)
    {
        return Results.NotFound();
    }

    if (result.StatusCode == 401)
    {
        return Results.Unauthorized();
    }

    return Results.Content(result.Xml!, result.ContentType!, System.Text.Encoding.UTF8);
});

app.MapPost("/api/v1/feeds", async (
    CreateFeedRequest body,
    FeedCommands commands,
    HttpRequest request,
    CancellationToken cancellationToken) =>
{
    var feed = await commands.CreateFeedAsync(body, cancellationToken);
    var rssUrl = $"{request.Scheme}://{request.Host}/api/v1/feeds/{feed.Id}/rss.xml?token={feed.AccessToken}";
    return Results.Created($"/api/v1/feeds/{feed.Id}", new
    {
        id = feed.Id,
        title = feed.Title,
        accessToken = feed.AccessToken,
        rssUrl
    });
});

app.MapGet("/api/v1/feeds/{feedId:guid}", async (
    Guid feedId,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var feed = await db.Feeds.FindAsync([feedId], cancellationToken);
    return feed is null ? Results.NotFound() : Results.Ok(feed);
});

app.MapGet("/api/v1/feeds/{feedId:guid}/episodes", async (
    Guid feedId,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var episodes = await db.Episodes
        .Where(e => e.FeedId == feedId)
        .ToListAsync(cancellationToken);
    return Results.Ok(episodes.OrderByDescending(e => e.PublishDate).ToList());
});

app.MapPost("/api/v1/feeds/{feedId:guid}/episodes", async (
    Guid feedId,
    CreateEpisodeRequest body,
    FeedCommands commands,
    CancellationToken cancellationToken) =>
{
    var episode = await commands.CreateDraftEpisodeAsync(feedId, body, cancellationToken);
    return Results.Created($"/api/v1/episodes/{episode.Id}", episode);
});

app.MapGet("/api/v1/episodes/{episodeId:guid}", async (
    Guid episodeId,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var episode = await db.Episodes
        .Include(e => e.MediaAssets)
        .Include(e => e.IngestJobs)
        .FirstOrDefaultAsync(e => e.Id == episodeId, cancellationToken);
    return episode is null ? Results.NotFound() : Results.Ok(episode);
});

app.MapGet("/api/v1/jobs/{jobId:guid}", async (
    Guid jobId,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var job = await db.IngestJobs.FindAsync([jobId], cancellationToken);
    return job is null ? Results.NotFound() : Results.Ok(job);
});

app.MapPost("/api/v1/feeds/{feedId:guid}/ingest", async (
    Guid feedId,
    IngestRequest body,
    FeedCommands commands,
    IBackgroundJobClient jobs,
    CancellationToken cancellationToken) =>
{
    var (episode, job, alreadyExists) = await commands.StartIngestAsync(feedId, body, cancellationToken);
    if (!alreadyExists && job.State == FeedForge.Domain.IngestJobState.Queued)
    {
        jobs.Enqueue<IngestProcessor>(processor => processor.ProcessJobAsync(job.Id, CancellationToken.None));
    }

    return Results.Accepted($"/api/v1/jobs/{job.Id}", new
    {
        episodeId = episode.Id,
        jobId = job.Id,
        state = episode.PublishState.ToString().ToLowerInvariant(),
        alreadyExists
    });
});

app.MapPost("/api/v1/feeds/{feedId:guid}/uploads", async (
    Guid feedId,
    HttpRequest request,
    FeedCommands commands,
    LocalBlobStorage blobStorage,
    IBackgroundJobClient jobs,
    CancellationToken cancellationToken) =>
{
    if (!request.HasFormContentType)
    {
        return Results.BadRequest(new { error = "multipart/form-data required" });
    }

    var form = await request.ReadFormAsync(cancellationToken);
    var file = form.Files.GetFile("file") ?? form.Files.FirstOrDefault();
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest(new { error = "file is required" });
    }

    var title = form["title"].FirstOrDefault() ?? Path.GetFileNameWithoutExtension(file.FileName);
    var stagingKey = $"staging/{feedId:D}/{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";

    await using (var stream = file.OpenReadStream())
    {
        await blobStorage.PutAsync(
            stream,
            new FeedForge.Application.Abstractions.ObjectMetadata(
                stagingKey,
                file.ContentType ?? "application/octet-stream",
                file.Length),
            cancellationToken);
    }

    var (episode, job) = await commands.StartUploadAsync(
        feedId,
        title,
        stagingKey,
        file.ContentType ?? "application/octet-stream",
        file.Length,
        cancellationToken);

    jobs.Enqueue<IngestProcessor>(processor => processor.ProcessJobAsync(job.Id, CancellationToken.None));

    return Results.Accepted($"/api/v1/jobs/{job.Id}", new
    {
        episodeId = episode.Id,
        jobId = job.Id,
        state = "processing"
    });
});

app.MapGet("/media/{*key}", async (
    string key,
    LocalBlobStorage blobStorage,
    HttpRequest request,
    HttpResponse response,
    CancellationToken cancellationToken) =>
{
    try
    {
        var fullPath = blobStorage.GetFullPath(key);
        if (!File.Exists(fullPath))
        {
            return Results.NotFound();
        }

        var fileInfo = new FileInfo(fullPath);
        var contentType = Path.GetExtension(fullPath).ToLowerInvariant() switch
        {
            ".mp3" => "audio/mpeg",
            ".m4a" => "audio/mp4",
            ".mp4" => "video/mp4",
            _ => "application/octet-stream"
        };

        response.Headers.CacheControl = "public, max-age=31536000, immutable";
        response.Headers.AcceptRanges = "bytes";

        if (request.Headers.TryGetValue("Range", out var rangeHeader)
            && TryParseRange(rangeHeader.ToString(), fileInfo.Length, out var start, out var end))
        {
            var length = end - start + 1;
            response.StatusCode = StatusCodes.Status206PartialContent;
            response.Headers.ContentRange = $"bytes {start}-{end}/{fileInfo.Length}";
            response.ContentType = contentType;
            response.ContentLength = length;

            await using var stream = File.OpenRead(fullPath);
            stream.Seek(start, SeekOrigin.Begin);
            var buffer = new byte[81920];
            var remaining = length;
            while (remaining > 0)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, remaining)), cancellationToken);
                if (read == 0)
                {
                    break;
                }

                await response.Body.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                remaining -= read;
            }

            return Results.Empty;
        }

        return Results.File(fullPath, contentType, enableRangeProcessing: true);
    }
    catch (FileNotFoundException)
    {
        return Results.NotFound();
    }
});

app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();

static bool TryParseRange(string header, long fileLength, out long start, out long end)
{
    start = 0;
    end = fileLength - 1;
    if (!header.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    var spec = header["bytes=".Length..];
    var parts = spec.Split('-', 2);
    if (parts.Length != 2)
    {
        return false;
    }

    if (!string.IsNullOrEmpty(parts[0]))
    {
        start = long.Parse(parts[0]);
    }

    if (!string.IsNullOrEmpty(parts[1]))
    {
        end = long.Parse(parts[1]);
    }

    if (start < 0 || end >= fileLength || start > end)
    {
        return false;
    }

    return true;
}

public partial class Program;
