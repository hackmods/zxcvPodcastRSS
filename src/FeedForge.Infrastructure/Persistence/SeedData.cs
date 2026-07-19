using FeedForge.Application.Auth;
using FeedForge.Domain;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FeedForge.Infrastructure.Persistence;

public static class SeedData
{
    public static readonly Guid DemoWorkspaceId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid DemoFeedId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid DemoEpisodeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid DemoEpisodeGuid = Guid.Parse("550e8400-e29b-41d4-a716-446655440000");
    public const string DemoAccessToken = "demo-feed-token";

    /// <summary>Demo API key plaintext for local/dev (hashed at seed time).</summary>
    public const string DemoApiKeyPlaintext = "ff_live_demo000000000000000000000001";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FeedForgeDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        await db.Database.MigrateAsync();

        if (await db.Feeds.AnyAsync())
        {
            return;
        }

        logger.LogInformation("Seeding demo workspace, feed, episode, chapters, and API key");

        var workspace = new Workspace
        {
            Id = DemoWorkspaceId,
            Name = "Personal Library",
            SettingsJson = """{"allowedProviders":["upload","http-url","youtube","vimeo","rss-import"],"youtube":{"maxDurationMinutes":600}}"""
        };

        var feed = new Feed
        {
            Id = DemoFeedId,
            WorkspaceId = workspace.Id,
            Title = "FeedForge Demo Audiobooks",
            Link = "https://localhost:8080",
            Subtitle = "Personal long-form listening",
            Author = "FeedForge",
            Summary = "Demo feed for Overcast validation",
            Description = "Seeded demo feed with one episode for RSS validation.",
            Language = "en-us",
            Explicit = ExplicitLevel.No,
            ImageUrl = "https://via.placeholder.com/1400x1400.png?text=FeedForge",
            Category = "Technology",
            OwnerName = "FeedForge",
            OwnerEmail = "owner@example.com",
            AccessToken = DemoAccessToken,
            AccessMode = AccessMode.Unlisted
        };

        var episode = new Episode
        {
            Id = DemoEpisodeId,
            FeedId = feed.Id,
            Guid = DemoEpisodeGuid,
            Title = "Demo Episode — Hello Overcast",
            Description = "A sample episode with a known enclosure for RSS golden tests.",
            Summary = "Sample episode",
            Author = "FeedForge",
            Link = "https://localhost:8080/episodes/demo",
            PublishDate = new DateTimeOffset(2026, 7, 17, 5, 0, 0, TimeSpan.Zero),
            DurationMs = 65_000,
            Explicit = ExplicitLevel.No,
            EpisodeType = EpisodeType.Full,
            ImageUrl = "https://via.placeholder.com/1400x1400.png?text=Episode",
            PublishState = PublishState.Ready,
            SortOrder = 1,
            SeasonNumber = 1,
            EpisodeNumber = 1
        };

        var asset = new MediaAsset
        {
            EpisodeId = episode.Id,
            Variant = MediaVariant.AudioMp3,
            MimeType = "audio/mpeg",
            ByteLength = 1_048_576,
            DurationMs = 65_000,
            StorageProvider = "local",
            StorageKey = "episodes/550e8400-e29b-41d4-a716-446655440000/v1/audio.mp3",
            PublicUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-1.mp3",
            Checksum = "seed",
            Version = 1
        };

        var chapters = new[]
        {
            new Chapter { EpisodeId = episode.Id, Title = "Introduction", StartMs = 0, SortOrder = 0 },
            new Chapter { EpisodeId = episode.Id, Title = "Main theme", StartMs = 20_000, SortOrder = 1 },
            new Chapter { EpisodeId = episode.Id, Title = "Closing", StartMs = 50_000, EndMs = 65_000, SortOrder = 2 }
        };

        var apiKey = new ApiKey
        {
            WorkspaceId = workspace.Id,
            Name = "Demo key",
            Prefix = DemoApiKeyPlaintext[..16],
            KeyHash = ApiKeyService.Hash(DemoApiKeyPlaintext),
            IsActive = true
        };

        db.Workspaces.Add(workspace);
        db.Feeds.Add(feed);
        db.Episodes.Add(episode);
        db.MediaAssets.Add(asset);
        db.Chapters.AddRange(chapters);
        db.ApiKeys.Add(apiKey);
        await db.SaveChangesAsync();
    }
}
