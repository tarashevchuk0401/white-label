# Contract: HTTP endpoints stay identical (FR-007)

This is the regression contract the migration must satisfy — every row's HTTP-visible shape is
unchanged before/after. The only thing allowed to change per row is *which class* handles it.

| Route | Method | Auth | Before (minimal API) | After (Controller) |
|---|---|---|---|---|
| `/api/auth/register` | POST | Anonymous | `AuthEndpoints.RegisterAsync` | `AuthController.Register` → `IAuthService.RegisterAsync` |
| `/api/auth/login` | POST | Anonymous | `AuthEndpoints.LoginAsync` | `AuthController.Login` → `IAuthService.LoginAsync` |
| `/api/auth/refresh` | POST | Anonymous (reads cookie) | `AuthEndpoints.RefreshAsync` | `AuthController.Refresh` → `IAuthService.RefreshAsync` |
| `/api/auth/logout` | POST | `[Authorize]` | `AuthEndpoints.LogoutAsync` | `AuthController.Logout` → `IAuthService.LogoutAsync` |
| `/api/tenant-config` | GET | Anonymous | `AuthEndpoints.GetTenantConfigAsync` | `AuthController.GetTenantConfig` → `ITenantConfigService.GetCurrentTenantConfigAsync` |
| `/api/dev/tenants` | POST | Anonymous, `IsDevelopment()`-only | `DevEndpoints.MapDevEndpoints` | `DevTenantsController.Create` → `IDevTenantService.CreateTenantAsync` |

**Verification**: the existing `AuthEndpointsTests.cs` and `OpenApiDocumentTests.cs` integration
tests exercise every row above over real HTTP and MUST pass with zero modification — that's what
proves this contract held. `X-Tenant-Id` header behavior (dev-only tenant resolution, declared in
the OpenAPI document by `TenantHeaderParameterTransformer`) is unchanged — it's read by
`TenantResolutionMiddleware` from the raw request, which runs before MVC either way.

## Behavioral contract: module gating

Not currently exercised by any production controller (`IdentityModule` is the one module that's
never gated — see `CLAUDE.md`), but the mechanism itself must be behaviorally equivalent for the
next module that uses it:

| Scenario | Before | After |
|---|---|---|
| Tenant has the module enabled | Request proceeds | Request proceeds |
| Tenant does not have the module enabled | `404 Not Found` | `404 Not Found` |
| No tenant resolved | `404 Not Found` | `404 Not Found` |

**Verification**: a new `RequireModuleAttributeTests.cs` (fast unit test, no HTTP) exercises
`RequireModuleAttribute.OnActionExecutionAsync` directly against a fake `ActionExecutingContext`
for all three rows above.
