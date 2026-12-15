# Phase 0 Research: Backend Layered Architecture Migration

## 1. Controller discovery without a per-module `MapEndpoints` call

**Decision**: `IWhiteLabelModule` drops `MapEndpoints(IEndpointRouteBuilder)` entirely. In
`Program.cs`, the same `foreach (var module in modules)` loop that calls `RegisterServices` also
registers that module's assembly as an MVC "Application Part":
```csharp
var mvcBuilder = builder.Services.AddControllers();
foreach (var module in modules)
{
    module.RegisterServices(builder.Services, builder.Configuration);
    mvcBuilder.AddApplicationPart(module.GetType().Assembly);
}
```
A single `app.MapControllers();` after `app.Build()` replaces the old
`foreach (var module in modules) { module.MapEndpoints(app); }` loop. Host's own controllers
(`DevTenantsController`) need no `AddApplicationPart` call — MVC auto-discovers controllers in the
entry assembly.

**Rationale**: Controllers are discovered via attribute routing, not manually mapped — a per-module
`MapEndpoints` method has nothing left to do once there's no `RouteGroupBuilder` to configure.
`AddApplicationPart(module.GetType().Assembly)` is the standard way to tell ASP.NET Core MVC "scan
this other project's assembly for controllers too," since Identity's controllers live in a
separate class library from Host. This also *shrinks* `IWhiteLabelModule`'s contract rather than
growing it, keeping Principle I's module system as simple as it can be.

**Alternatives considered**: Keep `MapEndpoints` but repurpose it to take an `IMvcBuilder` and
call `AddApplicationPart` itself — rejected as needless indirection; Host already has the
module's `Type` (hence its `Assembly`) without the module needing to do anything.

## 2. Where cookie handling lives (the HttpContext boundary)

**Decision**: `IAuthService`'s methods take and return plain values (raw token strings,
expiration timestamps) — never `HttpContext`, never `CookieOptions`. `AuthController`'s actions
read the incoming `refresh_token` cookie before calling the service, and write the
`Set-Cookie`/clear-cookie response after calling it.

**Rationale**: Reading/writing an HTTP cookie is a presentation-layer concern (it's literally an
HTTP request/response header), not a business rule. Keeping `IAuthService` framework-agnostic is
what makes it callable from a plain unit test with no `HttpContext` at all (SC-002) — the business
rule being tested is "does a reused, already-rotated refresh token revoke the chain," not "does a
cookie get written," and those two concerns shouldn't be entangled in one method the way they are
in today's `AuthEndpoints.RefreshAsync`.

**Alternatives considered**: Pass `HttpContext` into the service (as today's minimal-API handlers
do) — rejected, since that's exactly the coupling this migration exists to remove per FR-002/FR-003.

## 3. Re-expressing `RequireModule` as an MVC mechanism

**Decision**: `RequireModuleAttribute : Attribute, IAsyncActionFilter`, taking the module name in
its constructor, applied directly on a module's controller(s) (e.g. a future module would write
`[RequireModule("Billing")]` on its controller class). Inside `OnActionExecutionAsync`, it
resolves `ITenantContext` from `context.HttpContext.RequestServices`, awaits
`GetTenantAsync()`, and either calls `next()` or sets `context.Result = new NotFoundResult()` —
the same branch the current `ModuleEndpointExtensions.RequireModule` endpoint filter makes.

**Rationale**: A self-contained attribute keeps the same one-line-at-the-call-site ergonomics the
minimal-API version had (`.RequireModule("Name")` → `[RequireModule("Name")]`), rather than
requiring `[ServiceFilter(typeof(RequireModuleFilter))]` plus separate DI registration for every
module. `IdentityModule` still doesn't use it — that's unchanged from today (auth has to work
before any tenant-specific module gating can apply) — so this filter currently has no production
call site, same as before; it exists for the next module.

**Alternatives considered**: A global `IAsyncActionFilter` reading an `[RequireModule]`-style
marker via reflection — rejected as more machinery than six endpoints and zero current call sites
justify; the per-controller attribute is simpler and matches the minimal-API version's shape.

