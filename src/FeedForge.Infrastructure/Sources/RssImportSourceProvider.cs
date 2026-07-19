using System.Xml.Linq;
using FeedForge.Application.Abstractions;
using FeedForge.Application.Security;
using Microsoft.Extensions.Logging;

namespace FeedForge.Infrastructure.Sources;

/// <summary>
/// Imports the first enclosure from an external RSS feed item list.
/// LEGAL: Only import content you have rights to redistribute. This provider
/// re-hosts media and must not be used to pirate copyrighted feeds.
/// </summary>
public sealed class RssImportSourceProvider : ISourceProvider
{
    private static readonly HttpClient Http = new();
    private readonly ILogger<RssImportSourceProvider> _logger;

    public RssImportSourceProvider(ILogger<RssImportSourceProvider> logger)
    {
        _logger = logger;
    }

    public string ProviderId => "rss-import";

    public string DisplayName => "RSS Import (legal use only)";

    public bool CanHandle(SourceDescriptor input)
        => string.Equals(input.ProviderId, ProviderId, StringComparison.OrdinalIgnoreCase)
           && !string.IsNullOrWhiteSpace(input.Url);

    public async Task<SourceManifest> ResolveAsync(SourceDescriptor input, CancellationToken cancellationToken = default)
    {
        var url = input.Url ?? throw new ArgumentException("Url is required.");
        UrlSafety.EnsureSafeHttpUrl(url);
        _logger.LogWarning(
            "rss-import used for {Url}. Ensure you have redistribution rights.",
            url);

        var xml = await Http.GetStringAsync(url, cancellationToken);
        var doc = XDocument.Parse(xml);
        XNamespace itunes = "http://www.itunes.com/dtds/podcast-1.0.dtd";

        var item = doc.Descendants("item").FirstOrDefault()
            ?? throw new InvalidOperationException("RSS feed has no items.");

        var title = item.Element("title")?.Value ?? "Imported episode";
        var description = item.Element("description")?.Value
                          ?? item.Element(itunes + "summary")?.Value;
        var author = item.Element(itunes + "author")?.Value;
        var enclosure = item.Element("enclosure")
            ?? throw new InvalidOperationException("First RSS item has no enclosure.");

        var enclosureUrl = enclosure.Attribute("url")?.Value
            ?? throw new InvalidOperationException("Enclosure missing url.");
        UrlSafety.EnsureSafeHttpUrl(enclosureUrl);
        var mime = enclosure.Attribute("type")?.Value ?? "audio/mpeg";
        long? length = long.TryParse(enclosure.Attribute("length")?.Value, out var l) ? l : null;

        return new SourceManifest(
            Title: title,
            Description: description + "\n\n[Imported via rss-import — verify redistribution rights]",
            Author: author,
            ArtworkUrl: null,
            MediaCandidates:
            [
                new SourceMediaCandidate(enclosureUrl, mime, length, null, RequiresDownload: true)
            ],
            Metadata: new Dictionary<string, string>
            {
                ["warning"] = "legal-redistribution-required",
                ["sourceFeed"] = url
            });
    }
}
