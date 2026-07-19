namespace FeedForge.Domain.Entities;

public class IngestJob
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EpisodeId { get; set; }

    public Episode? Episode { get; set; }

    public string ProviderId { get; set; } = string.Empty;

    public IngestJobState State { get; set; } = IngestJobState.Queued;

    public string? CurrentStep { get; set; }

    public string? ErrorMessage { get; set; }

    public int Attempts { get; set; }

    public string? SourceUrl { get; set; }

    public string? TranscodeProfile { get; set; } = "mp3-128";

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAt { get; set; }
}
