using System.Diagnostics;
using System.Text.Json;
using FeedForge.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace FeedForge.Infrastructure.Sources;

public sealed class YouTubeSourceProvider : ISourceProvider
{
    private readonly ILogger<YouTubeSourceProvider> _logger;

    public YouTubeSourceProvider(ILogger<YouTubeSourceProvider> logger)
    {
        _logger = logger;
    }

    public string ProviderId => "youtube";

    public string DisplayName => "YouTube";

    public bool CanHandle(SourceDescriptor input)
    {
        if (!string.Equals(input.ProviderId, ProviderId, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(input.Url))
        {
            return false;
        }

        if (!Uri.TryCreate(input.Url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Host.Contains("youtube.com", StringComparison.OrdinalIgnoreCase)
               || uri.Host.Contains("youtu.be", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<SourceManifest> ResolveAsync(SourceDescriptor input, CancellationToken cancellationToken = default)
    {
        var url = input.Url ?? throw new ArgumentException("Url is required.");
        var workDir = Path.Combine(Path.GetTempPath(), $"feedforge-yt-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);

        try
        {
            var metaJson = await RunYtDlpAsync(
                $"--dump-single-json --no-playlist \"{url}\"",
                workDir,
                cancellationToken);

            using var doc = JsonDocument.Parse(metaJson);
            var root = doc.RootElement;
            var title = root.TryGetProperty("title", out var t) ? t.GetString() ?? "YouTube audio" : "YouTube audio";
            var description = root.TryGetProperty("description", out var d) ? d.GetString() : null;
            var author = root.TryGetProperty("uploader", out var u) ? u.GetString() : null;
            Uri? artwork = null;
            if (root.TryGetProperty("thumbnail", out var thumb) && Uri.TryCreate(thumb.GetString(), UriKind.Absolute, out var art))
            {
                artwork = art;
            }

            var outputTemplate = Path.Combine(workDir, "audio.%(ext)s");
            await RunYtDlpAsync(
                $"-x --audio-format mp3 --audio-quality 5 -o \"{outputTemplate}\" --no-playlist \"{url}\"",
                workDir,
                cancellationToken);

            var audioFile = Directory.GetFiles(workDir, "audio.*").FirstOrDefault()
                ?? throw new InvalidOperationException("yt-dlp did not produce an audio file.");

            return new SourceManifest(
                Title: title,
                Description: description,
                Author: author,
                ArtworkUrl: artwork,
                MediaCandidates:
                [
                    new SourceMediaCandidate(
                        Url: audioFile,
                        MimeType: "audio/mpeg",
                        ByteLength: new FileInfo(audioFile).Length,
                        DurationMs: null,
                        RequiresDownload: false,
                        LocalPath: audioFile)
                ],
                Metadata: new Dictionary<string, string>
                {
                    ["sourceUrl"] = url,
                    ["provider"] = "youtube"
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "YouTube resolve failed for {Url}", url);
            throw;
        }
    }

    private static async Task<string> RunYtDlpAsync(string args, string workDir, CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "yt-dlp",
            Arguments = args,
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start yt-dlp. Is it installed?");

        var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"yt-dlp failed ({process.ExitCode}): {stderr}");
        }

        return stdout;
    }
}
