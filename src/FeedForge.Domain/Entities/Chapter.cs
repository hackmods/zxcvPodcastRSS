namespace FeedForge.Domain.Entities;

public class Chapter
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EpisodeId { get; set; }

    public Episode? Episode { get; set; }

    public string Title { get; set; } = string.Empty;

    public long StartMs { get; set; }

    public long? EndMs { get; set; }

    public string? ImageUrl { get; set; }

    public int SortOrder { get; set; }
}
