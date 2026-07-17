namespace zxcvPodcastRSS.Models;

/// <summary>
/// The Podcast model for individual episode entries.
/// </summary>
public class PodcastModel
{
    public string? Title { get; set; }

    /// <summary>
    /// Episode web page link (not the media enclosure).
    /// </summary>
    public string? Link { get; set; }

    /// <summary>
    /// Direct media URL for the RSS enclosure.
    /// When unset, <see cref="Link"/> is used for backward compatibility.
    /// </summary>
    public string? EnclosureUrl { get; set; }

    public string? MimeType { get; set; } = "audio/mpeg";

    /// <summary>
    /// Exact enclosure byte length. Required for valid RSS.
    /// </summary>
    public long? ByteLength { get; set; }

    /// <summary>
    /// Duration in milliseconds. Preferred over <see cref="Duration"/>.
    /// </summary>
    public long? DurationMs { get; set; }

    public string? Description { get; set; }

    public string? Summary { get; set; }

    public string? Author { get; set; }

    public string? AtomLink { get; set; }

    public string? Docs { get; set; }

    public string? Generator { get; set; }

    /// <summary>
    /// Optional pre-formatted RFC 822 date. Prefer <see cref="PublishDateOffset"/>.
    /// </summary>
    public string? PublishDate { get; set; }

    public DateTimeOffset? PublishDateOffset { get; set; }

    /// <summary>
    /// Optional pre-formatted itunes:duration. Prefer <see cref="DurationMs"/>.
    /// </summary>
    public string? Duration { get; set; }

    public string? Guid { get; set; }

    public PodcastImage? Image { get; set; }

    public string? Language { get; set; }

    public string? LastBuildDate { get; set; }

    /// <summary>
    /// itunes:explicit value: yes / no / clean.
    /// </summary>
    public string Explicit { get; set; } = "no";

    public string? EpisodeType { get; set; } = "full";

    public int? SeasonNumber { get; set; }

    public int? EpisodeNumber { get; set; }

    public string? ChaptersUrl { get; set; }
}

/// <summary>
/// The Podcast Image used for Episode artwork.
/// </summary>
public class PodcastImage
{
    public PodcastImage()
    {
        url = "";
        title = "";
        link = "";
    }

    public string url { get; set; }

    public string title { get; set; }

    public string link { get; set; }
}
