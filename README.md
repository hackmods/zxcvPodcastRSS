# FeedForge (zxcvPodcastRSS)

Personal podcast feed platform for long-form audiobooks and ingested video audio, delivered as standards-compliant RSS for **Overcast** / Apple Podcasts on iPhone.

This repository evolves the original **zxcvPodcastRSS** .NET library into a modular monolith:

| Project | Role |
|---------|------|
| `libs/zxcvPodcastRSS` | RSS 2.0 + iTunes emitter (XmlWriter, v2) |
| `src/FeedForge.Api` | REST API + RSS endpoint + Hangfire |
| `src/FeedForge.Worker` | Background ingest host (ffmpeg / yt-dlp) |
| `src/FeedForge.Domain` / `.Application` / `.Infrastructure` | Modular monolith layers |
| `docs/` | Architecture and phased roadmap |

## Quick start

```bash
dotnet restore FeedForge.sln
dotnet test FeedForge.sln
dotnet run --project src/FeedForge.Api
```

- Swagger: `http://localhost:5080/swagger` (dev)
- Demo RSS: `GET /api/v1/feeds/22222222-2222-2222-2222-222222222222/rss.xml?token=demo-feed-token`
- Health: `GET /health`

Local defaults use **SQLite** (`feedforge.db`) and on-disk blob storage. For PostgreSQL + MinIO, see `deploy/docker-compose.yml`.

## Overcast subscription

1. Create a feed: `POST /api/v1/feeds`
2. Upload audio: `POST /api/v1/feeds/{id}/uploads` (multipart `file` + optional `title`)
3. Wait for job `ready` via `GET /api/v1/jobs/{jobId}` or `GET /api/v1/episodes/{id}`
4. In Overcast → Podcasts → **Add URL** → paste the `rssUrl` (includes `?token=`)

## Ingest from URL

```bash
curl -X POST http://localhost:5080/api/v1/feeds/{feedId}/ingest \
  -H 'Content-Type: application/json' \
  -d '{"provider":"youtube","url":"https://www.youtube.com/watch?v=..."}'
```

Enclosure URLs are always self-hosted media — never YouTube watch pages.

## Planning docs

| Resource | Path |
|----------|------|
| Documentation index | [`docs/00-index.md`](docs/00-index.md) |
| Phased roadmap | [`docs/09-phased-roadmap.md`](docs/09-phased-roadmap.md) |
| Known bugs (fixed in v2) | [`docs/10-known-bugs-and-gaps.md`](docs/10-known-bugs-and-gaps.md) |
| Cursor agent plan | [`.cursor/plans/feedforge-master.plan.md`](.cursor/plans/feedforge-master.plan.md) |

## Library-only usage

```csharp
var feed = new PodcastFeed();
feed.SetFeedOwner("Name", "you@example.com");
feed.SetFeedDetails("Title", "https://example.com", "Summary", "Description");
feed.AddPodcast(new PodcastModel {
  Title = "Episode",
  EnclosureUrl = "https://cdn.example.com/ep.mp3",
  MimeType = "audio/mpeg",
  ByteLength = 1_048_576,
  DurationMs = 3_600_000,
  Guid = Guid.NewGuid().ToString("D")
});
string rss = feed.GenerateFeed();
```
