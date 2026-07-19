using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FeedForge.Application.Abstractions;
using FeedForge.Domain;
using FeedForge.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FeedForge.Tests;

[TestClass]
public class UploadIngestTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private string _dbPath = null!;

    [TestInitialize]
    public void Init()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"feedforge-upload-{Guid.NewGuid():N}.db");
        var blobRoot = Path.Combine(Path.GetTempPath(), $"feedforge-blobs-{Guid.NewGuid():N}");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
            builder.UseSetting("BlobStorage:RootPath", blobRoot);
            builder.UseSetting("BlobStorage:PublicBaseUrl", "http://localhost/media");
            builder.ConfigureTestServices(services =>
            {
                // CI runners may not have ffprobe; stub probe for deterministic upload path tests.
                services.RemoveAll<IMediaProbe>();
                services.AddSingleton<IMediaProbe, StubMediaProbe>();
            });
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
    public async Task Upload_ProcessesToReady_AndAppearsInRss()
    {
        var client = _factory.CreateClient();

        // Tiny fake mp3-like payload; upload path uses copy profile + stubbed probe.
        var bytes = Enumerable.Repeat((byte)0xFF, 4096).ToArray();
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
        content.Add(fileContent, "file", "chapter1.mp3");
        content.Add(new StringContent("Chapter One"), "title");

        var uploadResponse = await client.PostAsync(
            $"/api/v1/feeds/{SeedData.DemoFeedId}/uploads",
            content);
        Assert.AreEqual(HttpStatusCode.Accepted, uploadResponse.StatusCode);

        var payload = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>();
        var episodeId = payload.GetProperty("episodeId").GetGuid();
        var jobId = payload.GetProperty("jobId").GetGuid();

        // Hangfire memory server runs inline/async — poll until ready.
        PublishState? state = null;
        for (var i = 0; i < 40; i++)
        {
            await Task.Delay(250);
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FeedForgeDbContext>();
            var episode = await db.Episodes.FindAsync(episodeId);
            var job = await db.IngestJobs.FindAsync(jobId);
            Assert.IsNotNull(episode);
            Assert.IsNotNull(job);
            state = episode.PublishState;
            if (state is PublishState.Ready or PublishState.Failed)
            {
                Assert.AreEqual(PublishState.Ready, state, episode.ErrorMessage);
                Assert.IsTrue(episode.MediaAssets.Count > 0 || db.MediaAssets.Any(a => a.EpisodeId == episodeId));
                break;
            }
        }

        Assert.AreEqual(PublishState.Ready, state);

        var rss = await client.GetAsync($"/api/v1/feeds/{SeedData.DemoFeedId}/rss.xml?token={SeedData.DemoAccessToken}");
        Assert.AreEqual(HttpStatusCode.OK, rss.StatusCode);
        var xml = await rss.Content.ReadAsStringAsync();
        StringAssert.Contains(xml, "Chapter One");
        StringAssert.Contains(xml, "length=");
        Assert.IsFalse(xml.Contains("length=\"1024\""));
    }

    private sealed class StubMediaProbe : IMediaProbe
    {
        public Task<MediaProbeResult> ProbeAsync(string filePath, CancellationToken cancellationToken = default)
        {
            var length = File.Exists(filePath) ? new FileInfo(filePath).Length : 4096;
            return Task.FromResult(new MediaProbeResult(
                DurationMs: 60_000,
                ByteLength: length,
                Codec: "mp3",
                FormatName: "mp3",
                Bitrate: 128_000));
        }
    }
}
