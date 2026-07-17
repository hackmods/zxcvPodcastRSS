# CDN & Production Storage

## Recommended topology

```
Overcast / clients
       │
       ▼
 Cloudflare / Caddy (TLS)
       │
       ├── /api/*        → FeedForge.Api
       ├── /admin/*      → FeedForge.Api static
       └── /media/*      → R2/B2/S3 (or API proxy in small deploys)
```

## Object storage

| Provider | Notes |
|----------|-------|
| Cloudflare R2 | S3-compatible, no egress fees — preferred |
| Backblaze B2 | S3-compatible, cheap storage |
| MinIO | Local/dev via `deploy/docker-compose.yml` |
| Local disk | Default for SQLite/dev (`BlobStorage:RootPath`) |

### Environment

```bash
ConnectionStrings__Default=Host=postgres;Database=feedforge;Username=feedforge;Password=...
BlobStorage__PublicBaseUrl=https://media.example.com
Auth__RequireApiKey=true
MAX_UPLOAD_BYTES=5368709120
```

Set `BlobStorage:PublicBaseUrl` to the CDN origin that serves immutable media keys.

### Cache headers (already implemented for `/media`)

- Media: `Cache-Control: public, max-age=31536000, immutable`
- RSS / JSON Feed: `Cache-Control: public, max-age=60` + `ETag`

### Range requests

CDN/origin must pass through `Range` / `206 Partial Content` for Overcast seeking on long audiobooks.

## Worker image

`deploy/Dockerfile.worker` includes ffmpeg + yt-dlp. Pin yt-dlp in production and rebuild when extractors break.
