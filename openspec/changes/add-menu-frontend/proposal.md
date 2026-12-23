# Proposal

## Why

The backend already exposes a working, public `Menu` catalog API (`/api/menu/categories`,
`/api/menu/dishes`) and every tenant already carries an `enabledModules` list, but nothing in the
frontend reads either yet: there is no app-wide navigation, and `menu-catalog`'s own change
explicitly scoped itself backend-only. Tenants with `"Menu"` enabled currently have no way for a
visitor to actually reach or see their menu.

## What Changes

- Add a tenant-branded toolbar as permanent app chrome (wraps every route), showing the tenant's
  `logoUrl` (or tenant name as a text fallback when there's no logo) and one nav button per
  enabled module, in a fixed order: Menu, About us, Contact, Info.
- Add a reusable structural directive (e.g. `*appModuleEnabled="'Menu'"`) that conditionally
  renders its host content based on whether a named module is enabled for the current tenant —
  built on the existing `TenantConfigService.isModuleEnabled()` (no new store: that service is
  already the tenant's module list held in a signal, populated once at bootstrap before any
  component renders). The toolbar's own buttons use this same check.
- Add a public, unauthenticated `/menu` page: fetches the tenant's menu categories and dishes from
  the already-existing backend endpoints and renders them with Angular Material (`mat-card` per
  dish), tenant colors applied automatically via the existing `--mat-sys-*` CSS custom property
  theming (no new theming work). Categories are listed down the left side; selecting one filters
  the dishes shown. No pagination.
- Add three minimal stub pages/routes for About us, Contact, and Info — each a bare heading inside
  the existing `page-shell`, so their toolbar buttons navigate somewhere real. **Only `Menu` has
  backend-module gating today** (`[RequireModule("Menu")]`); the other three are purely frontend
  concepts gated the same client-side way (`isModuleEnabled`), since no backend module exists for
  them and none is being added in this change.
- Toolbar also surfaces authentication actions: Login + Register buttons when signed out; a Logout
  button and the (admin-only) Theme Settings link when signed in — reusing `AuthService`'s existing
  `isAuthenticated`/`isAdmin` signals, the same ones `HomePage` already used for this.
- Toolbar is responsive: a `mat-toolbar` top bar on desktop, and the same nav content (module
  buttons + auth actions) presented in a `mat-sidenav` drawer opened from a toggle on mobile.
- Menu becomes the application's default (`''`) and fallback (unmatched/wildcard) route. The
  existing `authGuard`-protected `HomePage` route is removed entirely: its "Sign out" button and
  admin-only "Theme settings" link move into the toolbar, but its theme-preview block (color
  swatches, font samples, a spacing demo) has no replacement in this change and is removed with it.
- Existing e2e tests/page-objects that assumed `/` renders `HomePage`
  (`e2e/tests/auth.spec.ts`, `e2e/tests/theme-settings.spec.ts`, `e2e/pages/home-page.ts`) are
  updated to match the new default route.
- No backend changes — this is frontend-only, building entirely against the existing Menu API and
  `TenantConfig.enabledModules`.

## Capabilities

### New Capabilities
- `tenant-module-navigation`: an app-wide toolbar and a reusable directive that show/hide UI based
  on which modules a tenant has enabled, reusing the existing tenant-config store.
- `menu-display`: a public page that fetches and displays a tenant's menu (categories + dishes)
  from the existing backend Menu API, with Material cards and tenant branding.

### Modified Capabilities
(none — this builds entirely on existing `tenant-resolution`/`tenant-theme` mechanisms and the
already-shipped `menu-catalog` backend API; no requirement in any of those changes)

## Impact

- **New code**: `frontend/src/app/shell/app-toolbar/` (responsive shell wrapper: `mat-toolbar` +
  `mat-sidenav-container`), a new structural directive in `core/tenant/`, `frontend/src/app/core/menu/`
  (menu service + `/menu` page: category list + dish cards), three stub page components for
  About us/Contact/Info, revised routes in `frontend/src/app/app.routes.ts`, `app.ts`/`app.html`.
- **Removed**: `frontend/src/app/shell/home-page/` (component, template, styles, spec) and its
  `''` route entry.
- **Reused as-is, not modified**: `TenantConfigService`, `TenantThemeService`, `AuthService`
  (`isAuthenticated`/`isAdmin`/`logout`), `core/routing/feature-enabled.guard.ts`, the
  `auth.interceptor.ts`, Material's existing `mat.theme()`/`--mat-sys-*` token setup in
  `styles.scss`, `@angular/cdk/layout`'s `BreakpointObserver` (already an installed transitive
  dependency of `@angular/material`, newly used here for the toolbar's responsive behavior).
- **Updated**: `e2e/tests/auth.spec.ts`, `e2e/tests/theme-settings.spec.ts`,
  `e2e/pages/home-page.ts` (all currently assume `/` renders `HomePage`).
- **No backend changes.**
- Assumption (per user confirmation): the toolbar's visual layout — logo/name on the left, nav
  buttons on the right — is a standard Material toolbar, since the reference image provided for it
  resolved to the same screenshot as the categories/cards reference, not a distinct mockup.
