---
name: FeedForge Master Plan
overview: |
  Evolve zxcvPodcastRSS into FeedForge — a modular platform for personal podcast feeds
  (audiobooks, YouTube/video ingest, valid RSS for Overcast/iPhone). Start by fixing the
  RSS library, then scaffold API + upload, then source plugins.
todos:
  - id: phase0-rss-rewrite
    content: "Phase 0: Rewrite zxcvPodcastRSS GenerateFeed() with XmlWriter; fix BUG-001 through BUG-010"
    status: completed
  - id: phase0-snapshots
    content: "Phase 0: Add FeedSnapshot/EpisodeSnapshot DTOs and IFeedEmitter interface"
    status: completed
  - id: phase0-golden-tests
    content: "Phase 0: Add golden-file RSS XML tests and XmlDocument validation"
    status: completed
  - id: phase0-net8
    content: "Phase 0: Upgrade all projects to net8.0; add .editorconfig and Directory.Build.props"
    status: completed
  - id: phase0-monorepo
    content: "Phase 0: Scaffold FeedForge.Domain, .Application, .Infrastructure, .Api projects"
    status: completed
  - id: phase0-database
    content: "Phase 0: PostgreSQL schema + EF Core migrations (workspaces, feeds, episodes, media_assets)"
    status: completed
  - id: phase0-rss-endpoint
    content: "Phase 0: GET /api/v1/feeds/{id}/rss.xml serving from DB seed data"
    status: completed
  - id: phase1-storage
    content: "Phase 1: S3/MinIO blob storage + IBlobStorage implementation"
    status: completed
  - id: phase1-upload
    content: "Phase 1: POST /feeds/{id}/uploads multipart + ffprobe metadata extraction"
    status: completed
  - id: phase1-worker
    content: "Phase 1: FeedForge.Worker with Hangfire ingest job (store → publish)"
    status: completed
  - id: phase1-overcast
    content: "Phase 1: End-to-end Overcast validation — upload MP3, subscribe, play, seek"
    status: pending
  - id: phase2-plugins
    content: "Phase 2: ISourceProvider + HttpUrlProvider + YouTubeProvider (yt-dlp)"
    status: completed
  - id: phase2-ingest-api
    content: "Phase 2: POST /feeds/{id}/ingest with idempotency + job status API"
    status: completed

  - id: phase3-chapters
    content: "Phase 3: Chapter CRUD + podcast:chapters JSON + tus.io large uploads"
    status: completed
  - id: phase4-hardening
    content: "Phase 4: API keys, webhooks, JSON Feed, CI/CD, CDN production config"
    status: completed
  - id: phase5-polish
    content: "Phase 5: Admin SPA (/admin), preview player, CLI, Vimeo/rss-import, search"
    status: completed
---

# FeedForge — Cursor Master Plan

> **Resume here.** This file is the executable plan for Cursor Cloud Agents and local sessions.

## Quick context

- **Repo:** zxcvPodcastRSS (→ FeedForge monorepo)
- **Current state:** .NET RSS library only — no web app, no upload, no player
- **Goal:** Private RSS feeds for Overcast — audiobooks + YouTube ingested audio
- **Full docs:** [`docs/00-index.md`](../../docs/00-index.md)

## Before you write code

1. Read [`docs/10-known-bugs-and-gaps.md`](../../docs/10-known-bugs-and-gaps.md)
2. Read [`docs/13-observations-and-missed-items.md`](../../docs/13-observations-and-missed-items.md)
3. Pick the next `pending` todo above
4. Follow acceptance criteria in [`docs/09-phased-roadmap.md`](../../docs/09-phased-roadmap.md)

## Phase 0 — Foundation (START HERE)

### 0.1 Fix zxcvPodcastRSS (blocking)

**Files:** `zxcvPodcastRSS/PodcastFeed.cs`, `Models/*.cs`

| Bug ID | Fix |
|--------|-----|
| BUG-001 | Real `length` on enclosure |
| BUG-002 | Dynamic `type` MIME |
| BUG-003 | Stable GUID with `isPermaLink="false"` |
| BUG-004 | Episode `Explicit` field |
| BUG-005 | Fix category XML |
| BUG-006 | Emit per-episode `itunes:image` |
| BUG-007 | XmlWriter + escaping |
| BUG-008 | No default 10-min duration |
| BUG-009 | RFC 822 pubDate |
| BUG-010 | Implement ResultCount |
| BUG-011 | Fix RemovePodcast off-by-one |

**Also add:**
- `xmlns:atom` + self-referencing `<atom:link rel="self">`
- `FormatDuration(ms)` helper for `HH:MM:SS`
- Separate `EnclosureUrl` from episode `Link`

### 0.2 Golden tests

Create `tests/fixtures/rss/`:
- `expected-single-episode.xml`
- `expected-audiobook-duration.xml` (10+ hour)
- `expected-special-chars.xml` (`&`, `<`, quotes in title)

Test: parse output with `XmlDocument`; compare normalized XML.

### 0.3 Monorepo scaffold

```
src/FeedForge.Domain/
src/FeedForge.Application/
src/FeedForge.Infrastructure/
src/FeedForge.Api/
libs/zxcvPodcastRSS/          ← git mv existing
```

### 0.4 Database + RSS endpoint

- Seed one feed + one episode with known MP3 URL
- `GET /api/v1/feeds/{id}/rss.xml?token=...`

**Done when:** Podbase validator passes; GUID stable across regenerations.

---

## Phase 1 — Upload → Overcast

See [`docs/09-phased-roadmap.md`](../../docs/09-phased-roadmap.md) Phase 1.

**Done when:** 50MB MP3 uploaded, plays in Overcast with seek.

---

## Phase 2 — YouTube ingest

See [`docs/05-ingest-workflow.md`](../../docs/05-ingest-workflow.md).

**Done when:** YouTube URL → self-hosted MP3 in feed; no duplicate on re-submit.

---

## Phase 3–5

See roadmap doc. Do not start until prior phase acceptance criteria pass.

---

## Key files reference

| Path | Purpose |
|------|---------|
| `zxcvPodcastRSS/PodcastFeed.cs` | RSS generator to fix |
| `docs/02-architecture.md` | System design |
| `docs/03-domain-model.md` | Entities |
| `docs/04-plugin-system.md` | ISourceProvider, etc. |
| `docs/06-rss-distribution.md` | Overcast requirements |
| `docs/07-api-surface.md` | REST API |
| `.cursor/rules/feedforge.mdc` | Project rules for agents |

---

## Constraints for agents

- Do not put YouTube URLs in `<enclosure>` — always self-host
- Never change episode GUID after creation
- Never hardcode enclosure `length` or default duration
- Run `dotnet test` before committing
- Prefer modular monolith; no microservices yet
- Minimize scope per PR — one phase slice at a time

---

## Suggested commit messages

```
fix(rss): rewrite GenerateFeed with XmlWriter and stable GUIDs
feat(domain): add FeedSnapshot DTOs and golden RSS tests
chore: upgrade to net8.0 and scaffold FeedForge monorepo
feat(api): add feed RSS endpoint with PostgreSQL backing
feat(upload): multipart upload with ffprobe and S3 storage
feat(ingest): YouTube source provider with yt-dlp worker
docs: add FeedForge architecture and Cursor plan files
```
