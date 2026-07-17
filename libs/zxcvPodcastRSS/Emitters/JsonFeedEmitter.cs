using System.Text.Json;
using System.Text.Json.Serialization;
using zxcvPodcastRSS.Snapshots;

namespace zxcvPodcastRSS.Emitters;

public sealed class JsonFeedEmitter : IFeedEmitter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string FormatId => "json-feed";

    public string ContentType => "application/feed+json; charset=utf-8";

    public string Render(FeedSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var doc = new
        {
            version = "https://jsonfeed.org/version/1.1",
            title = snapshot.Channel.Title,
            home_page_url = snapshot.Channel.Link,
            feed_url = snapshot.Channel.SelfLink,
            description = snapshot.Channel.Description ?? snapshot.Channel.Summary,
            icon = snapshot.Channel.ImageUrl,
            authors = string.IsNullOrWhiteSpace(snapshot.Channel.Author)
                ? null
                : new[] { new { name = snapshot.Channel.Author } },
            items = snapshot.Episodes.Select(e => new
            {
                id = e.Guid,
                title = e.Title,
                content_html = e.Description,
                summary = e.Summary,
                url = e.Link,
                date_published = e.PublishDate.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                image = e.ImageUrl,
                attachments = new[]
                {
                    new
                    {
                        url = e.EnclosureUrl,
                        mime_type = e.MimeType,
                        size_in_bytes = e.ByteLength,
                        duration_in_seconds = e.DurationMs.HasValue ? e.DurationMs.Value / 1000 : (long?)null
                    }
                }
            }).ToList()
        };

        return JsonSerializer.Serialize(doc, Options);
    }
}
