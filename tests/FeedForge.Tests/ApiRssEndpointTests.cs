using System.Net;
using System.Net.Http.Json;
using System.Xml;
using FeedForge.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FeedForge.Tests;

[TestClass]
public class ApiRssEndpointTests
{
    private static WebApplicationFactory<Program> _factory = null!;

    [ClassInitialize]
    public static void ClassInit(TestContext context)
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:Default", "Data Source=feedforge-tests.db");
                builder.UseSetting("BlobStorage:RootPath", Path.Combine(Path.GetTempPath(), "feedforge-test-blobs"));
                builder.UseSetting("BlobStorage:PublicBaseUrl", "http://localhost/media");
            });
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        _factory.Dispose();
        if (File.Exists("feedforge-tests.db"))
        {
            File.Delete("feedforge-tests.db");
        }
    }

    [TestMethod]
    public async Task RssEndpoint_ReturnsWellFormedXml_WithSeedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/v1/feeds/{SeedData.DemoFeedId}/rss.xml?token={SeedData.DemoAccessToken}");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        var xml = await response.Content.ReadAsStringAsync();
        var doc = new XmlDocument();
        doc.LoadXml(xml);

        Assert.AreEqual("rss", doc.DocumentElement!.Name);
        StringAssert.Contains(xml, SeedData.DemoEpisodeGuid.ToString("D"));
        StringAssert.Contains(xml, "length=\"1048576\"");
        StringAssert.Contains(xml, "isPermaLink=\"false\"");
        StringAssert.Contains(xml, "atom:link");
    }

    [TestMethod]
    public async Task RssEndpoint_RejectsBadToken()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/v1/feeds/{SeedData.DemoFeedId}/rss.xml?token=wrong");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Health_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task CreateFeed_ReturnsRssUrl()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/feeds", new
        {
            title = "Test Feed",
            author = "Tester",
            description = "Created in test",
            language = "en-us",
            @explicit = "no",
            ownerName = "Tester",
            ownerEmail = "tester@example.com"
        });

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<CreateFeedResponse>();
        Assert.IsNotNull(payload);
        Assert.IsFalse(string.IsNullOrWhiteSpace(payload.RssUrl));
        Assert.IsFalse(string.IsNullOrWhiteSpace(payload.AccessToken));
    }

    private sealed record CreateFeedResponse(Guid Id, string Title, string AccessToken, string RssUrl);
}
