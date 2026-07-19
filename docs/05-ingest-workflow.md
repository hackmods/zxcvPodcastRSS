# Ingest Workflow

## Overview

Ingest is an async directed acyclic graph (DAG). Each episode starts in `processing` state and transitions to `ready` or `failed` when the workflow completes.

## State machine

```mermaid
stateDiagram-v2
    [*] --> Queued
    Queued --> Resolving: worker picks job
    Resolving --> Downloading: manifest OK
    Resolving --> Failed: unsupported / blocked
    Downloading --> Probing
    Probing --> Transcoding: needs conversion
    Probing --> Storing: already compatible
    Transcoding --> Storing
    Storing --> Publishing
    Publishing --> Ready
    Failed --> [*]
    Ready --> [*]
```

## Workflow steps

| Step | Actor | Input | Output |
|------|-------|-------|--------|
| **Resolve** | Source provider | SourceDescriptor | SourceManifest |
| **Download** | Worker | Media candidate URL | Temp file on disk |
| **Probe** | ffprobe | Temp file | duration, codec, bitrate, size |
| **Transcode** | ffmpeg + profile | Temp file | Compatible audio file |
| **Normalize** | ffmpeg (optional) | Audio file | Loudness-normalized audio |
| **Extract chapters** | ffmpeg / parser | Audio + sidecar | Chapter list |
| **Store** | Blob storage | Final file | storageKey, publicUrl, checksum |
| **Publish** | Catalog service | MediaAsset | Episode → ready; invalidate cache |

## Job queue design

### Option A: Hangfire (.NET native)
- PostgreSQL or SQL Server backing store
- Dashboard built-in
- Good fit for all-.NET stack

### Option B: Redis + BullMQ (via Node bridge) or .NET Redis queue
- Higher throughput
- More moving parts

**Recommendation:** Hangfire + PostgreSQL for Phase 1–3.

### Job payload

```json
{
  "jobId": "uuid",
  "episodeId": "uuid",
  "feedId": "uuid",
  "providerId": "youtube",
  "sourceDescriptor": { "url": "https://..." },
  "transcodeProfile": "mp3-128",
  "idempotencyKey": "sha256:feedId:url"
}
```

## Idempotency

Prevent duplicate episodes when user re-submits same URL:

```
idempotencyKey = SHA256(feedId + ":" + normalizedSourceUrl)
```

On duplicate:
- Return existing episode if `ready`
- Re-queue job if previous `failed`
- No-op if `processing` (return job id)

## Retry policy

| Failure type | Retry | Max attempts |
|--------------|-------|--------------|
| Network timeout | Exponential backoff | 5 |
| yt-dlp rate limit | Long backoff | 3 |
| Unsupported format | No retry | 1 |
| Disk full | No retry | 1 (alert) |
| ffmpeg crash | Retry once | 2 |

Dead-letter: jobs exceeding max attempts → `failed` state with `ErrorMessage` visible in admin UI.

## Temp file management

- Worker temp dir: `/tmp/feedforge/{jobId}/`
- Always delete in `finally` block
- Max disk quota per worker; reject jobs if below threshold

## YouTube ingest detail

```
1. Parse video ID from URL
2. yt-dlp --dump-json URL → title, description, thumbnail, duration
3. yt-dlp -x --audio-format mp3 URL → audio file
4. ffprobe → verify duration matches
5. Upload to S3: feeds/{feedId}/episodes/{episodeGuid}/audio.mp3
6. Update episode metadata from manifest
```

**Never** put `youtube.com/watch` in RSS enclosure.

### yt-dlp maintenance
- Pin version in Docker image
- CI smoke test with a stable public domain video
- Monitor for breaking changes monthly

## Upload ingest detail

### Small files (< 100 MB)
- Standard multipart POST to API
- API streams to staging blob
- Enqueue ingest job with `uploadId`

### Large audiobooks (> 100 MB)
- **tus.io** resumable upload protocol
- Client uploads to tus endpoint
- On complete → enqueue ingest job

## Audiobook split workflow

Optional workflow template `audiobook-split`:

```
1. Probe single long file
2. If chapters.txt provided → split by timestamps
3. Else ffmpeg silencedetect → split points
4. Create N episodes sharing series metadata
5. Each chunk → store + publish independently
```

## Chapter extraction

Sources:
- User-provided JSON/CSV
- Embedded ffmetadata
- Audible-style chapter files (future plugin)
- CUE files

Output stored in `Chapter` table; emitter generates `chapters.json` hosted URL for Podcast Index tag.

## Parallelism

| Constraint | Limit |
|------------|-------|
| ffmpeg jobs per worker | CPU cores - 1 |
| yt-dlp concurrent | 2 per worker (rate limits) |
| API ingest requests | 10/min per API key |

## Observability

Log per step with correlation id = `jobId`:
```
ingest.job.started
ingest.resolve.completed
ingest.download.completed
ingest.probe.completed durationMs=...
ingest.transcode.completed
ingest.store.completed byteLength=...
ingest.publish.completed
ingest.job.failed error=...
```

Metrics (Prometheus optional):
- `ingest_job_duration_seconds`
- `ingest_job_failures_total`
- `ingest_queue_depth`

## Worker deployment

- **Do not run ffmpeg in API process** — CPU isolation
- Worker container includes: .NET runtime, ffmpeg, ffprobe, yt-dlp
- Scale workers horizontally; API stays lean

## Failure UX (admin)

Admin UI shows per episode:
- Current step with progress %
- Error message + stack (dev mode)
- **Retry** button → re-enqueue from failed step
- **Delete** button → remove episode + blob
