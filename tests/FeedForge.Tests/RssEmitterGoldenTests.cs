using System.Xml;
using zxcvPodcastRSS;
using zxcvPodcastRSS.Emitters;
using zxcvPodcastRSS.Models;
using zxcvPodcastRSS.Snapshots;

namespace FeedForge.Tests;

[TestClass]
public class RssEmitterGoldenTests
{
    private static readonly string FixturesDir = FindFixturesDir();

    [TestMethod]
    public void SingleEpisode_MatchesGoldenAndIsWellFormed()
    {
        var feed = new PodcastFeed();
        feed.SetFeedDetails(
            "FeedForge Demo Audiobooks",
            "https://localhost:8080",
            "Demo feed for Overcast validation",
            "Seeded demo feed with one episode for RSS validation.");
        feed.SetFeedOwner("FeedForge", "owner@example.com");
        feed.Feed.Subtitle = "Personal long-form listening";
        feed.Feed.Author = "FeedForge";
        feed.Feed.Category = "Technology";
        feed.Feed.ImageURL = "https://via.placeholder.com/1400x1400.png?text=FeedForge";
        feed.Feed.SelfLink = "https://localhost:8080/api/v1/feeds/22222222-2222-2222-2222-222222222222/rss.xml?token=demo-feed-token";

        feed.AddPodcast(new PodcastModel
        {
            Title = "Demo Episode — Hello Overcast",
            Summary = "Sample episode",
            Description = "A sample episode with a known enclosure for RSS golden tests.",
            Author = "FeedForge",
            Link = "https://localhost:8080/episodes/demo",
            EnclosureUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-1.mp3",
            MimeType = "audio/mpeg",
            ByteLength = 1_048_576,
            DurationMs = 65_000,
            PublishDateOffset = new DateTimeOffset(2026, 7, 17, 5, 0, 0, TimeSpan.Zero),
            Guid = "550e8400-e29b-41d4-a716-446655440000",
            Explicit = "no",
            EpisodeType = "full",
            Image = new PodcastImage
            {
                url = "https://via.placeholder.com/1400x1400.png?text=Episode",
                title = "Demo Episode — Hello Overcast",
                link = "https://via.placeholder.com/1400x1400.png?text=Episode"
            }
        });

        var xml = feed.GenerateFeed();
        AssertWellFormed(xml);
        AssertNormalizedEquals(ReadFixture("expected-single-episode.xml"), xml);

        StringAssert.Contains(xml, "length=\"1048576\"");
        StringAssert.Contains(xml, "type=\"audio/mpeg\"");
        StringAssert.Contains(xml, "isPermaLink=\"false\"");
        StringAssert.Contains(xml, "550e8400-e29b-41d4-a716-446655440000");
        Assert.IsFalse(xml.Contains("length=\"1024\""));
        Assert.IsFalse(xml.Contains("Behind7Proxies"));
        Assert.IsFalse(xml.Contains("00:10:00"));
    }

    [TestMethod]
    public void AudiobookDuration_FormatsAsHms()
    {
        // 32h 14m 7s = 32*3600 + 14*60 + 7 = 116047 seconds = 116047000 ms
        var durationMs = (32L * 3600 + 14 * 60 + 7) * 1000;
        Assert.AreEqual("32:14:07", RssFormatting.FormatDuration(durationMs));

        var emitter = new RssFeedEmitter();
        var snapshot = new FeedSnapshot(
            new FeedChannelSnapshot(
                "Long Form",
                "https://example.com",
                "en-us",
                null,
                "Narrator",
                null,
                "Audiobook feed",
                "Owner",
                "owner@example.com",
                "no",
                null,
                null,
                null),
            [
                new EpisodeSnapshot(
                    "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
                    "The Way of Kings",
                    "Book one",
                    null,
                    null,
                    null,
                    "https://cdn.example.com/way-of-kings.mp3",
                    "audio/mpeg",
                    987_654_321,
                    durationMs,
                    null,
                    new DateTimeOffset(2026, 7, 17, 5, 0, 0, TimeSpan.Zero),
                    null,
                    "no",
                    "full",
                    null,
                    null,
                    null)
            ]);

        var xml = emitter.Render(snapshot);
        AssertWellFormed(xml);
        AssertNormalizedEquals(ReadFixture("expected-audiobook-duration.xml"), xml);
        StringAssert.Contains(xml, "<itunes:duration>32:14:07</itunes:duration>");
    }

    [TestMethod]
    public void SpecialCharacters_AreXmlEscaped()
    {
        var emitter = new RssFeedEmitter();
        var snapshot = new FeedSnapshot(
            new FeedChannelSnapshot(
                "Cats & Dogs",
                "https://example.com",
                "en-us",
                null,
                null,
                null,
                "Titles with <special> chars",
                null,
                null,
                "no",
                null,
                null,
                null),
            [
                new EpisodeSnapshot(
                    "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                    "A & B <C> \"Quotes\"",
                    "Desc with & and <tag>",
                    null,
                    null,
                    null,
                    "https://cdn.example.com/a.mp3",
                    "audio/mpeg",
                    2048,
                    180_000,
                    null,
                    new DateTimeOffset(2026, 7, 17, 5, 0, 0, TimeSpan.Zero),
                    null,
                    "no",
                    "full",
                    null,
                    null,
                    null)
            ]);

        var xml = emitter.Render(snapshot);
        AssertWellFormed(xml);
        AssertNormalizedEquals(ReadFixture("expected-special-chars.xml"), xml);
        StringAssert.Contains(xml, "Cats &amp; Dogs");
        StringAssert.Contains(xml, "&lt;special&gt;");
        StringAssert.Contains(xml, "A &amp; B &lt;C&gt;");
    }

