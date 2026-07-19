using System.Diagnostics;
using FeedForge.Application.Abstractions;
using FeedForge.Application.Security;
using FeedForge.Application.Webhooks;
using FeedForge.Domain;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FeedForge.Application.Ingest;

public sealed class IngestProcessor
{
    private readonly IFeedForgeDbContext _db;
    private readonly IEnumerable<ISourceProvider> _providers;
    private readonly IBlobStorage _blobStorage;
    private readonly IMediaProbe _mediaProbe;
    private readonly WebhookDispatcher _webhooks;
    private readonly ILogger<IngestProcessor> _logger;

    public IngestProcessor(
        IFeedForgeDbContext db,
        IEnumerable<ISourceProvider> providers,
        IBlobStorage blobStorage,
        IMediaProbe mediaProbe,
        WebhookDispatcher webhooks,
        ILogger<IngestProcessor> logger)
    {
        _db = db;
        _providers = providers;
        _blobStorage = blobStorage;
        _mediaProbe = mediaProbe;
        _webhooks = webhooks;
        _logger = logger;
    }

    public async Task ProcessJobAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await _db.IngestJobs
            .Include(j => j.Episode)!
                .ThenInclude(e => e!.MediaAssets)
            .Include(j => j.Episode)!
                .ThenInclude(e => e!.Feed)
            .FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);

        if (job?.Episode is null)
        {
            _logger.LogWarning("Ingest job {JobId} not found", jobId);
            return;
        }

        var episode = job.Episode;
        job.State = IngestJobState.Running;
        job.Attempts += 1;
        job.CurrentStep = "resolve";
        episode.PublishState = PublishState.Processing;
        await _db.SaveChangesAsync(cancellationToken);

        string? tempFile = null;
        try
        {
            var provider = _providers.FirstOrDefault(p =>
                string.Equals(p.ProviderId, job.ProviderId, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"No provider registered for '{job.ProviderId}'.");

            var descriptor = new SourceDescriptor(
                job.ProviderId,
                job.SourceUrl,
                job.ProviderId is "upload" ? job.SourceUrl : null,
                null);

            var manifest = await provider.ResolveAsync(descriptor, cancellationToken);
            if (!string.IsNullOrWhiteSpace(manifest.Title) && episode.Title is "Processing…" or null or "")
            {
                episode.Title = manifest.Title;
            }

            episode.Description ??= manifest.Description;
            episode.Author ??= manifest.Author;
            if (manifest.ArtworkUrl is not null)
            {
                episode.ImageUrl ??= manifest.ArtworkUrl.ToString();
            }

            job.CurrentStep = "download";
            await _db.SaveChangesAsync(cancellationToken);

            var candidate = manifest.MediaCandidates.FirstOrDefault()
                ?? throw new InvalidOperationException("Source provider returned no media candidates.");

            if (!string.IsNullOrWhiteSpace(candidate.LocalPath) && File.Exists(candidate.LocalPath))
            {
                tempFile = candidate.LocalPath;
            }
            else if (candidate.RequiresDownload)
            {
                tempFile = await DownloadToTempAsync(candidate.Url, cancellationToken);
            }
            else
            {
                throw new InvalidOperationException("Media candidate has no local path and does not require download.");
            }

            job.CurrentStep = "probe";
            await _db.SaveChangesAsync(cancellationToken);
            var probe = await _mediaProbe.ProbeAsync(tempFile, cancellationToken);

            var shouldTranscode = NeedsTranscode(job.TranscodeProfile, probe, candidate.MimeType);
            if (shouldTranscode)
            {
                job.CurrentStep = "transcode";
                await _db.SaveChangesAsync(cancellationToken);
                var transcoded = await TranscodeToMp3Async(tempFile, cancellationToken);
                if (!string.Equals(tempFile, candidate.LocalPath, StringComparison.Ordinal))
                {
                    TryDelete(tempFile);
                }

                tempFile = transcoded;
                probe = await _mediaProbe.ProbeAsync(tempFile, cancellationToken);
            }

            job.CurrentStep = "store";
            await _db.SaveChangesAsync(cancellationToken);

            await using var stream = File.OpenRead(tempFile);
            var key = $"episodes/{episode.Guid:D}/v1/audio.mp3";
            var stored = await _blobStorage.PutAsync(
                stream,
                new ObjectMetadata(key, "audio/mpeg", probe.ByteLength),
                cancellationToken);

            var asset = new MediaAsset
            {
                EpisodeId = episode.Id,
                Variant = MediaVariant.AudioMp3,
                MimeType = stored.ContentType,
                ByteLength = stored.ByteLength,
                DurationMs = probe.DurationMs,
                StorageProvider = "local",
                StorageKey = stored.Key,
                PublicUrl = stored.PublicUrl,
                Checksum = stored.Checksum,
                Version = 1
            };

            _db.MediaAssets.Add(asset);
            episode.DurationMs = probe.DurationMs;
            episode.PublishState = PublishState.Ready;
            episode.UpdatedAt = DateTimeOffset.UtcNow;
            episode.ErrorMessage = null;

            job.CurrentStep = "publish";
            job.State = IngestJobState.Succeeded;
            job.CompletedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);

            if (episode.Feed is not null)
            {
                await _webhooks.DispatchAsync(
                    episode.Feed.WorkspaceId,
                    "episode.ready",
                    new { episodeId = episode.Id, feedId = episode.FeedId, title = episode.Title, jobId = job.Id },
                    cancellationToken);
            }

            _logger.LogInformation("Ingest job {JobId} succeeded for episode {EpisodeId}", jobId, episode.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ingest job {JobId} failed", jobId);
            job.State = IngestJobState.Failed;
            job.ErrorMessage = ex.Message;
            job.CompletedAt = DateTimeOffset.UtcNow;
            episode.PublishState = PublishState.Failed;
            episode.ErrorMessage = ex.Message;
            episode.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);

            if (episode.Feed is not null)
            {
                await _webhooks.DispatchAsync(
                    episode.Feed.WorkspaceId,
                    "episode.failed",
                    new { episodeId = episode.Id, feedId = episode.FeedId, error = ex.Message, jobId = job.Id },
                    cancellationToken);
            }
        }
        finally
        {
            if (tempFile is not null && tempFile.Contains(Path.GetTempPath(), StringComparison.Ordinal))
            {
                TryDelete(tempFile);
            }
        }
    }

    private static bool NeedsTranscode(string? profile, MediaProbeResult probe, string? mimeType)
    {
        if (string.Equals(profile, "copy", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(mimeType, "audio/mpeg", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var format = probe.FormatName?.ToLowerInvariant() ?? string.Empty;
        return !format.Contains("mp3", StringComparison.Ordinal);
    }

    private static async Task<string> DownloadToTempAsync(string url, CancellationToken cancellationToken)
    {
        if (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(url).LocalPath;
        }

        if (File.Exists(url))
        {
            return url;
        }

        UrlSafety.EnsureSafeHttpUrl(url);
        using var http = new HttpClient();
        var bytes = await http.GetByteArrayAsync(url, cancellationToken);
        var path = Path.Combine(Path.GetTempPath(), $"feedforge-{Guid.NewGuid():N}.bin");
        await File.WriteAllBytesAsync(path, bytes, cancellationToken);
        return path;
    }

    private static async Task<string> TranscodeToMp3Async(string inputPath, CancellationToken cancellationToken)
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"feedforge-{Guid.NewGuid():N}.mp3");
        var psi = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = $"-y -i \"{inputPath}\" -vn -acodec libmp3lame -b:a 128k \"{outputPath}\"",
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start ffmpeg.");
        var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0 || !File.Exists(outputPath))
        {
            throw new InvalidOperationException($"ffmpeg failed: {stderr}");
        }

        return outputPath;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // best-effort cleanup
        }
    }
}
