# RSS Distribution & Overcast Compatibility

## Goal

Generate RSS 2.0 feeds with iTunes namespace extensions that work in **Overcast**, **Apple Podcasts**, **Pocket Casts**, and other standard podcast clients.

## Critical rule

```xml
<enclosure url="https://YOUR-HOST/direct-file.mp3"
           type="audio/mpeg"
           length="12345678"/>
```

- `url` must be a **direct HTTPS media file**
- `length` must be **actual byte size**
- `type` must match real MIME type
- YouTube/Vimeo watch URLs **do not work** in enclosures

## Feed URL design

```
GET /api/v1/feeds/{feedId}/rss.xml?token={accessToken}
```

- Unlisted token prevents feed discovery
- No Apple Podcasts Connect submission required for personal use
- Overcast: Add URL manually → Podcasts → Add URL

## Required RSS structure

```xml
<?xml version="1.0" encoding="UTF-8"?>
<rss version="2.0"
     xmlns:itunes="http://www.itunes.com/dtds/podcast-1.0.dtd"
     xmlns:podcast="https://podcastindex.org/namespace/1.0">
  <channel>
    <title>...</title>
    <link>...</link>
    <language>en-us</language>
    <description>...</description>
    <itunes:author>...</itunes:author>
    <itunes:summary>...</itunes:summary>
    <itunes:image href="..."/>
    <itunes:explicit>no</itunes:explicit>
    <itunes:owner>
      <itunes:name>...</itunes:name>
      <itunes:email>...</itunes:email>
    </itunes:owner>
    <itunes:category text="Technology"/>
    <item>
      <title>...</title>
      <description>...</description>
      <link>...</link>
      <guid isPermaLink="false">550e8400-e29b-41d4-a716-446655440000</guid>
      <pubDate>Thu, 17 Jul 2026 05:00:00 +0000</pubDate>
      <enclosure url="https://..." type="audio/mpeg" length="12345678"/>
      <itunes:duration>32:14:07</itunes:duration>
      <itunes:explicit>no</itunes:explicit>
      <itunes:image href="..."/>
      <itunes:episodeType>full</itunes:episodeType>
    </item>
  </channel>
</rss>
```

## itunes:duration format

| Length | Format | Example |
|--------|--------|---------|
| Under 1 hour | `MM:SS` or `H:MM:SS` | `45:30` |
| Over 1 hour | `H:MM:SS` | `32:14:07` |

Convert from `DurationMs`:
```
hours = DurationMs / 3_600_000
minutes = (DurationMs % 3_600_000) / 60_000
seconds = (DurationMs % 60_000) / 1000
```

## pubDate format

RFC 822 / RFC 1123:
```
Thu, 17 Jul 2026 05:00:00 +0000
```

Use `DateTimeOffset.ToString("r")` in .NET — **not** `DateTime.Now.ToString()`.

## GUID rules

```xml
<guid isPermaLink="false">550e8400-e29b-41d4-a716-446655440000</guid>
```

- Generate UUID once at episode creation
- **Never change** on metadata update
- **Never** use random/empty GUID per feed generation (current library bug)

## Current library bugs to fix (zxcvPodcastRSS)

| Bug | Location | Fix |
|-----|----------|-----|
| Hardcoded `length="1024"` | PodcastFeed.cs:313 | Use `MediaAsset.ByteLength` |
| Hardcoded `type="audio/mpeg"` | PodcastFeed.cs:313 | Use `MediaAsset.MimeType` |
| GUID ignores `i.Guid` when set | PodcastFeed.cs:338-340 | Emit `i.Guid` with `isPermaLink="false"` |
| Empty GUID when unset | PodcastFeed.cs:344 | Generate UUID at episode creation, not emit time |
| `itunes:explicit` uses Author | PodcastFeed.cs:335 | Use explicit flag field |
| Malformed category XML | PodcastFeed.cs:304 | `<itunes:category text="{Feed.Category}"/>` |
| Episode Image not emitted | — | Add `<itunes:image href="..."/>` per item |
| No XML escaping | Throughout | Use `XmlWriter` |
| Default duration 10 min | PodcastFeed.cs:332 | Require duration from asset |
| `ResultCount` ignored | PodcastFeed.cs:284 | Implement `.Take(ResultCount)` |
| `Languague` typo | FeedModel.cs | Rename to `Language` (breaking; major version) |

## zxcvPodcastRSS v2 rewrite plan

1. Introduce `FeedSnapshot` / `EpisodeSnapshot` input DTOs
2. Replace string concat with `XmlWriter` into `StringWriter`
3. Add `XmlEscape` for all text nodes
4. Add `FormatDuration(long durationMs)` helper
5. Add `FormatPubDate(DateTimeOffset)` helper
6. Optional: `podcast:chapters` when chapters URL provided
7. Golden-file tests: compare against `tests/fixtures/expected-*.xml`
8. Validator test: parse output with `System.Xml.XmlDocument`

### Backward compatibility

Keep existing `PodcastFeed` class methods; internally map to snapshot and call new emitter. Mark broken behavior fixed in v2.0.0 changelog.

## Chapter support in RSS

### Podcast Index (recommended)

```xml
<podcast:chapters url="https://host/episodes/{id}/chapters.json"
                  type="application/json"/>
```

`chapters.json` format (Podcast Index spec):
```json
{
  "version": "1.2.0",
  "chapters": [
    { "startTime": 0, "title": "Introduction" },
    { "startTime": 325, "title": "Chapter 1" }
  ]
}
```

### Podlove Simple Chapters

Host `chapters.txt` or embed in RSS (less common for long lists).

## Caching

| Resource | Cache-Control |
|----------|---------------|
| Media files (immutable keys) | `public, max-age=31536000, immutable` |
| RSS feed | `public, max-age=60` + ETag |
| Chapter JSON | `public, max-age=3600` |

Invalidate RSS cache on `episode.ready` and `episode.deleted`.

## Audio format recommendations for Overcast

| Format | MIME | Notes |
|--------|------|-------|
| MP3 128kbps | audio/mpeg | Universal compatibility |
| M4A/AAC 128kbps | audio/mp4 | Better quality per bit; widely supported |
| Video MP4 | video/mp4 | Limited podcast client support; audio-first clients may ignore |

**Default:** MP3 128k for maximum compatibility.

## Validation checklist (before Overcast test)

- [ ] Feed validates as well-formed XML
- [ ] Every ready episode has enclosure with real length > 0
- [ ] Every episode has stable GUID
- [ ] Duration matches actual file (±2 seconds)
- [ ] pubDate is RFC 822
- [ ] Channel has itunes:owner with email
- [ ] Channel has itunes:image
- [ ] Media URL returns 200 with Content-Type matching enclosure type
- [ ] Media URL supports Range requests (test with `curl -H "Range: bytes=0-1023"`)

## Testing tools

- [Cast Feed Validator](https://castfeedvalidator.com/) (historical; still useful)
- [Podbase Podcast Validator](https://podba.se/validate/)
- Manual: Subscribe in Overcast → download → seek → verify position sync across devices

## JSON Feed (secondary output)

For web player / API consumers:

```json
{
  "version": "https://jsonfeed.org/version/1.1",
  "title": "My Audiobooks",
  "items": [{
    "id": "550e8400-...",
    "title": "...",
    "content_html": "...",
    "date_published": "2026-07-17T05:00:00Z",
    "attachments": [{
      "url": "https://.../audio.mp3",
      "mime_type": "audio/mpeg",
      "size_in_bytes": 12345678,
      "duration_in_seconds": 115747
    }]
  }]
}
```
