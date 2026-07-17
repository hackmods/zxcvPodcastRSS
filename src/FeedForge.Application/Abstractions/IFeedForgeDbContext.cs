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

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
