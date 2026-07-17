# FeedForge — Master Index

## Executive summary

**zxcvPodcastRSS** is a .NET 6 class library that generates iTunes-style RSS XML from in-memory C# objects. It is **not** a deployed website. The planned product (**FeedForge**) wraps and extends it into a modular platform: catalog + ingest + media pipeline + distribution (RSS).

**Primary user outcome:** Subscribe to a private RSS feed in Overcast on iPhone → listen to uploaded audiobooks and ingested YouTube/video content with speed control, sync, resume, CarPlay — without building a custom iOS app.

## Glossary

| Term | Definition |
|------|------------|
| **Feed** | A podcast RSS channel (e.g. "My Audiobooks") |
| **Episode** | One `<item>` in the feed — a book, chapter, or video-derived audio |
| **Enclosure** | RSS element pointing at direct media file URL (`<enclosure url type length>`) |
| **GUID** | Stable unique episode identifier; must not change across feed updates |
| **Source provider** | Plugin that resolves a URL/upload into a `SourceManifest` |
| **Emitter** | Plugin that renders catalog snapshot to RSS, JSON Feed, OPML, etc. |
| **Ingest workflow** | Async DAG: resolve → download → probe → transcode → store → publish |

## Resume checklist (for future sessions)

- [x] Read [01-codebase-review.md](./01-codebase-review.md) for current state
- [x] Read [10-known-bugs-and-gaps.md](./10-known-bugs-and-gaps.md) before touching `GenerateFeed()`
- [x] Pick phase from [09-phased-roadmap.md] (Phase 0–2 implemented)(./09-phased-roadmap.md)
- [ ] Follow [../.cursor/plans/feedforge-master.plan.md](../.cursor/plans/feedforge-master.plan.md) todos
- [ ] Validate RSS output against [06-rss-distribution.md](./06-rss-distribution.md) before Overcast testing

## Repository layout (target monorepo)

```
feedforge/  (this repo, evolved)
├── src/
│   ├── FeedForge.Domain/
│   ├── FeedForge.Application/
│   ├── FeedForge.Infrastructure/
│   ├── FeedForge.Api/
│   ├── FeedForge.Worker/
│   ├── FeedForge.Plugins.YouTube/
│   ├── FeedForge.Plugins.Upload/
│   └── FeedForge.Web/              # Next.js admin (optional phase)
├── libs/
│   └── zxcvPodcastRSS/             # existing project → v2 emitter
├── zxcvPodcastRSSDemo/             # keep until replaced by API demo
├── zxcvPodcastRSSTest/             # expand with golden RSS tests
├── docs/                           # this directory
└── .cursor/
    ├── plans/
    └── rules/
```

## Key architectural decisions (summary)

See [11-risks-and-decisions.md](./11-risks-and-decisions.md) for full ADRs.

| Decision | Choice |
|----------|--------|
| Architecture style | Modular monolith first |
| API framework | ASP.NET Core 8+ |
| Admin UI | Next.js 15 (or Blazor if single-stack preferred) |
| Database | PostgreSQL + JSONB |
| Queue | Hangfire (all-.NET) or Redis + BullMQ |
| Blob storage | S3-compatible (R2, B2, MinIO) |
| Transcode | ffmpeg/ffprobe in worker containers |
| iPhone playback | Overcast + private RSS (not custom iOS app) |
| YouTube strategy | yt-dlp → transcode → self-host (never YouTube URL in enclosure) |
| RSS library | Evolve zxcvPodcastRSS v2 with XmlWriter + tests |

## Conversation context preserved

### User request 1 (review)
- Review old podcast feed site
- Upload long-form audiobooks with dynamic player control
- Hook YouTube and video sources through RSS for Overcast/iPhone

### User request 2 (architecture)
- Modern app aligned with high-flexibility product design
- Plugin-based sources, output adapters, workflow ingest

### User request 3 (this dump)
- Convert all planning to Cursor + markdown files for later resume
- Full dump + post-review of missed items

## Related files outside docs/

| Path | Role |
|------|------|
| `zxcvPodcastRSS/PodcastFeed.cs` | Current RSS generator (has production-blocking bugs) |
| `zxcvPodcastRSS/Models/` | FeedModel, PodcastModel POCOs |
| `zxcvPodcastRSSDemo/Program.cs` | Console demo |
| `.cursor/plans/feedforge-master.plan.md` | Cursor agent executable plan |
| `.cursor/rules/feedforge.mdc` | Cursor project rules |
