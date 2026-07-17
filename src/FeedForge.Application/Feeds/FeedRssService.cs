using FeedForge.Application.Abstractions;
using FeedForge.Domain;
using Microsoft.EntityFrameworkCore;
using zxcvPodcastRSS.Emitters;

namespace FeedForge.Application.Feeds;

public sealed class FeedRssService
{
    private readonly IFeedForgeDbContext _db;
    private readonly RssFeedEmitter _emitter = new();

    public FeedRssService(IFeedForgeDbContext db)
    {
        _db = db;
    }

    public async Task<RssResult?> GetRssAsync(Guid feedId, string? token, string? selfLink, CancellationToken cancellationToken = default)
    {
        var feed = await _db.Feeds
            .AsNoTracking()
            .Include(f => f.Episodes)
                .ThenInclude(e => e.MediaAssets)
            .FirstOrDefaultAsync(f => f.Id == feedId, cancellationToken);

        if (feed is null)
        {
            return null;
        }

        if (feed.AccessMode == AccessMode.Private)
        {
            return RssResult.Unauthorized();
        }

        if (feed.AccessMode == AccessMode.Unlisted
            && !string.Equals(feed.AccessToken, token, StringComparison.Ordinal))
        {
            return RssResult.Unauthorized();
        }

        var snapshot = FeedSnapshotMapper.ToSnapshot(feed, selfLink);
        var xml = _emitter.Render(snapshot);
        return RssResult.Ok(xml, _emitter.ContentType);
    }
}

public sealed record RssResult(int StatusCode, string? Xml, string? ContentType)
{
    public static RssResult Ok(string xml, string contentType) => new(200, xml, contentType);

    public static RssResult Unauthorized() => new(401, null, null);

    public static RssResult NotFound() => new(404, null, null);
}
