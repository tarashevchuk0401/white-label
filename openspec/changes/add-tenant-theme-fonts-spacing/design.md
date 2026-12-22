# Design

## Context

See proposal.md - Why. Relevant current state:

- `Tenant` has flat columns `PrimaryColor`/`SecondaryColor`/`LogoUrl`/`FaviconUrl` (SharedKernel entity, configured in `TenantConfiguration : IEntityTypeConfiguration<Tenant>`). `EnabledModules` is the one non-flat field today, mapped by Npgsql as a native `text[]`.
- `TenantConfigService.GetCurrentTenantConfigAsync` (Identity module) maps `Tenant` -> `TenantConfigResponse`, served anonymously pre-auth by `GET /api/tenant-config`.
- `TenantThemeService.apply()` (frontend) sets CSS custom properties on `document.documentElement` and swaps the favicon `<link>` href directly from tenant data, with no validation — that's the existing precedent this change's font-loading follows.
- Fonts are currently build-time/static: `index.html` hardcodes a Google Fonts `<link>` for Roboto; `styles.scss`'s `mat.theme()` call hardcodes `typography: Roboto`.
- Tenants are only ever created via `DevTenantsController` (dev-only, per `ExcludeOutsideDevelopmentConvention`) -> `IDevTenantService`/`DevTenantService`. There is no tenant admin UI.

## Goals / Non-Goals

**Goals:**
- Add heading font, body font, and a spacing unit to tenant theme data, stored so future theme fields don't require another migration.
- Apply all of it (palette + fonts + spacing) before the app renders, consistent with how color is applied today.
- Make the two fonts actually render via Google Fonts, not just carry a CSS value that may not resolve to anything.

**Non-Goals:**
- No validation of font names or spacing values (no allowlist, no range check) — same trust level the existing `faviconUrl`/`primaryColor` fields already have. A future change can add it.
- No tenant admin UI for setting these values — out of scope, matches current state.
- No new color roles beyond the existing primary/secondary — "palette" in this change means reusing what's already there.
- No per-component spacing scale — just one base unit.

## Decisions

**1. New fields live in a single owned/JSON column, not new flat columns.**
A `ThemeExtras` property on `Tenant`, mapped as an EF Core owned type stored
as `jsonb` (`OwnsOne(t => t.ThemeExtras, b => b.ToJson())` — EF Core's native
JSON-column mapping, available since EF Core 8, which the Npgsql provider
backs with a real `jsonb` column rather than manual JSON string
serialization). Holds `HeadingFont`, `BodyFont`, `SpacingUnitPx` — all
nullable, meaning "tenant hasn't customized this."
*Alternative considered*: three more flat columns, matching
`PrimaryColor`/`SecondaryColor`'s existing style. Rejected per the proposal's
decision (Option B) — the explicit goal is that later theme additions slot
into this column with no new migration.
*Alternative considered*: fold `PrimaryColor`/`SecondaryColor` into the same
blob for consistency. Rejected — out of scope; no reason to touch working
fields just for stylistic consistency.

**2. Defaults are applied at the response-mapping layer, not stored.**
`TenantConfigService` fills in `"Roboto"` / `"Roboto"` / `8` per-field when
the stored value is null, rather than writing defaults into the database at
tenant-creation time. This keeps "tenant explicitly chose Roboto" and
"tenant never customized this" distinguishable in storage, which matters the
moment a future admin UI wants to show "not customized" differently from a
real choice.
*Alternative considered*: default at entity-construction time (like
`PrimaryColor`'s `= "#3f51b5"` property initializer). Rejected because that
only works cleanly for non-nullable flat columns; an owned JSON type's
per-field defaulting reads more naturally at the mapping layer.

**3. Frontend builds and swaps a single managed Google Fonts `<link>`.**
`TenantThemeService.apply()` builds a Google Fonts `css2` URL from
`headingFont` + `bodyFont` (space -> `+`, each family segment passed through
`encodeURIComponent` first so a font name can't inject extra query
parameters into the URL) and writes it to a `<link>` tagged with a stable
`id` (e.g. `id="tenant-fonts"`) that it creates if absent. `index.html`
drops its static Roboto `<link>` (keeping the `fonts.googleapis.com`/
`fonts.gstatic.com` `preconnect` tags, since every tenant still loads from
Google Fonts).
*Alternative considered*: leave the static Roboto link in `index.html` and
only add the tenant link alongside it. Rejected — two stylesheets loading
different fonts is just wasted requests once the tenant one always
overrides visually.
*Risk accepted*: this is still unauthenticated, unvalidated remote-URL
construction from tenant data — consistent with the existing `faviconUrl`
precedent, not a new category of trust. `encodeURIComponent` prevents query
injection but does not validate that the string is a real font family.

**4. Spacing is a single `--space-unit: <n>px` custom property.**
No scale, no multiplier helpers — just the raw pixel value as one CSS custom
property, for shared/ui components to reference (e.g. `calc(var(--space-unit) * 2)`)
if and when they want to. Nothing in this change requires any component to
consume it yet.

## Risks / Trade-offs

- **Unvalidated tenant-controlled font names reaching a remote URL** →
  Mitigated by `encodeURIComponent`-ing each family segment (prevents query
  injection); full validation/allowlisting is an explicit non-goal and left
  to a later change.
- **Unvalidated `spacingUnitPx` (e.g. negative or huge) could break layout** →
  Accepted for this basic version; no component depends on it yet, so the
  blast radius today is zero. Flag for the next iteration that adds real
  validation.
- **EF Core owned-JSON (`ToJson()`) mapping is a newer EF Core feature** →
  Low risk here since the stack is already EF Core 8+/.NET 10, but worth a
  quick sanity check against the installed EF Core/Npgsql provider versions
  during implementation before writing the migration.

## Migration Plan

- Add an EF Core migration adding the new `jsonb` column (nullable,
  no default) to `Tenants`. Existing rows get `NULL`, which
  `TenantConfigService`'s per-field defaulting already treats as
  "not customized" — no backfill needed.
- Applies automatically in `IsDevelopment()` (existing `Database.MigrateAsync()`
  call in `Program.cs`); production applies it as an explicit `deploy.yml`
  step, per the project's existing migration convention.
- No rollback complexity: the column is purely additive and nullable, so a
  rollback is just reverting the migration.
