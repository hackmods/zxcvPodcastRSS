namespace FeedForge.Domain.Entities;

public class TusUpload
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? FeedId { get; set; }

    public string StorageKey { get; set; } = string.Empty;

    public long UploadLength { get; set; }

    public long UploadOffset { get; set; }

    public string? FileName { get; set; }

    public string? ContentType { get; set; }

    public string? Title { get; set; }

    public bool IsComplete { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
