# AGENTS.md

## Cursor Cloud specific instructions

FeedForge is a single-product .NET 8 solution (`FeedForge.sln`). Standard build/test/run commands live in `README.md` and `.github/workflows/ci.yml`; use those as the source of truth.

### Environment
- The .NET 8 SDK is installed at `~/.dotnet` (not a system package). Interactive login shells get it on `PATH` via `~/.bashrc`. In non-interactive contexts, invoke `~/.dotnet/dotnet` directly or add `~/.dotnet` to `PATH` first.
- The startup update script runs `dotnet restore FeedForge.sln`. No separate services, database, or migrations are needed to start.

### Running the app (dev)
- `dotnet run --project src/FeedForge.Api` serves everything on `http://localhost:5080`: REST API, admin UI (`/admin/`), Swagger (`/swagger`), RSS/JSON feeds, tus uploads, and the Hangfire dashboard (`/hangfire`).
- The API runs its own in-process Hangfire server and uses embedded SQLite (`feedforge.db`, auto-created) plus on-disk blob storage (`data/blobs`). So running just the API is enough to exercise the product end to end; the separate `FeedForge.Worker`, PostgreSQL, and `docker-compose` path are for production/scaling and are not required in dev.
- On first startup the logs show EF Core `dbug`-level "An error occurred using the connection to database 'main'" lines. These are benign: EF probes for the SQLite file, then creates and seeds it. The app is healthy once it logs `Now listening on: http://localhost:5080`.
- Auth is open in dev (`Auth:RequireApiKey` defaults to `false`). Seeded demo feed id `22222222-2222-2222-2222-222222222222` with token `demo-feed-token`; demo API key `ff_live_demo000000000000000000000001`.

### Media ingest
- `ffmpeg`/`ffprobe` are present (system packages) and are needed for transcoding/probing non-mp3 uploads and for the test suite's non-stubbed media paths.
- `yt-dlp` is NOT installed; install it only if testing YouTube/Vimeo ingest providers.

### Lint / test / build
- There is no dedicated linter; the compiler build is the closest gate (`TreatWarningsAsErrors` is `false`, style governed only by `.editorconfig`). `dotnet format FeedForge.sln --verify-no-changes` is available via the SDK if a format check is wanted.
- Tests: `dotnet test FeedForge.sln` (MSTest; uses SQLite + in-memory web host).
- Build: `dotnet build FeedForge.sln -c Release`.
