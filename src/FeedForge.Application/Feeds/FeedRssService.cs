using System.Security.Cryptography;
using System.Text;
using FeedForge.Application.Abstractions;
using FeedForge.Domain;
using Microsoft.EntityFrameworkCore;
using zxcvPodcastRSS.Emitters;

namespace FeedForge.Application.Feeds;

public sealed class FeedRssService
{
    private readonly IFeedForgeDbContext _db;
    private readonly RssFeedEmitter _rssEmitter = new();
    private readonly JsonFeedEmitter _jsonEmitter = new();

    public FeedRssService(IFeedForgeDbContext db)
    {
        _db = db;
    }

    public async Task<FeedDocumentResult?> GetRssAsync(
        Guid feedId,
        string? token,
        string? selfLink,
        string? publicBaseUrl,
        string? ifNoneMatch,
        CancellationToken cancellationToken = default)
    {
        var feed = await LoadFeedAsync(feedId, cancellationToken);
        if (feed is null)
        {
            return null;
        }

        if (!Authorize(feed, token))
        {
            return FeedDocumentResult.Unauthorized();
        }

        var snapshot = FeedSnapshotMapper.ToSnapshot(feed, selfLink, publicBaseUrl);
        var xml = _rssEmitter.Render(snapshot);
        var etag = ComputeEtag(xml);
        if (!string.IsNullOrWhiteSpace(ifNoneMatch) && string.Equals(ifNoneMatch.Trim('"'), etag, StringComparison.Ordinal))
        {
            return FeedDocumentResult.NotModified(etag);
        }

        return FeedDocumentResult.Ok(xml, _rssEmitter.ContentType, etag);
    }

    public async Task<FeedDocumentResult?> GetJsonFeedAsync(
        Guid feedId,
        string? token,
        string? selfLink,
        string? publicBaseUrl,
        string? ifNoneMatch,
        CancellationToken cancellationToken = default)
    {
        var feed = await LoadFeedAsync(feedId, cancellationToken);
        if (feed is null)
        {
            return null;
        }

        if (!Authorize(feed, token))
        {
            return FeedDocumentResult.Unauthorized();
        }

        var snapshot = FeedSnapshotMapper.ToSnapshot(feed, selfLink, publicBaseUrl);
        var json = _jsonEmitter.Render(snapshot);
        var etag = ComputeEtag(json);
        if (!string.IsNullOrWhiteSpace(ifNoneMatch) && string.Equals(ifNoneMatch.Trim('"'), etag, StringComparison.Ordinal))
        {
            return FeedDocumentResult.NotModified(etag);
        }

        return FeedDocumentResult.Ok(json, _jsonEmitter.ContentType, etag);
    }

    private async Task<Domain.Entities.Feed?> LoadFeedAsync(Guid feedId, CancellationToken cancellationToken)
    {
        return await _db.Feeds
            .AsNoTracking()
            .Include(f => f.Episodes)
                .ThenInclude(e => e.MediaAssets)
            .Include(f => f.Episodes)
                .ThenInclude(e => e.Chapters)
            .FirstOrDefaultAsync(f => f.Id == feedId, cancellationToken);
    }

    private static bool Authorize(Domain.Entities.Feed feed, string? token)
    {
        if (feed.AccessMode == AccessMode.Private)
        {
            return false;
        }

        if (feed.AccessMode == AccessMode.Unlisted
            && !string.Equals(feed.AccessToken, token, StringComparison.Ordinal))
        {
            return false;
        }

        return true;
    }

    public static string ComputeEtag(string content)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(hash)[..16].ToLowerInvariant();
    }
}

public sealed record FeedDocumentResult(int StatusCode, string? Body, string? ContentType, string? ETag)
{
    public static FeedDocumentResult Ok(string body, string contentType, string etag) => new(200, body, contentType, etag);

    public static FeedDocumentResult NotModified(string etag) => new(304, null, null, etag);

    public static FeedDocumentResult Unauthorized() => new(401, null, null, null);
}
