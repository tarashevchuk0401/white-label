---
description: "Task list for Backend Layered Architecture Migration"
---

# Tasks: Backend Layered Architecture Migration

**Input**: Design documents from `/specs/002-backend-layered-architecture/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/http-endpoints.md,
contracts/service-layer.md, quickstart.md

**Tests**: Included — Constitution Principle III (NON-NEGOTIABLE) requires test coverage matching
this change's blast radius (module wiring), and the plan's whole regression proof (FR-007/SC-003)
rests on the existing integration tests passing unmodified plus new unit tests being added.

**Organization**: Tasks are grouped by user story (spec.md). Unlike `001-api-docs-explorer`, the
three stories here are **not** mutually independent — User Story 1 and 2 both need the MVC
pipeline wired first, so there is a real Foundational phase this time.

## Format: `[ID] [P?] [Story] Description`

## Path Conventions

Backend-only feature. All paths are relative to the repository root.

---

## Phase 1: Setup

**Purpose**: Change the module/repository contracts every later task builds on.

- [X] T001 [P] Remove `MapEndpoints(IEndpointRouteBuilder)` from `IWhiteLabelModule` in
      `backend/src/SharedKernel/Modules/IWhiteLabelModule.cs`, leaving `Name` and
      `RegisterServices` (data-model.md "Changed: Module contract").
- [X] T002 [P] Create `RequireModuleAttribute` (`Attribute, IAsyncActionFilter`) in
      `backend/src/SharedKernel/Modules/RequireModuleAttribute.cs` per research.md §3; delete
      `backend/src/SharedKernel/Modules/ModuleEndpointExtensions.cs`.
- [X] T003 [P] Add `AddAsync(Tenant, CancellationToken)` and `SaveChangesAsync(CancellationToken)`
      to `ITenantRepository` in `backend/src/SharedKernel/Multitenancy/ITenantRepository.cs`
      (data-model.md "Changed: Repository contracts").
- [X] T004 Implement the two new `ITenantRepository` members in
      `backend/src/Host/Persistence/EfTenantRepository.cs`. Depends on T003.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Wire the MVC pipeline itself. **No controller can be mapped until this is done.**

- [X] T005 In `backend/src/Host/Program.cs`, replace the plain module `RegisterServices` loop with
      one that also builds MVC: capture `AddControllers()`'s `IMvcBuilder`, and inside the same
      `foreach (var module in modules)` loop call `.AddApplicationPart(module.GetType().Assembly)`
      (research.md §1). Depends on T001.
- [X] T006 In the same file, replace the post-`app.Build()` loop
      `foreach (var module in modules) { module.MapEndpoints(app); }` with a single
      `app.MapControllers();` call. Depends on T005 (same file, sequential).
- [X] T007 [P] Create `ExcludeOutsideDevelopmentConvention` (`IApplicationModelConvention`) in
      `backend/src/Host/Mvc/ExcludeOutsideDevelopmentConvention.cs` per research.md §4 — removes a
      named controller `Type` from `ApplicationModel.Controllers` when applied.
- [X] T008 In `backend/src/Host/Program.cs`, inside the `AddControllers(options => ...)` call from
      T005, conditionally add `new ExcludeOutsideDevelopmentConvention(typeof(DevTenantsController))`
      to `options.Conventions` only when `!builder.Environment.IsDevelopment()` (research.md §4).
      Depends on T005, T007 (same file as T005/T006 — sequential).

**Checkpoint**: MVC pipeline is wired. No controllers exist yet — the app has no working
`/api/auth/*` or `/api/dev/tenants` routes until the user story phases below add them back.

---

## Phase 3: User Story 1 - Business logic is testable without the web framework (Priority: P1) 🎯 MVP

**Goal**: `IAuthService`/`ITenantConfigService` hold the business logic that today lives inside
`AuthEndpoints`'s static handlers; `AuthController` is a thin translator; `AuthEndpoints.cs` is
gone.

**Independent Test**: Call `IAuthService`/`ITenantConfigService` directly from a unit test with no
`HttpContext`/`WebApplicationFactory`; confirm `AuthController`'s actions contain no business
logic; confirm the existing `AuthEndpointsTests.cs` HTTP-contract tests pass with zero
modification.

### Tests for User Story 1

> Write first; expected not to compile until the Implementation tasks below exist.

- [X] T009 [P] [US1] Write `backend/tests/WhiteLabel.Modules.Identity.Tests/AuthServiceTests.cs`:
      unit tests for `IAuthService.RegisterAsync/LoginAsync/RefreshAsync/LogoutAsync` (tenant
      unresolved, successful register, invalid credentials, refresh rotation, reuse-detection
      revokes the chain, logout revokes an active token) using fakes/mocks for
      `UserManager`/`SignInManager`/`ITokenService`/`IRefreshTokenStore`/`ITenantContext` — no
      `HttpContext`, no `WebApplicationFactory` anywhere in this file
      (contracts/service-layer.md's verification rule).

### Implementation for User Story 1

- [X] T010 [P] [US1] Create `IAuthService` in
      `backend/src/Modules/Identity/Services/IAuthService.cs` per data-model.md's method table —
      methods take/return plain values only, never `HttpContext`/cookies (research.md §2).
- [X] T011 [US1] Implement `AuthService` in
      `backend/src/Modules/Identity/Services/AuthService.cs`, moving the business logic out of
      `AuthEndpoints.RegisterAsync/LoginAsync/RefreshAsync/LogoutAsync` verbatim (same
      `UserManager`/`SignInManager`/`ITokenService`/`IRefreshTokenStore`/`ITenantContext` calls),
      returning raw tokens/expirations instead of `IResult`/setting cookies. Depends on T010.
- [X] T012 [P] [US1] Create `ITenantConfigService` in
      `backend/src/Modules/Identity/Services/ITenantConfigService.cs` per data-model.md.
- [X] T013 [US1] Implement `TenantConfigService` in
      `backend/src/Modules/Identity/Services/TenantConfigService.cs`, moving
      `AuthEndpoints.GetTenantConfigAsync`'s logic. Depends on T012.
- [X] T014 [US1] Create `AuthController` (`[ApiController]`) in
      `backend/src/Modules/Identity/Controllers/AuthController.cs` with actions for
      `POST /api/auth/register`, `/login`, `/refresh` (reads the `refresh_token` cookie, calls
      `IAuthService.RefreshAsync`, writes the new cookie), `POST /api/auth/logout`
      (`[Authorize]`, reads the cookie, calls `LogoutAsync`, always clears the cookie), and
      `GET /api/tenant-config` (calls `ITenantConfigService`) — identical routes, verbs, and
      status codes to contracts/http-endpoints.md's table; cookie read/write stays in this
      controller (research.md §2). Depends on T011, T013.
- [X] T015 [US1] Register `IAuthService`/`ITenantConfigService` in
      `IdentityModule.RegisterServices` (`backend/src/Modules/Identity/IdentityModule.cs`); remove
      `MapEndpoints` from that class; delete `backend/src/Modules/Identity/AuthEndpoints.cs`.
      Depends on T014.
- [X] T016 [US1] Run
      `dotnet test tests/WhiteLabel.Host.IntegrationTests --filter "FullyQualifiedName~AuthEndpointsTests"`
      and confirm it passes with **zero modification** to that test file (FR-007/SC-003). Depends
      on T015.
- [X] T017 [US1] Run `AuthServiceTests.cs` (T009) and confirm it passes (SC-002). Depends on T009,
      T011, T013.

**Checkpoint**: Auth business logic is testable without HTTP; existing HTTP-contract tests still
pass unmodified.

---

## Phase 4: User Story 2 - Every endpoint follows the same structure, no exceptions (Priority: P2)

**Goal**: The dev-only tenant-seeding endpoint follows the identical four-layer structure as
`/api/auth/*` — no carve-out. The module-gating filter is proven behaviorally equivalent to the
retired minimal-API version.

**Independent Test**: Confirm `POST /api/dev/tenants` is a controller action backed by a service,
not inline minimal-API logic; confirm it's still unreachable (404) outside `IsDevelopment()`;
confirm `RequireModuleAttribute` 404s exactly when the retired filter would have; confirm no file
under `backend/src/` calls minimal-API `Map*` registration anymore.

### Tests for User Story 2

> Write first; `DevTenantsControllerTests.cs` is expected not to compile until T022 exists.
> `RequireModuleAttributeTests.cs` only needs T002 (Setup), already done.

- [X] T018 [P] [US2] Write
      `backend/tests/WhiteLabel.SharedKernel.Tests/RequireModuleAttributeTests.cs`: exercise
      `RequireModuleAttribute.OnActionExecutionAsync` directly against a fake
      `ActionExecutingContext`/`ITenantContext` for the three rows in
      contracts/http-endpoints.md's "Behavioral contract: module gating" table (enabled → proceeds,
      disabled → 404, unresolved tenant → 404). No HTTP involved.
- [X] T019 [P] [US2] Write
      `backend/tests/WhiteLabel.Host.IntegrationTests/DevTenantsControllerTests.cs`: boot
      `WhiteLabelApiFactory` normally and confirm `POST /api/dev/tenants` still returns 201 with
      the same response shape as before; boot a `Production`-environment factory (same pattern as
      `OpenApiDocumentTests`) and confirm it returns 404 (quickstart.md Scenario 4).

### Implementation for User Story 2

- [X] T020 [P] [US2] Create `IDevTenantService` in
      `backend/src/Host/Services/IDevTenantService.cs` per data-model.md.
- [X] T021 [US2] Implement `DevTenantService` in `backend/src/Host/Services/DevTenantService.cs`,
      moving `DevEndpoints.MapDevEndpoints`'s handler body to call
      `ITenantRepository.AddAsync`/`SaveChangesAsync` (T003/T004) instead of `AppDbContext`
      directly. Depends on T020, T004.
- [X] T022 [US2] Create `DevTenantsController` (`[ApiController]`, `[AllowAnonymous]`) in
      `backend/src/Host/Controllers/DevTenantsController.cs` with a `POST /api/dev/tenants` action,
      identical request/response shape to contracts/http-endpoints.md's table. Depends on T021.
- [X] T023 [US2] Delete `backend/src/Host/DevEndpoints.cs` and its `app.MapDevEndpoints();` call in
      `backend/src/Host/Program.cs` — the `IsDevelopment()` block keeps only the migration call;
      gating now comes from T008's conditional convention. Depends on T022, T008, T006.
- [X] T024 [US2] Run `RequireModuleAttributeTests.cs` (T018) and confirm it passes. Depends on
      T018 (T002 already satisfies the implementation dependency).
- [X] T025 [US2] Run `DevTenantsControllerTests.cs` (T019) and confirm it passes, including the
      `Production`-environment 404 case. Depends on T019, T023.
- [X] T026 [US2] Run `grep -rl "MapPost\|MapGet" backend/src/ --include="*.cs"` and confirm **zero**
      output (quickstart.md Scenario 3, SC-001). Depends on T015, T023.

**Checkpoint**: Every endpoint, including dev tooling, follows the same structure; module gating
is proven equivalent; no minimal-API registration remains anywhere in `backend/src/`.

---

## Phase 5: User Story 3 - Documentation describes the architecture that exists (Priority: P3)

**Goal**: `CLAUDE.md`, root `README.md`, and `backend/README.md` describe Controllers → Services
→ Repositories → Entities and the `RequireModuleAttribute` filter — not the superseded approach.

**Independent Test**: Read each of the three documents and confirm no remaining description of
minimal-API `Map*` registration or `RouteGroupBuilder`-based `RequireModule` as the current
approach.

### Implementation for User Story 3

- [X] T027 [P] [US3] Update `CLAUDE.md`'s "Backend: modular monolith" architecture section:
      describe the Controller/Service/Repository/Entity layering per module, replace the
      `.RequireModule("Name")`/`RouteGroupBuilder` description with `[RequireModule("Name")]`,
      and update `IWhiteLabelModule`'s described contract (no more `MapEndpoints`).
- [X] T028 [P] [US3] Update root `README.md`'s "Adding a new feature module" checklist: a module
      now adds a Controller (not a wrapped minimal-API route group) using the
      `[RequireModule("Name")]` attribute.
- [X] T029 [P] [US3] Update `backend/README.md`'s module-system section and "Planning a change?"
      checklist (written during `001-api-docs-explorer`, before this migration) to match the new
      layering throughout.

**Checkpoint**: All three user stories complete; documentation matches the real architecture.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T030 [P] Run `dotnet format --verify-no-changes` from `backend/`.
- [X] T031 Run the full `dotnet test` suite (all four test projects) and confirm 100% pass.
      Depends on T016, T017, T024, T025, T026.
- [X] T032 Run `OpenApiDocumentTests.cs` specifically and confirm every existing assertion (six
      endpoints' summaries, the `bearerAuth` security scheme, `/swagger` reachability, the
      `Production`-environment 404 case) still passes **unmodified** against the new controllers
      (FR-009, research.md §6). Depends on T031.
- [X] T033 With `docker compose up -d --build api` running, execute `quickstart.md` Scenarios 1–6
      by hand, including the login → Authorize → logout round-trip through Swagger UI against
      `AuthController`. Depends on T031.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on T001 (Setup) — **BLOCKS** Phase 3 and Phase 4.
- **User Story 1 (Phase 3)**: Depends on Foundational. Independent of US2's files.
- **User Story 2 (Phase 4)**: Depends on Foundational and on T003/T004 (Setup). T026's grep check
  also depends on US1's T015 having removed `AuthEndpoints.cs`'s `Map*` calls.
- **User Story 3 (Phase 5)**: Independent of US1/US2's code — but describing an architecture that
  doesn't exist yet is pointless, so do it last in practice even though nothing blocks it formally.
- **Polish (Phase 6)**: After whichever stories you've implemented; T031–T033 need US1 and US2
  both done to be meaningful.

### Within Phase 2 (Foundational)

T001 → T005 → T006 → (T007 parallel to T005/T006) → T008

### Within Phase 3 (US1)

T009 (parallel to T010) → T010 → T011; T012 (parallel to T010/T011) → T013; T014 (needs T011 +
T013) → T015 → T016; T017 needs T009 + T011 + T013.

### Within Phase 4 (US2)

T018 (parallel, only needs T002) ; T019 (parallel) → T020 → T021 → T022 → T023 → T024/T025/T026.

### Parallel Opportunities

- T001, T002, T003 (Setup, different files).
- T007 alongside T005/T006 (different file).
- T009, T010, T012 at the start of US1 (different files, no interdependency yet).
- T018, T019 at the start of US2 (different files).
- T027, T028, T029 (US3, three different files, fully independent of each other).
- T030 alongside T031–T033 (independent of test execution).

---

## Implementation Strategy

### MVP First

1. Phase 1 (Setup) → Phase 2 (Foundational) → Phase 3 (US1). Stop and validate via US1's
   Independent Test. This alone proves the core payoff (testable business logic) on the highest-
   traffic endpoints (auth).

### Incremental Delivery

1. Setup + Foundational → MVC pipeline ready, nothing mapped yet.
2. Add US1 → auth endpoints migrated, regression-proven.
3. Add US2 → dev endpoint migrated too, no exceptions left, filter proven equivalent.
4. Add US3 → docs catch up.
5. Phase 6 polish once all three are in.
