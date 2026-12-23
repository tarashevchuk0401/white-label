# Design

## Context

See `proposal.md` for motivation. Frontend research for this change found:

- There is **no existing app shell/toolbar**. `App` (`frontend/src/app/app.ts`) is a one-line
  inline-template component (`<router-outlet />`) with no `.html`/`.scss` files. Every page wraps
  itself individually in `<app-page-shell>`, which only centers/bounds content — no header.
- `TenantConfigService` (`core/tenant/tenant-config.service.ts`) already holds the tenant's full
  config, including `enabledModules: string[]`, in a signal populated by an app initializer
  (`tenant-init.ts`) **before any component renders** — no loading state needed anywhere this
  change touches. It already exposes `isModuleEnabled(moduleName: string): boolean`.
- `core/routing/feature-enabled.guard.ts`'s `featureEnabledGuard(moduleName)` already wraps that
  same `isModuleEnabled` check as a `CanMatchFn`, referenced in a forward-looking comment in
  `app.routes.ts` but not yet actually used by any route.
- `@angular/material` is installed (`^22.3.2`) and `styles.scss` already wires Material 3 tokens
  (`--mat-sys-*`) via `mat.theme()`; `TenantThemeService` overrides `--mat-sys-primary`/
  `--mat-sys-tertiary` at runtime, so any `mat-card`/`mat-toolbar` added picks up tenant branding
  automatically. No `mat-card`/`mat-toolbar`/`mat-sidenav` exists in the codebase yet — this change
  introduces the first usage of each.
- No `httpResource`/`resource` call exists anywhere yet, despite being the documented convention —
  this change is the first real usage. The global `auth.interceptor.ts` already attaches the dev
  tenant header and (if present) the bearer token to every outgoing request, so the new Menu
  service needs no custom HTTP wrapper.
- Only `"Identity"` and `"Menu"` are real backend `IWhiteLabelModule`s. `enabledModules` is a plain
  `string[]` with no backend-enforced enum, so `"About us"`/`"Contact"`/`"Info"` are purely
  frontend-recognized labels with nothing backing them server-side.
- Per user confirmation: the toolbar's reference image resolved to a duplicate of the
  categories/cards screenshot, so its exact visual design is this document's assumption, not a
  literal spec; it's a standard Material toolbar (logo/name left, module buttons right).
- Per user confirmation: About us/Contact/Info get minimal stub pages (heading only) so their
  toolbar buttons go somewhere real.
- `AuthService` (`core/auth/auth.service.ts`) already exposes `isAuthenticated` (computed signal),
  `isAdmin` (computed signal, reads the JWT role claim), and `logout()` (revokes the refresh-token
  cookie, clears the in-memory access token). `HomePage` already uses all three today.
- `HomePage` (`shell/home-page/`) currently renders, behind `authGuard` at `''`: a welcome heading,
  a "Sign out" button (`authService.logout()` then navigate to `/login`), an `@if (authService.isAdmin())`-gated
  link to `/theme-settings`, and a "theme summary" block (color swatches, font samples, a spacing
  demo) with no other purpose than visually confirming applied theming. `theme-settings-page`'s
  own "Cancel" button already calls a `goHome()` that just navigates to `'/'` — compatible with `/`
  resolving to the menu page instead, no change needed there.
- `@angular/cdk` (`^22.3.2`) is already an installed dependency of `@angular/material`;
  `@angular/cdk/layout`'s `BreakpointObserver` is available for detecting desktop-vs-mobile
  viewport without hand-rolled `matchMedia` wiring, and is the idiomatic pairing with
  `mat-sidenav-container`'s `mode`/`opened` inputs for exactly this "responsive app shell" pattern.
- `e2e/pages/home-page.ts` and `e2e/tests/auth.spec.ts`/`theme-settings.spec.ts` assume `/` renders
  `HomePage` today (asserting on its heading/testids after login) — these break once `/` redirects
  to the menu page, and need updating as part of this change, not left failing.

## Goals / Non-Goals

**Goals:**
- One reusable mechanism (`TenantConfigService.isModuleEnabled` + a new structural directive) for
  "show this UI only if module X is enabled," used by both the toolbar and (for consistency) the
  menu page's own internals wherever relevant.
