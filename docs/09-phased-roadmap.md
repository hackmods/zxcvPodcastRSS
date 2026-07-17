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
- [ ] tus.io resumable uploads for large files
- [ ] Chapter CRUD API
- [ ] `chapters.json` hosting
- [ ] `podcast:chapters` in RSS emitter
- [ ] Season/episode numbers, `itunes:episodeType`
- [ ] Episode sort order in admin
- [ ] Optional: audiobook-split workflow

### Acceptance criteria
- [ ] Upload 500MB+ M4A via tus without timeout
- [ ] Chapters visible in supporting clients (or web player)
- [ ] 10-hour duration formatted as `H:MM:SS` in RSS

---

## Phase 4 — Flexibility hardening

**Goal:** Production-ready personal platform with automation hooks.

### Tasks
- [ ] API keys + auth middleware
- [ ] Webhooks (`episode.ready`, `episode.failed`)
- [ ] JSON Feed emitter
- [ ] OPML export
- [ ] Per-workspace provider policy
- [ ] RSS ETag caching
- [ ] CDN documentation + R2/B2 production config
- [ ] CI/CD pipeline
- [ ] OpenAPI spec export

### Acceptance criteria
- [ ] Webhook fires on episode ready; signature validates
- [ ] JSON Feed consumable by test client
- [ ] CI runs on every PR

---

## Phase 5 — Optional polish

**Goal:** Better UX; not required for Overcast workflow.

### Tasks
- [ ] Next.js admin dashboard (full)
- [ ] Web preview player (Media Chrome)
- [ ] Full-text search
- [ ] Import/export (OPML + backup)
- [ ] VimeoProvider
- [ ] rss-import provider (with legal warning)
- [ ] CLI tool (`feedforge` dotnet tool)

### Acceptance criteria
- [ ] User can manage entire library from web UI without curl
- [ ] Web player seeks with chapter markers

---

## Dependency graph

```
Phase 0 ──► Phase 1 ──► Phase 2 ──► Phase 3
                              └──► Phase 4 ──► Phase 5
```

Phase 0 is blocking for everything. Phase 1 and 2 can overlap after 0 if staffed separately (upload vs YouTube).

## Definition of done (global)

- [ ] No hardcoded enclosure length or duration defaults in production code paths
- [ ] All RSS output covered by golden tests
- [ ] No secrets in repository
- [ ] README updated with Overcast subscription instructions
