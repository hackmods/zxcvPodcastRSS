using zxcvPodcastRSS.Snapshots;

namespace zxcvPodcastRSS.Emitters;

/// <summary>
/// Renders a catalog snapshot into a feed document (RSS, JSON Feed, etc.).
/// </summary>
public interface IFeedEmitter
{
    string FormatId { get; }

    string ContentType { get; }

    string Render(FeedSnapshot snapshot);
}
