using FeedForge.Application.Abstractions;
using FeedForge.Infrastructure.Storage;

namespace FeedForge.Infrastructure.Sources;

public sealed class UploadSourceProvider : ISourceProvider
{
    private readonly LocalBlobStorage _blobStorage;

    public UploadSourceProvider(LocalBlobStorage blobStorage)
    {
        _blobStorage = blobStorage;
    }

    public string ProviderId => "upload";

    public string DisplayName => "Direct Upload";

    public bool CanHandle(SourceDescriptor input)
        => string.Equals(input.ProviderId, ProviderId, StringComparison.OrdinalIgnoreCase)
           && !string.IsNullOrWhiteSpace(input.UploadId);

    public Task<SourceManifest> ResolveAsync(SourceDescriptor input, CancellationToken cancellationToken = default)
    {
        var key = input.UploadId ?? throw new ArgumentException("UploadId is required.");
        var path = _blobStorage.GetFullPath(key);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Uploaded file not found: {key}", path);
        }

        var title = Path.GetFileNameWithoutExtension(key);
        var ext = Path.GetExtension(path).ToLowerInvariant();
        var mime = ext switch
        {
            ".mp3" => "audio/mpeg",
            ".m4a" => "audio/mp4",
            ".mp4" => "video/mp4",
            ".wav" => "audio/wav",
            _ => "application/octet-stream"
        };

        var manifest = new SourceManifest(
            Title: title,
            Description: null,
            Author: null,
            ArtworkUrl: null,
            MediaCandidates:
            [
                new SourceMediaCandidate(
                    Url: path,
                    MimeType: mime,
                    ByteLength: new FileInfo(path).Length,
                    DurationMs: null,
                    RequiresDownload: false,
                    LocalPath: path)
            ],
            Metadata: new Dictionary<string, string>());

        return Task.FromResult(manifest);
    }
}
