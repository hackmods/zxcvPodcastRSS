using System.Text;
using System.Text.Json.Serialization;
using FeedForge.Api.Auth;
using FeedForge.Application.Auth;
using FeedForge.Application.Chapters;
using FeedForge.Application.Feeds;
using FeedForge.Application.Ingest;
using FeedForge.Application.Uploads;
using FeedForge.Application.Webhooks;
using FeedForge.Domain.Entities;
using FeedForge.Infrastructure;
using FeedForge.Infrastructure.Persistence;
using FeedForge.Infrastructure.Storage;
using Hangfire;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using zxcvPodcastRSS.Emitters;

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
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "FeedForge API", Version = "v1" });
});

var app = builder.Build();

await SeedData.InitializeAsync(app.Services);

app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue("Swagger:Enabled", true))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ApiKeyMiddleware>();
app.UseHangfireDashboard("/hangfire");

app.MapGet("/health", () => Results.Ok(new { status = "ok", version = "3.0.0" }));

app.MapGet("/", () => Results.Redirect("/admin/"));

// --- Feed documents ---
app.MapGet("/api/v1/feeds/{feedId:guid}/rss.xml", async (
    Guid feedId,
    string? token,
    HttpRequest request,
    FeedRssService rssService,
    CancellationToken cancellationToken) =>
{
    var baseUrl = $"{request.Scheme}://{request.Host}";
    var selfLink = $"{baseUrl}/api/v1/feeds/{feedId}/rss.xml";
    if (!string.IsNullOrWhiteSpace(token))
    {
        selfLink += $"?token={Uri.EscapeDataString(token)}";
    }

    var result = await rssService.GetRssAsync(
        feedId,
        token,
        selfLink,
        baseUrl,
        request.Headers.IfNoneMatch.ToString(),
        cancellationToken);

    return ToFeedResponse(request.HttpContext.Response, result);
});

app.MapGet("/api/v1/feeds/{feedId:guid}/feed.json", async (
    Guid feedId,
    string? token,
    HttpRequest request,
    FeedRssService rssService,
    CancellationToken cancellationToken) =>
{
    var baseUrl = $"{request.Scheme}://{request.Host}";
    var selfLink = $"{baseUrl}/api/v1/feeds/{feedId}/feed.json";
    if (!string.IsNullOrWhiteSpace(token))
    {
        selfLink += $"?token={Uri.EscapeDataString(token)}";
    }

    var result = await rssService.GetJsonFeedAsync(
        feedId,
        token,
        selfLink,
        baseUrl,
        request.Headers.IfNoneMatch.ToString(),
        cancellationToken);

    return ToFeedResponse(request.HttpContext.Response, result);
});

app.MapGet("/api/v1/workspaces/{workspaceId:guid}/export.opml", async (
    Guid workspaceId,
    HttpRequest request,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var workspace = await db.Workspaces.Include(w => w.Feeds)
        .FirstOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);
    if (workspace is null)
    {
        return Results.NotFound();
    }

    var baseUrl = $"{request.Scheme}://{request.Host}";
    var outlines = workspace.Feeds.Select(f => new OpmlOutline(
        f.Title,
        $"{baseUrl}/api/v1/feeds/{f.Id}/rss.xml?token={Uri.EscapeDataString(f.AccessToken)}",
        f.Link));
    var opml = OpmlEmitter.Render(workspace.Name, outlines);
    return Results.Content(opml, "text/x-opml; charset=utf-8", Encoding.UTF8);
});

app.MapGet("/api/v1/feeds", async (FeedForgeDbContext db, CancellationToken cancellationToken) =>
{
    var feeds = await db.Feeds.AsNoTracking().ToListAsync(cancellationToken);
    return Results.Ok(feeds);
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
        rssUrl,
        jsonFeedUrl = $"{request.Scheme}://{request.Host}/api/v1/feeds/{feed.Id}/feed.json?token={feed.AccessToken}"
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
        .Include(e => e.MediaAssets)
        .Include(e => e.Chapters)
        .ToListAsync(cancellationToken);
    return Results.Ok(episodes.OrderBy(e => e.SortOrder).ThenByDescending(e => e.PublishDate).ToList());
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
        .Include(e => e.Chapters)
        .FirstOrDefaultAsync(e => e.Id == episodeId, cancellationToken);
    return episode is null ? Results.NotFound() : Results.Ok(episode);
});

