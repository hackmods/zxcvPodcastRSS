# Phased Roadmap

Each phase has **acceptance criteria**. Local/dev implementation for Phases 0–5 is in-tree; items still open are called out explicitly.

---

## Phase 0 — Foundation

**Goal:** Fix RSS library; scaffold monorepo; prove XML output is client-safe.

### Tasks
- [x] Upgrade `zxcvPodcastRSS` to `net8.0`
- [x] Rewrite `GenerateFeed()` with `XmlWriter`
- [x] Fix all bugs in [10-known-bugs-and-gaps.md](./10-known-bugs-and-gaps.md)
- [x] Add `FeedSnapshot` / `EpisodeSnapshot` DTOs
- [x] Golden-file RSS tests (3+ fixtures: single episode, audiobook duration, special chars)
- [x] Create solution structure: `FeedForge.Domain`, `.Application`, `.Infrastructure`, `.Api`
- [x] Schema: workspaces, feeds, episodes, media_assets (SQLite + Postgres-capable)
- [x] EF Core migrations
- [x] `GET /feeds/{id}/rss.xml` reading from DB (seed data)

### Acceptance criteria
- [x] `dotnet test` passes including XML validation tests
- [ ] Generated RSS loads in [Podbase validator](https://podba.se/validate/) without errors (manual)
- [x] GUID stable across two consecutive `GenerateFeed()` calls

---

## Phase 1 — Upload path (audiobooks)

**Goal:** Upload MP3/M4A → stored → appears in RSS → plays in Overcast.

### Tasks
- [x] Local blob storage + HTTP Range on `/media/{*key}`
- [ ] MinIO/S3/R2 blob storage adapter (see [14-cdn-and-production.md](./14-cdn-and-production.md))
- [x] `POST /feeds/{id}/uploads` multipart endpoint
- [x] ffprobe in worker/API: duration + byte length
- [x] Hangfire job: store → update episode → ready
- [x] Episode publish state machine
- [x] Feed ETag / cache headers
- [x] Admin UI upload path
- [x] Copy RSS URL flow documented in README

### Acceptance criteria
- [x] Upload path covered by automated test (stubbed probe in CI)
- [ ] Upload 50MB+ MP3; RSS shows correct duration (within 2s) and byte length (manual)
- [ ] Subscribe in Overcast; episode downloads and plays (manual)
- [ ] Seeking works (Range requests verified on device)
- [ ] Position sync across two devices (Overcast feature)

---

## Phase 2 — Source plugins

**Goal:** Paste YouTube URL → audio in feed.

### Tasks
- [x] `ISourceProvider` interface + DI registration
- [x] `HttpUrlProvider` (direct MP3 links) with SSRF baseline
- [x] `YouTubeProvider` (yt-dlp + ffmpeg)
- [x] `POST /feeds/{id}/ingest` endpoint
- [x] Job status API + polling
- [x] Idempotency keys
- [x] Retry / dead-letter via Hangfire
- [x] Admin UI: ingest form + job status

### Acceptance criteria
- [ ] Ingest public YouTube video; episode appears in feed within 10 min (needs yt-dlp host)
- [x] Re-submitting same URL does not duplicate episode (idempotency)
- [x] Failed ingest shows error
- [x] Enclosure is self-hosted MP3 path, not YouTube URL

---

## Phase 3 — Audiobook features

**Goal:** Long-form content with chapters and library organization.

### Tasks
- [x] tus.io resumable uploads for large files
- [x] Chapter CRUD API
- [x] `chapters.json` hosting
- [x] `podcast:chapters` in RSS emitter
- [x] Season/episode numbers, `itunes:episodeType`
- [x] Episode sort order in admin
- [ ] Optional: audiobook-split workflow

### Acceptance criteria
- [x] tus upload API covered by tests
- [x] Chapters visible in web player / chapter JSON
- [x] 10-hour duration formatted as `H:MM:SS` in RSS golden fixtures

---

## Phase 4 — Flexibility hardening

**Goal:** Personal platform with automation hooks (production adapters still pending).

### Tasks
- [x] API keys + auth middleware (off by default in Development)
- [x] Webhooks (`episode.ready`, `episode.failed`)
- [x] JSON Feed emitter
- [x] OPML export
- [x] RSS ETag caching
- [x] CDN documentation + R2/B2 production notes
- [x] CI/CD pipeline
- [x] OpenAPI spec export
- [ ] Durable Hangfire storage (not MemoryStorage)
- [ ] Real S3-compatible blob adapter

### Acceptance criteria
- [x] Webhook fires on episode ready; signature validates
- [x] JSON Feed consumable by test client
- [x] CI runs on every PR

---

## Phase 5 — Optional polish

**Goal:** Better UX; not required for Overcast workflow.

### Tasks
- [x] Admin dashboard (SPA at `/admin`, API-hosted)
- [x] Web preview player with chapter markers
- [x] Full-text search
- [x] Import/export (OPML)
- [x] VimeoProvider
- [x] rss-import provider (with legal warning + SSRF checks)
- [x] CLI tool (`feedforge` dotnet tool)

### Acceptance criteria
- [x] User can manage library from web UI without curl
- [x] Web player seeks with chapter markers

---

## Dependency graph

```
Phase 0 ──► Phase 1 ──► Phase 2 ──► Phase 3
                              └──► Phase 4 ──► Phase 5
```

## Definition of done (global)

- [x] No hardcoded enclosure length or duration defaults in production code paths
- [x] All RSS output covered by golden tests
- [x] No secrets in repository
- [x] README updated with Overcast subscription instructions
- [ ] Manual Overcast device validation
- [ ] Production blob + durable job store
