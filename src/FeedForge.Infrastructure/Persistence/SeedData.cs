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

        logger.LogInformation("Seeding demo feed and episode");

        var workspace = new Workspace
        {
            Id = DemoWorkspaceId,
            Name = "Personal Library"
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
            SortOrder = 1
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

        db.Workspaces.Add(workspace);
        db.Feeds.Add(feed);
        db.Episodes.Add(episode);
        db.MediaAssets.Add(asset);
        await db.SaveChangesAsync();
    }
}
