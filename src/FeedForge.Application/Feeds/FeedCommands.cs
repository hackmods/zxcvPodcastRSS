using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FeedForge.Application.Abstractions;
using FeedForge.Domain;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedForge.Application.Feeds;

public sealed class FeedCommands
{
    private readonly IFeedForgeDbContext _db;

    public FeedCommands(IFeedForgeDbContext db)
    {
        _db = db;
    }

    public async Task<Feed> CreateFeedAsync(CreateFeedRequest request, CancellationToken cancellationToken = default)
    {
        var workspace = await EnsureDefaultWorkspaceAsync(cancellationToken);

        var feed = new Feed
        {
            WorkspaceId = workspace.Id,
            Title = request.Title,
            Link = request.Link ?? "https://localhost",
            Author = request.Author,
            Description = request.Description,
            Summary = request.Description,
            Language = request.Language ?? "en-us",
            Explicit = ParseExplicit(request.Explicit),
            OwnerName = request.OwnerName,
            OwnerEmail = request.OwnerEmail,
            Category = request.Category,
            ImageUrl = request.ImageUrl,
            AccessMode = AccessMode.Unlisted
        };

        _db.Feeds.Add(feed);
        await _db.SaveChangesAsync(cancellationToken);
        return feed;
    }

    public async Task<Episode> CreateDraftEpisodeAsync(Guid feedId, CreateEpisodeRequest request, CancellationToken cancellationToken = default)
    {
        var feedExists = await _db.Feeds.AnyAsync(f => f.Id == feedId, cancellationToken);
        if (!feedExists)
        {
            throw new InvalidOperationException($"Feed {feedId} not found.");
        }

        var episode = new Episode
        {
            FeedId = feedId,
            Title = request.Title,
            Description = request.Description,
            Summary = request.Summary,
            Author = request.Author,
            PublishDate = request.PublishDate ?? DateTimeOffset.UtcNow,
            PublishState = PublishState.Draft,
            ImageUrl = request.ImageUrl
        };

        _db.Episodes.Add(episode);
        await _db.SaveChangesAsync(cancellationToken);
        return episode;
    }

    public async Task<(Episode Episode, IngestJob Job, bool AlreadyExists)> StartIngestAsync(
        Guid feedId,
        IngestRequest request,
        CancellationToken cancellationToken = default)
    {
        var feedExists = await _db.Feeds.AnyAsync(f => f.Id == feedId, cancellationToken);
        if (!feedExists)
        {
            throw new InvalidOperationException($"Feed {feedId} not found.");
        }

        var sourceKey = !string.IsNullOrWhiteSpace(request.UploadId)
            ? request.UploadId!.Trim()
            : request.Url?.Trim()
              ?? throw new ArgumentException("Url or UploadId is required.");

        var normalizedUrl = sourceKey.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                            || sourceKey.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? NormalizeUrl(sourceKey)
            : sourceKey.ToLowerInvariant();
        var idempotencyKey = ComputeIdempotencyKey(feedId, normalizedUrl);

        var existing = await _db.Episodes
            .Include(e => e.IngestJobs)
            .FirstOrDefaultAsync(e => e.FeedId == feedId && e.IdempotencyKey == idempotencyKey, cancellationToken);

        if (existing is not null)
        {
            if (existing.PublishState == PublishState.Ready)
            {
                var lastJob = existing.IngestJobs.OrderByDescending(j => j.Id).FirstOrDefault()
                    ?? new IngestJob { EpisodeId = existing.Id, ProviderId = request.Provider, State = IngestJobState.Succeeded };
                return (existing, lastJob, true);
            }

            if (existing.PublishState == PublishState.Processing)
            {
                var running = existing.IngestJobs.OrderByDescending(j => j.Id).First();
                return (existing, running, true);
            }

            // Retry failed
            existing.PublishState = PublishState.Processing;
            existing.ErrorMessage = null;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            var retryJob = new IngestJob
            {
                EpisodeId = existing.Id,
                ProviderId = request.Provider,
                SourceUrl = normalizedUrl,
                TranscodeProfile = request.TranscodeProfile ?? "mp3-128",
                State = IngestJobState.Queued,
                CurrentStep = "queued"
            };
            _db.IngestJobs.Add(retryJob);
            await _db.SaveChangesAsync(cancellationToken);
            return (existing, retryJob, false);
        }

        var episode = new Episode
        {
            FeedId = feedId,
            Title = request.Title ?? "Processing…",
            PublishState = PublishState.Processing,
            IdempotencyKey = idempotencyKey,
            SourceRefJson = JsonSerializer.Serialize(new
            {
                providerId = request.Provider,
                sourceUrl = normalizedUrl,
                ingestedAt = DateTimeOffset.UtcNow,
                idempotencyKey
            })
        };

        var job = new IngestJob
        {
            Episode = episode,
            ProviderId = request.Provider,
            SourceUrl = normalizedUrl,
            TranscodeProfile = request.TranscodeProfile ?? "mp3-128",
            State = IngestJobState.Queued,
            CurrentStep = "queued"
        };

        _db.Episodes.Add(episode);
        _db.IngestJobs.Add(job);
        await _db.SaveChangesAsync(cancellationToken);
        return (episode, job, false);
    }

