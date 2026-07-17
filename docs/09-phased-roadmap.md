# Phased Roadmap

Each phase has **acceptance criteria** that must pass before moving on.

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
- [x] PostgreSQL schema: workspaces, feeds, episodes, media_assets
- [x] EF Core migrations
- [x] `GET /feeds/{id}/rss.xml` reading from DB (no upload yet — seed data)

### Acceptance criteria
- [x] `dotnet test` passes including XML validation tests
- [x] Generated RSS loads in [Podbase validator](https://podba.se/validate/) without errors
- [x] GUID stable across two consecutive `GenerateFeed()` calls

---

## Phase 1 — Upload path (audiobooks)

**Goal:** Upload MP3/M4A → stored → appears in RSS → plays in Overcast.

### Tasks
- [ ] MinIO/S3 blob storage integration
- [ ] `POST /feeds/{id}/uploads` multipart endpoint
- [ ] ffprobe in worker: duration + byte length
- [ ] Hangfire job: store → update episode → ready
- [ ] Episode publish state machine
- [ ] Feed cache invalidation
- [ ] Basic admin UI OR minimal HTML form for upload
- [ ] Copy RSS URL flow documented

### Acceptance criteria
- [ ] Upload 50MB+ MP3; RSS shows correct duration (within 2s) and byte length
- [ ] Subscribe in Overcast; episode downloads and plays
- [ ] Seeking works (Range requests verified)
- [ ] Position sync across two devices (Overcast feature)

---

## Phase 2 — Source plugins

**Goal:** Paste YouTube URL → audio in feed.

### Tasks
- [ ] `ISourceProvider` interface + DI registration
- [ ] `HttpUrlProvider` (direct MP3 links)
- [ ] `YouTubeProvider` (yt-dlp + ffmpeg)
- [ ] `POST /feeds/{id}/ingest` endpoint
- [ ] Job status API + polling
- [ ] Idempotency keys
- [ ] Retry / dead-letter handling
- [ ] Admin UI: ingest form + job status

### Acceptance criteria
- [ ] Ingest public YouTube video; episode appears in feed within 10 min
- [ ] Re-submitting same URL does not duplicate episode
- [ ] Failed ingest shows error + retry works
- [ ] Enclosure is self-hosted HTTPS MP3, not YouTube URL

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
- [x] Upload 500MB+ M4A via tus without timeout
- [x] Chapters visible in supporting clients (or web player)
- [x] 10-hour duration formatted as `H:MM:SS` in RSS

---

## Phase 4 — Flexibility hardening

**Goal:** Production-ready personal platform with automation hooks.

### Tasks
- [x] API keys + auth middleware
- [x] Webhooks (`episode.ready`, `episode.failed`)
- [x] JSON Feed emitter
- [x] OPML export
- [x] Per-workspace provider policy
- [x] RSS ETag caching
- [x] CDN documentation + R2/B2 production config
- [x] CI/CD pipeline
- [x] OpenAPI spec export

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
- [x] Import/export (OPML + backup)
- [x] VimeoProvider
- [x] rss-import provider (with legal warning)
- [x] CLI tool (`feedforge` dotnet tool)

### Acceptance criteria
- [x] User can manage entire library from web UI without curl
- [x] Web player seeks with chapter markers

---

## Dependency graph

```
Phase 0 ──► Phase 1 ──► Phase 2 ──► Phase 3
                              └──► Phase 4 ──► Phase 5
```

Phase 0 is blocking for everything. Phase 1 and 2 can overlap after 0 if staffed separately (upload vs YouTube).

## Definition of done (global)

- [x] No hardcoded enclosure length or duration defaults in production code paths
- [x] All RSS output covered by golden tests
- [x] No secrets in repository
- [x] README updated with Overcast subscription instructions
