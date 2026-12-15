# Data Model: Backend Layered Architecture Migration

This feature introduces **no new domain entities** and changes **no persisted schema** — per
FR-005, entities stay exactly as they are (`ApplicationUser`, `ApplicationRole`, `RefreshToken`,
`Tenant`). What changes is the set of interfaces and classes sitting between an HTTP request and
those entities. This document records the new/changed contracts; the full method bodies belong in
`tasks.md`/implementation, not here.

## New: Service layer contracts

### `IAuthService` (`backend/src/Modules/Identity/Services/IAuthService.cs`)

Business logic extracted from today's `AuthEndpoints`. Takes and returns plain values only — no
`HttpContext`, no cookies (research.md §2).

| Method | Replaces | Notes |
|---|---|---|
| `RegisterAsync(email, password, ct)` | `AuthEndpoints.RegisterAsync` body | Still resolves the tenant via `ITenantContext`; same failure modes (unresolved tenant, `CreateAsync` failure) |
| `LoginAsync(email, password, ct)` | `AuthEndpoints.LoginAsync` body | Returns access token + **raw** refresh token + both expirations; controller sets the cookie |
| `RefreshAsync(rawRefreshToken, ct)` | `AuthEndpoints.RefreshAsync` body | Same reuse-detection/rotation logic; controller supplies the raw token read from the cookie, gets back the new one to re-set it |
| `LogoutAsync(rawRefreshToken, ct)` | `AuthEndpoints.LogoutAsync` body | Revokes if an active token was found; controller clears the cookie unconditionally either way (unchanged behavior) |

### `ITenantConfigService` (`backend/src/Modules/Identity/Services/ITenantConfigService.cs`)

| Method | Replaces |
|---|---|
| `GetCurrentTenantConfigAsync(ct)` | `AuthEndpoints.GetTenantConfigAsync` body |

### `IDevTenantService` (`backend/src/Host/Services/IDevTenantService.cs`)

| Method | Replaces |
|---|---|
| `CreateTenantAsync(slug, name, primaryColor, secondaryColor, enabledModules, ct)` | `DevEndpoints.MapDevEndpoints`'s handler body |

## Changed: Repository contracts

### `ITenantRepository` (`backend/src/SharedKernel/Multitenancy/ITenantRepository.cs`)

Existing: `FindBySlugAsync`, `FindByIdAsync` — unchanged.
**Added**: `AddAsync(Tenant, CancellationToken)`, `SaveChangesAsync(CancellationToken)` — mirrors
`IRefreshTokenStore`'s existing shape, so `IDevTenantService` can persist a tenant through the
repository instead of touching `AppDbContext` directly (research.md §7). Implemented by the
existing `EfTenantRepository` (Host) — no new implementing class.

`IRefreshTokenStore` — unchanged.

## Changed: Module contract

### `IWhiteLabelModule` (`backend/src/SharedKernel/Modules/IWhiteLabelModule.cs`)

`MapEndpoints(IEndpointRouteBuilder)` is **removed**. `Name` and `RegisterServices` are unchanged.
See research.md §1 for how Host discovers a module's controllers without it.

### New: `RequireModuleAttribute` (`backend/src/SharedKernel/Modules/RequireModuleAttribute.cs`)

Replaces `ModuleEndpointExtensions.RequireModule` (which is removed along with the
`RouteGroupBuilder` it extended). Same constructor input (a module name string), same behavioral
contract (404 when the resolved tenant hasn't enabled that module) — see research.md §3.

## Removed

- `backend/src/Modules/Identity/AuthEndpoints.cs` — logic distributed into `AuthController` +
  `IAuthService`/`ITenantConfigService`.
- `backend/src/Host/DevEndpoints.cs` — logic distributed into `DevTenantsController` +
  `IDevTenantService`.
- `backend/src/SharedKernel/Modules/ModuleEndpointExtensions.cs` — superseded by
  `RequireModuleAttribute`.
