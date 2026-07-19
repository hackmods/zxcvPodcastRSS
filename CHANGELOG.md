# Changelog

## 2.0.0 — FeedForge foundation

### zxcvPodcastRSS
- Rewrote `GenerateFeed()` with `XmlWriter` (proper escaping)
- Fixed enclosure `length` / `type` (BUG-001, BUG-002)
- Fixed stable GUID with `isPermaLink="false"` (BUG-003)
- Added episode `Explicit` field (BUG-004)
- Fixed `itunes:category` XML (BUG-005)
- Emit per-episode `itunes:image` (BUG-006)
- Removed default 10-minute duration (BUG-008)
- RFC 822 `pubDate` via `DateTimeOffset` (BUG-009)
- Implemented `ResultCount` (BUG-010)
- Fixed `RemovePodcast(int)` off-by-one (BUG-011)
- Separated `EnclosureUrl` from episode `Link` (BUG-012)
- Renamed `Languague` → `Language` (obsolete alias retained) (BUG-013)
- Removed Behind7Proxies placeholder defaults (BUG-014)
- Added `FeedSnapshot` / `EpisodeSnapshot` and `IFeedEmitter` / `RssFeedEmitter`
- Added `atom:link rel="self"` and Podcast Index namespace support
- Target framework: `net8.0`

### FeedForge platform
- Modular monolith: Domain, Application, Infrastructure, Api, Worker
- SQLite (dev/test) + PostgreSQL connection support
- Seeded demo feed + `GET /api/v1/feeds/{id}/rss.xml`
- Upload + HTTP URL + YouTube source providers
- Local blob storage with HTTP Range support
- Hangfire ingest jobs + ffprobe metadata


## 3.0.0 — Phases 3–5

- Chapters CRUD, Podcast Index JSON, WebVTT, `podcast:chapters` in RSS
- tus resumable uploads (`/files`) with auto-ingest on completion
- Episode PATCH (sort/season/episodeType), full-text search
- API keys middleware, webhook HMAC delivery, workspace provider settings
- JSON Feed + OPML export + RSS/JSON ETag caching
- Admin UI at `/admin` with preview player + chapter seek
- Vimeo + rss-import providers; `FeedForge.Cli` tool
- CDN/production guide in `docs/14-cdn-and-production.md`
