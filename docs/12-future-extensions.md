# Future Extensions

Long-term flexibility hooks. None are required for MVP; document now to avoid painting into corners.

## New source providers

| Provider | Input | Notes |
|----------|-------|-------|
| `spotify` | Spotify URL | DRM — likely impossible; document as unsupported |
| `soundcloud` | Track URL | yt-dlp may support |
| `twitch` | VOD URL | yt-dlp support |
| `dropbox` | Share link | Download + mirror |
| `google-drive` | File link | Requires API or gdown |
| `apple-podcasts` | Show URL | Import only; cannot re-host DRM content |
| `kindle` | — | DRM blocked |
| `playlist` | YouTube playlist URL | Batch ingest N episodes |
| `watch-later` | Browser bookmark export | Automation via webhook |

## New output emitters

| Emitter | Format | Consumer |
|---------|--------|----------|
| `atom` | Atom 1.0 | Legacy readers |
| `podcast-index` | Podcast Index namespace extensions | Modern apps |
| `xspf` | Playlist | Desktop players |
| `m3u` | M3U8 playlist | VLC |
| `opml` | OPML 2.0 | Feed readers |

## Playback enhancements

| Feature | Mechanism |
|---------|-----------|
| Cross-device sync (non-Overcast) | Optional `playback_position` API + web player |
| Variable speed default per feed | `extensions.playback.defaultSpeed` |
| Sleep timer | Client-side only (Overcast has this) |
| Smart bookmarks | API endpoint `POST /episodes/{id}/bookmarks` |
| Lyrics/show notes sync | Timed JSON in extensions |

## Library management

| Feature | Description |
|---------|-------------|
| Full-text search | PostgreSQL `tsvector` on title/description |
| Tags / collections | Many-to-many tags across episodes |
| Series grouping | Feed hierarchy or `series` entity |
| Duplicate detection | Audio fingerprint (chromaprint) — heavy |
| Bulk import | ZIP of MP3s + CSV metadata |

## Automation integrations

| Integration | Trigger |
|-------------|---------|
| n8n / Zapier | Webhooks |
| IFTTT | RSS poll + webhook |
| Sonarr-style rules | Auto-ingest new videos from channel |
| Readwise / Omnivore | Article → TTS → episode (future) |

## AI-assisted features (optional, far future)

| Feature | Notes |
|---------|-------|
| Auto chapter titles | Whisper transcription + LLM |
| Auto show notes | From transcript |
| TTS for articles | edge-tts / OpenAI TTS → episode |

## Infrastructure extensions

| Extension | When |
|-----------|------|
| Read replicas | High RSS traffic |
| Multi-region storage | Global users |
| Kubernetes | Scale beyond 1 VPS |
| Edge workers for RSS | Sub-50ms feed globally |
| Separate CDN per feed | Enterprise |

## Mobile apps

| App | Recommendation |
|-----|----------------|
| iOS native | **Not recommended** — Overcast covers |
| Android | AntennaPod + private RSS |
| React Native admin | Only if web insufficient |

## Federation (far future)

- Share read-only feed tokens with friends
- ActivityPub for social podcasting — almost certainly out of scope

## Extension points summary

```
ISourceProvider     → new content sources
IBlobStorage        → new storage backends
ITranscodeProfile   → new audio/video formats
IFeedEmitter        → new syndication formats
INotifier           → new automation channels
IPolicyRule         → custom workspace rules (future)
```

When adding any extension:
1. New project `FeedForge.Plugins.{Name}`
2. Integration tests with fixtures
3. Document in `docs/plugins/{name}.md`
4. Register in worker DI
5. Add to workspace policy schema
