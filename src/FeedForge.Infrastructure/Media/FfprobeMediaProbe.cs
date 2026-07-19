using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using FeedForge.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace FeedForge.Infrastructure.Media;

public sealed class FfprobeMediaProbe : IMediaProbe
{
    private readonly ILogger<FfprobeMediaProbe> _logger;

    public FfprobeMediaProbe(ILogger<FfprobeMediaProbe> logger)
    {
        _logger = logger;
    }

    public async Task<MediaProbeResult> ProbeAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Media file not found for probe.", filePath);
        }

        var fileInfo = new FileInfo(filePath);
        var psi = new ProcessStartInfo
        {
            FileName = "ffprobe",
            Arguments = $"-v quiet -print_format json -show_format -show_streams \"{filePath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return Fallback(fileInfo);
        }

        var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            _logger.LogWarning("ffprobe failed for {Path}; using file length fallback", filePath);
            return Fallback(fileInfo);
        }

        using var doc = JsonDocument.Parse(stdout);
        var root = doc.RootElement;
        long durationMs = 0;
        string? codec = null;
        string? formatName = null;
        int? bitrate = null;

        if (root.TryGetProperty("format", out var format))
        {
            if (format.TryGetProperty("duration", out var durationProp)
                && double.TryParse(durationProp.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
            {
                durationMs = (long)(seconds * 1000);
            }

            if (format.TryGetProperty("format_name", out var formatNameProp))
            {
                formatName = formatNameProp.GetString();
            }

            if (format.TryGetProperty("bit_rate", out var br)
                && int.TryParse(br.GetString(), out var parsedBr))
            {
                bitrate = parsedBr;
            }
        }

        if (root.TryGetProperty("streams", out var streams))
        {
            foreach (var stream in streams.EnumerateArray())
            {
                if (stream.TryGetProperty("codec_type", out var type)
                    && type.GetString() == "audio"
                    && stream.TryGetProperty("codec_name", out var codecProp))
                {
                    codec = codecProp.GetString();
                    break;
                }
            }
        }

        return new MediaProbeResult(durationMs, fileInfo.Length, codec, formatName, bitrate);
    }

    private static MediaProbeResult Fallback(FileInfo fileInfo)
        => new(0, fileInfo.Length, null, null, null);
}
