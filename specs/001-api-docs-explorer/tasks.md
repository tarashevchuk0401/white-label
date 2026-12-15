---
description: "Task list for Interactive API Documentation Explorer"
---

# Tasks: Interactive API Documentation Explorer

**Input**: Design documents from `/specs/001-api-docs-explorer/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/endpoint-annotations.md, quickstart.md

**Tests**: Included — the Constitution Check in `plan.md` commits to a test verifying the
generated OpenAPI document (Principle III), so this isn't optional scope for this feature.

**Organization**: Tasks are grouped by user story (spec.md). All three stories are independent of
each other — none blocks another — so there is no separate Foundational phase; Setup only covers
the one shared dependency addition.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an incomplete task)
- **[Story]**: US1 / US2 / US3, per spec.md's priorities (P1/P2/P3)

## Path Conventions

Backend-only feature. All paths are relative to the repository root, under `backend/`.

---

## Phase 1: Setup

**Purpose**: Add the one new shared dependency this feature needs.

- [X] T001 [P] Add `Scalar.AspNetCore` `PackageReference` (pin the latest stable version compatible
      with `net10.0`) to `backend/src/Host/WhiteLabel.Host.csproj` — see research.md §1 for why
      Scalar and not Swashbuckle/NSwag.

---

## Phase 2: User Story 1 - Browse and try out any endpoint from the browser (Priority: P1) 🎯 MVP

**Goal**: A developer can open one page locally, see every current endpoint with its method,
parameters, and schemas, and execute a real request — including an authenticated one — against a
running instance.

**Independent Test**: With the backend running locally, open `http://localhost:5080/scalar/v1`,
confirm every current endpoint is listed, execute `GET /api/tenant-config` and see a real
response, then log in, paste the returned access token into the page's Authorize field, and
execute `POST /api/auth/logout` successfully.

### Implementation for User Story 1

- [X] T002 [P] [US1] Create `BearerSecuritySchemeTransformer` (implements
      `IOpenApiDocumentTransformer`) in `backend/src/Host/OpenApi/BearerSecuritySchemeTransformer.cs`,
      adding an `http`/`bearer` security scheme named `bearerAuth` to `components.securitySchemes`
      plus a document-level `security` requirement referencing it — see research.md §2 and
      data-model.md's "BearerSecuritySchemeTransformer" section for the exact shape.
- [X] T003 [US1] In `backend/src/Host/Program.cs`, register the transformer:
      `builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());`
      replacing the existing bare `builder.Services.AddOpenApi();` call. Depends on T001 (package)
      and T002 (type must exist).
- [X] T004 [US1] In `backend/src/Host/Program.cs`, add `app.MapScalarApiReference();`
      immediately after the existing `app.MapOpenApi();` call, inside the existing
      `if (app.Environment.IsDevelopment())` block — same gate as `MapOpenApi()`/
      `MapDevEndpoints()`, no new gating mechanism (research.md §4, FR-007). Depends on T001;
      same file as T003 so do after it, not in parallel.
- [X] T005 [US1] Create `backend/tests/WhiteLabel.Host.IntegrationTests/OpenApiDocumentTests.cs`
      using the existing `WhiteLabelApiFactory`: assert `GET /openapi/v1.json` returns 200 and its
      body's `components.securitySchemes` contains a `bearerAuth` entry; assert
      `GET /scalar/v1` returns 200. Depends on T002–T004 (nothing to assert on before then).
- [X] T006 [US1] In the same file, add a test that boots `WhiteLabelApiFactory` with
      `ASPNETCORE_ENVIRONMENT=Production` and asserts both `GET /openapi/v1.json` and
      `GET /scalar/v1` return 404 (quickstart.md Scenario 5, FR-007). Same file as T005, so
      sequential with it, not parallel.

**Checkpoint**: User Story 1 is fully functional and independently testable — the page lists
every endpoint, supports try-it-out including bearer auth, and stays unreachable outside
`IsDevelopment()`.

---

## Phase 3: User Story 2 - Endpoint descriptions stay accurate as the API changes (Priority: P2)

**Goal**: Every existing endpoint shows a real, human-readable summary on the documentation page
instead of a bare route, and any newly added endpoint shows up automatically with no extra
documentation step required just to appear.

**Independent Test**: Open any existing endpoint on the documentation page (or inspect
`/openapi/v1.json` directly) and confirm it has a non-empty `summary`; add a temporary endpoint
locally, restart, and confirm it appears on the page before any `.WithSummary()` is added to it.

### Implementation for User Story 2

Per the per-endpoint table in `contracts/endpoint-annotations.md`:

- [X] T007 [US2] Add `.WithSummary(...)` and `.WithDescription(...)` to the `/api/auth/register`
      `MapPost` call in `backend/src/Modules/Identity/IdentityModule.cs`.
- [X] T008 [US2] Add `.WithSummary(...)` and `.WithDescription(...)` to the `/api/auth/login`
      `MapPost` call in `backend/src/Modules/Identity/IdentityModule.cs`. Same file as T007 — do
      sequentially.
- [X] T009 [US2] Add `.WithSummary(...)` and `.WithDescription(...)` to the `/api/auth/refresh`
      `MapPost` call in `backend/src/Modules/Identity/IdentityModule.cs`. Same file — sequential.
