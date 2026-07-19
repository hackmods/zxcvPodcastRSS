# FeedForge — Master Index

## Executive summary

**FeedForge** is a personal podcast feed platform built around a fixed **zxcvPodcastRSS** emitter (XmlWriter, golden tests). The monorepo ships an ASP.NET Core API, Hangfire ingest, local blob storage, and an admin UI so you can subscribe in Overcast on iPhone without a custom iOS app.

**Primary user outcome:** Subscribe to a private RSS feed in Overcast → listen to uploaded audiobooks and ingested YouTube/video content with speed control, sync, resume, CarPlay.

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

- [x] Read [01-codebase-review.md](./01-codebase-review.md) for historical context
- [x] Read [10-known-bugs-and-gaps.md](./10-known-bugs-and-gaps.md) — BUG-001–014 fixed in `libs/zxcvPodcastRSS`
- [x] Phases 0–5 implemented for local/dev — see [09-phased-roadmap.md](./09-phased-roadmap.md)
- [ ] Follow remaining todos in [../.cursor/plans/feedforge-master.plan.md](../.cursor/plans/feedforge-master.plan.md) (production adapters)
- [ ] Validate a live feed in Overcast per [06-rss-distribution.md](./06-rss-distribution.md)

## Repository layout

```
├── src/
│   ├── FeedForge.Domain/
│   ├── FeedForge.Application/
│   ├── FeedForge.Infrastructure/
│   ├── FeedForge.Api/              # REST + /admin SPA
│   ├── FeedForge.Worker/
│   └── FeedForge.Cli/
├── libs/
│   └── zxcvPodcastRSS/             # v2 XmlWriter emitters
├── tests/
│   └── FeedForge.Tests/
├── deploy/
├── docs/
└── .cursor/
    ├── plans/
    └── rules/
```

## Key architectural decisions (summary)

See [11-risks-and-decisions.md](./11-risks-and-decisions.md) for full ADRs.

| Decision | Choice |
|----------|--------|
| Architecture style | Modular monolith |
| API framework | ASP.NET Core 8 |
| Admin UI | Static SPA under `/admin` (API-hosted) |
| Database | SQLite local; PostgreSQL via connection string |
| Queue | Hangfire MemoryStorage (local); durable store pending |
| Blob storage | Local disk; S3/R2 adapter pending |
| Transcode | ffmpeg/ffprobe in worker/API images |
| iPhone playback | Overcast + private RSS (not custom iOS app) |
| YouTube strategy | yt-dlp → transcode → self-host (never YouTube URL in enclosure) |
| RSS library | zxcvPodcastRSS v2 with XmlWriter + golden tests |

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
| `libs/zxcvPodcastRSS/` | RSS / JSON Feed / OPML emitters |
| `src/FeedForge.Api/Program.cs` | HTTP surface |
| `.cursor/plans/feedforge-master.plan.md` | Cursor agent executable plan |
| `.cursor/rules/feedforge.mdc` | Cursor project rules |
| `.cursor/rules/proxmox-lxc-docker-nesting.mdc` | Docker-ready Proxmox LXC guidance |
