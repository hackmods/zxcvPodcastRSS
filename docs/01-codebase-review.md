# Codebase Review — Current State (2026-07-17)

## What this repository actually is

| Aspect | Reality |
|--------|---------|
| Type | .NET 6 class library + console demo + MSTest project |
| Web application | **None** |
| Database | **None** (in-memory POCOs only) |
| File upload | **None** |
| Audio hosting | **None** (URL strings only) |
| Player | **None** |
| YouTube integration | **None** |
| CI/CD | **None** |
| NuGet package | Mentioned in README, **never published** |
| Deployment config | **None** |

The user referred to an "old site"; the repo is the **RSS generator library** that would have powered such a site, not the site itself.

## Project structure (as-is)

```
/workspace/
├── zxcvPodcastRSS.sln
├── README.md
├── LICENSE (Apache 2.0)
├── zxcvPodcastRSS/
│   ├── PodcastFeed.cs          # Core API + GenerateFeed()
│   ├── Models/
│   │   ├── FeedModel.cs
│   │   └── PodcastModel.cs
│   └── zxcvPodcastRSS.csproj   # net6.0
├── zxcvPodcastRSSDemo/
│   └── Program.cs              # Prints RSS to stdout
└── zxcvPodcastRSSTest/
    └── PodcastFeedTest.cs      # 3 basic tests
```

## PodcastFeed API surface

### Constructors
- `PodcastFeed()` — empty feed
- `PodcastFeed(FeedModel)` — with feed metadata
- `PodcastFeed(List<PodcastModel>)` — episodes only
- `PodcastFeed(FeedModel?, PodcastModel)` — single episode
- `PodcastFeed(FeedModel?, List<PodcastModel>?)` — full

### Configuration methods
- `SetFeedDetails(title, link, summary, description)`
- `SetFeedOwner(ownerName, ownerEmail)`

### Episode methods
- `AddPodcast(PodcastModel)`
- `AddPodcast(title, podcastUrl, imageUrl)` — overload chain
- `AddPodcast(title, summary, podcastUrl, imageUrl, description)`
- `UpdatePodcasts(list)`
- `RemovePodcast(int index)` — **bug: cannot remove last item**
- `RemovePodcast(PodcastModel)`
- `RemovePodcast(string title)`

### Output
- `GenerateFeed()` → all episodes
- `GenerateFeed(int resultCount)` → **resultCount ignored**

## FeedModel properties

| Property | Default | Notes |
|----------|---------|-------|
| Title, Link, Subtitle, Author | null | Channel metadata |
| Summary, Description | null | Channel text |
| OwnerName, OwnerEmail | null | iTunes owner |
| Category | null | Broken in RSS output |
| Explicit | `"no"` | Works at channel level |
| ImageURL | `http://www.Behind7Proxies.com/podcast-icon.jpg` | Placeholder |
| Languague | `"en-us"` | **Typo** (should be Language) |

## PodcastModel properties

| Property | Used in RSS? | Notes |
|----------|--------------|-------|
| Title | Yes | |
| Link | Yes | Used as both `<link>` and `<enclosure url>` |
| Summary | Yes | `itunes:summary` |
| Description | Yes | |
| Author | Yes | Also wrongly used for `itunes:explicit` |
| PublishDate | Partial | Falls back to `DateTime.Now` (not RFC 822) |
| Duration | Partial | Falls back to `00:10:00` |
| Guid | **Broken** | Ignored when set; empty GUID when unset |
| Image | **No** | Set by AddPodcast but never serialized |
| AtomLink, Docs, Generator, Language, LastBuildDate | **No** | Dead properties |

## Demo application behavior

`zxcvPodcastRSSDemo/Program.cs`:
1. Creates `PodcastFeed`
2. Sets owner and feed details (note: typo in email `email@ryanmorris,ca`)
3. Adds sample episodes with placeholder URLs
4. Prints generated XML to console

No file write, no HTTP server, no validation.

## Test coverage

`zxcvPodcastRSSTest/PodcastFeedTest.cs` — 3 tests:
1. Version equals `"1.0"`
2. Version does not equal `"0.6"`
3. `SetFeedDetails` sets title on Feed model

**Missing tests:**
- RSS XML structure validation
- Enclosure attributes
- GUID stability
- XML escaping
- iTunes namespace correctness
- Golden-file snapshot tests

## Dependencies

- Library: zero NuGet dependencies
- Tests: MSTest only
- Target: `net6.0` (.NET 6 is EOL — upgrade to net8.0 recommended)

## Gap vs user goals

| User goal | Current capability |
|-----------|-------------------|
| Upload audiobooks | Not possible — URL only |
| Long-form duration | Manual string or wrong 10-min default |
| Dynamic player | No player exists |
| YouTube in RSS | No integration; would not work with watch URLs anyway |
| Overcast on iPhone | Theoretically if fed correct XML + hosted MP3 — current XML has blocking bugs |

## What to preserve

- `PodcastFeed` fluent API pattern (`SetFeedDetails`, `AddPodcast` overloads)
- `FeedModel` / `PodcastModel` as starting DTOs (extend, don't discard)
- Apache 2.0 license continuity
- Demo project as regression harness until API exists

## What to replace/rewrite

- `GenerateFeed()` string concatenation → `XmlWriter` / `XDocument`
- GUID, explicit, enclosure, category logic
- Add `MimeType`, `EnclosureLength`, `EnclosureUrl` separation from `Link`
