# Plugin System

The plugin architecture is the primary flexibility mechanism. New content sources, storage backends, and output formats ship without modifying core domain logic.

## Plugin categories

| Category | Interface | Examples |
|----------|-----------|----------|
| Source providers | `ISourceProvider` | upload, youtube, vimeo, http-url, rss-import |
| Blob storage | `IBlobStorage` | local, s3, r2, b2 |
| Transcode profiles | `ITranscodeProfile` | mp3-128, m4a-aac, copy |
| Feed emitters | `IFeedEmitter` | rss-itunes, json-feed, opml |
| Notifiers | `INotifier` | webhook, email, slack |

## ISourceProvider

```csharp
public interface ISourceProvider
{
  string ProviderId { get; }
  string DisplayName { get; }
  bool CanHandle(SourceDescriptor input);
  Task<SourceManifest> ResolveAsync(
    SourceDescriptor input,
    CancellationToken cancellationToken);
}

public record SourceDescriptor(
  string ProviderId,
  string? Url,
  string? UploadId,
  IReadOnlyDictionary<string, string>? Options
);

public record SourceManifest(
  string Title,
  string? Description,
  string? Author,
  Uri? ArtworkUrl,
  IReadOnlyList<SourceMediaCandidate> MediaCandidates,
  IReadOnlyDictionary<string, string> Metadata
);

public record SourceMediaCandidate(
  string Url,
  string? MimeType,
  long? ByteLength,
  long? DurationMs,
  bool RequiresDownload
);
```

### Built-in providers (planned)

| ProviderId | Input | Behavior |
|------------|-------|----------|
| `upload` | Multipart / tus upload id | Read from staging storage → probe |
| `http-url` | Direct media URL | HEAD request + optional mirror to own storage |
| `youtube` | youtube.com / youtu.be URL | yt-dlp metadata + audio extract |
| `vimeo` | vimeo.com URL | Same pattern as YouTube |
| `rss-import` | External RSS URL | Parse items; re-host or proxy enclosures |
| `audiobook-split` | Upload id + split config | ffmpeg silence detection or chapter file → N episodes |

### Provider registration

```csharp
services.AddSourceProviders(config =>
{
  config.Register<UploadProvider>();
  config.Register<HttpUrlProvider>();
  config.Register<YouTubeProvider>();
  // Per-workspace enable/disable via Policy
});
```

### Per-workspace provider policy

```json
{
  "allowedProviders": ["upload", "http-url", "youtube"],
  "youtube": { "maxDurationMinutes": 600 }
}
```

## IBlobStorage

```csharp
public interface IBlobStorage
{
  Task<StoredObject> PutAsync(
    Stream content,
    ObjectMetadata metadata,
    CancellationToken ct);

  Task<Stream> OpenReadAsync(string key, CancellationToken ct);

  Task<string> GetPublicUrlAsync(string key, TimeSpan? ttl = null);

  Task<bool> SupportsRangeRequestsAsync(string key);

  Task DeleteAsync(string key, CancellationToken ct);
}

public record ObjectMetadata(
  string ContentType,
  long ContentLength,
  string? CacheControl
);

public record StoredObject(
  string Key,
  string PublicUrl,
  long ByteLength,
  string Checksum
);
```

### Implementations

| Provider | Use case |
|----------|----------|
| `LocalBlobStorage` | Development |
| `S3BlobStorage` | Production (AWS, R2, B2, MinIO) |

### Requirements for Overcast

- HTTPS public URLs
- HTTP Range request support (seeking in long audiobooks)
- `Cache-Control: public, max-age=31536000` for immutable content-addressed keys

## ITranscodeProfile

```csharp
public interface ITranscodeProfile
{
  string ProfileId { get; }
  string OutputMimeType { get; }
  string OutputExtension { get; }
  Task TranscodeAsync(
    string inputPath,
    string outputPath,
    CancellationToken ct);
}
```

### Default profiles

| ProfileId | Output | ffmpeg args (conceptual) |
|-----------|--------|--------------------------|
| `copy` | Same as input | `-c copy` |
| `mp3-128` | audio/mpeg | `-c:a libmp3lame -b:a 128k` |
| `m4a-aac` | audio/mp4 | `-c:a aac -b:a 128k` |
| `mp4-h264` | video/mp4 | Video podcast (optional) |

Workspace policy selects default profile per feed.

## IFeedEmitter

```csharp
public interface IFeedEmitter
{
  string Format { get; }           // "rss-itunes"
  string ContentType { get; }      // "application/rss+xml"
  Task<string> RenderAsync(
    FeedSnapshot snapshot,
    EmitOptions options,
    CancellationToken ct);
}

public record EmitOptions(
  int? MaxEpisodes,
  bool IncludeChapters,
  string? BaseUrl
);
```

### Built-in emitters

| Format | Package |
|--------|---------|
| `rss-itunes` | zxcvPodcastRSS v2 |
| `json-feed` | FeedForge.Plugins.JsonFeed |
| `opml` | FeedForge.Plugins.Opml |

## INotifier (webhooks)

```csharp
public interface INotifier
{
  Task NotifyAsync(DomainEvent evt, CancellationToken ct);
}

// Events: episode.ready, episode.failed, feed.updated, ingest.started
```

## Plugin loading strategy

### Phase 1: In-process DI
All plugins registered in `Program.cs` / composition root.

### Phase 2: Assembly scanning
```csharp
services.Scan(scan => scan
  .FromAssemblyOf<YouTubeProvider>()
  .AddClasses(c => c.AssignableTo<ISourceProvider>())
  .AsImplementedInterfaces()
  .WithScopedLifetime());
```

### Phase 3: External plugins (optional)
- Plugins as separate DLLs in `./plugins/` folder
- Sandboxed gRPC sidecars for untrusted providers

Start with Phase 1; only advance when needed.

## Adding a new source (developer guide)

1. Create `FeedForge.Plugins.{Name}` project
2. Implement `ISourceProvider`
3. Add integration test with recorded HTTP fixtures (do not hit live APIs in CI)
4. Register in `FeedForge.Worker` DI
5. Add provider to workspace policy schema
6. Document in `docs/plugins/{name}.md`

## Copyright / legal note for rss-import

Re-syndicating third-party RSS may violate copyright or Terms of Service. Document as **personal use only**; provider should warn user and optionally require `mirrorToOwnStorage` acknowledgment.
