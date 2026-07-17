# System Architecture

## Vision

**FeedForge** is a source-agnostic, output-agnostic platform for building personal podcast feeds. Content enters via uploads or external URLs (YouTube, Vimeo, direct MP3); media is processed, stored, and published as standards-compliant RSS for consumption in Overcast, Apple Podcasts, and similar apps.

## Design principles

| Principle | Implementation |
|-----------|----------------|
| Source-agnostic | `ISourceProvider` plugins |
| Output-agnostic | `IFeedEmitter` plugins (RSS, JSON Feed, OPML) |
| Media pipeline as workflow | Composable DAG with job queue |
| Stable identity | Immutable episode GUIDs separate from media versions |
| Client-first enclosures | Direct HTTPS media with correct length/type/duration |
| API-first | All UIs and automations use same REST API |
| Extension without fork | Plugins for sources, storage, emitters |

## System context diagram

```mermaid
flowchart TB
    subgraph users [Users]
        Admin[Admin UI / CLI]
        Phone[Overcast / Apple Podcasts / CarPlay]
    end

    subgraph platform [FeedForge Platform]
        API[API Gateway]
        Core[Core Domain]
        Workers[Worker Fleet]
        Emitters[Feed Emitters]
    end

    subgraph external [External]
        YT[YouTube / Vimeo / URLs]
        S3[Object Storage]
        CDN[CDN / Reverse Proxy]
    end

    Admin --> API
    API --> Core
    Core --> Workers
    Workers --> YT
    Workers --> S3
    Core --> Emitters
    Emitters --> CDN
    Phone --> CDN
    Phone --> Emitters
```

## Bounded contexts

```
┌─────────────────────────────────────────────────────────────────┐
│                        FeedForge                                 │
├──────────────┬──────────────┬──────────────┬────────────────────┤
│   Catalog    │   Ingest     │   Media      │   Distribution     │
│   feeds,     │   sources,   │   assets,    │   RSS, JSON,       │
│   episodes,  │   jobs,      │   transcode, │   OPML, webhooks   │
│   chapters   │   workflows  │   storage    │                    │
├──────────────┴──────────────┴──────────────┴────────────────────┤
│   Identity   │   Policy     │   Audit      │   Notifications    │
└─────────────────────────────────────────────────────────────────┘
```

### Catalog
- CRUD for workspaces, feeds, episodes, chapters
- Ordering, seasons, episode types
- Publish state machine

### Ingest
- Accept source descriptors (upload, URL, provider id)
- Schedule and track workflow jobs
- Idempotency and deduplication

### Media
- Blob storage abstraction
- ffprobe metadata extraction
- ffmpeg transcoding profiles
- Multiple variants per episode (optional)

### Distribution
- Render feed snapshots via emitters
- Cache invalidation on publish
- Content negotiation (RSS vs JSON)

### Identity
- Users, workspaces, API keys
- Unlisted feed tokens

### Policy
- Per-workspace quotas (storage, ingest rate)
- Allowed source provider whitelist

### Audit
- Domain events for debugging and webhooks
- Job history and replay

## Component architecture

```mermaid
flowchart LR
    subgraph presentation [Presentation]
        Web[Next.js Admin]
        CLI[CLI / Scripts]
    end

    subgraph application [Application Layer]
        API[ASP.NET Core API]
        Commands[Command Handlers]
        Queries[Query Handlers]
    end

    subgraph domain [Domain]
        FeedAgg[Feed Aggregate]
        EpisodeAgg[Episode Aggregate]
        IngestOrch[Ingest Orchestrator]
    end

    subgraph infrastructure [Infrastructure]
        PG[(PostgreSQL)]
        Redis[(Redis)]
        Queue[Job Queue]
        Blob[Blob Storage]
        FFmpeg[ffmpeg / ffprobe]
        Plugins[Source Plugins]
    end

    subgraph libraries [Libraries]
        RSSLib[zxcvPodcastRSS v2]
    end

    Web --> API
    CLI --> API
    API --> Commands
    API --> Queries
    Commands --> domain
    Queries --> PG
    domain --> Queue
    Queue --> Plugins
    Plugins --> FFmpeg
    Plugins --> Blob
    domain --> RSSLib
```

## Technology stack

| Layer | Technology | Notes |
|-------|------------|-------|
| Runtime | .NET 8+ | Upgrade from net6.0 |
| API | ASP.NET Core Minimal APIs or Controllers | OpenAPI/Swagger |
| ORM | EF Core 8 | PostgreSQL provider |
| Admin UI | Next.js 15 | Or Blazor for single-stack |
| Queue | Hangfire + PostgreSQL | Or Redis + BullMQ |
| Storage | S3-compatible | R2, B2, MinIO, AWS S3 |
| Transcode | ffmpeg, ffprobe | Worker containers only |
| YouTube | yt-dlp | Worker only; pin versions |
| Auth | API keys + optional OIDC | Personal tool: simple first |
| RSS | zxcvPodcastRSS v2 | XmlWriter, golden tests |

## Player strategy

| Surface | Role | Features |
|---------|------|----------|
| Overcast (iPhone) | **Primary consumption** | Speed, sync, CarPlay, downloads |
| Web preview player | Admin QA (optional) | Chapters, scrubber, waveform |
| Custom iOS app | **Not recommended** | RSS + Overcast covers the need |

Dynamic control on iPhone is achieved through **Overcast's** player (speed, smart speed, silence trim, position sync) — not a custom feedForge player on device.

## Data flow: add YouTube video

```
1. POST /api/v1/feeds/{id}/ingest { "source": "youtube", "url": "..." }
2. API creates Episode (state: processing) + IngestJob
3. Worker: YouTubeProvider.ResolveAsync() → manifest
4. Worker: yt-dlp download → temp file
5. Worker: ffprobe → duration, size
6. Worker: ffmpeg → MP3 or M4A (Overcast-friendly)
7. Worker: upload to S3 → storageKey
8. Worker: update Episode → state: ready, attach MediaAsset
9. Distribution: invalidate feed cache
10. Overcast polls RSS → new <item> with valid <enclosure>
```

## Monolith vs microservices

**Start: modular monolith** with project-per-bounded-context.

Split when:
- Ingest workers need independent horizontal scaling beyond single VPS
- Team size grows
- Feed serving latency requires dedicated read replicas

Until then, `FeedForge.Api` and `FeedForge.Worker` can be separate processes sharing the same solution.

## Integration with existing library

`zxcvPodcastRSS` becomes `libs/zxcvPodcastRSS` implementing `IFeedEmitter`:

```
Catalog DB → FeedSnapshot DTO → zxcvPodcastRSS.Generate(snapshot) → XML string
```

Existing `PodcastFeed` public API can remain as a thin facade over the new snapshot model for backward compatibility.
