namespace FeedForge.Domain.Entities;

public class Workspace
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public string SettingsJson { get; set; } = "{}";

    public ICollection<Feed> Feeds { get; set; } = new List<Feed>();
}
