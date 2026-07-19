namespace FeedForge.Application.Abstractions;

public interface IMediaProbe
{
    Task<MediaProbeResult> ProbeAsync(string filePath, CancellationToken cancellationToken = default);
}

public sealed record MediaProbeResult(
    long DurationMs,
    long ByteLength,
    string? Codec,
    string? FormatName,
    int? Bitrate);
