namespace zxcvPodcastRSS.Snapshots;

/// <summary>
/// Immutable read model passed to feed emitters.
/// </summary>
public sealed record FeedSnapshot(
    FeedChannelSnapshot Channel,
    IReadOnlyList<EpisodeSnapshot> Episodes);

public sealed record FeedChannelSnapshot(
    string Title,
    string Link,
    string? Language,
    string? Subtitle,
    string? Author,
    string? Summary,
    string? Description,
    string? OwnerName,
    string? OwnerEmail,
    string Explicit,
    string? ImageUrl,
    string? Category,
    string? SelfLink);

public sealed record EpisodeSnapshot(
    string Guid,
    string Title,
    string? Description,
    string? Summary,
    string? Author,
    string? Link,
    string EnclosureUrl,
    string MimeType,
    long ByteLength,
    long? DurationMs,
    string? DurationFormatted,
    DateTimeOffset PublishDate,
    string? ImageUrl,
    string Explicit,
    string? EpisodeType,
    int? SeasonNumber,
    int? EpisodeNumber,
    string? ChaptersUrl);
