<!--
Sync Impact Report
==================
Version change: [TEMPLATE] → 1.0.0 (initial ratification)
Modified principles: n/a (first adoption; prior file was an unfilled template)
Added sections:
  - Core Principles I–VI (Module Boundaries via Composition Root; Tenant Isolation Is
    Non-Negotiable; Test Coverage Before Merge; Auth & Secret Handling; Runtime Theming &
    Pluggability Without Rebuilds; Dev/Prod Parity)
  - Technology & Architectural Constraints
  - Development Workflow & Quality Gates
  - Governance
Removed sections: none
Templates requiring updates:
  - .specify/templates/plan-template.md — ✅ no changes needed (Constitution Check gate reads
    this file at runtime, no principle names hardcoded there)
  - .specify/templates/spec-template.md — ✅ no changes needed
  - .specify/templates/tasks-template.md — ✅ no changes needed
  - .claude/commands/speckit-*.md — ✅ no changes needed (read constitution.md at runtime)
Follow-up TODOs: none — all placeholders resolved from CLAUDE.md / README.md, which are the
  repo's own authoritative record of these decisions.
-->

# White Label Constitution

## Core Principles

### I. Module Boundaries via Composition Root
`backend/src/Host` MUST remain the only place that enumerates feature modules, as one explicit
array in `Program.cs`. A new feature MUST ship as a self-contained class library under
`backend/src/Modules/<Name>` implementing `IWhiteLabelModule`, registered with exactly one array
entry plus one `ProjectReference`. Modules MUST NOT reference Host directly — Host depends on every
module, so the reverse would be circular; a module that needs to read `AppDbContext` MUST define
its own narrow interface (e.g. `ITenantRepository`) and let Host supply the implementation. A
module's routes MUST be wrapped in `.RequireModule("<Name>")` so per-tenant enablement is checked
per request, not at startup — every module's services and routes are wired unconditionally for
every tenant, since one process serves all tenants simultaneously.
**Rationale**: this is what lets the same deployed binary serve tenants with different enabled
feature sets without per-tenant builds, while keeping module code decoupled enough to add, remove,
or disable without touching unrelated modules.

### II. Tenant Isolation Is Non-Negotiable
Every tenant-scoped entity MUST implement `ITenantScoped` or inherit `TenantEntity`. No code path
may read or write tenant-scoped data through a mechanism that bypasses the EF Core global query
filter applied by `ApplyTenantModelBuilderExtensions.ApplyTenantQueryFilters` (e.g. raw SQL without
an explicit tenant predicate, or `IgnoreQueryFilters()` outside of migrations/admin tooling that is
itself reviewed for tenant safety). `TenantId` MUST be treated as immutable after creation —
`TenantSaveChangesInterceptor` rejecting a `TenantId` change on an existing entity is enforcing this,
not a bug to work around. Tenant resolution MUST follow the documented precedence: an authenticated
request's JWT `tenant_id` claim always wins; pre-auth endpoints resolve by subdomain in production,
or by `X-Tenant-Id` header / `?tenant=` query param only when `IsDevelopment()`.
**Rationale**: shared database, shared schema means cross-tenant data leakage is the single most
damaging class of bug this architecture can produce; isolation must be structural (enforced by the
model and the interceptor) rather than something every query author has to remember.

### III. Test Coverage Before Merge (NON-NEGOTIABLE)
Every backend change MUST pass `dotnet test` (unit tests, no Docker required) before merge. A
change touching tenant resolution, migrations, module wiring, or auth MUST also pass the
Testcontainers-backed integration suite (`dotnet test tests/WhiteLabel.Host.IntegrationTests`). A
change touching a user-facing flow MUST have Playwright E2E coverage added or updated under `e2e/`.
`dotnet format --verify-no-changes` and the frontend's `npm run lint` MUST pass — these are what CI
runs, so a PR that doesn't pass them locally will not pass in CI either. New backend or frontend
logic SHOULD be accompanied by unit tests in the same PR, not deferred.
**Rationale**: the three-tier test split (fast unit, Docker-backed integration, browser E2E) exists
so most of the suite stays fast; skipping the tier that matches a change's blast radius is how
tenant-isolation and auth regressions slip through unnoticed.

