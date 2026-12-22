# Design

## Context

See proposal.md - Why. Relevant current state:

- `GET /api/tenant-config` lives on `AuthController` (`[HttpGet("/api/tenant-config")]`,
  `[AllowAnonymous]`), backed by `ITenantConfigService.GetCurrentTenantConfigAsync` (Identity
  module), which resolves the tenant via `ITenantContext.GetTenantAsync()` — a cached, detached
  (`AsNoTracking`) read.
- `ITenantRepository` (SharedKernel interface, implemented in Host as `EfTenantRepository`) only
  supports `FindBySlugAsync`/`FindByIdAsync` (both `AsNoTracking`) and `AddAsync` +
  `SaveChangesAsync` — there is no tracked-fetch-then-update path today, because nothing has ever
  needed to mutate an existing `Tenant`.
- Roles (`AppRoles.Member`/`AppRoles.Admin`) already flow into the JWT: `TokenService` adds
  `new Claim(ClaimTypes.Role, role)` for each role. `ClaimTypes.Role` is the long URI
  `http://schemas.xmlsoap.org/ws/2005/05/identity/claims/role` — because `TokenService` builds a
  `JwtSecurityToken` directly (not via `SecurityTokenDescriptor` + the handler's outbound claim
  mapping), that long URI is literally what ends up as the JSON key in the token payload. Today
  nothing reads the role claim except ASP.NET Core's own `[Authorize(Roles: ...)]`, which works
  because the JWT bearer handler's default `RoleClaimType` already matches `ClaimTypes.Role`.
- The frontend has no JWT-decoding logic anywhere. `AuthService` only ever stores the raw access
  token string in memory (`_accessToken`); nothing has needed to look inside it.
- `TenantConfigService.GetCurrentTenantConfigAsync` already shows the precedent for per-field
  defaulting (null `ThemeExtras` fields read back as `"Roboto"`/`8`) — this change reuses that
  same precedent on the write side: an update that omits/nulls a font or spacing field resets it
  to "not customized" rather than requiring the admin to always specify every field.
- `core/auth/auth.guard.ts` is the existing pattern for a route guard that redirects rather than
  throws (`authGuard`): `CanActivateFn` returning `true` or a `UrlTree`.

## Goals / Non-Goals

**Goals:**
- Let an Admin update a tenant's branding fields in one request and see it applied immediately.
- Make the frontend able to read the caller's role out of the access token it already holds, as a
  reusable building block (not a one-off hack private to this one page).

**Non-Goals:**
- No mechanism for granting the Admin role (see proposal.md - What Changes). Out of scope here.
- No validation of submitted theme values (see spec: "No Content Validation on Theme Update").
- No generated/typed form for the theme fields — a single JSON textarea is the whole UI, per the
  user's explicit request to avoid building form/validation machinery for this first cut.
- No optimistic concurrency / conflict handling for two admins saving at once — last write wins,
  same as there being no versioning anywhere else in this schema today.

## Decisions

**1. Update logic extends `ITenantConfigService`, not a new interface.**
Add `UpdateCurrentTenantConfigAsync(UpdateTenantConfigRequest, CancellationToken)` next to the
existing `GetCurrentTenantConfigAsync`, implemented in the same `TenantConfigService`. It resolves
the tenant ID from `ITenantContext.TenantId` (the synchronous, already-resolved JWT claim) rather
than calling `GetTenantAsync()` — that method returns a cached `AsNoTracking` entity not meant for
mutation, and reusing it for a write risks silently discarding the change or operating on stale
data under a request-scoped cache.
*Alternative considered*: a separate `ITenantAdminService`. Rejected — one more interface for a
single method, when the existing service already owns "read the current tenant's config" and
"write it" is the same cohesive responsibility.

**2. `ITenantRepository` gains a tracked fetch, used only for updates.**
Add `Task<Tenant?> FindTrackedByIdAsync(Guid id, CancellationToken)` to `ITenantRepository`,
implemented in `EfTenantRepository` without `AsNoTracking()`. The existing `FindByIdAsync` stays
as-is (still used by read paths like `ITenantContext`). The update flow: fetch tracked, mutate the
returned entity's properties, call the existing `SaveChangesAsync()`.
*Alternative considered*: give `FindByIdAsync` an `asTracking` parameter. Rejected — changes an
existing method's signature/behavior for every caller to serve one new caller; a second, clearly-
named method is more explicit about why it's tracked.

**3. New endpoint lives on `AuthController`, same route as the existing `GET`.**
`[HttpPut("/api/tenant-config")]`, `[Authorize(Roles = AppRoles.Admin)]`, alongside the existing
`[HttpGet("/api/tenant-config")]` action. Standard REST shape (GET/PUT on the same resource) and
keeps the tenant-config surface in one place rather than introducing a new controller for a single
action.

