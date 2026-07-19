using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedForge.Application.Abstractions;

public interface IFeedForgeDbContext
{
    DbSet<Workspace> Workspaces { get; }

    DbSet<Feed> Feeds { get; }

    DbSet<Episode> Episodes { get; }

    DbSet<MediaAsset> MediaAssets { get; }

    DbSet<Chapter> Chapters { get; }

    DbSet<IngestJob> IngestJobs { get; }

    DbSet<ApiKey> ApiKeys { get; }

    DbSet<WebhookEndpoint> WebhookEndpoints { get; }

    DbSet<TusUpload> TusUploads { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
