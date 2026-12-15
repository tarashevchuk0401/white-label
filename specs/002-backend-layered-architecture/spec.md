# Feature Specification: Backend Layered Architecture Migration

**Feature Branch**: `002-backend-layered-architecture`

**Created**: 2026-12-15

**Status**: Draft

**Input**: User description: "Migrate the backend to a layered Clean/Onion architecture per
module: ASP.NET Core MVC Controllers (presentation) calling dedicated Service classes (business
logic, e.g. IAuthService/AuthService) which use Repository interfaces (data access, e.g.
ITenantRepository/IRefreshTokenStore, already implemented in Host) over Entities (domain,
unchanged). Replace every minimal-API Map* endpoint registration with a Controller action — no
exceptions, including the dev-only POST /api/dev/tenants endpoint. Re-express the per-tenant
RequireModule gating as an MVC filter instead of the current minimal-API RouteGroupBuilder
endpoint filter. Also update CLAUDE.md, root README.md, and backend/README.md to describe the new
architecture instead of minimal APIs."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Business logic is testable and changeable without the web framework (Priority: P1)

A backend developer wants to change or test what an endpoint actually *does* — its business
rules — without needing to go through the HTTP pipeline to exercise that logic, and without HTTP
concerns (status codes, request parsing) tangled into the same method as the business rule itself.

**Why this priority**: This is the actual problem being solved. Everything else (uniform endpoint
style, updated docs) is in service of this; without it, the migration has no real payoff.

**Independent Test**: Pick any existing endpoint's business logic (e.g. login) and confirm it can
be exercised by an automated test that calls the business-logic layer directly, with no HTTP
request involved; confirm the corresponding presentation-layer action contains no business rule —
only request-to-call and result-to-response translation.

**Acceptance Scenarios**:

1. **Given** an endpoint's business logic has moved to a dedicated class behind an interface,
   **When** a developer writes a test for that logic, **Then** the test calls that class directly
   and needs no running web server or HTTP client.
2. **Given** a presentation-layer action for that endpoint, **When** a developer reads it, **Then**
   it does nothing but translate the incoming request into a call on the business-logic layer and
   translate the result back into a response — no business rule is decided there.

---

### User Story 2 - Every endpoint follows the same structure, with no exceptions (Priority: P2)

A developer reading or extending the backend wants exactly one pattern to learn for "how an
endpoint is built here" — including the local developer-tooling endpoint — so there's no second,
different style to remember or accidentally copy.

**Why this priority**: A consistent structure is what makes the migration actually reduce
cognitive load; a single carved-out exception (e.g. "except the dev endpoint") becomes the thing
every future contributor copies by accident. Depends on User Story 1's layers existing first.

**Independent Test**: Enumerate every HTTP endpoint the backend exposes, including the local
developer-tooling one; confirm each follows the identical presentation → business-logic →
data-access structure, with none left on the previous style.

**Acceptance Scenarios**:

1. **Given** the full list of endpoints the backend exposes, **When** a developer checks how each
   is implemented, **Then** every single one — including the local-development-only tenant-seeding
   endpoint — follows the same structure.
2. **Given** per-tenant module enablement existed before this migration, **When** a tenant that
   hasn't enabled a module requests one of its endpoints, **Then** the request is still rejected as
   not found, exactly as it was before — the enforcement mechanism may change internally, but the
   outward behavior MUST NOT.

---

### User Story 3 - Documentation describes the architecture that actually exists (Priority: P3)

A new contributor (or future-you) reading the project's architecture documentation wants it to
describe the real, current structure of the backend, not a superseded one, so they don't build
their mental model — or their next change — on something that's no longer true.

**Why this priority**: Lowest priority because the code being correct matters more than the
documentation being correct, but a migration that leaves the docs describing the old approach
actively misleads the next person to read them.

