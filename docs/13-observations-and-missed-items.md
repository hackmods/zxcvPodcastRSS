# Observations and Missed Items (Post-Review)

This document captures knowledge discovered during the **post-dump review** after initial architecture planning. Read this before resuming implementation to avoid rediscovering the same gaps.

**Review date:** 2026-07-17

---

## Corrections to initial assumptions

### "Old site" vs actual repo
The user described an "old site," but the repository contains only a **.NET class library** and console demo — no web frontend, no deployment artifacts, no database migrations. Any "site" was either never committed, lives in another repo, or was planned but not built. Plan accordingly: greenfield for everything except RSS generation logic.

### README promises unfulfilled
- "Upcoming Nuget package" — `IsPackable` not configured; no `nuget.org` publishing pipeline
- "iTunes valid RSS feeds" — current generator has blocking bugs (see BUG-001 through BUG-010)

---

## Items missed in first architecture pass (now documented)

### Technical misses

| Item | Why it matters | Where addressed |
|------|----------------|-----------------|
| `.NET 6` EOL | Security patches ended | Phase 0 upgrade to net8.0 |
| `RemovePodcast(int)` off-by-one | Cannot remove last episode | BUG-011 |
| Demo email typo `ryanmorris,ca` | Indicates demo never run recently | GAP in 10-known-bugs |
| `PodcastModel.Link` dual purpose | Episode web page vs enclosure conflated | ADR in domain model |
| SSRF on ingest URLs | Worker could fetch internal IPs | R-008, ingest validation |
| tus.io for large uploads | Audiobooks exceed HTTP timeout | Phase 3 |
| HTTP Range requests | Required for seek in 10+ hour files | 06-rss-distribution validation |
| RFC 822 pubDate | `DateTime.Now.ToString()` is invalid | BUG-009 |
| `itunes:episodeType` | full/trailer/bonus for audiobooks | 06-rss-distribution |
| Podcast Index `podcast:` namespace | Modern chapter support | 06-rss-distribution |
| Idempotency on ingest | Duplicate YouTube submits | 05-ingest-workflow |
| Redirect old enclosure URLs | Re-transcode without breaking clients | 03-domain-model versioning |
| yt-dlp version pinning | Breaks frequently | 08-deployment Dockerfile |
| Worker disk quota | Large temp files fill disk | 05-ingest-workflow |
| Hangfire vs BullMQ decision | Was mentioned both ways | ADR-005 proposes Hangfire |
| OPML export | Multi-feed management | Phase 4 |
| JSON Feed | Web player data source | Phase 4 |
| CarPlay | User mentioned iPhone | Works via Overcast automatically — no work needed |
| M4A vs MP3 default | Was implied but not decided | ADR-007: MP3 default |
| Channel-level `atom:link` self | Some clients expect feed self-link | **Add to Phase 0 RSS** |
| `itunes:new-feed-url` | For feed URL migrations | **Add to future** if domain changes |
| `content:encoded` | HTML descriptions | Optional enhancement |
| SQLite for single-user dev | Lighter than Postgres locally | **Consider** for dev profile only |
| EF Core vs Dapper | ORM choice | EF Core chosen; Dapper for hot paths later |
| Blazor as single-stack alternative | User is .NET-native | Documented in Q-001 |
| Whisper/transcription | Not in scope but common ask | 12-future-extensions AI section |
| DRM sources (Audible, Spotify) | Cannot enclosure | Document as unsupported |
| Playlist batch ingest | YouTube playlist → N episodes | 12-future-extensions |
| Legal/copyright disclaimers | rss-import, YouTube | 11-risks-and-decisions |
| `content-length` on media responses | CDN must pass through | 08-deployment |
| ETag on RSS | Reduce bandwidth | Phase 4 |
| API versioning `/api/v1` | Future breaking changes | 07-api-surface |
| Webhook HMAC signatures | Security | 07-api-surface |
| Health check endpoints | Deploy orchestration | 08-deployment |
| pg_dump backup strategy | Data loss prevention | 08-deployment |
| Caddy vs Cloudflare | TLS termination | 08-deployment |
| chromaprint duplicate detection | Nice-to-have | 12-future-extensions |
| `itunes:season` / `itunes:episode` tags | Serial content | Phase 3 |
| Podlove namespace | Alternative chapters | 06-rss-distribution |
| WebVTT chapters | Web player | 07-api-surface |
| CLI dotnet tool | Power users | Phase 5 |
| `.editorconfig` + `Directory.Build.props` | Monorepo consistency | **Add in Phase 0** |
| GitHub Actions CI | No pipeline exists | Phase 4 |
| Cast Feed Validator | Testing tool URL | 06-rss-distribution |

### RSS enhancements to add in Phase 0 (newly identified)

```xml
<!-- Self-referencing feed link (recommended) -->
<atom:link href="https://host/api/v1/feeds/{id}/rss.xml"
           rel="self" type="application/rss+xml"
           xmlns:atom="http://www.w3.org/2005/Atom"/>

<!-- content:encoded for HTML descriptions (optional) -->
<content:encoded><![CDATA[<p>HTML description</p>]]></content:encoded>
```

Add `xmlns:atom` and `xmlns:content` to RSS root when implementing v2.

### Overcast-specific behaviors (research notes)

- Overcast refreshes feeds on its schedule; cannot force refresh from server
- Overcast uses GUID for episode identity — **stable GUID is non-negotiable**
- Overcast supports Smart Speed, Voice Boost — no server involvement
- Overcast position sync is per-account — works once feed is valid
- Overcast "Add URL" accepts unlisted feeds without Apple directory
- Very long episodes (10+ hours) work if enclosure is valid and Range requests work
- Overcast may reject feeds with invalid XML or zero-length enclosures

### Apple Podcasts vs Overcast

For **private personal feeds**, Apple Podcasts Connect validation is optional. Focus on:
1. Well-formed XML
2. Valid enclosures
3. Stable GUIDs

Podbase/Cast Feed Validator sufficient for CI.

---

## Repository files to create in Phase 0 (not yet present)

```
.editorconfig
Directory.Build.props
.github/workflows/ci.yml
deploy/docker-compose.yml
deploy/Dockerfile.api
deploy/Dockerfile.worker
tests/fixtures/rss/expected-single-episode.xml
```

---

## Monorepo migration notes

When restructuring, preserve git history for `zxcvPodcastRSS/`:
- Move to `libs/zxcvPodcastRSS/` via `git mv`
- Update solution paths
- Keep `zxcvPodcastRSSDemo` and `zxcvPodcastRSSTest` until new API tests replace them

---

## User intent preservation (verbatim goals)

1. Upload **long-form audiobooks**
2. **Dynamic control** player (achieved via Overcast, not custom app)
3. Hook **YouTube and video sources** through RSS
4. Load in **Overcast** and similar apps on **iPhone**
5. **Best of both worlds**: playback + control without managing from phone
6. **High flexibility** modern product architecture

---

## Recommended first Cursor session prompt

```
Resume FeedForge implementation at Phase 0.
Read docs/00-index.md, docs/10-known-bugs-and-gaps.md, and
.cursor/plans/feedforge-master.plan.md.
Start with zxcvPodcastRSS v2 XmlWriter rewrite and golden tests.
```

---

## Changelog for this planning dump

| Date | Action |
|------|--------|
| 2026-07-17 | Initial architecture conversation |
| 2026-07-17 | Full docs + Cursor plan dump |
| 2026-07-17 | Post-review observations committed (this file) |