- [X] T010 [US2] Add `.WithSummary(...)` and `.WithDescription(...)` to the `/api/auth/logout`
      `MapPost` call in `backend/src/Modules/Identity/IdentityModule.cs` (already
      `.RequireAuthorization()` — annotation only adds text, the security requirement already
      comes from T002/T003). Same file — sequential.
- [X] T011 [US2] Add `.WithSummary(...)` and `.WithDescription(...)` to the `/api/tenant-config`
      `MapGet` call in `backend/src/Modules/Identity/IdentityModule.cs`. Same file — sequential.
- [X] T012 [P] [US2] Add `.WithSummary(...)` and `.WithDescription(...)` to the
      `/api/dev/tenants` `MapPost` call in `backend/src/Host/DevEndpoints.cs` — different file
      from T007–T011, can run in parallel with them.
- [X] T013 [US2] Extend `backend/tests/WhiteLabel.Host.IntegrationTests/OpenApiDocumentTests.cs`
      (from T005) with an assertion that all six operations' `summary` fields are non-empty.
      Depends on T007–T012.

**Checkpoint**: User Stories 1 AND 2 both work independently — the page is now useful, not just
present.

---

## Phase 4: User Story 3 - A new contributor can find the documentation page unassisted (Priority: P3)

**Goal**: The README tells a new contributor the documentation page exists and how to reach it.

**Independent Test**: Starting from a clean checkout, follow only `README.md`'s local development
steps and confirm they lead to the documentation page loading in a browser.

### Implementation for User Story 3

- [X] T014 [US3] Add a line to `README.md`'s "Local development" section stating the
      documentation page's URL (`http://localhost:5080/scalar/v1`), next to the existing
      `POST /api/dev/tenants` seeding snippet (FR-008).

**Checkpoint**: All three user stories are independently functional.

---

## Phase 5: Polish & Cross-Cutting Concerns

- [X] T015 [P] Run `dotnet format --verify-no-changes` from `backend/` to confirm the new/changed
      files match CI's formatting gate.
- [X] T016 With `docker compose up -d` running, execute `quickstart.md` Scenarios 1–6 by hand
      end-to-end and confirm each one's expected outcome.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **User Story 1 (Phase 2)**: Depends on Setup (T001) for the Scalar package. No dependency on
  US2 or US3.
- **User Story 2 (Phase 3)**: Independent of US1 — annotations can be added and verified via
  `/openapi/v1.json` directly even before Scalar is wired up. Its test task (T013) extends the
  file T005 created, so in practice do Phase 2 first to avoid a merge conflict on that test file,
  but there is no *functional* dependency.
- **User Story 3 (Phase 4)**: Fully independent — a README edit with no code dependency.
- **Polish (Phase 5)**: After whichever stories you've implemented.

### Within Phase 2 (US1)

T001 → T002 (parallel to T001) → T003 → T004 → T005 → T006

### Within Phase 3 (US2)

T007 → T008 → T009 → T010 → T011 (sequential, same file); T012 parallel to all of them; T013
after T007–T012.

### Parallel Opportunities

- T001 and T002 (different files).
- T012 alongside T007–T011 (different file).
- T015 alongside any remaining implementation task (independent of feature code).

---

## Implementation Strategy

### MVP First

1. Phase 1 (Setup) → Phase 2 (US1). Stop and validate via the Independent Test above. This alone
   delivers a working, triable documentation page.

### Incremental Delivery

1. Setup + US1 → demo-able MVP.
2. Add US2 → endpoints read well, not just present.
3. Add US3 → new contributors find it without help.
4. Phase 5 polish once the stories you want are in.

---

## Addendum: UI swap, Scalar → Swagger UI

After T001–T016 above were completed and verified (Scalar.AspNetCore), the user asked for the
classic Swagger UI look instead, since it's more familiar. Completed as a follow-up rather than
rewriting the historical tasks above, which describe what was actually implemented at the time:

- [X] T017 [P] Removed `Scalar.AspNetCore` `PackageReference`; added
      `Swashbuckle.AspNetCore.SwaggerUI` (UI-only package, no generator of its own — still exactly
      one OpenAPI generator in the app) to `backend/src/Host/WhiteLabel.Host.csproj`.
- [X] T018 In `backend/src/Host/Program.cs`, replaced `app.MapScalarApiReference();` with
      `app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "WhiteLabel.Host v1"));`,
      same `IsDevelopment()` gate, same `/openapi/v1.json` source document. Page moved from
      `/scalar/v1` to `/swagger` (redirects to `/swagger/index.html`).
- [X] T019 Updated `backend/tests/WhiteLabel.Host.IntegrationTests/OpenApiDocumentTests.cs`:
      replaced `/scalar/v1` assertions with `/swagger/index.html` (200 in Development, 404
      outside it). All 9 tests re-verified passing.
- [X] T020 Updated `README.md` and this feature's design docs (`research.md`, `plan.md`,
      `data-model.md`, `quickstart.md`) to reference Swagger UI / `/swagger` instead of
      Scalar / `/scalar/v1`, so they stay truthful to what's actually implemented.

Re-verified live via `docker compose up -d --build api`: `/swagger/index.html` returns the real
Swagger UI (`<title>Swagger UI</title>`), `/scalar/v1` now 404s, and the full
register → login → logout round-trip (including the Authorize token) still works exactly as
before.
