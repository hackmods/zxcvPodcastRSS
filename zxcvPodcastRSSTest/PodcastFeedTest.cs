using Microsoft.VisualStudio.TestTools.UnitTesting;
using zxcvPodcastRSS;

namespace zxcvPodcastRSSTest;

[TestClass]
public class PodcastFeedTest
{
    [TestMethod]
    public void ValidateLibraryVersion1()
    {
        var podcastFeed = new PodcastFeed();
        Assert.AreEqual("2.0.0", podcastFeed.Version);
    }

    [TestMethod]
    public void ValidateLibraryVersion2()
    {
        var podcastFeed = new PodcastFeed();
        Assert.AreNotEqual("0.6", podcastFeed.Version);
    }

    [TestMethod]
    public void ValidateFeedGeneration1()
    {
        var podcastFeed = new PodcastFeed();
        podcastFeed.SetFeedDetails("Title", "Link", "Summary", "Description");
        Assert.AreEqual("Title", podcastFeed.Feed.Title);
    }
}
