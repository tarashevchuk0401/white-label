# Tasks

## 1. Short role claim type (backend)

- [x] 1.1 Add `TenantClaimTypes.Role = "role"` next to the existing `TenantClaimTypes.TenantId` and update `TokenService.CreateAccessToken` to emit `new Claim(TenantClaimTypes.Role, role)` instead of `ClaimTypes.Role`; verify `TokenServiceTests` still passes and add a case asserting the issued token's claims contain the short `"role"` type.
- [x] 1.2 Set `TokenValidationParameters.RoleClaimType = TenantClaimTypes.Role` in the JWT bearer configuration (`IdentityModule`/wherever `JwtBearerOptions` is bound); verify `AuthEndpointsTests` (existing `[Authorize]`-gated `logout` test) still passes, confirming role-based `ClaimsPrincipal.IsInRole` / `[Authorize(Roles: ...)]` still resolves correctly end-to-end.

## 2. Tenant update plumbing (backend)

- [x] 2.1 Add `Task<Tenant?> FindTrackedByIdAsync(Guid id, CancellationToken)` to `ITenantRepository` and implement it in `EfTenantRepository` (same as `FindByIdAsync` but without `AsNoTracking()`); verify with a focused repository/integration test that a mutation made on the returned entity persists after `SaveChangesAsync()`.
- [x] 2.2 Add `UpdateTenantConfigRequest` record (`Name`, `PrimaryColor`, `SecondaryColor`, `LogoUrl`, `FaviconUrl`, `HeadingFont`, `BodyFont`, `SpacingUnitPx` — matching `TenantConfigResponse`'s shape minus `Slug`/`EnabledModules`) to `Contracts.cs`.
- [x] 2.3 Add `UpdateCurrentTenantConfigAsync(UpdateTenantConfigRequest, CancellationToken)` to `ITenantConfigService`/`TenantConfigService`: resolve the tenant via `ITenantContext.TenantId` + the new `FindTrackedByIdAsync`, overwrite `Name`/`PrimaryColor`/`SecondaryColor`/`LogoUrl`/`FaviconUrl`/`ThemeExtras.HeadingFont`/`ThemeExtras.BodyFont`/`ThemeExtras.SpacingUnitPx` from the request (null font/spacing fields reset to "not customized"), save, and return the updated `TenantConfigResponse`; extend `TenantConfigServiceTests` with cases for a full update and a partial (null font/spacing) update that falls back to defaults on next read.

## 3. Update endpoint (backend)

- [x] 3.1 Add `[HttpPut("/api/tenant-config")]`, `[Authorize(Roles = AppRoles.Admin)]` action to `AuthController` calling `UpdateCurrentTenantConfigAsync`, returning the updated `TenantConfigResponse` as `200 OK` (or `404` if the tenant can't be resolved, mirroring the existing `GET` action).
- [x] 3.2 Add integration tests in `WhiteLabel.Host.IntegrationTests` (new `TenantConfigEndpointsTests` or alongside `AuthEndpointsTests`) covering: an Admin successfully updates and the response reflects the new values; a non-Admin authenticated user gets `403`; an unauthenticated caller gets `401`; a value with no validation applied (e.g. an arbitrary non-hex color string) round-trips unchanged. Test setup assigns the `Admin` role to a seeded user directly via `UserManager`/`RoleManager` (no product-level grant flow exists yet — see design.md).

## 4. Role awareness (frontend)

- [x] 4.1 Add a JWT-payload-decoding helper and a computed `role` (or `isAdmin`) signal to `AuthService`, derived from `_accessToken`, reading the short `"role"` claim; add `auth.service.spec.ts` cases covering a decoded Admin token, a decoded Member token, and a null token (logged out).
- [x] 4.2 Add `adminGuard` (`core/auth/admin.guard.ts`), mirroring `authGuard`'s `CanActivateFn` shape, redirecting to `/` when the signed-in user isn't Admin; add a guard spec covering both outcomes.

## 5. Theme-settings page (frontend)

- [x] 5.1 Add `TenantConfigUpdate` (the editable subset of `TenantConfig`, matching the backend's `UpdateTenantConfigRequest`) to `tenant-config.model.ts`. The `PUT` call itself and the call to `TenantConfigService.setConfig(...)` live in the theme-settings-page component (task 5.2), matching the existing pattern where `tenant-init.ts` calls `HttpClient` directly and feeds the result to `TenantConfigService`/`TenantThemeService` rather than routing it through the state-holder service itself.
- [x] 5.2 Add a `theme-settings-page` component: on init, fetch the current config into a signal holding its JSON-stringified form for a `<textarea>`; on Save, `JSON.parse` the textarea content, showing an inline error and not submitting on a parse failure (per spec: "Invalid Input Blocked Before Submission"); on successful save, call `TenantThemeService.apply(...)` with the response so the current page re-themes without reload. Add a component spec covering: successful save re-applies theme, and invalid JSON blocks submission and shows an error.
- [x] 5.3 Register the lazy route (e.g. `theme-settings`) in `app.routes.ts` with `canActivate: [authGuard, adminGuard]`, and add a conditionally-shown link to it from `home-page.ts` (visible only when `authService.role() === 'Admin'` or equivalent).

## 6. End-to-end verification

- [x] 6.1 Add/extend an e2e spec verifying a non-Admin user cannot reach or see a link to the theme-settings page (using the existing seeded-tenant + registered-user flow, which only ever yields a `Member`).
- [x] 6.2 Manually verify the Admin path once per design.md's accepted limitation: seed a tenant/user via the existing e2e/dev flow, assign `Admin` directly in the database, log in, edit the JSON, save, and confirm the page re-themes live without a reload. Caught a real bug this way (see design.md Decision 8: `ITenantContext`'s 60s tenant cache wasn't invalidated on update) — fixed and covered by a regression test (task 2.3/3.2's suite) before re-verifying.
