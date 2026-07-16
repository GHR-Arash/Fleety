# Slice 02E Plan: Asset Registry UI Pages

## Overview

Add authenticated Blazor UI pages for the fleet asset registry so an administrator can manage vehicles, drivers, tracking devices, and assignments from the browser. This extends the existing `/vehicle-groups` page pattern and stays backend-service driven inside `Fleety.Web`.

## Scope

- Vehicle registry page.
- Driver registry page.
- Tracking device registry page.
- Assignment management page.
- Shared UI polish for dense registry workflows.
- Concise user manual and project context updates.

## Architecture Decisions

- Use Blazor interactive server pages with injected application services, matching `VehicleGroups.razor`.
- Keep UI routes simple: `/vehicles`, `/drivers`, `/devices`, and `/assignments`.
- Keep pages operational and dense, not marketing-style.
- Surface one-time device secrets only after create/rotate and avoid storing them in page state longer than needed.
- Keep assignment UI explicit: end active assignment before creating a replacement.
- Do not introduce a client-side API layer unless repeated page code becomes a real maintenance issue.

## Task List

### Phase 1: Shared UI Shell

- [x] Task 1: Add registry navigation and shared page styling.

### Phase 2: Asset Pages

- [x] Task 2: Add vehicle registry page.
- [x] Task 3: Add driver registry page.
- [x] Task 4: Add tracking device registry page.

### Checkpoint: Asset Pages

- [x] Authenticated user can list/create/update/archive vehicles.
- [x] Authenticated user can list/create/update/status/archive drivers.
- [x] Authenticated user can list/create/status/rotate tracking devices.
- [x] Targeted UI smoke checks pass.

### Phase 3: Assignment Page

- [x] Task 5: Add assignment management page.

### Checkpoint: Assignment UI

- [x] User can assign/end driver assignments.
- [x] User can assign/end device assignments.
- [x] Conflict/error states are visible and actionable.

### Phase 4: Verification and Documentation

- [x] Task 6: Add UI smoke/E2E coverage.
- [ ] Task 7: Manual browser verification.
- [x] Task 8: Update user manual, context, and task tracking.

### Checkpoint: Slice 02E Complete

- [ ] Fleet registry UI works locally.
- [x] User manual is current.
- [x] Next target is administrative audit logging.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Blazor page size grows quickly | Medium | Keep one page per workflow and extract only obvious repeated display helpers. |
| Device secret exposure in UI | High | Show plaintext secret only from create/rotate response and clearly avoid listing hashes/secrets. |
| Assignment UX ambiguity | Medium | Require explicit end before replacement and show current active assignment clearly. |
| Manual UI testing fragility | Medium | Add route/auth smoke tests and keep manual verification concise. |

## Open Questions

- Should assignment management live on one `/assignments` page or be embedded into vehicle/driver/device pages later?
- Should vehicle/driver/device pages support search/filter in this slice or defer until live tracking/search work?

## Recommendation

- Start with one `/assignments` page.
- Add simple in-page filtering only if the page becomes hard to use during manual verification.
