# Design

## Context

See `proposal.md` for motivation. This builds directly on `add-menu-frontend` (still in-flight):
`ModuleEnabledDirective` (`core/tenant/module-enabled.directive.ts`), `MenuService`
(`core/menu/menu.service.ts`, currently read-only `httpResource`s for `categories`/`dishes`),
`MenuCategory`/`MenuDish` models, and the toolbar (`shell/app-toolbar/`) all already exist from
that change. `ThemeSettingsPage` (`shell/theme-settings-page/`) is older, pre-dating both changes,
and is reused verbatim as a tab's content.

The backend Menu API (`backend/src/Modules/Menu/Controllers/*.cs`) is unchanged by this proposal:
`GET /api/menu/categories`, `GET /api/menu/dishes` (public), `POST`/`PUT`/`DELETE` on both
(`Authorize(Roles = RoleNames.Admin)`). `DELETE /api/menu/categories/{id}` cascades to delete every
dish in that category, with no confirmation or dish-count warning at the API level — the Menu
backend's own design.md explicitly deferred that to "whatever admin UI is built against this API."
This change is that admin UI, so it owns that warning (see Decisions).

Neither Angular Material's `mat-table`/`MatTableModule`, `MatDialog`, `mat-tab-group`, nor
`mat-button-toggle-group` have been used anywhere in this codebase yet — this change is their
first usage, same situation `add-menu-frontend` was in for `mat-card`/`mat-toolbar`/`mat-sidenav`
and `httpResource`.

## Goals / Non-Goals

**Goals:**
- One admin-only entry point (`/configuration`) for every admin-facing configuration surface,
  replacing the single-purpose `/theme-settings` route.
- Tabs gated the same way the toolbar already gates its own buttons — no second module-gating
  mechanism.
- Full CRUD over menu categories and dishes through a table + dialog UI, reusing the existing
  admin API as-is.
- A cascade-delete warning that tells the admin how many dishes a category delete would also
  remove, computed client-side from data already fetched (no backend change needed for this).

**Non-Goals:**
- No real editable content for About us/Info — placeholder tabs only (per user confirmation); a
  future change adds that once a content model exists.
- No changes to `ThemeSettingsPage`'s internal editing behavior (still the raw-JSON editor) — only
  where it's mounted changes.
- No backend changes of any kind — this is a pure frontend consumer of the existing Menu API.
- No pagination, search, sort, or filtering on the Categories/Dishes tables — "existing data" in a
  table with CRUD, nothing more, matching the same minimal-scope posture `add-menu-frontend` took
  for the public menu page.
- No bulk operations (multi-select delete, etc.).
- No changes to `tenant-theme`'s or `menu-catalog`'s archived main specs — this change relies on
  their existing requirements as-is (see Risks for the one edge this brushes against).

## Decisions

