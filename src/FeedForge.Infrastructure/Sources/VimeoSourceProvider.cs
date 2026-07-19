using FeedForge.Application.Abstractions;

namespace FeedForge.Infrastructure.Sources;

/// <summary>
/// Vimeo ingest via yt-dlp (same extraction engine as YouTube).
/// </summary>
public sealed class VimeoSourceProvider : ISourceProvider
{
    private readonly YouTubeSourceProvider _ytDlp;

    public VimeoSourceProvider(YouTubeSourceProvider ytDlp)
    {
        _ytDlp = ytDlp;
    }

    public string ProviderId => "vimeo";

    public string DisplayName => "Vimeo";

    public bool CanHandle(SourceDescriptor input)
    {
        if (!string.Equals(input.ProviderId, ProviderId, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(input.Url))
        {
            return false;
        }

        return Uri.TryCreate(input.Url, UriKind.Absolute, out var uri)
               && uri.Host.Contains("vimeo.com", StringComparison.OrdinalIgnoreCase);
    }

    public Task<SourceManifest> ResolveAsync(SourceDescriptor input, CancellationToken cancellationToken = default)
        => _ytDlp.ResolveAsync(input with { ProviderId = "youtube" }, cancellationToken);
}
