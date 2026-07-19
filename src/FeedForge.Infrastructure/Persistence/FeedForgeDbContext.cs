using FeedForge.Application.Abstractions;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedForge.Infrastructure.Persistence;

public sealed class FeedForgeDbContext : DbContext, IFeedForgeDbContext
{
    public FeedForgeDbContext(DbContextOptions<FeedForgeDbContext> options)
        : base(options)
    {
    }

    public DbSet<Workspace> Workspaces => Set<Workspace>();

    public DbSet<Feed> Feeds => Set<Feed>();

    public DbSet<Episode> Episodes => Set<Episode>();

    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    public DbSet<Chapter> Chapters => Set<Chapter>();

    public DbSet<IngestJob> IngestJobs => Set<IngestJob>();

    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();

    public DbSet<WebhookEndpoint> WebhookEndpoints => Set<WebhookEndpoint>();

    public DbSet<TusUpload> TusUploads => Set<TusUpload>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Workspace>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Feed>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(500).IsRequired();
            e.Property(x => x.AccessToken).HasMaxLength(128).IsRequired();
            e.HasIndex(x => x.AccessToken);
            e.HasOne(x => x.Workspace)
                .WithMany(x => x.Feeds)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Episode>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(500).IsRequired();
            e.HasIndex(x => x.Guid).IsUnique();
            e.HasIndex(x => new { x.FeedId, x.IdempotencyKey });
            e.HasOne(x => x.Feed)
                .WithMany(x => x.Episodes)
                .HasForeignKey(x => x.FeedId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MediaAsset>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.MimeType).HasMaxLength(100).IsRequired();
            e.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
            e.Property(x => x.PublicUrl).HasMaxLength(1000).IsRequired();
            e.HasOne(x => x.Episode)
                .WithMany(x => x.MediaAssets)
                .HasForeignKey(x => x.EpisodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Chapter>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(500).IsRequired();
            e.HasOne(x => x.Episode)
                .WithMany(x => x.Chapters)
                .HasForeignKey(x => x.EpisodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<IngestJob>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ProviderId).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.Episode)
                .WithMany(x => x.IngestJobs)
                .HasForeignKey(x => x.EpisodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApiKey>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Prefix).HasMaxLength(32).IsRequired();
            e.Property(x => x.KeyHash).HasMaxLength(128).IsRequired();
            e.HasIndex(x => x.KeyHash).IsUnique();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WebhookEndpoint>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Url).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Secret).HasMaxLength(200).IsRequired();
            e.HasOne(x => x.Workspace)
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TusUpload>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        });
    }
}