### `/configuration` replaces `/theme-settings`; `ThemeSettingsPage` is reused, not rewritten
`app.routes.ts`'s `theme-settings` route entry is removed; a new `configuration` route (same
`canActivate: [authGuard, adminGuard]` guard pair `/theme-settings` already used) loads the new
`AdminConfigPage`, which renders `<app-theme-settings-page>` inside its Theme tab's content
unchanged. `tenant-theme`'s existing requirement ("Theme Settings Access Restricted to Admin")
describes behavior ("a signed-in Admin navigates to the theme-settings page... pre-filled... for
editing"), not a specific URL — moving where that page is mounted doesn't violate it, so this
isn't treated as a Modified Capability against the archived `tenant-theme` spec. `ThemeSettingsPage`
itself needs zero code changes. Its `goHome()` ("Cancel") still navigates to `/`, which (per
`add-menu-frontend`) now lands on the public menu page rather than back to the Theme tab —
slightly different from before, but changing that button's destination to "stay in this tab" is
UI polish nobody asked for; left as-is to keep this change's footprint minimal.

### Tabs are gated with the exact same `*appModuleEnabled` directive the toolbar uses
`AdminConfigPage`'s template wraps the Menu/About-us/Info `mat-tab`s in `*appModuleEnabled`, the
same directive and the same module-name strings (`"Menu"`, `"About us"`, `"Info"`) the toolbar
already uses for its nav buttons — not a second gating mechanism. The Theme tab carries no such
wrapper (always present once an Admin reaches the route at all). Alternative considered: compute a
tab list in the component class and `@for` over it (mirroring the toolbar's `NAV_ENTRIES`
constant) — rejected only because `mat-tab-group` doesn't support a dynamic list of `<ng-template
matTabContent>` as cleanly as four explicit `<mat-tab>` elements each individually gated; the
underlying check is identical either way.

### Sub-navigation inside the Menu tab: `mat-button-toggle-group`, not nested tabs
Recommendation for the user's "buttons like in menu module or something else?" question: a
**`mat-button-toggle-group`** with two toggles, "Categories" and "Dishes", backed by a local
`activeMenuSection = signal<'categories' | 'dishes'>('categories')`. Alternative considered: a
second, nested `mat-tab-group` inside the Menu tab — rejected because Material's own design
guidance discourages tabs-within-tabs (ambiguous hierarchy, unclear what "back" means), and a
button-toggle is the idiomatic Material component for "switch between 2–3 closely related views
within one section," distinct from top-level navigation tabs. This is *not* the same as the public
menu page's plain `mat-button` category sidebar (a list of N dynamic categories, open-ended) — this
is a fixed 2-way switch, which is exactly what `mat-button-toggle-group` is for.

### Categories and Dishes are two Material tables, each with its own create/update dialog
`MenuAdminCategoriesTable`/`MenuAdminDishesTable` (or similar — exact component names are an
implementation detail) each render a `mat-table` over `MenuService.categories.value()` /
`.dishes.value()` (already-fetched data, no new fetch). Each row has Edit/Delete icon buttons; a
toolbar-level "+" button opens the same dialog component in create mode. One dialog component per
entity (`CategoryDialog`, `DishDialog`), parameterized by `MAT_DIALOG_DATA` carrying either `null`
(create) or the existing entity (edit) — not two separate create/edit dialog components, since the
form fields are identical either way and only the submit action (POST vs. PUT) differs.
`DishDialog`'s form includes a `mat-select` of categories (from `MenuService.categories.value()`)
for `menuCategoryId`. Forms use Signal Forms, matching every other form in this codebase (login,
register) — required-field checks only (`Name`, `Price`, `MenuCategoryId`), no format/range
validation, consistent with the backend's own "validation stays minimal" stance for this module.

### Deleting a category warns with the real dish count, computed client-side
Before calling `DELETE /api/menu/categories/{id}`, the confirmation dialog shows
`MenuService.dishes.value().filter(d => d.menuCategoryId === category.id).length` — "This will
also delete N dish(es)" when that count is greater than zero, or a plain confirmation when it's
zero. The backend has no endpoint that reports a category's dish count directly, but the admin
page already holds the full dishes list in memory (for the Dishes table), so this needs no new
network call. This directly answers the risk the Menu backend's own design.md flagged and
explicitly left to "whatever admin UI is built against this API."

### `MenuService` gains CRUD methods; its existing read-only resources are reloaded after a mutation
`createCategory`/`updateCategory`/`deleteCategory`/`createDish`/`updateDish`/`deleteDish` are added
to the existing `MenuService` (not a new service) as plain `HttpClient` calls via
`firstValueFrom(...)`, matching `AuthService`'s existing read/write-in-one-service shape. After a
successful mutation, the component calls `menuService.categories.reload()` and/or
`menuService.dishes.reload()` (both already-existing `httpResource`s, whose `HttpResourceRef`
exposes `.reload()`) rather than optimistically patching local state — simpler, and the tables are
small enough that a refetch is cheap.

## Risks / Trade-offs

- [Depends on `add-menu-frontend`, not yet archived] → Recommend finishing that change first;
  implementing both concurrently risks merge-order confusion in `app.routes.ts`/the toolbar/
  `MenuService`. Noted explicitly in proposal.md's Impact.
- [`ThemeSettingsPage`'s "Cancel" button now leaves the whole configuration area instead of
  resetting the tab] → Accepted; fixing it is unrequested polish, see Decisions.
- [First usage of `mat-table`, `MatDialog`, `mat-tab-group`, and `mat-button-toggle-group` in this
  codebase] → Same category of low risk `add-menu-frontend` already accepted for `mat-card`/
  `mat-sidenav`/`httpResource` — no existing call site to mirror exactly, but these are standard,
  well-documented Material APIs.
- [No backend dish-count-per-category endpoint] → Computed client-side instead (see Decisions);
  acceptable since the full dishes list is already loaded for the Dishes table.
