# API Surface

## Base URL

```
https://feedforge.example.com/api/v1
```

## Authentication

| Method | Header | Use case |
|--------|--------|----------|
| API Key | `Authorization: Bearer ff_live_...` | CLI, automation |
| Session cookie | OIDC (optional) | Admin web UI |
| Feed token | Query param `?token=` | RSS consumption (read-only) |

## Feeds

### Create feed
```
POST /feeds
Content-Type: application/json

{
  "title": "My Audiobooks",
  "author": "Ryan",
  "description": "Personal audiobook library",
  "language": "en-us",
  "explicit": "no",
  "ownerName": "Ryan",
  "ownerEmail": "me@example.com"
}

→ 201 Created
{
  "id": "uuid",
  "rssUrl": "https://.../feeds/{id}/rss.xml?token=...",
  "accessToken": "..."
}
```

### Get feed
```
GET /feeds/{feedId}
```

### Update feed
```
PATCH /feeds/{feedId}
```

### Delete feed
```
DELETE /feeds/{feedId}
```

### List feeds
```
GET /feeds?workspaceId={id}
```

## Episodes

### Create episode (metadata only, draft)
```
POST /feeds/{feedId}/episodes

{
  "title": "The Way of Kings",
  "description": "...",
  "publishDate": "2026-07-17T05:00:00Z"
}
```

### List episodes
```
GET /feeds/{feedId}/episodes?state=ready&limit=50&offset=0
```

### Get episode
```
GET /episodes/{episodeId}
```

### Update episode
```
PATCH /episodes/{episodeId}
```

### Delete episode
```
DELETE /episodes/{episodeId}
```

## Ingest

### Ingest from URL
```
POST /feeds/{feedId}/ingest

{
  "provider": "youtube",
  "url": "https://www.youtube.com/watch?v=...",
  "transcodeProfile": "mp3-128",
  "options": {}
}

→ 202 Accepted
{
  "episodeId": "uuid",
  "jobId": "uuid",
  "state": "processing"
}
```

### Upload file
```
POST /feeds/{feedId}/uploads
Content-Type: multipart/form-data

file: (binary)
title: (optional override)

→ 202 Accepted
```

### Resumable upload (large files)
```
POST /uploads/tus
... tus protocol ...

→ upload URL
```

Then:
```
POST /feeds/{feedId}/ingest
{ "provider": "upload", "uploadId": "..." }
```

## Jobs

### Get job status
```
GET /jobs/{jobId}

{
  "id": "uuid",
  "state": "running",
  "currentStep": "transcoding",
  "episodeId": "uuid",
  "error": null,
  "createdAt": "...",
  "completedAt": null
}
```

### Retry failed job
```
POST /jobs/{jobId}/retry
```

## Chapters

### Set chapters
```
PUT /episodes/{episodeId}/chapters

{
  "chapters": [
    { "startMs": 0, "title": "Intro" },
    { "startMs": 125000, "title": "Chapter 1" }
  ]
}
```

### Get chapters (JSON)
```
GET /episodes/{episodeId}/chapters.json
```

### Get chapters (WebVTT — web player)
```
GET /episodes/{episodeId}/chapters.vtt
```

## Distribution

### RSS feed
```
GET /feeds/{feedId}/rss.xml?token={accessToken}
Accept: application/rss+xml
```

### JSON Feed
```
GET /feeds/{feedId}/feed.json?token={accessToken}
```

### OPML export (all feeds in workspace)
```
GET /workspaces/{workspaceId}/export.opml
```

## Media

### Direct media (redirect or proxy)
```
GET /media/{assetId}/file
→ 302 Redirect to signed/public S3 URL
```

### Signed URL generation (optional)
```
POST /media/{assetId}/signed-url
{ "ttlSeconds": 3600 }
```

## Webhooks

### Register webhook
```
POST /webhooks

{
  "url": "https://my-server.com/hook",
  "events": ["episode.ready", "episode.failed"],
  "secret": "whsec_..."
}
```

### Event payload example
```json
{
  "event": "episode.ready",
  "timestamp": "2026-07-17T05:00:00Z",
  "data": {
    "episodeId": "uuid",
    "feedId": "uuid",
    "title": "...",
    "durationMs": 115747000
  }
}
```

Signature: `HMAC-SHA256(secret, rawBody)` in `X-FeedForge-Signature` header.

## Error responses

```json
{
  "error": {
    "code": "INGEST_PROVIDER_UNSUPPORTED",
    "message": "Provider 'tiktok' is not enabled for this workspace.",
    "details": {}
  }
}
```

| HTTP | Meaning |
|------|---------|
| 400 | Validation error |
| 401 | Missing/invalid auth |
| 403 | Provider not allowed by policy |
| 404 | Resource not found |
| 409 | Idempotency conflict |
| 422 | Ingest resolution failed |
| 429 | Rate limited |
| 500 | Internal error |

## OpenAPI

- Generate Swagger from ASP.NET Core attributes / Swashbuckle
- Export `openapi.yaml` to `docs/openapi.yaml` on CI build
- Generate TypeScript client for Next.js admin

## CLI examples (future)

```bash
feedforge feed create --title "My Audiobooks"
feedforge ingest --feed $ID --youtube "https://youtu.be/..."
feedforge upload --feed $ID --file "./book.mp3"
feedforge feed url $ID   # print RSS URL for Overcast
```

## Rate limits (default policy)

| Endpoint | Limit |
|----------|-------|
| POST /ingest | 10/hour per feed |
| POST /uploads | 5 concurrent |
| GET /rss.xml | 60/min per IP (CDN handles most) |