    public async Task<(Episode Episode, IngestJob Job)> StartUploadAsync(
        Guid feedId,
        string title,
        string stagingKey,
        string contentType,
        long byteLength,
        CancellationToken cancellationToken = default)
    {
        var feedExists = await _db.Feeds.AnyAsync(f => f.Id == feedId, cancellationToken);
        if (!feedExists)
        {
            throw new InvalidOperationException($"Feed {feedId} not found.");
        }

        var episode = new Episode
        {
            FeedId = feedId,
            Title = title,
            PublishState = PublishState.Processing,
            SourceRefJson = JsonSerializer.Serialize(new
            {
                providerId = "upload",
                uploadId = stagingKey,
                ingestedAt = DateTimeOffset.UtcNow
            })
        };

        var job = new IngestJob
        {
            Episode = episode,
            ProviderId = "upload",
            SourceUrl = stagingKey,
            State = IngestJobState.Queued,
            CurrentStep = "queued",
            TranscodeProfile = "copy"
        };

        _db.Episodes.Add(episode);
        _db.IngestJobs.Add(job);
        await _db.SaveChangesAsync(cancellationToken);
        return (episode, job);
    }

    private async Task<Workspace> EnsureDefaultWorkspaceAsync(CancellationToken cancellationToken)
    {
        // Avoid ORDER BY DateTimeOffset — SQLite provider does not support it.
        var workspace = await _db.Workspaces.OrderBy(w => w.Id).FirstOrDefaultAsync(cancellationToken);
        if (workspace is not null)
        {
            return workspace;
        }

        workspace = new Workspace { Name = "Default" };
        _db.Workspaces.Add(workspace);
        await _db.SaveChangesAsync(cancellationToken);
        return workspace;
    }

    public static string ComputeIdempotencyKey(Guid feedId, string normalizedUrl)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{feedId:D}:{normalizedUrl}"));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string NormalizeUrl(string url)
    {
        var uri = new Uri(url.Trim());
        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/').ToLowerInvariant()
               + (string.IsNullOrEmpty(uri.Query) ? string.Empty : uri.Query.ToLowerInvariant());
    }

    private static ExplicitLevel ParseExplicit(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "yes" or "true" => ExplicitLevel.Yes,
        "clean" => ExplicitLevel.Clean,
        _ => ExplicitLevel.No
    };
}

public sealed record CreateFeedRequest(
    string Title,
    string? Link,
    string? Author,
    string? Description,
    string? Language,
    string? Explicit,
    string? OwnerName,
    string? OwnerEmail,
    string? Category,
    string? ImageUrl);

public sealed record CreateEpisodeRequest(
    string Title,
    string? Description,
    string? Summary,
    string? Author,
    DateTimeOffset? PublishDate,
    string? ImageUrl);

public sealed record IngestRequest(
    string Provider,
    string? Url,
    string? Title,
    string? TranscodeProfile,
    string? UploadId = null);
