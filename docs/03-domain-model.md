# Domain Model

## Entity relationship (logical)

```
Workspace
 └── Feed (1..n)
      ├── FeedSettings
      ├── AccessPolicy
      └── Episode (1..n)
           ├── EpisodeIdentity      # immutable
           ├── Metadata
           ├── SourceRef
           ├── MediaAsset (1..n)
           ├── Chapters (0..n)
           └── PublishState
```

## Workspace

Top-level tenant boundary. For personal use, one workspace per user.

| Field | Type | Notes |
|-------|------|-------|
| Id | UUID | PK |
| Name | string | Display name |
| CreatedAt | timestamp | |
| Settings | JSONB | Quotas, defaults |

## Feed

A podcast channel — one RSS output.

| Field | Type | Notes |
|-------|------|-------|
| Id | UUID | PK |
| WorkspaceId | UUID | FK |
| Title | string | RSS `<title>` |
| Link | string | Channel website URL |
| Subtitle | string? | `itunes:subtitle` |
| Author | string? | `itunes:author` |
| Summary | string? | `itunes:summary` |
| Description | string? | `<description>` |
| Language | string | Default `en-us` |
| Explicit | enum | yes / no / clean |
| ImageUrl | string? | Channel artwork |
| Category | string? | iTunes category |
| OwnerName | string? | |
| OwnerEmail | string? | |
| AccessToken | string | Secret for unlisted RSS URL |
| CreatedAt | timestamp | |
| UpdatedAt | timestamp | |

### Access policy

| Mode | RSS URL pattern |
|------|-----------------|
| Unlisted | `/api/v1/feeds/{id}/rss.xml?token={AccessToken}` |
| Public | `/api/v1/feeds/{id}/rss.xml` (no token) |
| Private | Requires API auth; no public RSS |

For personal Overcast use, **unlisted** is recommended.

## Episode

One item in a feed.

| Field | Type | Notes |
|-------|------|-------|
| Id | UUID | PK |
| FeedId | UUID | FK |
| Guid | UUID | **Immutable** — RSS `<guid>` |
| Title | string | |
| Description | string? | HTML allowed; must escape in RSS |
| Summary | string? | Plain text preferred |
| Author | string? | |
| Link | string? | Episode web page (not enclosure) |
| PublishDate | timestamp | RFC 822 in RSS |
| DurationMs | long | From ffprobe |
| Explicit | enum | yes / no / clean |
| SeasonNumber | int? | Optional |
| EpisodeNumber | int? | Optional |
| EpisodeType | enum? | full / trailer / bonus |
| ImageUrl | string? | Per-episode artwork |
| SortOrder | int | Manual ordering |
| PublishState | enum | draft / processing / ready / failed |
| SourceRef | JSONB | See below |
| Extensions | JSONB | Custom metadata |
| CreatedAt | timestamp | |
| UpdatedAt | timestamp | |

### SourceRef (JSONB)

```json
{
  "providerId": "youtube",
  "sourceUrl": "https://www.youtube.com/watch?v=abc123",
  "externalId": "abc123",
  "ingestedAt": "2026-07-17T05:00:00Z",
  "idempotencyKey": "sha256:..."
}
```

### Extensions (JSONB) — flexibility hook

```json
{
  "audiobook": {
    "series": "The Stormlight Archive",
    "bookNumber": 1,
    "narrator": "Michael Kramer"
  },
  "playback": {
    "defaultSpeed": 1.25
  },
  "tags": ["fantasy", "long-form"]
}
```

Unknown extension keys are preserved in API/DB; emitters map known keys to RSS tags.

## MediaAsset

Stored media file (master or derived variant).

| Field | Type | Notes |
|-------|------|-------|
| Id | UUID | PK |
| EpisodeId | UUID | FK |
| Variant | enum | master / audio_mp3 / audio_m4a / video_mp4 |
| MimeType | string | e.g. `audio/mpeg` |
| ByteLength | long | For `<enclosure length>` |
| DurationMs | long | For `itunes:duration` |
| StorageProvider | string | s3 / local / r2 |
| StorageKey | string | Object key in bucket |
| PublicUrl | string | HTTPS URL for enclosure |
| Checksum | string | SHA-256 |
| Version | int | Increment on re-transcode |
| CreatedAt | timestamp | |

### Enclosure selection rule

RSS emitter picks the **best compatible variant** for podcast clients:
1. `audio_m4a` if policy prefers AAC
2. `audio_mp3` as default fallback
3. `video_mp4` only if feed is video-podcast enabled

## Chapter

| Field | Type | Notes |
|-------|------|-------|
| Id | UUID | PK |
| EpisodeId | UUID | FK |
| Title | string | |
| StartMs | long | Zero-based |
| EndMs | long? | Optional |
| ImageUrl | string? | |
| SortOrder | int | |

Emitted as:
- Podcast Index `podcast:chapters` JSON URL
- Podlove Simple Chapters
- WebVTT for web player

## IngestJob

| Field | Type | Notes |
|-------|------|-------|
| Id | UUID | PK |
| EpisodeId | UUID | FK |
| ProviderId | string | |
| State | enum | queued / running / succeeded / failed |
| CurrentStep | string | |
| ErrorMessage | string? | |
| Attempts | int | |
| CreatedAt | timestamp | |
| CompletedAt | timestamp? | |

## Domain invariants

1. **Episode.Guid never changes** after creation.
2. **Enclosure byte length and duration** must come from ffprobe, never hardcoded.
3. **PublishState = ready** requires at least one MediaAsset with PublicUrl.
4. **Re-transcode** creates new MediaAsset version; old URL should 301 redirect or remain until clients finish (configurable).
5. **pubDate** stored as UTC; formatted RFC 822 only at emit time.
6. **Feed must have OwnerEmail** for Apple Podcasts compatibility (can use placeholder for personal feeds).

## EpisodeIdentity vs MediaAsset versioning

```
Episode Guid: 550e8400-e29b-41d4-a716-446655440000  (never changes)

MediaAsset v1: .../episodes/550e8400/audio.mp3  (replaced)
MediaAsset v2: .../episodes/550e8400/v2/audio.mp3  (current enclosure)
```

Overcast tracks by GUID — stable GUID is more important than stable enclosure URL, but URL stability avoids re-downloads.

## Audiobook modeling options

| Model | Episodes | Best for |
|-------|----------|----------|
| One file = one episode | 1 per book | Simple; large downloads |
| One file = many episodes (chapters split) | N per book | Better resume granularity |
| One file + chapter markers | 1 per book + chapters | In-app navigation |

Recommend supporting all three via ingest workflow templates.

## DTO: FeedSnapshot (for emitters)

Immutable read model passed to `IFeedEmitter.RenderAsync()`:

```csharp
public record FeedSnapshot(
    FeedDto Feed,
    IReadOnlyList<EpisodeSnapshot> Episodes
);

public record EpisodeSnapshot(
    Guid Guid,
    string Title,
    string? Description,
    string? Summary,
    string EnclosureUrl,
    string MimeType,
    long ByteLength,
    long DurationMs,
    DateTimeOffset PublishDate,
    string? ImageUrl,
    bool Explicit,
    IReadOnlyList<ChapterDto>? Chapters
);
```

This decouples RSS generation from EF entities.
