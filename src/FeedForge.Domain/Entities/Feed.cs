namespace FeedForge.Domain.Entities;

public class Feed
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkspaceId { get; set; }

    public Workspace? Workspace { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Link { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    public string? Author { get; set; }

    public string? Summary { get; set; }

    public string? Description { get; set; }

    public string Language { get; set; } = "en-us";

    public ExplicitLevel Explicit { get; set; } = ExplicitLevel.No;

    public string? ImageUrl { get; set; }

    public string? Category { get; set; }

    public string? OwnerName { get; set; }

    public string? OwnerEmail { get; set; }

    public string AccessToken { get; set; } = Convert.ToHexString(Guid.NewGuid().ToByteArray()).ToLowerInvariant();

    public AccessMode AccessMode { get; set; } = AccessMode.Unlisted;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Episode> Episodes { get; set; } = new List<Episode>();
}
