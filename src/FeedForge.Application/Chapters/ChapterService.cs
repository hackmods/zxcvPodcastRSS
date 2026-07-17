using System.Globalization;
using System.Text;
using System.Text.Json;
using FeedForge.Application.Abstractions;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedForge.Application.Chapters;

public sealed class ChapterService
{
    private readonly IFeedForgeDbContext _db;

    public ChapterService(IFeedForgeDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Chapter>> ReplaceChaptersAsync(
        Guid episodeId,
        IReadOnlyList<ChapterInput> chapters,
        CancellationToken cancellationToken = default)
    {
        var episode = await _db.Episodes
            .Include(e => e.Chapters)
            .FirstOrDefaultAsync(e => e.Id == episodeId, cancellationToken)
            ?? throw new InvalidOperationException($"Episode {episodeId} not found.");

        foreach (var existing in episode.Chapters.ToList())
        {
            _db.Chapters.Remove(existing);
        }

        var ordered = chapters
            .OrderBy(c => c.StartMs)
            .Select((c, index) => new Chapter
            {
                EpisodeId = episodeId,
                Title = c.Title,
                StartMs = c.StartMs,
                EndMs = c.EndMs,
                ImageUrl = c.ImageUrl,
                SortOrder = index
            })
            .ToList();

        foreach (var chapter in ordered)
        {
            _db.Chapters.Add(chapter);
        }

        episode.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return ordered;
    }

    public async Task<IReadOnlyList<Chapter>> GetChaptersAsync(Guid episodeId, CancellationToken cancellationToken = default)
    {
        return await _db.Chapters
            .Where(c => c.EpisodeId == episodeId)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.StartMs)
            .ToListAsync(cancellationToken);
    }

    public static string ToPodcastIndexJson(IEnumerable<Chapter> chapters)
    {
        var payload = new
        {
            version = "1.2.0",
            chapters = chapters.Select(c => new
            {
                startTime = c.StartMs / 1000.0,
                title = c.Title,
                img = c.ImageUrl
            })
        };
        return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
    }

    public static string ToWebVtt(IEnumerable<Chapter> chapters, long? episodeDurationMs = null)
    {
        var list = chapters.OrderBy(c => c.StartMs).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("WEBVTT");
        sb.AppendLine();

        for (var i = 0; i < list.Count; i++)
        {
            var start = list[i].StartMs;
            var end = list[i].EndMs
                      ?? (i + 1 < list.Count ? list[i + 1].StartMs : episodeDurationMs ?? start + 60_000);
            if (end <= start)
            {
                end = start + 1000;
            }

            sb.AppendLine($"{i + 1}");
            sb.AppendLine($"{FormatVtt(start)} --> {FormatVtt(end)}");
            sb.AppendLine(list[i].Title);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string FormatVtt(long ms)
    {
        var ts = TimeSpan.FromMilliseconds(ms);
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0:00}:{1:00}:{2:00}.{3:000}",
            (int)ts.TotalHours,
            ts.Minutes,
            ts.Seconds,
            ts.Milliseconds);
    }
}

public sealed record ChapterInput(long StartMs, string Title, long? EndMs = null, string? ImageUrl = null);
