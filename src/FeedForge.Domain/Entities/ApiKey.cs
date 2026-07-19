namespace FeedForge.Domain.Entities;

public class ApiKey
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WorkspaceId { get; set; }

    public Workspace? Workspace { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Prefix shown in UI, e.g. ff_live_abcd.</summary>
    public string Prefix { get; set; } = string.Empty;

    /// <summary>SHA-256 hash of the full secret key.</summary>
    public string KeyHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastUsedAt { get; set; }
}
