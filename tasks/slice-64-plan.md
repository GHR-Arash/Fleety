# Slice 64 Plan: Capture MVP-Load Probe Evidence

## Objective

Run the repo-managed browser latency probe against the local Development app and capture evidence for the Phase 6 1,000-visible-vehicle requirement.

## Scope

- Install locked Node probe dependencies locally.
- Start PostgreSQL and apply current EF migrations.
- Start the Development web app on `http://127.0.0.1:5128`.
- Run a small probe smoke first to verify the harness and runtime path.
- Run `npm run probe:live-latency:mvp-load`.
- Record summarized evidence in this slice artifact and project context.

## Verification

- `npm ci`
- `docker compose up -d postgres`
- `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- Development app responds on `/health/live`.
- `npm run probe:live-latency -- --vehicles=3 --samples-per-vehicle=1 --concurrency=2 --timeout-ms=60000`
- `npm run probe:live-latency:mvp-load`
