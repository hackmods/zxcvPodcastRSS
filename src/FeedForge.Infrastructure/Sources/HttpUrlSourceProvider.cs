using FeedForge.Application.Abstractions;

namespace FeedForge.Infrastructure.Sources;

public sealed class HttpUrlSourceProvider : ISourceProvider
{
    private static readonly HttpClient Http = new();

    public string ProviderId => "http-url";

    public string DisplayName => "Direct HTTP Media URL";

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

        return uri.Scheme is "http" or "https";
    }

    public async Task<SourceManifest> ResolveAsync(SourceDescriptor input, CancellationToken cancellationToken = default)
    {
        var url = input.Url ?? throw new ArgumentException("Url is required.");
        ValidateNotPrivate(url);

        using var request = new HttpRequestMessage(HttpMethod.Head, url);
        using var response = await Http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        var length = response.Content.Headers.ContentLength;
        var title = Path.GetFileName(new Uri(url).AbsolutePath);
        if (string.IsNullOrWhiteSpace(title))
        {
            title = "Remote media";
        }

        return new SourceManifest(
            Title: Uri.UnescapeDataString(title),
            Description: null,
            Author: null,
            ArtworkUrl: null,
            MediaCandidates:
            [
                new SourceMediaCandidate(url, contentType, length, null, RequiresDownload: true)
            ],
            Metadata: new Dictionary<string, string>());
    }

    private static void ValidateNotPrivate(string url)
    {
        var host = new Uri(url).Host;
        if (host is "localhost" or "127.0.0.1" or "::1" || host.StartsWith("10.") || host.StartsWith("192.168.") || host.StartsWith("169.254."))
        {
            throw new InvalidOperationException("Refusing to fetch private/internal URLs (SSRF protection).");
        }
    }
}
