# Proposal

## Why

The Menu backend (`menu-catalog`) and the public menu display (`menu-display`, currently mid-flight
in `add-menu-frontend`) both deliberately scoped out an admin UI — "the user will build a separate
admin surface against this API." That surface doesn't exist yet: an admin has no way to actually
create, edit, or delete menu categories/dishes except raw HTTP calls. Separately, theme editing
already exists as a standalone `/theme-settings` route, but as more admin-only surfaces are added
(starting with Menu management here), scattering each behind its own top-level route doesn't scale
as well as one consolidated configuration area.

## What Changes

- Add a single admin-only `/configuration` route reachable from a toolbar link (replacing today's
  "Theme Settings" link; `/theme-settings` is retired as a standalone route — its content becomes
  this page's Theme tab, unchanged internally).
- The page is a `mat-tab-group` with up to four tabs — Theme, Menu, About us, Info — gated the same
  way the toolbar's own buttons are: Theme is always present (not module-gated, matching
  `/theme-settings`'s existing admin-only behavior); Menu/About us/Info each only appear when that
  tenant module is enabled, reusing the existing `*appModuleEnabled` directive.
- **Theme tab**: embeds the existing `ThemeSettingsPage` component as-is — no changes to its
  internal editing logic.
- **Menu tab**: a Categories/Dishes sub-navigation (see design.md for the recommended UI pattern),
  each showing a Material table of that tenant's existing data (fetched through the Menu module's
  existing public GET endpoints), with create/update handled in a shared dialog per entity type and
  delete requiring confirmation — calling the Menu module's existing admin-gated
  POST/PUT/DELETE endpoints (`/api/menu/categories`, `/api/menu/dishes`). No backend changes.
- **About us / Info tabs**: placeholder content ("content management coming soon") — there is no
  backend content model for either yet; building real editing UI for them is out of scope here.
- Existing e2e coverage that targets `/theme-settings` is updated to target `/configuration`
  instead.

## Capabilities

### New Capabilities
- `admin-configuration`: the tabbed admin configuration shell — route, admin-only access, per-tab
  module gating, and hosting the (unchanged) theme editor and the placeholder About us/Info tabs.
- `menu-admin-management`: admin CRUD over menu categories and dishes through a Material
  table/dialog UI, built against the already-existing Menu admin API.

### Modified Capabilities
(none — see Impact: this intentionally does not touch the archived `tenant-theme` or `menu-catalog`
main specs, and the capabilities it most overlaps with, `tenant-module-navigation`/`menu-display`,
are still mid-flight in `add-menu-frontend` and not yet in `openspec/specs/`, so there is nothing
archived yet to declare as formally modified — see Impact for how this change relates to that one)

## Impact

- **New code**: `frontend/src/app/shell/admin-config-page/` (tab shell + route), a Menu-management
  feature area under `frontend/src/app/core/menu/` (categories table + dialog, dishes table +
  dialog, sub-navigation), placeholder About-us/Info tab components, new CRUD methods added to the
  existing `MenuService` (`core/menu/menu.service.ts`), a new route in `app.routes.ts`.
- **Removed**: the standalone `/theme-settings` route (its component, `ThemeSettingsPage`, is
  reused — not removed — now rendered inside the new Theme tab instead of at its own route).
- **Reused as-is, not modified**: `ThemeSettingsPage`'s internal editing logic, `ModuleEnabledDirective`,
  `TenantConfigService`, `AuthService`, the existing Menu GET endpoints and `MenuService`'s existing
  `categories`/`dishes` `httpResource`s (CRUD methods are additive to that same service, see
  design.md).
- **Depends on in-flight work**: this change builds directly on top of `add-menu-frontend`
  (toolbar, `ModuleEnabledDirective`, `MenuService`, `MenuCategory`/`MenuDish` models), which is not
  yet archived (12/15 tasks done at time of writing). Implementing this change before
  `add-menu-frontend` finishes risks editing the same files concurrently — recommend finishing and
  archiving `add-menu-frontend` first.
- **Updated**: whichever e2e spec currently exercises `/theme-settings` (asserting admin/non-admin
  reachability) — retargeted to `/configuration`.
- **No backend changes** — this is a frontend-only admin surface against the already-shipped Menu
  API.
