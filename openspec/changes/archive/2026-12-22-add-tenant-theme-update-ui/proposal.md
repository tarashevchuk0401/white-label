# Proposal

## Why

Tenant theming (colors, logo, favicon, fonts, spacing) can currently only be set through the
dev-only `POST /api/dev/tenants` seeding endpoint or direct database access — there is no way to
change a tenant's branding once it exists, short of redeploying or editing the database by hand.
Tenants need a way to update their own theme after creation.

## What Changes

- Add `PUT /api/tenant-config`: authenticated, restricted to the `Admin` role
  (`[Authorize(Roles = AppRoles.Admin)]`), resolves the tenant the same way every other
  authenticated endpoint does (JWT `tenant_id` claim), and replaces the current tenant's `Name`,
  `PrimaryColor`, `SecondaryColor`, `LogoUrl`, `FaviconUrl`, and `ThemeExtras`
  (`HeadingFont`/`BodyFont`/`SpacingUnitPx`) from the request body. Returns the updated
  `TenantConfigResponse`, same shape as the existing `GET`.
- No validation of the submitted values beyond JSON shape — same trust level the existing
  `faviconUrl`/font fields already have (see the prior `add-tenant-theme-fonts-spacing` change's
  design.md). No color-format checks, no font-name allowlist, no spacing range checks.
- `ITenantRepository` gains a way to fetch a tenant for update (today's `FindByIdAsync` is
  `AsNoTracking`, read-only) and persist the change.
- Frontend: a new theme-settings page, reachable only when the signed-in user's role is `Admin`.
  It fetches the current tenant config, renders it as a single JSON textarea the admin edits
  directly (no generated form, no field-level validation beyond valid-JSON), and on Save calls the
  new `PUT` endpoint. On success, it immediately re-applies the returned theme via the existing
  `TenantThemeService.apply()` and updates `TenantConfigService`'s signal — no page reload.
- `AuthService` decodes the `role` claim out of the JWT access token it already holds in memory
  (new capability — nothing on the frontend reads JWT claims today) so the UI can conditionally
  show the theme-settings link/route for `Admin` users only.
- No mechanism is added for granting the `Admin` role itself — out of scope for this change. A
  tester sets it directly (database/dev tooling) until a later change adds one.
- `slug` and `enabledModules` stay out of this endpoint's scope: `slug` is routing-sensitive
  (subdomain resolution) and `enabledModules` is module management, not branding.

## Capabilities

### New Capabilities
- `tenant-theme`: tenant-scoped branding (colors, logo, favicon, fonts, spacing) fetched from the
  backend and applied to the frontend. This capability has no corresponding file yet under
  `openspec/specs/` (the prior `add-tenant-theme-fonts-spacing` change that defined its read side
  is implemented but not yet archived/synced), so this change's delta spec adds only the
  requirements it introduces — authenticated update — on the same capability path, to be merged
  with that change's delta when both are archived.

### Modified Capabilities
(none — see above; this change is additive on an unarchived capability rather than a modification
of an existing main spec.)

## Impact

- **Backend**: `AuthController` (new `PUT /api/tenant-config` action, alongside the existing
  anonymous `GET`), `ITenantConfigService`/`TenantConfigService` (new update method),
  `ITenantRepository`/`EfTenantRepository` (new tracked-fetch + save path), `Tenant` (no schema
  change — existing columns and `ThemeExtras` jsonb are reused).
- **Frontend**: new theme-settings route/component, `AuthService` (JWT role decoding),
  `TenantConfigService` (expose a way to update the held config after a successful save),
  `app.routes.ts` (new route, role-gated), likely a new guard alongside `auth.guard.ts`.
- **No breaking changes**: the existing anonymous `GET /api/tenant-config` is untouched; the new
  endpoint is additive.
