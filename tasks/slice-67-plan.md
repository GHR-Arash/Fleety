# Slice 67 Plan: Phase 6 Security and Authorization Review

## Objective

Close the compressed Phase 6 security review by checking high-risk release surfaces and adding focused tests for identified coverage gaps.

## Scope

- Review endpoint authentication posture for user APIs, exports, telemetry ingestion, operations metrics, health, and development endpoints.
- Review application-service authorization for organization admin actions and vehicle-group scoped reads.
- Review device credential and CSV export boundaries.
- Add focused tests for uncovered admin-sensitive service paths.
- Record findings, accepted alpha limitations, and follow-up deferrals in a review artifact.

## Verification

- `dotnet build Fleety.slnx --no-restore`
- `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --filter OrganizationUserServiceTests --no-build`
- `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --filter OrganizationSettingsServiceTests --no-build`
- `dotnet test Fleety.slnx --no-build`
