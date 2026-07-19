namespace FeedForge.Application.Abstractions;

public interface ISourceProvider
{
    string ProviderId { get; }

    string DisplayName { get; }

    bool CanHandle(SourceDescriptor input);

    Task<SourceManifest> ResolveAsync(SourceDescriptor input, CancellationToken cancellationToken = default);
}

public sealed record SourceDescriptor(
    string ProviderId,
    string? Url,
    string? UploadId,
    IReadOnlyDictionary<string, string>? Options);

public sealed record SourceManifest(
    string Title,
    string? Description,
    string? Author,
    Uri? ArtworkUrl,
    IReadOnlyList<SourceMediaCandidate> MediaCandidates,
    IReadOnlyDictionary<string, string> Metadata);

public sealed record SourceMediaCandidate(
    string Url,
    string? MimeType,
    long? ByteLength,
    long? DurationMs,
    bool RequiresDownload,
    string? LocalPath = null);
