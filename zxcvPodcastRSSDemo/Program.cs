using zxcvPodcastRSS;
using zxcvPodcastRSS.Models;

// Initialize the Podcast Feed
var podcastFeed = new PodcastFeed();

// Set Podcast Feed information for the feed owner
podcastFeed.SetFeedOwner("Owner Name", "email@ryanmorris.ca");

// Set Podcast Feed information containing general Podcast information
podcastFeed.SetFeedDetails(
    "Podcast Title",
    "http://ryanmorris.ca",
    "My awesome podcast summary.",
    "A detail description of what our Podcast covers.");
podcastFeed.Feed.Author = "Owner Name";
podcastFeed.Feed.Category = "Technology";
podcastFeed.Feed.ImageURL = "https://via.placeholder.com/1400x1400.png?text=Podcast";
podcastFeed.Feed.SelfLink = "https://example.com/feed.xml";

// Add a Podcast episode with enclosure metadata required for valid RSS
podcastFeed.AddPodcast(new PodcastModel
{
    Title = "Podcast Title",
    Summary = "Podcast Summary",
    Description = "Podcast Description",
    EnclosureUrl = "https://cdn.example.com/episode-1.mp3",
    Link = "https://example.com/episodes/1",
    MimeType = "audio/mpeg",
    ByteLength = 5_242_880,
    DurationMs = 1_800_000,
    PublishDateOffset = DateTimeOffset.UtcNow,
    Explicit = "no",
    Image = new PodcastImage
    {
        url = "https://via.placeholder.com/1400x1400.png?text=Episode",
        title = "Podcast Title",
        link = "https://via.placeholder.com/1400x1400.png?text=Episode"
    }
});

// Generate the iTunes-supported Podcast feed
var generatedRss = podcastFeed.GenerateFeed();

Console.WriteLine("Generated feed:");
Console.WriteLine(generatedRss);