### IV. Auth & Secret Handling
The access token MUST be returned in the response body and held in memory only on the frontend —
it MUST NOT be written to `localStorage`, `sessionStorage`, or any cookie. The refresh token MUST
be stored server-side only in hashed form, delivered as an `httpOnly, Secure, SameSite=Strict`
cookie, and rotated on every use with reuse-detection (presenting an already-rotated token MUST
revoke the rest of that token's chain). JWT signing configuration MUST be bound lazily via
`IOptions<JwtOptions>`, never read eagerly from `IConfiguration` in `Program.cs` top-level
statements — eager reads run before `WebApplicationFactory` config overrides are merged, silently
breaking integration tests.
**Rationale**: these are the properties that make the token scheme resistant to XSS (no
client-readable access token) and replay (hashed, rotated, reuse-detected refresh token); relaxing
any one of them reopens a specific, known attack class.

### V. Runtime Theming & Pluggability Without Rebuilds
Per-tenant branding MUST be applied at runtime via CSS custom properties set on
`document.documentElement`, never via a per-tenant build-time Sass recompile. Per-tenant feature
enablement MUST be enforced on both sides: the backend via `.RequireModule` against the tenant's
`EnabledModules`, and the frontend via `canMatch: [featureEnabledGuard('ModuleName')]` on that
feature's lazy route, so a disabled feature's JS chunk is never downloaded. Adding a feature module
MUST NOT require a new per-tenant deployment or build artifact.
**Rationale**: the one-codebase-many-tenants model only holds if theming and feature toggles are
config read at request/runtime, not compile-time branches — otherwise "one deployment serving every
tenant" quietly becomes "one deployment per tenant."

### VI. Dev/Prod Parity
`Program.cs` MUST read configuration the same way regardless of environment (e.g.
`GetConnectionString("Default")`); only the underlying config *source* may differ between
environments (Compose env vars locally, Key Vault references in Azure). EF Core migrations MAY
auto-apply on startup only when `IsDevelopment()`; production MUST apply migrations as an explicit,
separate deploy step to avoid multiple scaled-out instances racing to migrate concurrently.
Endpoints intended for local/E2E convenience only (e.g. `POST /api/dev/tenants`) MUST be mapped
conditionally on `IsDevelopment()` and MUST NOT be reachable in any deployed environment.
**Rationale**: divergent code paths between dev and prod are how "works on my machine" bugs reach
production; the only safe place for environment-specific behavior is config sourcing and the few
explicitly-guarded exceptions called out above.

## Technology & Architectural Constraints

- Backend: .NET 10, ASP.NET Core minimal APIs, EF Core + Npgsql, PostgreSQL. One shared
  `AppDbContext` lives in Host (not SharedKernel) because only the composition root may know about
  every module's entity types.
- Frontend: Angular 22, standalone components only (no NgModules), Signal Forms for all forms,
  `resource`/`httpResource`/`rxResource` as the default for reactive server data — the only
  sanctioned exception is a one-shot bootstrap fetch that must block `provideAppInitializer` on a
  Promise (e.g. tenant-config init), which these primitives aren't built for.
- Unit tests: xUnit + Shouldly (backend), Vitest (frontend). E2E: Playwright. IaC: Bicep. CI/CD:
  GitHub Actions → Azure via OIDC.
- A new technology choice that duplicates something the stack already provides (a second state
  library, a second ORM, a second test runner) MUST be justified against the existing choice before
  it is adopted, not added alongside it by default.

## Development Workflow & Quality Gates

- PRs MUST pass CI (`dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`, frontend
  `npm run lint`, frontend `npm test`) before merge; integration and E2E suites run where the
  change's scope requires them per Principle III.
- A new feature module MUST follow the four-step checklist in `README.md` ("Adding a new feature
  module"): class library + `IWhiteLabelModule`, registration in Host's module array, frontend lazy
  route behind `featureEnabledGuard`, and an `EnabledModules` toggle — skipping a step is treated as
  an incomplete module, not an acceptable shortcut.
- Any deviation from Principles I–VI (an exception to tenant isolation, a module reaching into Host,
  a secret handled outside the documented auth flow) MUST be called out explicitly in the relevant
  plan's Complexity Tracking section with a stated reason and an evaluated simpler alternative.

## Governance

This constitution supersedes conflicting ad-hoc practice for this repository. `CLAUDE.md` remains
the condensed, durable record of *why* these architectural decisions were made; this document is
the normative, testable restatement of the rules that follow from them, used to gate specs and
plans produced by the Spec Kit workflow.

**Amendment procedure**: propose the change (principle wording, addition, or removal) with its
rationale; update this file via `/speckit-constitution`, which regenerates the Sync Impact Report
and bumps `CONSTITUTION_VERSION` per semantic versioning (MAJOR for a backward-incompatible
principle removal/redefinition, MINOR for a new principle or materially expanded guidance, PATCH
for wording/clarification only); update `LAST_AMENDED_DATE`.

**Compliance review**: every `/speckit-plan` run MUST re-check its design against this constitution
at the plan template's Constitution Check gate before proceeding to task breakdown; an unresolved
violation blocks progression unless justified per the Complexity Tracking rule above.

**Version**: 1.0.0 | **Ratified**: 2026-12-15 | **Last Amended**: 2026-12-15
