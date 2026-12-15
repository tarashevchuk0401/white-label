# Backend overview

Read this for a map of how the pieces fit together before making changes. For the *why* behind
each decision (not just the *what*), see the root [`CLAUDE.md`](../CLAUDE.md) — this file is the
quick orientation; that one is the design rationale.

## Projects

```text
backend/
├── src/
│   ├── Host/                      # composition root — the only project every other project feeds into
│   │   ├── Program.cs              # DI registration, middleware pipeline, the module list, AddControllers()/MapControllers()
│   │   ├── Controllers/             # Host's own controllers — dev-only tooling (DevTenantsController), not a feature module
│   │   ├── Services/                 # business logic behind those controllers (IDevTenantService/DevTenantService)
│   │   ├── Mvc/                      # ExcludeOutsideDevelopmentConvention — keeps dev-only controllers unmapped outside IsDevelopment()
│   │   ├── Persistence/              # AppDbContext + the EF-backed implementations modules depend on
│   │   ├── OpenApi/                   # document/operation transformers for the dev-only API docs
│   │   └── Migrations/
│   ├── SharedKernel/                # cross-cutting contracts every module can depend on
│   │   ├── Entities/                  # Tenant
│   │   ├── Multitenancy/              # ITenantScoped, TenantEntity, query-filter plumbing, middleware
│   │   └── Modules/                   # IWhiteLabelModule, RequireModuleAttribute
│   └── Modules/
│       └── Identity/                # auth module: Controllers/ (AuthController), Services/ (IAuthService/AuthService, ITenantConfigService/TenantConfigService)
└── tests/
    ├── WhiteLabel.SharedKernel.Tests/        # fast, no Docker
    ├── WhiteLabel.Modules.Identity.Tests/    # fast, no Docker
    └── WhiteLabel.Host.IntegrationTests/     # Testcontainers Postgres + WebApplicationFactory
```

**Dependency direction**: `Host` → every module + `SharedKernel`. Modules → `SharedKernel` only,
never `Host` (that would be circular, since `Host` already depends on every module). If you find
yourself wanting a module to reference `Host`, the fix is almost always: define a narrow interface
in the module, implement it in `Host` (see `ITenantRepository`/`EfTenantRepository` below).

## The module system

