# Slice 55 Todo: Automatic Maintenance Due Generation

- [x] Add maintenance due generation service.
- [x] Generate records from date, odometer, and engine-hour due markers.
- [x] Prevent duplicate scheduled records for the same plan and vehicle.
- [x] Respect current organization and vehicle-group scope.
- [x] Run due generation before maintenance record list and dashboard summary reads.
- [x] Add `POST /api/maintenance-records/generate-due`.
- [x] Add focused application and E2E tests.
- [x] Run final verification and commit.

## Verification

- [x] `dotnet build Fleety.slnx --no-restore`
- [x] `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --no-build --filter "FullyQualifiedName~Maintenance"`
- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-build --filter "FullyQualifiedName~MaintenanceRecordsEndpointTests"`
- [x] All non-E2E test projects pass individually.
- [x] E2E tests pass when split by namespace/test group.
- [ ] Full E2E project wrapper timed out once without output; split E2E verification passed all 159 E2E tests.
