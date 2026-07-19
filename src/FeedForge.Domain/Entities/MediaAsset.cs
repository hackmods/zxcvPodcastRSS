namespace FeedForge.Domain.Entities;

public class MediaAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EpisodeId { get; set; }

    public Episode? Episode { get; set; }

    public MediaVariant Variant { get; set; } = MediaVariant.AudioMp3;

    public string MimeType { get; set; } = "audio/mpeg";

    public long ByteLength { get; set; }

    public long DurationMs { get; set; }

    public string StorageProvider { get; set; } = "local";

    public string StorageKey { get; set; } = string.Empty;

    public string PublicUrl { get; set; } = string.Empty;

    public string? Checksum { get; set; }

    public int Version { get; set; } = 1;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
