# Known Bugs and Gaps

## Critical — RSS generator (`PodcastFeed.cs`)

These block production use with Overcast/Apple Podcasts.

### BUG-001: Hardcoded enclosure length
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:313`
- **Code:** `length="1024"`
- **Impact:** Clients show wrong download size; some reject enclosures
- **Fix:** Use actual `ByteLength` from MediaAsset

### BUG-002: Hardcoded MIME type
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:313`
- **Code:** `type="audio/mpeg"`
- **Impact:** M4A/video enclosures mislabeled
- **Fix:** Dynamic `MimeType` field

### BUG-003: GUID logic inverted
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:338-345`
- **Behavior:** When `Guid` is set → emits hardcoded `hhttp://www.Behind7Proxies.com/2`; when unset → `new Guid()` (empty)
- **Impact:** Episode identity broken; Overcast re-downloads / loses history
- **Fix:** Always emit `Episode.Guid` with `isPermaLink="false"`

### BUG-004: itunes:explicit uses Author
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:335`
- **Impact:** Invalid explicit flag
- **Fix:** Add `Explicit` field to PodcastModel; emit `yes`/`no`/`clean`

### BUG-005: Malformed itunes:category
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:304`
- **Code:** `<itunes:category text="Category Name"/>${Feed.Category}</itunes:category>`
- **Impact:** Invalid XML
- **Fix:** `<itunes:category text="{Feed.Category}" />`

### BUG-006: Episode image not serialized
- **File:** `PodcastFeed.cs` GenerateFeed loop
- **Impact:** Per-episode artwork ignored despite `AddPodcast` setting `Image`
- **Fix:** Emit `<itunes:image href="..."/>`

### BUG-007: No XML escaping
- **File:** Entire `GenerateFeed()`
- **Impact:** Titles with `&`, `<`, `"` break feed
- **Fix:** XmlWriter

### BUG-008: Default duration 10 minutes
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:332`
- **Impact:** Audiobook feeds show wrong duration
- **Fix:** Require duration; no default in production

### BUG-009: pubDate not RFC 822
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:321`
- **Code:** `DateTime.Now` default ToString()
- **Fix:** `DateTimeOffset.UtcNow.ToString("r")`

### BUG-010: ResultCount parameter ignored
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:284`
- **Fix:** `Podcasts.Take(ResultCount)` or document removal

## Medium — API design issues

### BUG-011: RemovePodcast(int) off-by-one
- **File:** `zxcvPodcastRSS/PodcastFeed.cs:232`
- **Code:** `if (i < Podcasts.Count - 1)` — cannot remove last episode
- **Fix:** `if (i >= 0 && i < Podcasts.Count)`

### BUG-012: Link used as enclosure URL
- **Design:** `PodcastModel.Link` serves double duty as web link and media URL
- **Fix:** Separate `EnclosureUrl` and `EpisodeLink` in v2 model

### BUG-013: Languague typo
- **File:** `zxcvPodcastRSS/Models/FeedModel.cs:56`
- **Fix:** Rename to `Language` (breaking change → v2.0)

### BUG-014: Placeholder defaults
- **File:** `FeedModel.cs:12`, `PodcastFeed.cs:340`
- **Defaults:** `Behind7Proxies.com` URLs in image and guid
- **Fix:** Remove joke placeholders; require explicit values or sensible defaults

## Low — Code quality

### GAP-001: Dead model properties
- `PodcastModel`: AtomLink, Docs, Generator, Language, LastBuildDate — never used

### GAP-002: No PodcastModel.Explicit field
- Channel has Explicit; episode does not (but Author misused)

### GAP-003: No input validation
- AddPodcast accepts null/empty URLs silently

### GAP-004: Public fields vs properties
- `PodcastFeed.Feed` and `PodcastFeed.Podcasts` are public fields

## Test gaps

| Missing test | Priority |
|--------------|----------|
| RSS XML well-formedness | P0 |
| Enclosure attributes | P0 |
| GUID stability | P0 |
| XML escaping (special chars) | P0 |
| Duration formatting | P1 |
| pubDate format | P1 |
| RemovePodcast edge cases | P2 |

## Repository / infrastructure gaps

| Gap | Notes |
|-----|-------|
| No CI/CD | Add GitHub Actions |
| .NET 6 target | EOL; upgrade to net8.0 |
| No NuGet packaging | README promises package; csproj not configured |
| No Dockerfile | Needed for worker |
| No OpenAPI | N/A until API exists |
| No .editorconfig | Consistency |
| Demo email typo | `email@ryanmorris,ca` (comma instead of dot) |

## Security gaps (future platform)

| Gap | Mitigation phase |
|-----|------------------|
| No auth | Phase 4 |
| No rate limiting | Phase 2 |
| yt-dlp SSRF risk | Validate URLs in ingest |
| Unrestricted upload size | MAX_UPLOAD_BYTES |

## Documentation gaps (addressed by this planning dump)

- [x] Architecture documented → `docs/02-architecture.md`
- [x] API design documented → `docs/07-api-surface.md`
- [x] Roadmap documented → `docs/09-phased-roadmap.md`
- [ ] OpenAPI spec → Phase 4
- [ ] Overcast setup guide for end user → add to root README in Phase 1
