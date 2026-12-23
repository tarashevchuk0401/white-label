# Proposal

## Why

The frontend was built across several rapid changes (`add-menu-frontend`, `add-admin-config-page`)
with zero attention paid to narrow viewports — there's not a single `@media` query anywhere in the
app's stylesheets — and zero user-facing feedback on whether an action actually succeeded or
failed. A direct audit confirms two concrete classes of problems: (1) several layouts (the public
menu page, the admin Categories/Dishes tables, the theme-editor textarea) use fixed pixel widths
that overflow well before 320px, and the three CRUD dialogs have no `.scss` at all, so their
`mat-form-field`s aren't guaranteed to stretch the way login/register's already do; (2) every menu
CRUD call (create/update/delete category or dish) can fail silently — the promise rejects with
nothing catching it, so a duplicate name or a network error currently produces an unhandled
rejection and zero UI feedback, while login/logout give no confirmation of success at all.

## What Changes

- **Responsive layout, 320px minimum**: fix the public menu page's category-list/dish-card layout
  (currently needs ~404px, only has ~272px of budget inside `page-shell`), wrap the admin
  Categories/Dishes tables in a horizontal-scroll container (per explicit decision — not a
  mobile card redesign), fix the toolbar's tenant-name overflow (no truncation today), fix the
  theme-settings textarea's fixed `cols="60"` intrinsic width, and reduce `page-shell`'s padding on
  narrow viewports to free up usable content width.
- **Dialog spacing**: add `.scss` to `category-dialog`, `dish-dialog`, and `confirm-dialog` — none
  currently have one. The concrete, load-bearing fix is giving each dialog's `<form>` the same
  `display: flex; flex-direction: column; gap: var(--space-unit, 8px)` that login/register already
  rely on to stretch their `mat-form-field`s; without it, field stretching isn't guaranteed at all,
  not just "a bit cramped."
- **Success toasts** (`MatSnackBar`, unused anywhere in the app today, zero new dependencies) for:
  login, logout, and all six menu CRUD operations (create/update/delete category, create/
  update/delete dish).
- **Error popup** (a new `MatDialog`-based component, matching the user's explicit word "popup"
  rather than another toast) for a failure of any of those same operations — scoped to exactly the
  list above, not a blanket rewrite of every API call's error handling in the app (see design.md's
  Non-Goals for what's explicitly excluded and why).
- A real bug surfaces and gets fixed as part of this: `app-toolbar.ts`'s `logout()` currently
  cannot reach its own `navigateByUrl('/login')` call if the backend logout request fails, even
  though the local access token is already cleared by that point — this change makes logout always
  navigate to `/login` (toast on full success, popup if the server call failed) since the user is
  effectively logged out locally either way.

## Capabilities

### New Capabilities
- `responsive-layout`: the app renders usably down to a 320px viewport width, with no
  horizontally-overflowing content outside of deliberately-scrollable containers (the admin
  tables).
- `operation-feedback`: every login, logout, and menu-category/dish create/update/delete shows a
  success toast or an error popup, instead of succeeding/failing silently.

### Modified Capabilities
(none — `admin-configuration`/`menu-admin-management`/`user-authentication` are modified only in
implementation, not in their existing documented requirements; see Impact)

## Impact

- **New code**: `shared/notification.service.ts` (wraps `MatSnackBar` for success, opens the new
  error dialog for failure), `shared/ui/error-dialog/` (a new, minimal acknowledgement dialog —
  title + message + Close), a small shared `extractErrorMessage(err: unknown): string` helper.
- **Styling-only changes**: new `.scss` for `category-dialog`/`dish-dialog`/`confirm-dialog`;
  updated `.scss` for `app-toolbar` (tenant-name truncation), `menu-page` (responsive category
  list + dish card), `page-shell` (narrow-viewport padding), `theme-settings-page` (textarea
  width), `categories-table`/`dishes-table` (scroll wrapper).
- **Behavior changes**: `app-toolbar.ts`'s `logout()`, `login-page.ts`'s submit handler,
  `categories-table.ts`/`dishes-table.ts`'s six CRUD call sites — each gets a success/error
  notification call; the logout bug fix described above.
- **Explicitly unchanged**: `register-page.ts`'s existing inline `serverError`/`ErrorMessage`
  display, `theme-settings-page.ts`'s JSON-validation error display and its (separately
  pre-existing, not introduced here) unhandled-save-failure gap — neither was named in the
  request's operation list, so both are left exactly as they are. `ErrorMessage` and `ConfirmDialog`
  are reused, not replaced.
- **No backend changes.**