    [TestMethod]
    public void Guid_IsStableAcrossRegenerations()
    {
        var feed = CreateMinimalFeed("stable-guid-0001");
        var first = feed.GenerateFeed();
        var second = feed.GenerateFeed();
        Assert.AreEqual(first, second);
        StringAssert.Contains(first, "stable-guid-0001");
    }

    [TestMethod]
    public void ResultCount_LimitsEpisodes()
    {
        var feed = new PodcastFeed();
        feed.SetFeedDetails("T", "https://example.com", "S", "D");
        feed.SetFeedOwner("O", "o@example.com");
        for (var i = 0; i < 5; i++)
        {
            feed.AddPodcast(new PodcastModel
            {
                Title = $"E{i}",
                EnclosureUrl = $"https://cdn.example.com/{i}.mp3",
                MimeType = "audio/mpeg",
                ByteLength = 1000 + i,
                DurationMs = 60_000,
                PublishDateOffset = new DateTimeOffset(2026, 7, 17, 5, 0, 0, TimeSpan.Zero),
                Guid = $"00000000-0000-0000-0000-00000000000{i}"
            });
        }

        var xml = feed.GenerateFeed(2);
        Assert.AreEqual(2, CountOccurrences(xml, "<item>"));
    }

    [TestMethod]
    public void RemovePodcast_CanRemoveLastItem()
    {
        var feed = new PodcastFeed();
        feed.AddPodcast(new PodcastModel
        {
            Title = "Only",
            EnclosureUrl = "https://cdn.example.com/a.mp3",
            ByteLength = 10,
            MimeType = "audio/mpeg",
            DurationMs = 1000,
            Guid = "cccccccc-cccc-cccc-cccc-cccccccccccc"
        });
        Assert.AreEqual(1, feed.Podcasts.Count);
        feed.RemovePodcast(0);
        Assert.AreEqual(0, feed.Podcasts.Count);
    }

    [TestMethod]
    public void Category_EmitsTextAttributeOnly()
    {
        var feed = CreateMinimalFeed("cat-guid");
        feed.Feed.Category = "Technology";
        var xml = feed.GenerateFeed();
        StringAssert.Contains(xml, "<itunes:category text=\"Technology\"");
        Assert.IsFalse(xml.Contains("Category Name"));
        Assert.IsFalse(xml.Contains("</itunes:category>Technology"));
    }

    [TestMethod]
    public void Explicit_UsesEpisodeFieldNotAuthor()
    {
        var feed = CreateMinimalFeed("exp-guid");
        feed.Podcasts[0].Author = "Some Author";
        feed.Podcasts[0].Explicit = "yes";
        var xml = feed.GenerateFeed();
        StringAssert.Contains(xml, "<itunes:explicit>yes</itunes:explicit>");
        Assert.IsFalse(xml.Contains("<itunes:explicit>Some Author</itunes:explicit>"));
    }

    [TestMethod]
    public void MissingByteLength_Throws()
    {
        var feed = CreateMinimalFeed("len-guid");
        feed.Podcasts[0].ByteLength = 0;
        Assert.ThrowsException<InvalidOperationException>(() => feed.GenerateFeed());
    }

    private static PodcastFeed CreateMinimalFeed(string guid)
    {
        var feed = new PodcastFeed();
        feed.SetFeedDetails("T", "https://example.com", "S", "D");
        feed.SetFeedOwner("O", "o@example.com");
        feed.AddPodcast(new PodcastModel
        {
            Title = "E",
            EnclosureUrl = "https://cdn.example.com/a.mp3",
            MimeType = "audio/mpeg",
            ByteLength = 1024,
            DurationMs = 60_000,
            PublishDateOffset = new DateTimeOffset(2026, 7, 17, 5, 0, 0, TimeSpan.Zero),
            Guid = guid
        });
        return feed;
    }

    private static void AssertWellFormed(string xml)
    {
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        Assert.AreEqual("rss", doc.DocumentElement!.Name);
    }

    private static void AssertNormalizedEquals(string expected, string actual)
    {
        Assert.AreEqual(Normalize(expected), Normalize(actual));
    }

    private static string Normalize(string xml)
    {
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        using var stringWriter = new StringWriter();
        using var writer = XmlWriter.Create(stringWriter, new XmlWriterSettings
        {
            Indent = false,
            OmitXmlDeclaration = false,
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace
        });
        doc.Save(writer);
        return stringWriter.ToString()
            .Replace(" />", "/>")
            .Replace("\r\n", "\n")
            .Trim();
    }

    private static string ReadFixture(string name) => File.ReadAllText(Path.Combine(FixturesDir, name));

    private static string FindFixturesDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "tests", "fixtures", "rss");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate tests/fixtures/rss");
    }

    private static int CountOccurrences(string haystack, string needle)
    {
        var count = 0;
        var index = 0;
        while ((index = haystack.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += needle.Length;
        }

        return count;
    }
}
