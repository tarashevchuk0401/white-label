# Proposal

## Why

Tenant theming today only covers two colors, a logo, and a favicon
(`Tenant.PrimaryColor`/`SecondaryColor`/`LogoUrl`/`FaviconUrl`, applied by
`TenantThemeService` at bootstrap). Fonts are hardcoded (a static Roboto
`<link>` in `index.html`, `typography: Roboto` in `mat.theme()`), and there is
no spacing/density concept beyond Material's single global `density: 0`. To
let a tenant's brand carry through typography and layout density — not just
color — the tenant config needs to also carry 2 font choices and a spacing
value, fetched from the backend and applied the same way colors are today.
This is intentionally a basic, extensible first cut: more theme knobs
(additional color roles, per-component spacing, etc.) are expected later.

## What Changes

- Add a new `ThemeExtras` field to `Tenant`, persisted as a single `jsonb`
  column (Npgsql maps a C# object to `jsonb` the same way it already maps
  `List<string>` to `text[]` for `EnabledModules`). Contains:
  - `HeadingFont` / `BodyFont`: Google Fonts family names (strings).
  - `SpacingUnitPx`: a single base spacing unit in pixels (int).
  - Existing `PrimaryColor`/`SecondaryColor`/`LogoUrl`/`FaviconUrl` columns
    are untouched — only the new fields live in the blob, so future theme
    additions (e.g. more color roles) can slot into this same column without
    another EF migration.
- Extend `TenantConfigResponse` (and the `GET /api/tenant-config` payload) and
  the frontend `TenantConfig` model with `headingFont`, `bodyFont`, and
  `spacingUnitPx`.
- Extend `TenantThemeService.apply()` to:
  - Set `--font-heading` / `--font-body` and `--space-unit` CSS custom
    properties on `document.documentElement` (same mechanism already used for
    `--color-primary`/`--mat-sys-primary`).
  - Dynamically inject/replace a Google Fonts `<link rel="stylesheet">` built
    from `headingFont` + `bodyFont`, replacing the static Roboto `<link>` in
    `index.html`. This mirrors the existing `faviconUrl` pattern, where
    tenant-supplied data is written directly into a DOM attribute with no
    allowlist.
- Extend `DevTenantsController`/`IDevTenantService`/`DevTenantService` and the
  `CreateTenantRequest` DTO so the dev/e2e tenant-seeding endpoint can set the
  new fields (defaulting sensibly when omitted, consistent with how
  `PrimaryColor`/`SecondaryColor` already default).
- Add an EF Core migration for the new `ThemeExtras` column.
- No tenant admin UI is introduced — matches the current state, where tenant
  theming data has no management UI and is only ever set via
  `DevTenantsController` (dev-only) or direct provisioning.

## Capabilities

### New Capabilities
- `tenant-theme`: tenant-scoped branding (colors, fonts, spacing) fetched
  from the backend and applied to the frontend at bootstrap.

### Modified Capabilities
(none — `tenant-theme` did not exist as a spec before this change; the
existing color/logo/favicon behavior is folded into this new capability's
spec alongside the new font/spacing behavior, since it's the same cohesive
behavior being specified for the first time.)

## Impact

- **Backend**: `WhiteLabel.SharedKernel.Entities.Tenant`,
  `TenantConfiguration` (EF config), a new migration, `TenantConfigResponse`
  and `TenantConfigService` (Identity module), `DevTenantsController` /
  `IDevTenantService` / `DevTenantService` (Host).
- **Frontend**: `TenantConfig` model, `TenantThemeService`,
  `frontend/src/index.html` (static Roboto `<link>` becomes a placeholder
  replaced at runtime).
- **No API breaking changes**: new fields are additive on
  `TenantConfigResponse`; existing consumers unaffected.
- **No database breaking changes**: new nullable-by-default `jsonb` column.
