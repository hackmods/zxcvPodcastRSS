using FeedForge.Application.Abstractions;
using FeedForge.Domain;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedForge.Application.Feeds;

public sealed class EpisodeCommands
{
    private readonly IFeedForgeDbContext _db;

    public EpisodeCommands(IFeedForgeDbContext db)
    {
        _db = db;
    }

    public async Task<Episode?> UpdateAsync(Guid episodeId, UpdateEpisodeRequest request, CancellationToken cancellationToken = default)
    {
        var episode = await _db.Episodes.FirstOrDefaultAsync(e => e.Id == episodeId, cancellationToken);
        if (episode is null)
        {
            return null;
        }

        if (request.Title is not null)
        {
            episode.Title = request.Title;
        }

        if (request.Description is not null)
        {
            episode.Description = request.Description;
        }

        if (request.Summary is not null)
        {
            episode.Summary = request.Summary;
        }

        if (request.Author is not null)
        {
            episode.Author = request.Author;
        }

        if (request.ImageUrl is not null)
        {
            episode.ImageUrl = request.ImageUrl;
        }

        if (request.SortOrder is not null)
        {
            episode.SortOrder = request.SortOrder.Value;
        }

        if (request.SeasonNumber is not null)
        {
            episode.SeasonNumber = request.SeasonNumber;
        }

        if (request.EpisodeNumber is not null)
        {
            episode.EpisodeNumber = request.EpisodeNumber;
        }

        if (request.EpisodeType is not null
            && Enum.TryParse<EpisodeType>(request.EpisodeType, true, out var episodeType))
        {
            episode.EpisodeType = episodeType;
        }

        if (request.PublishDate is not null)
        {
            episode.PublishDate = request.PublishDate.Value;
        }

        episode.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return episode;
    }

    public async Task<bool> DeleteAsync(Guid episodeId, CancellationToken cancellationToken = default)
    {
        var episode = await _db.Episodes.FirstOrDefaultAsync(e => e.Id == episodeId, cancellationToken);
        if (episode is null)
        {
            return false;
        }

        _db.Episodes.Remove(episode);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<Episode>> SearchAsync(string query, int limit = 50, CancellationToken cancellationToken = default)
    {
        query = query.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var lowered = query.ToLowerInvariant();
        var episodes = await _db.Episodes
            .Where(e =>
                e.Title.ToLower().Contains(lowered)
                || (e.Description != null && e.Description.ToLower().Contains(lowered))
                || (e.Summary != null && e.Summary.ToLower().Contains(lowered))
                || (e.Author != null && e.Author.ToLower().Contains(lowered)))
            .Take(Math.Clamp(limit, 1, 200))
            .ToListAsync(cancellationToken);

        return episodes;
    }
}

public sealed record UpdateEpisodeRequest(
    string? Title,
    string? Description,
    string? Summary,
    string? Author,
    string? ImageUrl,
    int? SortOrder,
    int? SeasonNumber,
    int? EpisodeNumber,
    string? EpisodeType,
    DateTimeOffset? PublishDate);
