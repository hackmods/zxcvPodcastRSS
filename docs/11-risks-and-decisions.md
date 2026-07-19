# Risks, Decisions, and Open Questions

## Architecture Decision Records (ADRs)

### ADR-001: Modular monolith first
- **Status:** Accepted
- **Context:** Solo/small team; personal tool scale
- **Decision:** Single repo, multiple projects; API + Worker as separate processes
- **Consequences:** Simple deploy; can extract services later

### ADR-002: Overcast as primary iPhone player
- **Status:** Accepted
- **Context:** User wants iPhone playback without custom app
- **Decision:** Optimize for RSS + Overcast; web player is admin-only optional
- **Consequences:** No App Store app needed; must nail RSS spec

### ADR-003: Self-host media, never hotlink YouTube
- **Status:** Accepted
- **Context:** YouTube URLs expire and violate enclosure contract
- **Decision:** yt-dlp → transcode → S3 → enclosure URL
- **Consequences:** Storage cost; legal/ToS awareness; reliable playback

### ADR-004: PostgreSQL + JSONB for extensions
- **Status:** Accepted
- **Context:** High flexibility without schema migration per plugin
- **Decision:** Core columns + `extensions` JSONB on episodes/feeds
- **Consequences:** Query flexibility; need JSON indexing for search later

### ADR-005: Hangfire for job queue (initial)
- **Status:** Proposed
- **Alternatives:** Redis+BullMQ, Azure Queue, SQS
- **Decision:** Hangfire + PostgreSQL for all-.NET simplicity
- **Consequences:** May revisit if throughput insufficient

### ADR-006: Evolve zxcvPodcastRSS in-place
- **Status:** Accepted
- **Alternatives:** Replace with third-party RSS lib
- **Decision:** Rewrite internals; keep package name and public API where possible
- **Consequences:** Existing consumers benefit from fixes

### ADR-007: MP3 128k default transcode
- **Status:** Accepted
- **Context:** Maximum podcast client compatibility
- **Alternatives:** M4A/AAC (better quality), Opus (limited support)
- **Decision:** Default mp3-128; offer m4a-aac as option

### ADR-008: Unlisted token URLs for feeds
- **Status:** Accepted
- **Context:** Personal feeds not in Apple directory
- **Decision:** Long random token in query string
- **Alternatives:** HTTP Basic Auth (poor Overcast support)

---

## Risk register

| ID | Risk | Likelihood | Impact | Mitigation |
|----|------|------------|--------|------------|
| R-001 | YouTube blocks yt-dlp | Medium | High | Pin versions; fallback to manual upload; monitor yt-dlp issues |
| R-002 | YouTube ToS violation | Medium | Legal | Personal use disclaimer; don't redistribute commercially |
| R-003 | Large audiobook upload failures | Medium | Medium | tus.io resumable uploads; chunked transfer |
| R-004 | ffmpeg CPU exhausts VPS | Medium | Medium | Worker isolation; concurrency limits |
| R-005 | RSS bugs break Overcast sync | High (now) | High | Golden tests; validator in CI |
| R-006 | GUID churn loses listen history | High (now) | High | Immutable Episode.Guid invariant |
| R-007 | Storage costs grow | Low | Medium | Lifecycle policies; transcode to efficient bitrate |
| R-008 | SSRF via ingest URL | Medium | High | URL allowlist; block private IPs |
| R-009 | .NET 6 EOL security | High (now) | Medium | Upgrade to net8.0 in Phase 0 |
| R-010 | Copyright on rss-import | Medium | Legal | Warn user; personal use only |

---

## Open questions

| ID | Question | Options | Recommendation |
|----|----------|---------|----------------|
| Q-001 | Admin UI: Next.js vs Blazor? | Next.js / Blazor / minimal HTML first | Minimal HTML Phase 1; Next.js Phase 5 |
| Q-002 | Single user vs multi-tenant? | Single / multi | Multi-tenant schema; single user initially |
| Q-003 | Video podcast support? | Audio-only / optional video | Audio-first; video as Phase 5+ |
| Q-004 | Public registration? | Invite-only / open | Invite-only or single-user deploy |
| Q-005 | Keep Behind7Proxies placeholder URLs? | Remove / keep as easter egg | Remove in v2 |
| Q-006 | NuGet publish timeline? | Phase 0 / Phase 4 / never | Phase 4 after API stable |
| Q-007 | Chapter split auto vs manual? | Auto silence / manual only | Manual first; auto in Phase 3 |

---

## Tradeoffs acknowledged

### RSS-only control vs custom app
- **Chosen:** RSS-only
- **Gain:** Zero iOS development; Overcast features free
- **Loss:** No custom UI on phone; dependent on Overcast features

### Transcode once vs on-the-fly
- **Chosen:** Transcode once at ingest
- **Gain:** Stable URLs; low CPU at playback time
- **Loss:** Storage duplication; ingest wait time

### Plugin in-process vs microservice
- **Chosen:** In-process DI first
- **Gain:** Simplicity
- **Loss:** ffmpeg blocks worker thread (mitigate with process isolation)

---

## Compliance notes

- **Apple Podcasts:** Not submitting to directory for personal feeds — relaxed requirements but RSS spec still applies for clients
- **YouTube:** Downloading may violate ToS; user assumes responsibility for personal use
- **DMCA:** Self-hosted personal library — user responsible for content rights
- **GDPR:** If multi-user, need data export/delete — defer to Phase 4

---

## Success metrics

| Metric | Target |
|--------|--------|
| Time from YouTube URL to Overcast playable | < 15 min (typical video) |
| RSS validator errors | 0 |
| Episode GUID stability | 100% across feed regenerations |
| Upload success rate (50MB file) | > 99% |
| Overcast seek on 10hr file | Works (Range requests) |