A "module" is a feature slice (`IWhiteLabelModule`: `Name`, `RegisterServices` — that's the whole
interface; there's no endpoint-mapping method, see below). Today there's exactly one,
`IdentityModule`. Within a module, every endpoint follows the same four layers, each depending
only inward: **Controllers** (`[ApiController]` classes — no minimal-API `Map*` registration
anywhere in this backend, including dev-only tooling) → **Services** (business logic behind an
interface — a controller action does nothing but translate the HTTP request into a service call
and the result back into a response) → **Repositories** (data access behind an interface the
module defines) → **Entities** (the domain model).

Two things to know before adding a second module:

1. **Every module is wired for every tenant, unconditionally**, in `Program.cs`'s explicit array
   (`IWhiteLabelModule[] modules = [new IdentityModule()];`). Host also registers MVC once there
   and, in the same loop, adds each module's assembly as an application part
   (`.AddApplicationPart(module.GetType().Assembly)`), so Host discovers that module's controllers
   — the module itself never maps anything. One process serves all tenants, so there's no
   per-tenant branch at DI-composition time.
2. **Per-tenant enablement is a per-request check instead**: apply `[RequireModule("YourModuleName")]`
   to your controller (`SharedKernel/Modules/RequireModuleAttribute.cs`, an MVC action filter) — it
   404s unless the resolved tenant's `EnabledModules` list contains that name. `IdentityModule` is
   the one deliberate exception (never decorated with it — auth has to work before any
   tenant-specific module gating can even apply).

Adding a module: new class library under `src/Modules/<Name>`, implement `IWhiteLabelModule`, add
`Controllers/`/`Services/` following the layering above, entities inherit `TenantEntity`, add one
array entry + one `ProjectReference` in `Host`. See the root `README.md`'s "Adding a new feature
module" for the frontend half.

## Multi-tenancy: how a request gets scoped

Shared database, shared schema, one `TenantId` column per tenant-scoped table. The mechanism has
three independent layers — know which one you're touching:

1. **Resolution** (`SharedKernel/Multitenancy/TenantResolutionMiddleware.cs` +
   `CurrentTenantService.cs`): figures out *which* tenant a request belongs to.
   - Authenticated requests: the JWT's `tenant_id` claim always wins — never a header, never the
     subdomain, on purpose (spoofing risk otherwise).
   - Pre-auth requests (`register`, `login`, `tenant-config`): production resolves from the
     subdomain; `IsDevelopment()` additionally accepts an `X-Tenant-Id` header or `?tenant=` query
     param (slug or Guid) since real subdomains don't exist against `localhost`.
2. **Enforcement** (`ITenantScoped` / `TenantEntity` + `TenantModelBuilderExtensions`): any entity
   implementing `ITenantScoped` gets a global EF Core query filter
   (`e => e.TenantId == context.CurrentTenantId`) applied automatically in
   `AppDbContext.OnModelCreating` — reflection-driven, so a new module gets this for free just by
   inheriting `TenantEntity`. The filter binds to `AppDbContext` itself (`IHasCurrentTenant`), not
   to a captured service, so it re-evaluates per query rather than freezing whichever tenant
   happened to be active when the model was first built.
3. **Write-time safety** (`TenantSaveChangesInterceptor`): stamps `TenantId` onto new entities from
   the resolved tenant, and throws if code tries to change an existing entity's `TenantId`. It
   depends on the narrow `ITenantIdAccessor`, not the richer `ITenantContext` — `ITenantContext`'s
   implementation resolves `ITenantRepository`, which resolves `AppDbContext`, so using it here
   would mean constructing `AppDbContext` from inside its own construction.

`Tenant` itself (`SharedKernel/Entities/Tenant.cs`) does *not* implement `ITenantScoped` — it isn't
scoped to itself.

## Auth (`src/Modules/Identity`)

ASP.NET Core Identity + a custom JWT layer (`TokenService`, `JwtOptions`), fronted by
`AuthController` and backed by `IAuthService`/`AuthService` (business logic) and
`ITenantConfigService`/`TenantConfigService`.

- **Access token**: 15 min default (`JwtOptions.AccessTokenLifetimeMinutes`), returned in the
  response body only — never a cookie. Frontend keeps it in memory.
- **Refresh token**: 14 days default, opaque, stored **hashed** (`RefreshToken.TokenHash`), set as
  an `httpOnly, Secure, SameSite=Strict` cookie, rotated on every use with reuse-detection
  (presenting an already-rotated token revokes the rest of that chain — see `AuthService`'s
  `RefreshAsync`). Reading/writing that cookie stays in `AuthController` — `AuthService` only ever
  takes and returns plain values (raw tokens, timestamps), never `HttpContext`, which is what
  makes it callable from a unit test with no web host involved (`AuthServiceTests.cs`).
- **`JwtOptions` is bound lazily** via `IOptions<JwtOptions>`, not read eagerly from
  `IConfiguration` in `Program.cs`'s top-level statements — eager reads happen before
  `WebApplicationFactory`'s config overrides are merged in, which broke integration tests.
- **Why `AppDbContext.AddEntityFrameworkStores<AppDbContext>()` lives in `Program.cs`, not
  `IdentityModule`**: that call needs `AppDbContext`, which lives in `Host`; a module referencing
  `Host` back would be circular. It's the one deliberate exception to "modules self-register
  everything."
- **Emails are unique per-tenant, not globally** — `AppDbContext` relaxes Identity's default
  global unique index on `NormalizedUserName` and adds a composite `(TenantId, NormalizedUserName)`
  one instead, so two tenants can each have a `jane@example.com`.

## Persistence (`src/Host/Persistence`)

`AppDbContext` is the **one** shared `DbContext`, deliberately living in `Host` rather than
`SharedKernel` — it has to see every module's entity types (today: `ApplicationUser`,
`ApplicationRole`), and only the composition root is allowed to know about every module. Modules
that need DB access define their own interface (`ITenantRepository`, `IRefreshTokenStore` — both
declared in `SharedKernel`) and `Host` supplies the implementation (`EfTenantRepository`,
`EfRefreshTokenStore`). That's the pattern to follow for a new module's persistence needs too.

