# FeedForge — Planning Documentation

This directory contains the full architecture, review, and implementation plan for evolving **zxcvPodcastRSS** into **FeedForge**: a modern, high-flexibility platform for personal/private podcast feeds (audiobooks, uploaded media, YouTube/video ingest) consumable in Overcast, Apple Podcasts, and similar clients.

## How to resume work

1. **Start here:** [00-index.md](./00-index.md) — document map and quick context
2. **Cursor agent plan:** [../.cursor/plans/feedforge-master.plan.md](../.cursor/plans/feedforge-master.plan.md) — phased todos for Cursor Cloud Agents
3. **Cursor rules:** [../.cursor/rules/feedforge.mdc](../.cursor/rules/feedforge.mdc) — project context injected into agent sessions

## Document map

| Doc | Purpose |
|-----|---------|
| [00-index.md](./00-index.md) | Master index, glossary, resume checklist |
| [01-codebase-review.md](./01-codebase-review.md) | Current repo audit (what exists vs what was assumed) |
| [02-architecture.md](./02-architecture.md) | System architecture, principles, bounded contexts |
| [03-domain-model.md](./03-domain-model.md) | Entities, invariants, JSONB extensions |
| [04-plugin-system.md](./04-plugin-system.md) | Source, storage, and output plugin interfaces |
| [05-ingest-workflow.md](./05-ingest-workflow.md) | DAG pipeline, jobs, idempotency, failure handling |
| [06-rss-distribution.md](./06-rss-distribution.md) | RSS/iTunes spec, Overcast requirements, library fixes |
| [07-api-surface.md](./07-api-surface.md) | REST API, webhooks, auth |
| [08-deployment.md](./08-deployment.md) | Docker, infra, scaling |
| [09-phased-roadmap.md](./09-phased-roadmap.md) | Implementation phases with acceptance criteria |
| [10-known-bugs-and-gaps.md](./10-known-bugs-and-gaps.md) | Current library bugs + repo gaps |
| [11-risks-and-decisions.md](./11-risks-and-decisions.md) | ADRs, tradeoffs, open questions |
| [12-future-extensions.md](./12-future-extensions.md) | Long-term flexibility hooks |
| [13-observations-and-missed-items.md](./13-observations-and-missed-items.md) | Post-dump review — additional knowledge |

## Origin

- **Repository:** [hackmods/zxcvPodcastRSS](https://github.com/hackmods/zxcvPodcastRSS)
- **License:** Apache 2.0
- **Planning date:** 2026-07-17
- **User goal:** Upload long-form audiobooks; ingest YouTube/video sources; serve valid RSS for Overcast/iPhone playback with dynamic control (speed, sync, resume) without managing playback from the phone directly.

## Product name

Working title: **FeedForge** (feed generation + media forging pipeline). The existing library name **zxcvPodcastRSS** remains as the RSS emitter package inside the monorepo.

- [14-cdn-and-production.md](./14-cdn-and-production.md) — CDN / R2 / production