**4. Role claim gets a short, explicit claim type instead of the default `ClaimTypes.Role` URI.**
Add a constant (e.g. `TenantClaimTypes.Role = "role"`, next to the existing
`TenantClaimTypes.TenantId = "tenant_id"`) and use it in two places: `TokenService` writes
`new Claim(TenantClaimTypes.Role, role)` instead of `new Claim(ClaimTypes.Role, role)`, and the JWT
bearer configuration sets `TokenValidationParameters.RoleClaimType = TenantClaimTypes.Role` so
`[Authorize(Roles: ...)]` keeps working against the new claim type. This also requires
`JwtBearerOptions.MapInboundClaims = false`: `JwtSecurityTokenHandler`'s default inbound claim map
otherwise rewrites the short `"role"` claim type back to the long `ClaimTypes.Role` URI while
building the request's `ClaimsPrincipal`, silently defeating `RoleClaimType` and failing every
`[Authorize(Roles: ...)]` check — found via task 3.2's integration test initially returning 403 for
a correctly Admin-promoted user. The frontend then decodes a
short, predictable `"role"` key out of the JWT payload instead of needing to hardcode ASP.NET
Core's internal long-URI claim-type convention.
*Alternative considered*: leave `ClaimTypes.Role` as-is and have the frontend hardcode the literal
string `"http://schemas.xmlsoap.org/ws/2005/05/identity/claims/role"` as the key to read. Rejected
— fragile, undocumented coupling to a framework implementation detail; `TenantClaimTypes` already
exists specifically to keep JWT claim names short and intentional (see `tenant_id`), so `role`
belongs there by the same logic.
*Risk*: this changes the shape of every newly-issued access token. Mitigated by the 15-minute
access-token lifetime — no token issued before deployment is still valid a moment after it, and
the refresh flow re-issues a fresh access token with the new claim shape on its next use, so no
migration step is needed for existing sessions.

**5. `AuthService` exposes a computed `role` (or `isAdmin`) signal, decoded from the access token.**
A small base64url-decode-the-JWT-payload helper, recomputed whenever `_accessToken` changes
(Angular `computed`), reading the `role` claim added in Decision 4. No JWT library is pulled in —
this is one `atob`-based decode of a payload we already fully trust (it's the same token already
used to authenticate every API call).

**6. Frontend route is guarded with a new `adminGuard`, mirroring `authGuard`'s shape.**
`CanActivateFn` returning `true` or `router.createUrlTree(['/'])` when the signed-in user isn't an
Admin. Declared as `canActivate: [authGuard, adminGuard]` on the new lazy route. This is a
per-user authorization check, a different concern from `featureEnabledGuard` (which gates a route
on the tenant's enabled-modules list via `canMatch`), so it does not reuse that guard.

**7. The theme-settings page is a single JSON textarea bound to a signal, not a Signal Forms model.**
On load, it reads `TenantConfigService.config()` — already populated at bootstrap by
`tenant-init.ts`'s app initializer, per `feature-enabled.guard.ts`'s existing documented guarantee
that tenant config is available synchronously after bootstrap on any route — rather than issuing
its own `GET`; `JSON.stringify`s the editable subset into the textarea. On Save, it `JSON.parse`s
the textarea content (catching a parse error per the spec's "Invalid Input Blocked Before
Submission" requirement, showing a message and not sending the request), `PUT`s it, and on success
calls `TenantConfigService.setConfig(...)` + `TenantThemeService.apply(...)` with the response body
so the current page re-themes immediately. This deliberately skips the Signal Forms pattern used
elsewhere (`login-page`, `register-page`) — per the user's explicit request, and because a raw-JSON
editor has no per-field model to bind.

**8. The update path must explicitly invalidate `ITenantContext`'s tenant cache.**
`CurrentTenantService.GetTenantAsync` (backing the anonymous `GET /api/tenant-config`, among
everything else that resolves the current tenant) caches the `Tenant` row in a process-wide
`IMemoryCache` for 60 seconds. `UpdateCurrentTenantConfigAsync` writes through
`ITenantRepository` directly, bypassing that cache entirely — so without an explicit invalidation,
anyone hitting `GET /api/tenant-config` within the remaining cache window (including the same
Admin, immediately after saving, on a page they didn't just re-theme client-side) could keep
getting the pre-update row for up to 60 seconds. `ITenantContext` gains
`InvalidateTenantCache(Guid tenantId)`, implemented by `CurrentTenantService` (the only place that
knows the cache key format), called from `UpdateCurrentTenantConfigAsync` right after
`SaveChangesAsync`.
*Found how*: not from code review — from task 6.2's manual verification. The first integration test
(task 3.2) didn't catch it because it only ever updated a brand-new tenant with no pre-existing
cache entry to go stale; manually updating the long-lived local "demo" tenant (which already had a
warm cache entry from normal use) reproduced it immediately on a plain page reload. Reproduced
deterministically afterward in a test by priming the cache with a `GET` before the `PUT` — confirmed
that test fails without this decision's fix and passes with it.

## Risks / Trade-offs

- **No validation of submitted theme data** → Accepted, matches the existing `faviconUrl`/font
  precedent; an Admin can put the tenant into a visually broken state. Explicit non-goal, same as
  the prior theming change.
- **Role-claim-type change touches already-shipped JWT shape** → Mitigated by the short
  access-token lifetime (Decision 4); covered by existing integration tests around
  `DevTenantsControllerTests`-style auth flows, which should be re-run after the change.
- **No Admin-grant mechanism** → A tester must set the role directly in the database until a later
  change adds one; this change's UI is simply unreachable for every tenant until that happens.
- **Last-write-wins on concurrent saves** → Accepted; no concurrency control exists anywhere else
  in this schema.

## Migration Plan

- No database schema change — reuses the existing `Tenant` columns and `ThemeExtras` jsonb column
  from the prior `add-tenant-theme-fonts-spacing` change. No EF migration needed.
- Deploys as a normal additive change: new endpoint, new route, new guard, modified JWT claim
  shape. No rollback complexity beyond reverting the commit — no data migration occurred.