Migrations auto-apply on startup only in `IsDevelopment()`; production applies them as an explicit
`deploy.yml` step instead, to avoid multiple scaled-out instances racing to migrate concurrently.
`Program.cs` reads `GetConnectionString("Default")` identically in both cases — only the
configuration *source* differs (Compose env vars locally, Key Vault in Azure).

## API docs (`src/Host/OpenApi`)

Dev-only, gated the same way as everything else in `Program.cs`'s `IsDevelopment()` block:
`Microsoft.AspNetCore.OpenApi` generates `/openapi/v1.json` from the live controller action
definitions via `ApiExplorer` (no second spec to keep in sync); `Swashbuckle.AspNetCore.SwaggerUI` renders it at
`/swagger` (UI-only package — it has no generator of its own, so there's still exactly one source
of truth for the API shape).

Two transformers extend that generated document:

- `BearerSecuritySchemeTransformer` — advertises the app's JWT bearer scheme so Swagger UI shows
  an "Authorize" button; reads the actual registered authentication scheme rather than
  hand-maintaining a security definition that could drift from what's really enforced.
- `TenantHeaderParameterTransformer` — declares the dev-only `X-Tenant-Id` header as an explicit
  parameter on exactly the three pre-auth endpoints that read it (`register`, `login`,
  `tenant-config`), since it's read directly off the raw request by middleware rather than bound
  as a handler parameter, so nothing would otherwise tell Swagger UI it exists. Also pre-fills a
  known-working local dev tenant/credentials as the example values — cosmetic only; the referenced
  tenant/user have to actually be seeded locally (see root `README.md`) for them to log in.

## Tests

- `WhiteLabel.SharedKernel.Tests`, `WhiteLabel.Modules.Identity.Tests` — fast, no Docker, run them
  constantly while iterating (`dotnet test`).
- `WhiteLabel.Host.IntegrationTests` — boots the real `Host` against a disposable Testcontainers
  Postgres (`WhiteLabelApiFactory`), so Postgres-specific behavior (the global query filters, the
  `EnabledModules` column) is actually exercised. This is also the only tier that can exercise
  anything inside `Program.cs`'s `IsDevelopment()` block (migrations run there too), which is why
  `OpenApiDocumentTests.cs` lives here rather than in a faster-but-nonexistent unit-test project.

Match the tier to what you're changing: a change to tenant resolution, migrations, module wiring,
or auth needs the integration tier; most other changes don't.

## Planning a change? Start here

1. **New feature slice** → new module under `src/Modules/<Name>`. Don't add it to `Host` or an
   existing module unless it's genuinely cross-cutting.
2. **New tenant-owned data** → entity inherits `TenantEntity`; you get isolation for free. Don't
   hand-write a `TenantId` filter — if you're doing that, something's wrong upstream.
3. **New persistence need from inside a module** → define the interface in that module (or
   `SharedKernel` if multiple modules will want it), implement it in `Host`. Don't reach for
   `AppDbContext` directly from a module project — you can't; it's not referenceable without
   creating the circular dependency `Host` exists to avoid.
4. **Touching auth, tenant resolution, or migrations** → run the integration tests, not just the
   unit tests, before calling it done.
5. **New endpoint that should show up in the local API docs with a real description** → add
   `[EndpointSummary("...")]`/`[EndpointDescription("...")]` to the controller action (see any
   action in `AuthController` for the pattern); it'll appear in the generated document whether you
   annotate it or not, but undocumented endpoints are a worse `/swagger` page.
6. **New controller that needs the dev-only-header's tenant context, or any other pre-auth
   endpoint** → declare it explicitly via an `IOpenApiOperationTransformer` keyed off the action's
   route (see `TenantHeaderParameterTransformer`), the same way `AuthController`'s pre-auth actions
   do — don't assume Swagger UI will show a field for a header that's read off the raw request.
