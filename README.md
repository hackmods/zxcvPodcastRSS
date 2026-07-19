# FeedForge (zxcvPodcastRSS)

Personal podcast feed platform for long-form audiobooks and ingested video audio, delivered as standards-compliant RSS for **Overcast** / Apple Podcasts on iPhone.

| Project | Role |
|---------|------|
| `libs/zxcvPodcastRSS` | RSS 2.0 + iTunes + JSON Feed emitters |
| `src/FeedForge.Api` | REST API, admin UI, tus uploads, Hangfire |
| `src/FeedForge.Worker` | Background ingest host (ffmpeg / yt-dlp) |
| `src/FeedForge.Cli` | `feedforge` dotnet tool |
| `docs/` | Architecture and roadmap |

## Quick start

```bash
dotnet restore FeedForge.sln
dotnet test FeedForge.sln
dotnet run --project src/FeedForge.Api
```

- **Admin UI:** http://localhost:5080/admin/
- **Swagger / OpenAPI:** http://localhost:5080/swagger → `/openapi/v1.json`
- **Demo RSS:** `/api/v1/feeds/22222222-2222-2222-2222-222222222222/rss.xml?token=demo-feed-token`
- **Demo JSON Feed:** same path with `/feed.json`
- **Demo API key:** `ff_live_demo000000000000000000000001`

Local defaults use **SQLite** + on-disk blobs + Hangfire **MemoryStorage** (jobs do not survive process restart). See `deploy/docker-compose.yml` and `docs/14-cdn-and-production.md` for Postgres/R2 guidance — object storage adapters and durable queues are still pending.

**Auth:** `Auth:RequireApiKey` defaults to `false` for local development. Enable it before exposing the API beyond localhost.

## Overcast subscription

1. Open the admin UI or `POST /api/v1/feeds`
2. Upload audio (`POST /uploads` or tus `/files`) or ingest a URL
3. Wait until the episode is `ready`
4. In Overcast → Podcasts → **Add URL** → paste the feed `rssUrl` (includes `?token=`)

Manual Overcast device validation (Range seeking, resume sync) is still pending outside CI.

## CLI

```bash
dotnet run --project src/FeedForge.Cli -- feeds --base-url http://localhost:5080 --api-key ff_live_demo000000000000000000000001
dotnet run --project src/FeedForge.Cli -- upload <feedId> ./book.mp3
dotnet run --project src/FeedForge.Cli -- ingest <feedId> https://www.youtube.com/watch?v=... --provider youtube
```

Install as a tool: `dotnet pack src/FeedForge.Cli -c Release && dotnet tool install --global --add-source ./src/FeedForge.Cli/nupkg FeedForge.Cli`

## Features by phase

| Phase | Status |
|-------|--------|
| 0 Foundation (RSS v2, monorepo, seed RSS) | Done (local/dev) |
| 1 Upload → publish | Done locally; Overcast device acceptance pending |
| 2 YouTube / HTTP ingest plugins | Done (local; needs ffmpeg/yt-dlp) |
| 3 Chapters, tus, season/sort | Done (local/dev) |
| 4 API keys, webhooks, JSON Feed, OPML, ETag | Done (local/dev; durable queue/CDN adapters pending) |
| 5 Admin UI, player, search, CLI, Vimeo/rss-import | Done (local/dev) |

## Planning docs

| Resource | Path |
|----------|------|
| Index | [`docs/00-index.md`](docs/00-index.md) |
| Roadmap | [`docs/09-phased-roadmap.md`](docs/09-phased-roadmap.md) |
| CDN / production | [`docs/14-cdn-and-production.md`](docs/14-cdn-and-production.md) |
| Cursor plan | [`.cursor/plans/feedforge-master.plan.md`](.cursor/plans/feedforge-master.plan.md) |