app.MapPatch("/api/v1/episodes/{episodeId:guid}", async (
    Guid episodeId,
    UpdateEpisodeRequest body,
    EpisodeCommands commands,
    CancellationToken cancellationToken) =>
{
    var episode = await commands.UpdateAsync(episodeId, body, cancellationToken);
    return episode is null ? Results.NotFound() : Results.Ok(episode);
});

app.MapDelete("/api/v1/episodes/{episodeId:guid}", async (
    Guid episodeId,
    EpisodeCommands commands,
    CancellationToken cancellationToken) =>
{
    var deleted = await commands.DeleteAsync(episodeId, cancellationToken);
    return deleted ? Results.NoContent() : Results.NotFound();
});

app.MapGet("/api/v1/search", async (
    string q,
    EpisodeCommands commands,
    CancellationToken cancellationToken) =>
{
    var results = await commands.SearchAsync(q, 50, cancellationToken);
    return Results.Ok(results);
});

app.MapGet("/api/v1/jobs/{jobId:guid}", async (
    Guid jobId,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var job = await db.IngestJobs.FindAsync([jobId], cancellationToken);
    return job is null ? Results.NotFound() : Results.Ok(job);
});

app.MapPost("/api/v1/jobs/{jobId:guid}/retry", async (
    Guid jobId,
    FeedForgeDbContext db,
    IBackgroundJobClient jobs,
    CancellationToken cancellationToken) =>
{
    var job = await db.IngestJobs.Include(j => j.Episode).FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
    if (job?.Episode is null)
    {
        return Results.NotFound();
    }

    var retry = new IngestJob
    {
        EpisodeId = job.EpisodeId,
        ProviderId = job.ProviderId,
        SourceUrl = job.SourceUrl,
        TranscodeProfile = job.TranscodeProfile,
        State = FeedForge.Domain.IngestJobState.Queued,
        CurrentStep = "queued"
    };
    job.Episode.PublishState = FeedForge.Domain.PublishState.Processing;
    job.Episode.ErrorMessage = null;
    db.IngestJobs.Add(retry);
    await db.SaveChangesAsync(cancellationToken);
    jobs.Enqueue<IngestProcessor>(p => p.ProcessJobAsync(retry.Id, CancellationToken.None));
    return Results.Accepted($"/api/v1/jobs/{retry.Id}", new { jobId = retry.Id, episodeId = job.EpisodeId });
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

// --- Chapters ---
app.MapPut("/api/v1/episodes/{episodeId:guid}/chapters", async (
    Guid episodeId,
    ChapterBatchRequest body,
    ChapterService chapters,
    CancellationToken cancellationToken) =>
{
    var saved = await chapters.ReplaceChaptersAsync(
        episodeId,
        body.Chapters.Select(c => new ChapterInput(c.StartMs, c.Title, c.EndMs, c.ImageUrl)).ToList(),
        cancellationToken);
    return Results.Ok(saved.Select(c => new
    {
        c.Id,
        c.EpisodeId,
        c.Title,
        c.StartMs,
        c.EndMs,
        c.ImageUrl,
        c.SortOrder
    }));
});

app.MapGet("/api/v1/episodes/{episodeId:guid}/chapters.json", async (
    Guid episodeId,
    ChapterService chapters,
    CancellationToken cancellationToken) =>
{
    var list = await chapters.GetChaptersAsync(episodeId, cancellationToken);
    var json = ChapterService.ToPodcastIndexJson(list);
    return Results.Content(json, "application/json; charset=utf-8", Encoding.UTF8);
});

app.MapGet("/api/v1/episodes/{episodeId:guid}/chapters.vtt", async (
    Guid episodeId,
    ChapterService chapters,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var episode = await db.Episodes.FindAsync([episodeId], cancellationToken);
    var list = await chapters.GetChaptersAsync(episodeId, cancellationToken);
    var vtt = ChapterService.ToWebVtt(list, episode?.DurationMs);
    return Results.Content(vtt, "text/vtt; charset=utf-8", Encoding.UTF8);
});

// --- tus resumable uploads ---
app.MapMethods("/files", ["OPTIONS", "POST"], async (
    HttpRequest request,
    TusUploadService tus,
    CancellationToken cancellationToken) =>
{
    if (HttpMethods.IsOptions(request.Method))
    {
        request.HttpContext.Response.Headers["Tus-Resumable"] = "1.0.0";
        request.HttpContext.Response.Headers["Tus-Version"] = "1.0.0";
        request.HttpContext.Response.Headers["Tus-Extension"] = "creation,creation-with-upload";
        request.HttpContext.Response.Headers["Tus-Max-Size"] = "5368709120";
        return Results.NoContent();
    }

    if (!request.Headers.TryGetValue("Upload-Length", out var lengthHeader)
        || !long.TryParse(lengthHeader, out var length)
        || length <= 0)
    {
        return Results.BadRequest(new { error = "Upload-Length required" });
    }

    Guid? feedId = null;
    if (request.Headers.TryGetValue("Upload-Metadata", out var meta))
    {
        feedId = ParseFeedIdFromTusMetadata(meta.ToString());
    }

    var fileName = ParseTusMetadataValue(request.Headers["Upload-Metadata"].ToString(), "filename");
    var title = ParseTusMetadataValue(request.Headers["Upload-Metadata"].ToString(), "title");
    var upload = await tus.CreateAsync(length, feedId, fileName, request.ContentType, title, cancellationToken);
    var location = $"{request.Scheme}://{request.Host}/files/{upload.Id:D}";
    request.HttpContext.Response.Headers["Tus-Resumable"] = "1.0.0";
    request.HttpContext.Response.Headers["Location"] = location;
    return Results.StatusCode(StatusCodes.Status201Created);
});

app.MapMethods("/files/{uploadId:guid}", ["HEAD", "PATCH", "OPTIONS"], async (
    Guid uploadId,
    HttpRequest request,
    TusUploadService tus,
    FeedCommands commands,
    IBackgroundJobClient jobs,
    CancellationToken cancellationToken) =>
{
    request.HttpContext.Response.Headers["Tus-Resumable"] = "1.0.0";
    request.HttpContext.Response.Headers["Cache-Control"] = "no-store";

    if (HttpMethods.IsOptions(request.Method))
    {
        return Results.NoContent();
    }

    var upload = await tus.GetAsync(uploadId, cancellationToken);
    if (upload is null)
    {
        return Results.NotFound();
    }

    if (HttpMethods.IsHead(request.Method))
    {
        request.HttpContext.Response.Headers["Upload-Offset"] = upload.UploadOffset.ToString();
        request.HttpContext.Response.Headers["Upload-Length"] = upload.UploadLength.ToString();
        return Results.Ok();
    }

    if (!request.Headers.TryGetValue("Upload-Offset", out var offsetHeader)
        || !long.TryParse(offsetHeader, out var offset))
    {
        return Results.BadRequest(new { error = "Upload-Offset required" });
    }

    try
    {
        upload = await tus.AppendAsync(uploadId, request.Body, offset, cancellationToken);
    }
    catch (InvalidOperationException ex) when (ex.Message.StartsWith("Conflict", StringComparison.Ordinal))
    {
        return Results.Conflict(new { error = ex.Message });
    }

    request.HttpContext.Response.Headers["Upload-Offset"] = upload.UploadOffset.ToString();

    if (upload.IsComplete && upload.FeedId is Guid feedId)
    {
        var (episode, job) = await commands.StartUploadAsync(
            feedId,
            upload.Title ?? upload.FileName ?? "Uploaded audiobook",
            upload.StorageKey,
            upload.ContentType ?? "application/octet-stream",
            upload.UploadLength,
            cancellationToken);
        jobs.Enqueue<IngestProcessor>(p => p.ProcessJobAsync(job.Id, CancellationToken.None));
        request.HttpContext.Response.Headers["Upload-Expires"] = DateTimeOffset.UtcNow.AddDays(1).ToString("R");
        request.HttpContext.Response.Headers["X-FeedForge-EpisodeId"] = episode.Id.ToString("D");
        request.HttpContext.Response.Headers["X-FeedForge-JobId"] = job.Id.ToString("D");
    }

    return Results.NoContent();
});

// --- Auth / webhooks / workspace ---
app.MapPost("/api/v1/workspaces/{workspaceId:guid}/api-keys", async (
    Guid workspaceId,
    ApiKeyCreateRequest body,
    ApiKeyService apiKeys,
    CancellationToken cancellationToken) =>
{
    var (entity, plaintext) = await apiKeys.CreateAsync(workspaceId, body.Name ?? "default", cancellationToken);
    return Results.Created($"/api/v1/api-keys/{entity.Id}", new
    {
        id = entity.Id,
        name = entity.Name,
        prefix = entity.Prefix,
        apiKey = plaintext,
        warning = "Store this key now; it will not be shown again."
    });
});

app.MapGet("/api/v1/workspaces/{workspaceId:guid}/api-keys", async (
    Guid workspaceId,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var keys = await db.ApiKeys.Where(k => k.WorkspaceId == workspaceId)
        .Select(k => new { k.Id, k.Name, k.Prefix, k.IsActive, k.CreatedAt, k.LastUsedAt })
        .ToListAsync(cancellationToken);
    return Results.Ok(keys);
});

app.MapPost("/api/v1/workspaces/{workspaceId:guid}/webhooks", async (
    Guid workspaceId,
    WebhookCreateRequest body,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var endpoint = new WebhookEndpoint
    {
        WorkspaceId = workspaceId,
        Url = body.Url,
        Secret = body.Secret ?? Convert.ToHexString(Guid.NewGuid().ToByteArray()).ToLowerInvariant(),
        Events = body.Events ?? "episode.ready,episode.failed",
        IsActive = true
    };
    db.WebhookEndpoints.Add(endpoint);
    await db.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/v1/webhooks/{endpoint.Id}", endpoint);
});

app.MapGet("/api/v1/workspaces/{workspaceId:guid}/webhooks", async (
    Guid workspaceId,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var hooks = await db.WebhookEndpoints.Where(w => w.WorkspaceId == workspaceId).ToListAsync(cancellationToken);
    return Results.Ok(hooks);
});

app.MapPatch("/api/v1/workspaces/{workspaceId:guid}/settings", async (
    Guid workspaceId,
    WorkspaceSettingsRequest body,
    FeedForgeDbContext db,
    CancellationToken cancellationToken) =>
{
    var workspace = await db.Workspaces.FindAsync([workspaceId], cancellationToken);
    if (workspace is null)
    {
        return Results.NotFound();
    }

    workspace.SettingsJson = System.Text.Json.JsonSerializer.Serialize(new
    {
        allowedProviders = body.AllowedProviders ?? ["upload", "http-url", "youtube", "vimeo"],
        youtube = new { maxDurationMinutes = body.YoutubeMaxDurationMinutes ?? 600 }
    });
    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { workspace.Id, settings = workspace.SettingsJson });
});

app.MapGet("/api/v1/workspaces", async (FeedForgeDbContext db, CancellationToken cancellationToken) =>
{
    var workspaces = await db.Workspaces.AsNoTracking().ToListAsync(cancellationToken);
    return Results.Ok(workspaces);
});

app.MapGet("/openapi/v1.json", () => Results.Redirect("/swagger/v1/swagger.json"));

app.MapGet("/media/{*key}", async (
    string key,
    LocalBlobStorage blobStorage,
    HttpRequest request,
    HttpResponse response,
    CancellationToken cancellationToken) =>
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
});