**Independent Test**: Read the project's architecture documentation and confirm every description
of how an endpoint is structured matches what User Story 1 and 2 actually produced — no mention of
the superseded endpoint style remains as the current guidance.

**Acceptance Scenarios**:

1. **Given** the migration is complete, **When** a developer reads the project's architecture
   documentation, **Then** it describes the current presentation/business-logic/data-access/domain
   structure, not the one it replaced.

---

### Edge Cases

- What happens to endpoints whose business logic is currently trivial (e.g. fetching tenant
  branding config)? They MUST still get the same structure as every other endpoint — "it's simple"
  is not an exception, per User Story 2.
- What happens to per-tenant module enablement enforcement once the underlying mechanism changes?
  Its observable behavior (a disabled module's endpoints respond as not found) MUST be identical to
  before; only the internal mechanism is allowed to change.
- What happens to the backend's existing automated tests? Every one of them MUST continue to pass
  after the migration — this is an internal restructuring, not a behavior change, and the tests are
  what prove that.
- What happens to the already-built local API documentation/exploration page? It MUST continue to
  work against the migrated endpoints without a developer needing to notice the migration happened.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every HTTP endpoint the backend exposes, including local-development-only tooling
  endpoints, MUST be implemented through a presentation-layer action — no endpoint may bypass this
  structure.
- **FR-002**: A presentation-layer action MUST contain no business logic. It MUST only translate an
  incoming request into a call on the business-logic layer and translate that call's result back
  into a response.
- **FR-003**: Each module's business logic MUST live behind an explicit interface, implemented by a
  dedicated business-logic class that is independently callable and testable without involving the
  HTTP pipeline.
- **FR-004**: Data access MUST remain behind repository interfaces owned by the module (or the
  shared kernel when used by more than one module), with concrete data-access implementations
  supplied by the composition root — continuing the pattern already used for tenant and
  refresh-token data access today.
- **FR-005**: Domain entities MUST remain free of framework-specific business logic, and MUST
  continue to carry tenant isolation exactly as they do today.
- **FR-006**: Per-tenant module enablement MUST continue to be enforced on every request with
  identical observable behavior (a disabled module's endpoints respond as not found), regardless of
  how the enforcement mechanism itself is implemented after the migration.
- **FR-007**: The migration MUST NOT change any endpoint's external contract: request/response
  shapes, status codes, and authentication/authorization behavior MUST be identical before and
  after.
- **FR-008**: The project's architecture documentation (the root architecture guide, the root
  project readme, and the backend-specific overview) MUST be updated to describe the new layered
  structure, with no remaining description of the superseded approach as current guidance.
- **FR-009**: The already-built local API documentation/exploration feature MUST continue to work,
  unchanged in behavior, against the migrated endpoints.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of the backend's HTTP endpoints follow the same layered structure; zero remain
  on the superseded style.
- **SC-002**: Every module's business logic can be exercised by at least one automated test that
  does not start an HTTP server or make an HTTP call.
- **SC-003**: 100% of the backend's existing automated tests continue to pass after the migration,
  with no observed behavior change in any of them.
- **SC-004**: A developer who has only read the updated documentation can correctly state where
  request handling, business logic, and data access each live, without reading source code to find
  out.

## Assumptions

- This is an internal restructuring, not a new user-facing capability — no end user or tenant
  observes any difference; "the user" in the scenarios above is the development team.
- The existing module/composition-root system (one explicit module array in the composition root,
  one project per module) is preserved as-is; only the internal structure *inside* each module
  changes, not how modules are discovered or wired together.
- Out of scope: no new feature module is added as part of this migration; the authentication token
  scheme, multi-tenancy resolution mechanism, and database schema are unchanged.
- The already-implemented local API documentation feature's underlying generator and UI are
  expected to keep working against the new endpoint style without modification, since both are
  designed to work with this kind of endpoint; if that assumption turns out to be wrong, it becomes
  a planning-time finding rather than a reason to change this requirement.