- A permanent, tenant-branded, responsive toolbar shown on every route: a top bar on desktop, a
  left-side drawer on mobile, both presenting the same module buttons and authentication actions.
- A public `/menu` route (no auth) rendering the tenant's categories (left sidebar) and dishes
  (Material cards, no pagination), built entirely against the existing Menu API.
- Menu as the application's default (`''`) and fallback (unmatched route) destination.

**Non-Goals:**
- No new client-side state-management library/pattern — reuse the existing signal-service idiom
  (`TenantConfigService`) rather than introducing a "store" abstraction that doesn't exist yet in
  this codebase.
- No real content for About us/Contact/Info beyond a heading — their content is out of scope here.
- No pagination, search, or filtering beyond "select a category" on the menu page.
- No responsive/mobile toggle behavior for the **menu page's category sidebar** specifically (that
  stays a plain two-column layout, unchanged by this revision) — this is distinct from the
  **toolbar's** own mobile drawer, which is in scope.
- No replacement for `HomePage`'s theme-preview block (color swatches/font samples/spacing demo) —
  it is removed along with the route, not relocated.
- No deeper fallback chain for the default/wildcard route beyond `Menu` itself — if `Menu` is
  disabled for a tenant, that redirect simply fails to match (see Risks); no "try the next enabled
  module" logic is being built, since only `Menu` was asked to be the default/fallback.
- No backend changes of any kind.
- No admin UI for toggling `enabledModules` — unrelated to this change (same gap the Menu backend
  change already called out).

## Decisions

### Toolbar lives in `App`'s template, not per-page — and wraps the outlet, not a sibling of it
`App`'s inline template becomes an external `app.html`/`app.scss` (matching every other component
in this codebase — `App` is currently the only exception) containing
`<app-toolbar><router-outlet /></app-toolbar>`. The outlet is **nested inside** the toolbar
component, not a sibling, because `app-toolbar`'s internal `mat-sidenav-container` has to contain
the main content area to push/overlay it correctly when the mobile drawer opens — a bare
`mat-toolbar` row next to the outlet can't do that. Alternative considered: a per-page toolbar like
`page-shell` — rejected because the toolbar needs to be identical, persistent chrome across every
route including `/login`/`/register`, and duplicating it per page would be exactly the kind of
repetition `page-shell` itself exists to avoid. Accepted trade-off: the login/register pages, which
today render with zero chrome, will now show the toolbar too — see Risks.

### Toolbar is responsive via `mat-sidenav` + CDK `BreakpointObserver`, same content either way
`shell/app-toolbar/app-toolbar.ts` injects `BreakpointObserver` and derives
`isMobile = toSignal(breakpointObserver.observe(Breakpoints.Handset).pipe(map(r => r.matches)))`.
The template is one `mat-sidenav-container`: a `mat-sidenav` (`mode="over"`, `opened` bound to a
local signal toggled by a hamburger `mat-icon-button`, shown only when `isMobile()`) holding the
module nav buttons and auth actions stacked vertically, and a `mat-sidenav-content` containing a
`mat-toolbar` (shown only when `!isMobile()`, holding the same buttons/actions laid out
horizontally) followed by `<ng-content />` for the routed page. Both the drawer's and the top
bar's nav content are the same list, rendered twice behind an `@if`, not duplicated logic — the
list itself, the `*appModuleEnabled` gating, and the auth-state checks live once in the component
class. Alternative considered: CSS-only responsive hiding (no `BreakpointObserver`) — rejected
because `mat-sidenav`'s `mode`/`opened` are component inputs the template needs to actually
set per breakpoint, not something pure CSS can drive on its own for a Material drawer.

### Toolbar's auth section mirrors exactly what `HomePage` already did, just relocated
When `!authService.isAuthenticated()`: a Login button (→ `/login`) and a Register button (→
`/register`). When `authService.isAuthenticated()`: a Logout button (calls the same
`authService.logout()` then navigates to `/login`, exactly as `HomePage.logout()` did) and, only
when `authService.isAdmin()` too, the Theme Settings link (→ `/theme-settings`) that `HomePage`
used to show. No new auth logic — this is a straight relocation of three existing template
fragments from `HomePage` into `app-toolbar`.