app.Run();

static IResult ToFeedResponse(HttpResponse response, FeedDocumentResult? result)
{
    if (result is null)
    {
        return Results.NotFound();
    }

    if (result.StatusCode == 401)
    {
        return Results.Unauthorized();
    }

    if (!string.IsNullOrWhiteSpace(result.ETag))
    {
        response.Headers.ETag = $"\"{result.ETag}\"";
        response.Headers.CacheControl = "public, max-age=60";
    }

    if (result.StatusCode == 304)
    {
        return Results.StatusCode(StatusCodes.Status304NotModified);
    }

    return Results.Content(result.Body!, result.ContentType!, Encoding.UTF8);
}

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

    return start >= 0 && end < fileLength && start <= end;
}

static Guid? ParseFeedIdFromTusMetadata(string? metadata)
{
    var value = ParseTusMetadataValue(metadata, "feedId");
    return Guid.TryParse(value, out var id) ? id : null;
}

static string? ParseTusMetadataValue(string? metadata, string key)
{
    if (string.IsNullOrWhiteSpace(metadata))
    {
        return null;
    }

    foreach (var part in metadata.Split(','))
    {
        var kv = part.Trim().Split(' ', 2);
        if (kv.Length == 2 && string.Equals(kv[0], key, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(kv[1]));
            }
            catch
            {
                return kv[1];
            }
        }
    }

    return null;
}

public sealed record ChapterBatchRequest(List<ChapterDto> Chapters);

public sealed record ChapterDto(long StartMs, string Title, long? EndMs = null, string? ImageUrl = null);

public sealed record ApiKeyCreateRequest(string? Name);

public sealed record WebhookCreateRequest(string Url, string? Secret, string? Events);

public sealed record WorkspaceSettingsRequest(string[]? AllowedProviders, int? YoutubeMaxDurationMinutes);

public partial class Program;
