namespace FeedForge.Domain.Entities;

public class Episode
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FeedId { get; set; }

    public Feed? Feed { get; set; }

    /// <summary>
    /// Immutable RSS GUID. Never change after creation.
    /// </summary>
    public Guid Guid { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Summary { get; set; }

    public string? Author { get; set; }

    public string? Link { get; set; }

    public DateTimeOffset PublishDate { get; set; } = DateTimeOffset.UtcNow;

    public long? DurationMs { get; set; }

    public ExplicitLevel Explicit { get; set; } = ExplicitLevel.No;

    public int? SeasonNumber { get; set; }

    public int? EpisodeNumber { get; set; }

    public EpisodeType EpisodeType { get; set; } = EpisodeType.Full;

    public string? ImageUrl { get; set; }

    public int SortOrder { get; set; }

    public PublishState PublishState { get; set; } = PublishState.Draft;

    public string? SourceRefJson { get; set; }

    public string? ExtensionsJson { get; set; }

    public string? IdempotencyKey { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<MediaAsset> MediaAssets { get; set; } = new List<MediaAsset>();

    public ICollection<Chapter> Chapters { get; set; } = new List<Chapter>();

    public ICollection<IngestJob> IngestJobs { get; set; } = new List<IngestJob>();
}
