using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using FeedForge.Application.Webhooks;
using FeedForge.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using zxcvPodcastRSS.Emitters;
using zxcvPodcastRSS.Snapshots;

namespace FeedForge.Tests;

[TestClass]
public class Phase345Tests
{
    private WebApplicationFactory<Program> _factory = null!;
    private string _dbPath = null!;

    [TestInitialize]
    public void Init()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"feedforge-p345-{Guid.NewGuid():N}.db");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
            builder.UseSetting("BlobStorage:RootPath", Path.Combine(Path.GetTempPath(), $"ff-blobs-{Guid.NewGuid():N}"));
            builder.UseSetting("BlobStorage:PublicBaseUrl", "http://localhost/media");
            builder.UseSetting("Auth:RequireApiKey", "false");
        });
    }

    [TestCleanup]
    public void Cleanup()
    {
        _factory.Dispose();
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }

    [TestMethod]
    public async Task Chapters_JsonAndVtt_AndRssChaptersLink()
    {
        var client = _factory.CreateClient();
        var put = await client.PutAsJsonAsync($"/api/v1/episodes/{SeedData.DemoEpisodeId}/chapters", new
        {
            chapters = new[]
            {
                new { startMs = 0, title = "Intro" },
                new { startMs = 15000, title = "Middle" }
            }
        });
        Assert.AreEqual(HttpStatusCode.OK, put.StatusCode);

        var json = await client.GetStringAsync($"/api/v1/episodes/{SeedData.DemoEpisodeId}/chapters.json");
        StringAssert.Contains(json, "Intro");
        StringAssert.Contains(json, "1.2.0");

        var vtt = await client.GetStringAsync($"/api/v1/episodes/{SeedData.DemoEpisodeId}/chapters.vtt");
        StringAssert.Contains(vtt, "WEBVTT");
        StringAssert.Contains(vtt, "Middle");

        var rss = await client.GetStringAsync($"/api/v1/feeds/{SeedData.DemoFeedId}/rss.xml?token={SeedData.DemoAccessToken}");
        StringAssert.Contains(rss, "podcast:chapters");
        StringAssert.Contains(rss, "/chapters.json");
    }

    [TestMethod]
    public async Task JsonFeed_ReturnsItems()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/v1/feeds/{SeedData.DemoFeedId}/feed.json?token={SeedData.DemoAccessToken}");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        StringAssert.Contains(json, "jsonfeed.org");
        StringAssert.Contains(json, SeedData.DemoEpisodeGuid.ToString("D"));
    }

    [TestMethod]
    public async Task Rss_SupportsEtagNotModified()
    {
        var client = _factory.CreateClient();
        var first = await client.GetAsync($"/api/v1/feeds/{SeedData.DemoFeedId}/rss.xml?token={SeedData.DemoAccessToken}");
        Assert.AreEqual(HttpStatusCode.OK, first.StatusCode);
        var etag = first.Headers.ETag?.Tag;
        Assert.IsFalse(string.IsNullOrWhiteSpace(etag));

        var req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/feeds/{SeedData.DemoFeedId}/rss.xml?token={SeedData.DemoAccessToken}");
        req.Headers.TryAddWithoutValidation("If-None-Match", etag);
        var second = await client.SendAsync(req);
        Assert.AreEqual(HttpStatusCode.NotModified, second.StatusCode);
    }

    [TestMethod]
    public async Task Opml_Export_ContainsFeed()
    {
        var client = _factory.CreateClient();
        var opml = await client.GetStringAsync($"/api/v1/workspaces/{SeedData.DemoWorkspaceId}/export.opml");
        var doc = new XmlDocument();
        doc.LoadXml(opml);
        StringAssert.Contains(opml, "FeedForge Demo Audiobooks");
        StringAssert.Contains(opml, "xmlUrl");
    }

    [TestMethod]
    public void WebhookSignature_RoundTrips()
    {
        const string secret = "whsec_test";
        const string payload = "{\"event\":\"episode.ready\"}";
        var sig = WebhookDispatcher.Sign(secret, payload);
        Assert.IsTrue(WebhookDispatcher.ValidateSignature(secret, payload, $"sha256={sig}"));
        Assert.IsFalse(WebhookDispatcher.ValidateSignature(secret, payload, "sha256=deadbeef"));
    }

    [TestMethod]
    public void JsonFeedEmitter_RendersAttachment()
    {
        var emitter = new JsonFeedEmitter();
        var json = emitter.Render(new FeedSnapshot(
            new FeedChannelSnapshot("T", "https://example.com", "en-us", null, "A", null, "D", "O", "o@e.com", "no", null, null, "https://example.com/feed.json"),
            [
                new EpisodeSnapshot(
                    "cccccccc-cccc-cccc-cccc-cccccccccccc",
                    "Ep",
                    "Desc",
                    null,
                    null,
                    null,
                    "https://cdn.example.com/a.mp3",
                    "audio/mpeg",
                    1234,
                    3_600_000,
                    null,
                    new DateTimeOffset(2026, 7, 17, 5, 0, 0, TimeSpan.Zero),
                    null,
                    "no",
                    "full",
                    1,
                    1,
                    null)
            ]));
        StringAssert.Contains(json, "size_in_bytes");
        StringAssert.Contains(json, "3600");
    }

    [TestMethod]
    public async Task Tus_CreateAndHead()
    {
        var client = _factory.CreateClient();
        var create = new HttpRequestMessage(HttpMethod.Post, "/files");
        create.Headers.TryAddWithoutValidation("Tus-Resumable", "1.0.0");
        create.Headers.TryAddWithoutValidation("Upload-Length", "1024");
        create.Headers.TryAddWithoutValidation(
            "Upload-Metadata",
            $"filename {Convert.ToBase64String(Encoding.UTF8.GetBytes("book.m4a"))},feedId {Convert.ToBase64String(Encoding.UTF8.GetBytes(SeedData.DemoFeedId.ToString("D")))}");

        var created = await client.SendAsync(create);
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        Assert.IsTrue(created.Headers.Contains("Location"));
        var location = created.Headers.Location!.ToString();
        var id = location.Split('/').Last();

        var head = new HttpRequestMessage(HttpMethod.Head, $"/files/{id}");
        head.Headers.TryAddWithoutValidation("Tus-Resumable", "1.0.0");
        var headed = await client.SendAsync(head);
        Assert.AreEqual(HttpStatusCode.OK, headed.StatusCode);
        Assert.AreEqual("0", headed.Headers.GetValues("Upload-Offset").First());
    }

    [TestMethod]
    public async Task Search_FindsDemoEpisode()
    {
        var client = _factory.CreateClient();
        var results = await client.GetFromJsonAsync<List<SearchHit>>("/api/v1/search?q=Overcast");
        Assert.IsNotNull(results);
        Assert.IsTrue(results.Count >= 1);
    }

    [TestMethod]
    public async Task Admin_Index_IsServed()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/admin/");
        StringAssert.Contains(html, "FeedForge");
        StringAssert.Contains(html, "Preview player");
    }

    private sealed record SearchHit(Guid Id, string Title);
}
