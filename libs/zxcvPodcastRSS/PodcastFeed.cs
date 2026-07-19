using System.Globalization;
using zxcvPodcastRSS.Emitters;
using zxcvPodcastRSS.Models;
using zxcvPodcastRSS.Snapshots;

namespace zxcvPodcastRSS;

/// <summary>
/// Builds an iTunes-compatible podcast RSS feed from in-memory models.
/// </summary>
public class PodcastFeed
{
    private const string LibraryVersion = "2.0.0";
    private readonly RssFeedEmitter _emitter = new();

    public FeedModel Feed;

    public List<PodcastModel> Podcasts;

    public PodcastFeed()
    {
        Feed = new FeedModel();
        Podcasts = new List<PodcastModel>();
    }

    public PodcastFeed(FeedModel feed)
    {
        Feed = feed ?? new FeedModel();
        Podcasts = new List<PodcastModel>();
    }

    public PodcastFeed(List<PodcastModel> podcasts)
    {
        Feed = new FeedModel();
        Podcasts = podcasts ?? new List<PodcastModel>();
    }

    public PodcastFeed(FeedModel? feed, PodcastModel podcast)
    {
        Feed = feed ?? new FeedModel();
        Podcasts = podcast is null ? new List<PodcastModel>() : new List<PodcastModel> { podcast };
    }

    public PodcastFeed(FeedModel? feed, List<PodcastModel>? podcasts)
    {
        Feed = feed ?? new FeedModel();
        Podcasts = podcasts ?? new List<PodcastModel>();
    }

    public string Version => LibraryVersion;

    public void SetFeedDetails(string title, string link, string summary, string description)
    {
        Feed.Title = title;
        Feed.Link = link;
        Feed.Summary = summary;
        Feed.Description = description;
    }

    public void SetFeedOwner(string ownerName, string ownerEmail)
    {
        Feed.OwnerName = ownerName;
        Feed.OwnerEmail = ownerEmail;
    }

    public void AddPodcast(PodcastModel podcast)
    {
        ArgumentNullException.ThrowIfNull(podcast);
        EnsureEpisodeIdentity(podcast);
        Podcasts.Add(podcast);
    }

    public void AddPodcast(string title, string podcastUrl, string imageUrl)
    {
        AddPodcast(title, "", podcastUrl, imageUrl, "");
    }

    public void AddPodcast(string title, string summary, string podcastUrl, string imageUrl)
    {
        AddPodcast(title, summary, podcastUrl, imageUrl, summary);
    }

    public void AddPodcast(string title, string summary, string podcastUrl, string imageUrl, string? description)
    {
        var podcast = new PodcastModel
        {
            Title = title,
            Summary = summary,
            EnclosureUrl = podcastUrl,
            Link = podcastUrl,
            Image = new PodcastImage
            {
                url = imageUrl,
                link = imageUrl,
                title = title
            },
            Description = description ?? string.Empty,
            Guid = Guid.NewGuid().ToString("D")
        };

        Podcasts.Add(podcast);
    }

    public void UpdatePodcasts(List<PodcastModel>? podcasts)
    {
        if (podcasts is { Count: > 0 })
        {
            foreach (var podcast in podcasts)
            {
                EnsureEpisodeIdentity(podcast);
            }

            Podcasts = podcasts;
        }
    }

    public void RemovePodcast(int index)
    {
        if (index >= 0 && index < Podcasts.Count)
        {
            Podcasts.RemoveAt(index);
        }
    }

    public void RemovePodcast(PodcastModel podcast)
    {
        var found = Podcasts.FirstOrDefault(x => ReferenceEquals(x, podcast) || x == podcast);
        if (found is not null)
        {
            Podcasts.Remove(found);
        }
    }

    public void RemovePodcast(string podcastTitle)
    {
        var found = Podcasts.FirstOrDefault(x => x.Title == podcastTitle);
        if (found is not null)
        {
            Podcasts.Remove(found);
        }
    }

    public string GenerateFeed()
    {
        return GenerateFeed(int.MaxValue);
    }

    public string GenerateFeed(int resultCount)
    {
        if (resultCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(resultCount));
        }

        var snapshot = ToSnapshot(resultCount);
        return _emitter.Render(snapshot);
    }

    public FeedSnapshot ToSnapshot(int resultCount = int.MaxValue)
    {
        foreach (var podcast in Podcasts)
        {
            EnsureEpisodeIdentity(podcast);
        }

        var episodes = Podcasts
            .Take(resultCount == int.MaxValue ? Podcasts.Count : resultCount)
            .Select(MapEpisode)
            .ToList();

        return new FeedSnapshot(
            new FeedChannelSnapshot(
                Title: Feed.Title ?? string.Empty,
                Link: Feed.Link ?? string.Empty,
                Language: Feed.Language,
                Subtitle: Feed.Subtitle,
                Author: Feed.Author,
                Summary: Feed.Summary,
                Description: Feed.Description,
                OwnerName: Feed.OwnerName,
                OwnerEmail: Feed.OwnerEmail,
                Explicit: Feed.Explicit,
                ImageUrl: Feed.ImageURL,
                Category: Feed.Category,
                SelfLink: Feed.SelfLink),
            episodes);
    }

    private static void EnsureEpisodeIdentity(PodcastModel podcast)
    {
        if (string.IsNullOrWhiteSpace(podcast.Guid))
        {
            podcast.Guid = Guid.NewGuid().ToString("D");
        }
    }

    private static EpisodeSnapshot MapEpisode(PodcastModel podcast)
    {
        var enclosureUrl = !string.IsNullOrWhiteSpace(podcast.EnclosureUrl)
            ? podcast.EnclosureUrl!
            : podcast.Link ?? string.Empty;

        long? durationMs = podcast.DurationMs;
        string? durationFormatted = null;

        if (!string.IsNullOrWhiteSpace(podcast.Duration))
        {
            durationFormatted = podcast.Duration;
        }
        else if (durationMs.HasValue)
        {
            durationFormatted = RssFormatting.FormatDuration(durationMs.Value);
        }

        var publishDate = ResolvePublishDate(podcast);
        var byteLength = podcast.ByteLength ?? 0;
        var mimeType = string.IsNullOrWhiteSpace(podcast.MimeType) ? "audio/mpeg" : podcast.MimeType!;

        return new EpisodeSnapshot(
            Guid: podcast.Guid!,
            Title: podcast.Title ?? string.Empty,
            Description: podcast.Description,
            Summary: podcast.Summary,
            Author: podcast.Author,
            Link: podcast.Link,
            EnclosureUrl: enclosureUrl,
            MimeType: mimeType,
            ByteLength: byteLength,
            DurationMs: durationMs,
            DurationFormatted: durationFormatted,
            PublishDate: publishDate,
            ImageUrl: podcast.Image?.url,
            Explicit: podcast.Explicit,
            EpisodeType: podcast.EpisodeType,
            SeasonNumber: podcast.SeasonNumber,
            EpisodeNumber: podcast.EpisodeNumber,
            ChaptersUrl: podcast.ChaptersUrl);
    }

    private static DateTimeOffset ResolvePublishDate(PodcastModel podcast)
    {
        if (podcast.PublishDateOffset.HasValue)
        {
            return podcast.PublishDateOffset.Value;
        }

        if (!string.IsNullOrWhiteSpace(podcast.PublishDate)
            && DateTimeOffset.TryParse(
                podcast.PublishDate,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            return parsed;
        }

        return DateTimeOffset.UtcNow;
    }
}
