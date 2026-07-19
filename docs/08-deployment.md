# Deployment

## Target environments

| Environment | Purpose |
|-------------|---------|
| local | docker-compose on developer machine |
| staging | Single VPS; test Overcast integration |
| production | VPS or PaaS with CDN |

## docker-compose (local / small prod)

```yaml
services:
  api:
    build: ./deploy/Dockerfile.api
    ports: ["8080:8080"]
    environment:
      DATABASE_URL: postgres://feedforge:secret@postgres:5432/feedforge
      REDIS_URL: redis://redis:6379
      S3_ENDPOINT: http://minio:9000
      S3_BUCKET: feedforge
    depends_on: [postgres, redis, minio]

  worker:
    build: ./deploy/Dockerfile.worker
    environment:
      DATABASE_URL: postgres://feedforge:secret@postgres:5432/feedforge
      REDIS_URL: redis://redis:6379
      S3_ENDPOINT: http://minio:9000
    depends_on: [postgres, redis, minio]
    # worker includes ffmpeg, ffprobe, yt-dlp

  postgres:
    image: postgres:16
    volumes: [pgdata:/var/lib/postgresql/data]
    environment:
      POSTGRES_DB: feedforge
      POSTGRES_USER: feedforge
      POSTGRES_PASSWORD: secret

  redis:
    image: redis:7-alpine

  minio:
    image: minio/minio
    command: server /data --console-address ":9001"
    ports: ["9000:9000", "9001:9001"]
    volumes: [miniodata:/data]

  caddy:
    image: caddy:2
    ports: ["80:80", "443:443"]
    volumes:
      - ./deploy/Caddyfile:/etc/caddy/Caddyfile
      - caddydata:/data
```

## Worker Docker image

Must include:
- .NET 8 runtime
- ffmpeg (with libmp3lame, aac)
- ffprobe
- yt-dlp (pinned version)

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0
RUN apt-get update && apt-get install -y ffmpeg python3 pip
RUN pip install yt-dlp==2024.XX.XX
COPY --from=build /app/publish /app
ENTRYPOINT ["dotnet", "FeedForge.Worker.dll"]
```

## Production topology

```mermaid
flowchart TB
    subgraph edge [Edge]
        CF[Cloudflare / Caddy]
    end

    subgraph app [Application]
        API[API x1-2]
        Worker[Worker x1-N]
    end

    subgraph data [Data]
        PG[(Postgres)]
        Redis[(Redis)]
        Blob[(S3 / R2)]
    end

    CF --> API
    CF --> Blob
    API --> PG
    API --> Redis
    Worker --> Redis
    Worker --> Blob
    Worker --> PG
```

## Hosting options

| Provider | Fit | Notes |
|----------|-----|-------|
| Single VPS (Hetzner, DO) | Best cost | docker-compose; 4GB+ RAM for ffmpeg |
| Fly.io | Good | Separate worker machines |
| Railway | Good | Easy Postgres add-on |
| AWS ECS | Overkill initially | Scale later |

## Storage (production)

**Recommended:** Cloudflare R2 or Backblaze B2
- S3-compatible API
- No egress fees (R2) or cheap egress (B2)
- Put CDN in front for media URLs

### Bucket layout

```
feeds/{feedId}/episodes/{episodeGuid}/v{version}/audio.mp3
feeds/{feedId}/artwork/channel.jpg
feeds/{feedId}/episodes/{episodeGuid}/artwork.jpg
feeds/{feedId}/episodes/{episodeGuid}/chapters.json
staging/uploads/{uploadId}   # temp; lifecycle delete after 7 days
```

## HTTPS

Required for Overcast. Options:
- Caddy with automatic Let's Encrypt
- Cloudflare proxy in front of VPS

## Environment variables

| Variable | Required | Description |
|----------|----------|-------------|
| DATABASE_URL | yes | PostgreSQL connection |
| REDIS_URL | yes | Queue/backplane |
| S3_ENDPOINT | yes | S3-compatible endpoint |
| S3_ACCESS_KEY | yes | |
| S3_SECRET_KEY | yes | |
| S3_BUCKET | yes | |
| S3_PUBLIC_BASE_URL | yes | CDN base for enclosure URLs |
| API_BASE_URL | yes | For RSS link generation |
| JWT_SECRET / API_KEY_SALT | yes | Auth |
| YTDLP_PATH | no | Default `yt-dlp` on PATH |
| FFMPEG_PATH | no | Default `ffmpeg` |
| MAX_UPLOAD_BYTES | no | Default 5GB |

## Database migrations

- EF Core migrations in `FeedForge.Infrastructure`
- Run on API startup or dedicated migration job
- Never auto-migrate worker separately — single migration source

## CI/CD (recommended)

```yaml
# .github/workflows/ci.yml
on: [push, pull_request]
jobs:
  build:
  - dotnet build
  - dotnet test
  - RSS golden file tests
  - docker build api worker
```

Deploy: push to `main` → deploy API + worker to VPS (GitHub Actions SSH or Fly deploy).

## Scaling guidance

| Signal | Action |
|--------|--------|
| Ingest queue depth > 10 sustained | Add worker instance |
| RSS latency > 500ms | Add Redis feed cache |
| Media bandwidth high | CDN cache rules on R2 |
| DB connections saturated | PgBouncer |

## Backup

| Data | Strategy |
|------|----------|
| PostgreSQL | Daily pg_dump to S3 |
| Media blobs | S3 versioning or B2 replication |
| Secrets | Vault or host env; never in repo |

## Health checks

```
GET /health/live   → 200 if process up
GET /health/ready  → 200 if DB + Redis + S3 reachable
```

Worker:
```
GET /health  → queue connected, disk space OK
```

## Security hardening

- Feed tokens: 32+ byte random, URL-safe base64
- API keys: prefix `ff_live_`, hash at rest
- Rate limit ingest endpoints
- Run worker as non-root
- Sandbox yt-dlp network egress if paranoid
- CORS: admin UI origin only

## Monitoring (optional Phase 4+)

- Sentry for exceptions
- Prometheus + Grafana for job metrics
- Uptime check on RSS URL
