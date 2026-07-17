using FeedForge.Domain;
using FeedForge.Domain.Entities;
using zxcvPodcastRSS.Snapshots;

namespace FeedForge.Application.Feeds;

public static class FeedSnapshotMapper
{
    public static FeedSnapshot ToSnapshot(Feed feed, string? selfLink = null, IEnumerable<Episode>? episodes = null)
    {
        var readyEpisodes = (episodes ?? feed.Episodes)
            .Where(e => e.PublishState == PublishState.Ready)
            .AsEnumerable()
            .OrderByDescending(e => e.PublishDate)
            .ThenBy(e => e.SortOrder)
            .Select(MapEpisode)
            .ToList();

        return new FeedSnapshot(
            new FeedChannelSnapshot(
                Title: feed.Title,
                Link: feed.Link,
                Language: feed.Language,
                Subtitle: feed.Subtitle,
                Author: feed.Author,
                Summary: feed.Summary,
                Description: feed.Description,
                OwnerName: feed.OwnerName,
                OwnerEmail: feed.OwnerEmail,
                Explicit: ToExplicitString(feed.Explicit),
                ImageUrl: feed.ImageUrl,
                Category: feed.Category,
                SelfLink: selfLink),
            readyEpisodes);
    }

    private static EpisodeSnapshot MapEpisode(Episode episode)
    {
        var asset = SelectEnclosure(episode)
            ?? throw new InvalidOperationException($"Episode {episode.Id} is ready but has no media asset.");

        return new EpisodeSnapshot(
            Guid: episode.Guid.ToString("D"),
            Title: episode.Title,
            Description: episode.Description,
            Summary: episode.Summary,
            Author: episode.Author,
            Link: episode.Link,
            EnclosureUrl: asset.PublicUrl,
            MimeType: asset.MimeType,
            ByteLength: asset.ByteLength,
            DurationMs: episode.DurationMs ?? asset.DurationMs,
            DurationFormatted: null,
            PublishDate: episode.PublishDate,
            ImageUrl: episode.ImageUrl,
            Explicit: ToExplicitString(episode.Explicit),
            EpisodeType: episode.EpisodeType.ToString().ToLowerInvariant(),
            SeasonNumber: episode.SeasonNumber,
            EpisodeNumber: episode.EpisodeNumber,
            ChaptersUrl: null);
    }

    public static MediaAsset? SelectEnclosure(Episode episode)
    {
        return episode.MediaAssets
            .OrderBy(a => a.Variant switch
            {
                MediaVariant.AudioMp3 => 0,
                MediaVariant.AudioM4a => 1,
                MediaVariant.VideoMp4 => 2,
                _ => 9
            })
            .ThenByDescending(a => a.Version)
            .FirstOrDefault(a => !string.IsNullOrWhiteSpace(a.PublicUrl) && a.ByteLength > 0);
    }

    public static string ToExplicitString(ExplicitLevel level) => level switch
    {
        ExplicitLevel.Yes => "yes",
        ExplicitLevel.Clean => "clean",
        _ => "no"
    };
}
