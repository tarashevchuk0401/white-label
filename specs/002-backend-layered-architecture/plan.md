# Implementation Plan: Backend Layered Architecture Migration

**Branch**: `002-backend-layered-architecture` | **Date**: 2026-12-15 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/002-backend-layered-architecture/spec.md`

## Summary

Replace every minimal-API endpoint in the backend (`IdentityModule`'s `/api/auth/*` +
`/api/tenant-config`, and Host's dev-only `/api/dev/tenants`) with ASP.NET Core MVC Controllers,
extracting the business logic currently inlined in `AuthEndpoints`'s static handlers into
dedicated service classes (`IAuthService`, `ITenantConfigService`) that controllers call and
nothing else touches. Repository interfaces stay exactly where they are today
(`ITenantRepository`, `IRefreshTokenStore`) — this migration only adds the missing Service layer
and swaps the presentation mechanism, it doesn't change the data-access pattern that already
exists. `RequireModule`'s per-tenant gating moves from a minimal-API `RouteGroupBuilder` endpoint
filter to an MVC action filter (`RequireModuleAttribute`). External contract (URLs, verbs,
payloads, status codes) stays identical, proven by the existing `WhiteLabel.Host.IntegrationTests`
suite passing unmodified.

## Technical Context

**Language/Version**: C# / .NET 10 (backend only — no frontend change; the frontend already calls
these same URLs and is unaffected by an internal restructuring, per FR-007)

**Primary Dependencies**: ASP.NET Core MVC (`Microsoft.AspNetCore.Mvc` — part of the
`Microsoft.AspNetCore.App` shared framework already referenced via `Microsoft.NET.Sdk.Web`, no new
NuGet package). `Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore.SwaggerUI` (already
present from `001-api-docs-explorer`) are expected to keep working against MVC controllers
unmodified — both read endpoint metadata via `ApiExplorer`, which supports controllers natively;
verified by extending the existing `OpenApiDocumentTests`, not just assumed.

**Storage**: Unchanged — PostgreSQL via the existing `AppDbContext`/EF Core, same entities. One
addition: `ITenantRepository` gains `AddAsync`/`SaveChangesAsync` so the dev-tooling controller's
service can persist a tenant through the same repository pattern instead of touching
`AppDbContext` directly (User Story 2's "no exceptions").

**Testing**: `dotnet test tests/WhiteLabel.Host.IntegrationTests` — the existing suite MUST pass
**unmodified** (FR-007, SC-003); it's the regression proof that external behavior didn't change.
`dotnet test tests/WhiteLabel.Modules.Identity.Tests` / `WhiteLabel.SharedKernel.Tests` — new fast
unit tests added here exercising `IAuthService`/`ITenantConfigService`/`RequireModuleAttribute`
directly, with no HTTP involved (SC-002). No new test project.

**Target Platform**: Same ASP.NET Core process (`backend/src/Host`), unchanged.

**Project Type**: Web service — backend-only internal restructuring, no new module, no frontend
change.

**Performance Goals**: N/A — internal restructuring, not a behavior or performance change.

**Constraints**: FR-007 (zero external-contract change) is the hard constraint every other
decision in this plan is shaped around. FR-001 ("no exceptions," including the dev-only endpoint)
forces the dev-tooling slice through the same four layers despite being test/local tooling, not a
product surface.

**Scale/Scope**: One existing module (`Identity`) + Host's own dev-tooling slice. Six endpoints
total: `POST /api/auth/register`, `/login`, `/refresh`, `/logout`, `GET /api/tenant-config`,
`POST /api/dev/tenants`. Plus doc updates: `CLAUDE.md`, root `README.md`, `backend/README.md`
(FR-008).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Checked against constitution **v2.0.0** (amended earlier this session specifically to make this
migration constitutional).

| Principle | Check | Result |
|---|---|---|
| I. Layered Architecture via Composition Root | This feature *is* the implementation of this principle. Controllers replace `Map*`; `IAuthService`/`ITenantConfigService` are the new Service layer; `ITenantRepository`/`IRefreshTokenStore` are the preserved Repository layer; entities unchanged. `RequireModule` becomes an MVC action filter. Host remains the sole module-enumerator; modules still don't reference Host. | PASS |
| II. Tenant Isolation Is Non-Negotiable | No entity or query-filter change. | PASS (N/A) |
| III. Test Coverage Before Merge | This is exactly a "module wiring" change — the Testcontainers integration suite MUST pass, per Principle III, and it's the acceptance bar for FR-007/SC-003. New unit tests added for the new service classes per Principle III's "new logic SHOULD be accompanied by unit tests." | PASS |
| IV. Auth & Secret Handling | Token lifetimes, hashing, httpOnly/Secure/Strict cookie, lazy `IOptions<JwtOptions>` binding all unchanged. Cookie read/write moves from the minimal-API handler to the Controller action (still the presentation layer, never the service) — the boundary this principle cares about (where tokens are minted/stored) doesn't move. | PASS |
| V. Runtime Theming & Pluggability Without Rebuilds | Its reference to the module-enablement mechanism already points at Principle I (updated in the same constitution amendment); frontend side is untouched. | PASS |
| VI. Dev/Prod Parity | The dev-only controller MUST be unreachable outside `IsDevelopment()` with identical (404) behavior — achieved via a conditional `IApplicationModelConvention` that removes it from the route table entirely when not in Development, the same class of mechanism (conditional mapping, not a runtime branch) as today's `if (IsDevelopment()) { app.MapDevEndpoints(); }`. | PASS |

No violations. **Complexity Tracking section is not needed.**

## Project Structure

### Documentation (this feature)

```text
specs/002-backend-layered-architecture/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md         # Phase 1 output
├── quickstart.md         # Phase 1 output
├── contracts/            # Phase 1 output
│   ├── http-endpoints.md
│   └── service-layer.md
└── tasks.md              # Phase 2 output (/speckit-tasks — not created by this command)
```

### Source Code (repository root)

```text
backend/
├── src/
│   ├── Host/
│   │   ├── Controllers/
│   │   │   └── DevTenantsController.cs          # new — replaces DevEndpoints.cs's minimal API
│   │   ├── Services/
│   │   │   ├── IDevTenantService.cs              # new
│   │   │   └── DevTenantService.cs               # new — calls ITenantRepository
│   │   ├── Mvc/
│   │   │   └── ExcludeOutsideDevelopmentConvention.cs  # new — IApplicationModelConvention
│   │   ├── Persistence/
│   │   │   └── EfTenantRepository.cs             # extended: AddAsync/SaveChangesAsync
│   │   ├── Program.cs                            # AddControllers()+AddApplicationPart per module, MapControllers(); DevEndpoints.cs removed
│   │   └── OpenApi/                              # unchanged (both transformers keep working against controllers)
│   ├── SharedKernel/
│   │   ├── Modules/
│   │   │   ├── IWhiteLabelModule.cs              # MapEndpoints removed — Name + RegisterServices only
│   │   │   └── RequireModuleAttribute.cs          # new — replaces ModuleEndpointExtensions.RequireModule
│   │   └── Multitenancy/
│   │       └── ITenantRepository.cs               # extended: AddAsync/SaveChangesAsync
│   └── Modules/
│       └── Identity/
│           ├── Controllers/
│           │   └── AuthController.cs              # new — replaces AuthEndpoints.cs's minimal-API mapping
│           ├── Services/
│           │   ├── IAuthService.cs / AuthService.cs                # new
│           │   └── ITenantConfigService.cs / TenantConfigService.cs # new
│           ├── IdentityModule.cs                  # RegisterServices only now
│           └── AuthEndpoints.cs                   # removed — logic moved into AuthController + the two services
├── tests/
│   ├── WhiteLabel.Modules.Identity.Tests/
│   │   └── AuthServiceTests.cs                    # new — exercises IAuthService directly, no HTTP (SC-002)
│   ├── WhiteLabel.SharedKernel.Tests/
│   │   └── RequireModuleAttributeTests.cs          # new — exercises the filter directly, no HTTP
│   └── WhiteLabel.Host.IntegrationTests/
│       ├── AuthEndpointsTests.cs                   # UNCHANGED — must keep passing verbatim
│       ├── OpenApiDocumentTests.cs                 # UNCHANGED — must keep passing verbatim
│       └── DevTenantsControllerTests.cs            # new — confirms 404 outside Development, same pattern as OpenApiDocumentTests
CLAUDE.md                                            # updated: architecture section describes the new layering
README.md                                            # updated: "Adding a new feature module" checklist
backend/README.md                                    # updated: module system + "Planning a change?" sections
```

**Structure Decision**: Stays within the existing modular-monolith layout — no new module, no new
project. The Service layer lives inside each module's own project (`Modules/Identity/Services/`)
or Host's own project (`Host/Services/` for the dev-tooling slice), matching where the entities
and repository interfaces for that slice already live. Controllers replace the file that used to
hold minimal-API mapping code, in the same project, same namespace area.

## Complexity Tracking

*No entries — Constitution Check reported no violations.*
