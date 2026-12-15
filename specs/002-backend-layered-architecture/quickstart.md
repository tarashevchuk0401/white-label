# Quickstart: Backend Layered Architecture Migration

Validates the migration end-to-end once implemented. This is a regression-proof exercise more
than a new-feature demo — the goal is confirming nothing observable changed.

## Prerequisites

- Docker running (for the Testcontainers-backed integration suite)
- `cd backend`

## Scenario 1 — Zero external behavior change (FR-007, SC-003)

```bash
dotnet test
```
Expected: **every** existing test passes, unmodified — `WhiteLabel.SharedKernel.Tests`,
`WhiteLabel.Modules.Identity.Tests`, and `WhiteLabel.Host.IntegrationTests` (including
`AuthEndpointsTests.cs` and `OpenApiDocumentTests.cs`, neither of which should have needed a
single line changed). A diff touching either of those two files is a signal this migration leaked
a behavior change, not just a structure change.

## Scenario 2 — Business logic testable without HTTP (User Story 1, SC-002)

```bash
dotnet test tests/WhiteLabel.Modules.Identity.Tests --filter "FullyQualifiedName~AuthServiceTests"
dotnet test tests/WhiteLabel.SharedKernel.Tests --filter "FullyQualifiedName~RequireModuleAttributeTests"
```
Expected: both pass, and neither test project references `WebApplicationFactory`, `HttpClient`,
or `HttpContext` anywhere in these new test files (contracts/service-layer.md's verification
rule).

## Scenario 3 — Every endpoint follows the same structure, no exceptions (User Story 2, SC-001)

```bash
grep -rl "MapPost\|MapGet" src/ --include="*.cs"
```
Expected: **no output** — no file in `src/` calls minimal-API `Map*` registration anymore,
including `DevTenantsController`'s slice (previously `DevEndpoints.cs`).

## Scenario 4 — Dev-only endpoint still unreachable outside Development (Edge case, Principle VI)

```bash
docker compose up -d --build api
curl -s -o /dev/null -w "%{http_code}\n" -X POST http://localhost:5080/api/dev/tenants -d '{}' -H 'Content-Type: application/json'
```
Expected: `201` (or a validation `400`) in dev as before. The automated equivalent —
`DevTenantsControllerTests.cs` booting a `Production`-environment factory and asserting `404` —
is the real proof; this manual step is a sanity check.

## Scenario 5 — Local API docs still work (FR-009)

1. Open `http://localhost:5080/swagger`.
2. Confirm the same six endpoints are listed with the same summaries as before the migration.
3. Confirm the `X-Tenant-Id` header field and the login body's pre-filled example (from
   `001-api-docs-explorer`) still appear on `POST /api/auth/login`.
4. Run the login → Authorize → logout round-trip from `001-api-docs-explorer`'s quickstart —
   confirm it still works, now against `AuthController` instead of `AuthEndpoints`.

## Scenario 6 — Documentation matches reality (User Story 3, SC-004)

Read `CLAUDE.md`'s architecture section, the root `README.md`'s module checklist, and
`backend/README.md`'s module-system section. Confirm each describes Controllers → Services →
Repositories → Entities and MVC-filter-based module gating — no remaining description of
minimal-API `Map*` registration or `RouteGroupBuilder`-based `RequireModule` as the current
approach.