### Menu is the default and fallback route via plain `redirectTo`; `HomePage` is deleted
`app.routes.ts`: `{ path: '', pathMatch: 'full', redirectTo: 'menu' }` and
`{ path: '**', redirectTo: 'menu' }`, replacing the old `''`/`HomePage` route entirely.
`shell/home-page/` (component, template, styles, spec) is deleted outright, not kept at another
path — nothing in this change's requirements calls for keeping it reachable anywhere, and its
"Sign out"/admin-link content already moved into the toolbar. Its theme-preview block has no
replacement (see Non-Goals). Alternative considered: keep `HomePage` mounted at some other path
(e.g. `/home`) — rejected as unrequested scope; nothing asked for it to remain reachable at all.

### No new store — the directive and toolbar both read `TenantConfigService` directly
The proposal's "store tenant's modules" requirement is already satisfied: `TenantConfigService`
holds `enabledModules` in a signal, populated once at bootstrap, with `isModuleEnabled()` already
public. Introducing a second store would just be a second source of truth for the same data.
Both the new directive and the new toolbar component inject `TenantConfigService` directly, the
same way `featureEnabledGuard` already does.

### A structural directive, `*appModuleEnabled`, wraps the same check as `featureEnabledGuard`
New file `core/tenant/module-enabled.directive.ts`: a structural directive (selector
`[appModuleEnabled]`, input `appModuleEnabled: string`) that shows/clears its `TemplateRef` based
on `tenantConfigService.isModuleEnabled(moduleName)`, reactively via `effect()` (so it stays
correct if `enabledModules` is ever updated after bootstrap, not just checked once) — consistent
with every other piece of reactive state in this codebase being signal-driven. Lives in
`core/tenant/`, not `core/routing/`, because it's a tenant-data concern with no router involvement
(`featureEnabledGuard` lives in `core/routing/` because it specifically implements `CanMatchFn`).
Alternative considered: a plain `@if (tenantConfig.isModuleEnabled('Menu'))` at every call site —
rejected because the proposal explicitly asks for a directive, and centralizing the check in one
reusable primitive avoids repeating the same injected-service call-site pattern everywhere a
module needs gating (the toolbar's four buttons, and potentially other pages later).

### Toolbar button list is a static, ordered constant; each route is also guarded independently
`shell/app-toolbar/app-toolbar.ts` defines a fixed, ordered list —
`[{ moduleName: 'Menu', label: 'Menu', route: '/menu' }, { moduleName: 'About us', ... }, { moduleName: 'Contact', ... }, { moduleName: 'Info', ... }]`
— and renders one button per entry wrapped in `*appModuleEnabled="entry.moduleName"`. The four
routes in `app.routes.ts` each additionally carry `canMatch: [featureEnabledGuard(moduleName)]`
with the **exact same module-name string** as the toolbar entry. This is two integration points
for one check (template visibility vs. router matching), not two different pieces of logic — both
ultimately call `isModuleEnabled`. Module-name strings are exact, case-sensitive matches against
`Tenant.EnabledModules`, same as the backend's own `RequireModuleAttribute` — `"Menu"` matches the
real backend module; `"About us"`, `"Contact"`, `"Info"` are strings this change defines as the
frontend-only convention for those toggles (nothing stops an operator from adding any of them to a
tenant's `EnabledModules` today, the same direct-DB-edit path the Menu backend change already
documented as the only way to toggle modules).

### Menu page: fetch everything once, filter client-side — no per-category refetch
`core/menu/menu.service.ts` uses `httpResource` to fetch `GET /api/menu/categories` and
`GET /api/menu/dishes` once (both anonymous, no `?categoryId=` query param used). `core/menu/menu-page/menu-page.ts`
holds `selectedCategoryId = signal<string | null>(null)` and a `computed()` that filters the
already-fetched dishes list by that id (or returns all dishes when null, e.g. an "All" entry in
the sidebar). Alternative considered: refetch dishes with `?categoryId=` on every sidebar click —
rejected because "no pagination for now" implies a small dataset where an extra round-trip per
click only adds latency for no benefit; client-side filtering also makes switching categories
instant.

### Menu page layout: plain two-column flex/grid, not `mat-sidenav`
The categories list is a plain `<nav>` in a fixed-width left column; dishes render in the
remaining space, each as a full-width `mat-card` row (per user-supplied reference screenshots) —
not a multi-column grid of smaller tiles. Each row lays out horizontally: name, description,
price, and (when unavailable) the badge on the left; the dish image fixed-size on the right, with
its weight printed underneath it. A heading above the dish list shows the selected category's
name (or "All" when none is selected). Price uses `var(--mat-sys-primary)`, not a hardcoded color,
so it still follows tenant branding rather than fixing it to whatever color happened to be in the
reference screenshot. Alternative considered: `mat-sidenav-container` for the category list itself
— rejected for now since nothing was asked for in terms of a collapsible/responsive drawer *for
the category list specifically* (the toolbar's own drawer is a separate, in-scope decision above);
that's meaningfully more component wiring for behavior nobody requested there. Can be revisited in
a future change if mobile responsiveness for the category list becomes a real requirement.

### `PageShell` gets a `wide` input rather than the menu page bypassing it
Per user feedback ("make card wider / use more space on desktop"), `shared/ui/page-shell/` gains
`readonly wide = input(false)`, applied as a `.wide` class that raises its `max-width` from 640px
to 1400px; `menu-page` is the first (and so far only) consumer passing `[wide]="true"`. This
directly matches what that component's own prior design doc anticipated ("a single typed place to
grow... without touching every page's CSS again") rather than contradicting its documented
"no inputs" state, which was simply true at the time, not a permanent constraint. Alternative
considered: have `menu-page` stop using `<app-page-shell>` and roll its own wider container —
rejected because it would duplicate `page-shell`'s padding/vertical-rhythm CSS for no benefit, and
every other page keeps the narrower default untouched (only an explicit `[wide]="true"` opts in).

### Dish cards show `isAvailable` as a visual badge, not a hide-toggle
The backend returns every dish regardless of `isAvailable` (confirmed: no query-time filtering in
`MenuDishService.ListAsync`). The card shows image, name, description, price, weight, and — when
`isAvailable` is `false` — a small "Unavailable" badge/dimmed style, rather than hiding the dish
entirely. This is the minimal, honest rendering of a field the backend already returns; hiding
unavailable dishes outright wasn't requested and would silently diverge from what the admin API
actually returns.

### Stub pages are one heading each, in `shell/`
`shell/about-us-page/`, `shell/contact-page/`, `shell/info-page/` — each the smallest possible
standalone component (`<app-page-shell><h1>About us</h1></app-page-shell>`-equivalent), matching
precedent (`home-page`, `theme-settings-page` both live in `shell/` as simple top-level pages).

## Risks / Trade-offs

- [Login/register pages gain a toolbar they never had] → Accepted: a single, universal shell is
  simpler and more consistent than deciding per-route whether to show chrome; the toolbar itself
  doesn't require authentication to render (it just reads `TenantConfigService`, already populated
  pre-auth).
- [`"About us"`/`"Contact"`/`"Info"` are frontend-invented string conventions with no backend
  enum, discoverability, or validation] → Accepted, same shape of gap the Menu backend change
  already has for `"Menu"` itself (no admin UI to toggle modules yet); documented here so it isn't
  mistaken for an oversight.
- [Fetching the entire category/dish list with no pagination could be slow for a very large menu]
  → Accepted per explicit instruction ("no pagination for now"); revisit if a tenant's real menu
  size becomes a problem.
- [This is the first real `httpResource` usage in the codebase] → Low risk (it's the documented,
  intended convention) but means there's no existing call site to copy exactly; implementation
  should double-check `httpResource`'s current Angular 22 API shape against the installed version
  rather than assuming an older RC's shape.
- [`HomePage`'s theme-preview block (color swatches/font samples/spacing demo) is deleted with no
  replacement] → Accepted per explicit confirmation; it was a demo/preview with no business
  function, and nothing in this change's requirements calls for preserving it.
- [If `Menu` is disabled for a tenant, `''` and unmatched routes redirect to `/menu`, whose
  `canMatch` then fails, leaving the router with nothing to render — a blank outlet] → Accepted as
  an explicit, documented gap rather than built-around; only `Menu` was asked to be the
  default/fallback, so no multi-module fallback chain is being added to paper over this case.
- [Existing e2e specs/page-objects assume `/` renders `HomePage`] → Must be updated in this same
  change (tracked in tasks.md) or they will fail immediately once the route changes.