## 4. Keeping the dev-only controller unreachable outside Development

**Decision**: `ExcludeOutsideDevelopmentConvention : IApplicationModelConvention`, registered
conditionally:
```csharp
builder.Services.AddControllers(options =>
{
    if (!builder.Environment.IsDevelopment())
    {
        options.Conventions.Add(new ExcludeOutsideDevelopmentConvention(typeof(DevTenantsController)));
    }
});
```
The convention removes the named controller from `ApplicationModel.Controllers` entirely, so no
route for it exists — not a 404 returned by a runtime check inside the action, an *absent* route,
identical in effect to today's `if (IsDevelopment()) { app.MapDevEndpoints(); }` never calling
`MapPost` at all outside Development.

**Rationale**: This preserves the same mechanism class the constitution's Dev/Prod Parity
principle already relies on elsewhere (conditional mapping decided once at startup from
`IsDevelopment()`, not a per-request environment branch inside business logic). Verified by a new
test mirroring `OpenApiDocumentTests`'s existing "boot a `Production`-environment factory and
assert 404" pattern.

**Alternatives considered**: An `[Authorize(Policy = "DevelopmentOnly")]`-style runtime check
inside the action — rejected because it still maps a route (observable as a 403/401 rather than a
true absence) and because Principle VI's existing pattern is "don't map it," not "map it and gate
it," which this migration should preserve exactly.

## 5. `UserManager`/`SignInManager` stay in the Service layer, not behind a new repository

**Decision**: `AuthService` injects `UserManager<ApplicationUser>` and
`SignInManager<ApplicationUser>` directly, the same as today's `AuthEndpoints`.

**Rationale**: `UserManager`/`SignInManager` are already the framework's own abstraction over user
storage — wrapping them in a second, project-specific repository interface would be pure
indirection with no behavior gained, and isn't what FR-004 asks for (FR-004 is about *this
project's* data access — `ITenantRepository`/`IRefreshTokenStore` — not re-abstracting a
first-party Identity API that's already an abstraction).

**Alternatives considered**: `IUserRepository` wrapping `UserManager` — rejected per above; no
real project has been observed benefiting from this extra layer over Identity's own API.

## 6. OpenAPI/Swagger UI compatibility with MVC controllers

**Decision**: No code change expected in `BearerSecuritySchemeTransformer` or
`TenantHeaderParameterTransformer` (both from `001-api-docs-explorer`) — both read
`OpenApiOperationTransformerContext.Description` (an `ApiDescription`), which `ApiExplorer`
populates identically for controller actions and minimal-API endpoints. Verified, not assumed: a
task extends `OpenApiDocumentTests` to assert the same six paths/summaries/security scheme still
appear after the migration.

**Rationale**: `Microsoft.AspNetCore.OpenApi` and `Swashbuckle.AspNetCore.SwaggerUI` are both
built against `ApiExplorer`, the framework-level endpoint-metadata abstraction that predates
minimal APIs and that MVC controllers have always populated — this is precisely the kind of
"should be fine" assumption FR-009 exists to make sure isn't just assumed.

**Alternatives considered**: None — this is a verification task, not a design choice with options.

## 7. Extending `ITenantRepository` instead of adding a parallel interface

**Decision**: Add `AddAsync(Tenant, CancellationToken)` and `SaveChangesAsync(CancellationToken)`
to the existing `ITenantRepository` (mirroring `IRefreshTokenStore`'s shape), rather than
introducing a new `IDevTenantRepository`.

**Rationale**: It's the same entity (`Tenant`) and the same implementing class
(`EfTenantRepository`, already in Host) either way; a second interface over the same aggregate
would be duplication with no isolation benefit, since nothing needs these two concerns (read vs.
write tenants) to vary independently.

**Alternatives considered**: `IDevTenantRepository` — rejected per above.

## Outcome

All unknowns resolved; no `NEEDS CLARIFICATION` markers remain. Ready for Phase 1.
