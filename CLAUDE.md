# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A white-label application starter: Angular 22 frontend + .NET 10 backend, structured so the same
codebase can be re-themed and re-extended per client from one multi-tenant deployment. See
`README.md` for the stack table and local dev quickstart. Full design rationale (why the modular
monolith looks the way it does, the tenant-isolation mechanism, the theming approach) lives in
`/Users/taras/.claude/plans/wondrous-singing-seahorse.md` if it's still present — this file is the
condensed, durable version of those decisions.

## Commands

**Backend** (`backend/`):
```bash
dotnet build                                          # whole solution
dotnet test                                           # all unit tests (fast, no Docker)
dotnet test tests/WhiteLabel.Host.IntegrationTests     # needs Docker (Testcontainers spins up real Postgres)
dotnet format --verify-no-changes                      # what CI runs; drop the flag to auto-fix
dotnet ef migrations add <Name> --project src/Host/WhiteLabel.Host.csproj --startup-project src/Host/WhiteLabel.Host.csproj
dotnet ef database update --project src/Host/WhiteLabel.Host.csproj --startup-project src/Host/WhiteLabel.Host.csproj
```
Run a single test: `dotnet test --filter "FullyQualifiedName~ClassName.MethodName"`.

**Frontend** (`frontend/`): `npm start` (dev server, proxies `/api` to `:5080`), `npm run build`,
`npm test` (Vitest — the CLI's default unit-test builder, nothing extra configured), `npm run lint`.

**E2E** (`e2e/`): `npm test` (Playwright; boots the Angular dev server itself — API + Postgres
must already be running via `docker compose up -d`). `npm run test:ui` for the interactive runner.

**Whole stack locally**: `docker compose up -d` (API + Postgres), then `cd frontend && npm start`.

## Architecture

See `backend/ARCHITECTURE.md` for the backend's layering and module structure explained via
NestJS equivalents, and for why it's a modular monolith rather than a literal Clean Architecture
per-layer project split.

### Backend: modular monolith, layered per module, one shared DbContext

`backend/src/Host` is the composition root — the **only** place that enumerates modules, as one
explicit array in `Program.cs` (`IWhiteLabelModule[] modules = [new IdentityModule()]`). Host also
registers MVC once (`AddControllers()`) and, in that same loop, adds each module's assembly as an
application part (`.AddApplicationPart(module.GetType().Assembly)`) so Host discovers that
module's controllers — `IWhiteLabelModule` itself only has `Name` and `RegisterServices`; there's
no per-module endpoint-mapping method, because controllers are discovered via attribute routing,
not manually mapped.

Each module is organized in four layers, each depending only inward: **Controllers**
(`[ApiController]` classes — ASP.NET Core minimal-API `Map*` registration is not used anywhere in
this backend, including dev-only tooling) → **Services** (a module's business logic lives behind
an interface, e.g. `IAuthService`/`AuthService` — a controller action does nothing but translate
the HTTP request into a service call and the result back into a response) → **Repositories**
(data access stays behind an interface the module defines) → **Entities** (the domain model,
framework-free). Every module's DI registrations and controllers are wired unconditionally at
startup (one process serves every tenant simultaneously, so there's no per-tenant decision to make
at that point); per-tenant enablement is enforced **per request** instead, via the
`[RequireModule("Name")]` action filter attribute (`WhiteLabel.SharedKernel.Modules.RequireModuleAttribute`)
applied to a module's controller, checked against the tenant's `EnabledModules` list.

`AppDbContext` (`backend/src/Host/Persistence/AppDbContext.cs`) is the one shared DbContext for the
whole app, deliberately living in **Host**, not SharedKernel — it needs to see every module's entity
types (`ApplicationUser` today), and only the composition root is allowed to know about every
module. Modules that need to query it do so via `ITenantRepository`/`IRefreshTokenStore`/
`IUserRepository`-style interfaces they define themselves, implemented in Host
(`EfTenantRepository`, `EfRefreshTokenStore`, `EfUserRepository`) — this is what keeps a module
from needing a direct reference to Host (which would be circular, since Host already references
every module). `dotnet ef migrations add`/`database update` use a separate
`AppDbContextFactory` (`IDesignTimeDbContextFactory<AppDbContext>`) with a placeholder connection
string, because the real one (`ConnectionStrings:Default`) is deliberately empty in
`appsettings.json` and only injected via env var at runtime — and building the `NpgsqlDataSource`
that backs the native `Role` enum mapping validates the connection string eagerly, which the
design-time tooling otherwise has none of.

A future feature module: new class library under `src/Modules/<Name>`, implementing
`IWhiteLabelModule`, with its own `Controllers/`/`Services/` following the layering above; entities
inherit `TenantEntity` (gets a `TenantId` column + automatic global query filter for free — see
below); add one line to Host's module array + one `ProjectReference`.

### Multi-tenancy

Shared database, shared schema. Every tenant-scoped entity implements `ITenantScoped`
(`Guid TenantId`) or inherits `TenantEntity`. `TenantModelBuilderExtensions.ApplyTenantQueryFilters`
reflects over the model and applies a global query filter to every such entity automatically —
`AppDbContext.OnModelCreating` just calls `modelBuilder.ApplyTenantQueryFilters(this)`, passing
`this` (not an injected service) so the filter binds to the live DbContext instance per EF Core's
documented pattern for context-instance-member query filters, not a value frozen from whichever
request happened to trigger model building first.

`TenantSaveChangesInterceptor` stamps `TenantId` onto newly-created entities and rejects changing it
on existing ones. It depends on `ITenantIdAccessor` (not the richer `ITenantContext`) specifically
because it's resolved from inside `AppDbContext`'s own `AddDbContext` factory callback — depending
on `ITenantContext` there (whose implementation resolves `ITenantRepository`, which resolves
`AppDbContext`) would mean constructing `AppDbContext` from inside its own construction. If you add
something to `ITenantContext` that needs a DB lookup, don't let the interceptor depend on it.

Tenant resolution (`TenantResolutionMiddleware` + `CurrentTenantService`): once authenticated, the
JWT's `tenant_id` claim always wins. Pre-auth (tenant-config, register, login, refresh), it's
subdomain in production, or the `X-Tenant-Id` header / `?tenant=` query param in `IsDevelopment()`
(real subdomains don't exist against `localhost`).

### Auth

Custom JWT over a plain `Users` table — **not** `UserManager`/`SignInManager`/`RoleManager` or
`IdentityDbContext`. `ApplicationUser` is a plain entity (`TenantId`, `Email`, `PasswordHash`,
`Role`, `AccessFailedCount`, `LockoutEnd`), mapped to a `Users` table (not `AspNetUsers`).
Password hashing reuses `Microsoft.AspNetCore.Identity.PasswordHasher<ApplicationUser>` directly
(the same hasher `UserManager` called internally) — only the generic multi-role/external-login/
claims/token-provider machinery around it was dropped, since this app never used any of that.
Failed-login lockout (5 attempts, 5-minute lockout — Identity's old defaults, now explicit
constants in `AuthService`) is reimplemented directly against `AccessFailedCount`/`LockoutEnd`.

Role is a single enum per user (`Role.Member`/`Role.Admin`, defined in
`Modules/Identity/Entities/Role.cs`), mapped to a **native Postgres enum type** (not a join
table) — there is no `RoleManager` and no `AspNetRoles`/`AspNetUserRoles` table. A small
`RoleNames` class provides compile-time-constant string mirrors purely for
`[Authorize(Roles = ...)]`, which can't accept an enum member directly; every other read/write
uses the `Role` enum. See `backend/ARCHITECTURE.md` for more on this split.

Email is matched **case-insensitively** for registration uniqueness and login — normalized to
lowercase once at write time and once at lookup time
(`WhiteLabel.SharedKernel.Text.IdentifierNormalization`), not via a database collation extension.
The same normalization applies to tenant slugs (`EfTenantRepository`).

Access token (15 min) returned in the response body, held **in memory only** on the frontend.
Refresh token (14 days) is opaque, stored **hashed**, set as an `httpOnly, Secure,
SameSite=Strict` cookie — rotated on every use with reuse-detection (presenting an
already-rotated token revokes the rest of that chain). See `infra/README.md` for why
`SameSite=Strict` requires the API and frontend to share a parent domain in production.

`IdentityModule.RegisterServices` does **not** read `IConfiguration` eagerly to build the JWT
signing key — it binds `JwtBearerOptions` lazily via `IOptions<JwtOptions>` instead. Reading it
eagerly broke `WebApplicationFactory`-based integration tests, because its config overrides aren't
merged into `IConfiguration` until `builder.Build()` runs, which is after any eager read in
`Program.cs`'s top-level statements. The same reasoning applies to `AppDbContext`'s Npgsql/`Role`
enum wiring in `Program.cs` — the connection string is read inside `AddDbContext`'s factory
callback, not at the top level.

### Frontend

Standalone components throughout; no NgModules. **Signal Forms** for all forms (`login-page`,
`register-page` under `core/auth/`) — the model is a signal, bound via `[formField]`.
**`resource`/`httpResource`/`rxResource`** is the default for reactive server data in components;
the one exception is `core/tenant/tenant-init.ts`'s one-shot tenant-config fetch, which blocks
`provideAppInitializer` on a Promise — a bootstrap concern that resource/httpResource aren't built
for.

Theming (`core/tenant/tenant-theme.service.ts`): applies branding via CSS custom properties set on
`document.documentElement` at runtime, not a build-time Sass recompile. Angular Material 3's system
tokens (`--mat-sys-primary` etc., see `styles.scss`) are themselves CSS custom properties, so the
same runtime override reaches Material components too — not a pixel-accurate tonal palette the way
`mat.theme()`'s Sass would produce, but no per-tenant rebuild required.

Pluggable modules on the frontend: lazy routes declared up front in `app.routes.ts` with
`canMatch: [featureEnabledGuard('ModuleName')]` (`core/routing/feature-enabled.guard.ts`) — a
disabled feature's JS chunk is never downloaded.

Session persistence: `core/auth/auth-session-init.ts` attempts a silent refresh on bootstrap using
whatever refresh-token cookie the browser already holds, so a page reload doesn't drop a valid
session (the access token itself only ever lives in memory).

### Local dev vs. production parity

`Program.cs` always reads `GetConnectionString("Default")` — same code path in dev and prod; only
the config *source* differs (Compose env vars locally, Key Vault references via App Service
settings in Azure). Migrations auto-apply in `IsDevelopment()` for convenience; production applies
them as an explicit `deploy.yml` step instead, specifically to avoid multiple scaled-out instances
racing to migrate.

`backend/src/Host/Controllers/DevTenantsController.cs` (`POST /api/dev/tenants`) is only ever
reachable when `IsDevelopment()` — a conditional `IApplicationModelConvention`
(`ExcludeOutsideDevelopmentConvention`) removes it from the route table entirely outside that, the
same class of mechanism as the dev-gated OpenAPI endpoints above, not a per-request runtime check.
It's how local manual testing and the e2e suite both seed a tenant through the API rather than
touching the database directly.
