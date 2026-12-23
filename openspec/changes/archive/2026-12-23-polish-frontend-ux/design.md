# Design

## Context

See `proposal.md` for motivation. A direct audit (reading Material's own compiled CSS, not
guessing) found:

- `Breakpoints.Handset` (`@angular/cdk/layout`, already used by `app-toolbar.ts`) resolves to
  `(max-width: 599.98px) and (orientation: portrait), (max-width: 959.98px) and (orientation: landscape)`
  — this reliably covers 320px, so the toolbar's desktop/mobile switch itself is already correct.
  The toolbar's actual 320px risk is unbounded tenant-name text (`white-space: nowrap` from
  Material's own `.mat-toolbar-single-row`, no `min-width: 0`/`text-overflow` on `.tenant-name`).
- `page-shell.scss`'s `padding: calc(var(--space-unit, 8px) * 3)` (24px/side, both the default and
  `wide` variants — `wide` only overrides `max-width`) leaves ~272px of content budget at 320px.
  `menu-page`'s `.category-list { flex: 0 0 180px }` plus `.dish-card`'s fixed `160px` image need
  ≥404px between them — a guaranteed overflow, not a close call.
- `dishes-table` (7 columns including a 48px thumbnail) needs roughly 673px by Material's own
  per-cell padding (`16px` each side, `24px` on the table's outer edges) — over 2× the viewport —
  and neither table is wrapped in any scroll container today, so the overflow currently bleeds onto
  the whole page rather than staying scoped to the table.
- `theme-settings-page.html`'s `<textarea ... cols="60">` has a fixed intrinsic width
  (~500–600px) entirely independent of viewport, with no `width` rule in its `.scss` to override it.
- None of the three dialogs (`category-dialog`, `dish-dialog`, `confirm-dialog`) have a `.scss` file
  or a `styleUrl` at all. Material's dialog *panel* is already responsive on its own (a built-in
  small-viewport media query clamps `max-width` to `calc(100vw - 32px)`) — the actual gap is that
  `mat-form-field` is `inline-flex` with no `width: 100%` of its own; `login-page`/`register-page`
  only get full-width fields because their `<form>` is `display: flex; flex-direction: column`,
  which stretches children via flex's default `align-items: stretch`. The dialogs' plain `<form>`
  has no such rule, so field stretching isn't guaranteed, not merely "a bit tight."
- `MatSnackBar` is part of the already-installed `@angular/material` package, unused anywhere in
  this app today (confirmed via full-codebase grep) — zero new dependencies, zero existing
  convention to reconcile.
- Every menu CRUD call site (`categories-table.ts`, `dishes-table.ts`) currently does
  `void this.menuService.createCategory(...)` etc. with no `.then()`/`.catch()` — `MenuService`'s
  methods reject on any HTTP error exactly as `firstValueFrom` normally does, so a failed request
  today is a silent unhandled promise rejection with no UI consequence at all.
- `--space-unit` (default 8px, tenant-overridable) is the one spacing token used everywhere via
  `calc()` — every styled file in the app already follows this convention, never a bare pixel
  literal for spacing (only for genuinely fixed asset dimensions like the dish image or drawer
  width).

## Goals / Non-Goals

**Goals:**
- No horizontal overflow of page content at a 320px viewport, outside of the admin tables'
  deliberate scroll containers.
- Dialog `mat-form-field`s reliably stretch and have consistent vertical spacing, reusing
  `--space-unit`.
- A toast confirms success, and a popup reports failure, for exactly: login, logout, create/
  update/delete category, create/update/delete dish.
- Fix the logout-can't-navigate-on-server-error bug surfaced while wiring its feedback.

**Non-Goals:**
- No mobile card-redesign of the admin tables — horizontal scroll only, per explicit decision.
- No change to `register-page`'s or `theme-settings-page`'s existing error display — neither was
  named in the request; `theme-settings-page.save()`'s own unhandled-rejection gap on the HTTP call
  (separate from its already-handled JSON-parse error) is a pre-existing issue this change does not
  fix, to keep scope to the literal operation list given.
- No redesign of `ErrorMessage` or `ConfirmDialog` — both are reused as-is; the new error popup is
  a distinct, new component for a distinct purpose (acknowledging an async operation's failure, not
  inline field validation and not a yes/no confirmation).
- No toast/popup for register, theme-settings save, or any other request not on the given list.
- No retry logic, offline handling, or queuing of failed requests — show the error and stop.
- No backend changes.

## Decisions

### A narrow-viewport breakpoint of 599px, matching CDK's `Breakpoints.Handset`, used consistently
Anywhere this change adds a plain CSS `@media (max-width: 599px)` query (menu-page, page-shell,
toolbar tenant-name), it uses the same cutoff `Breakpoints.Handset` already uses at the TypeScript
level in `app-toolbar.ts` — one mental model for "mobile" app-wide, not a second, differently-tuned
breakpoint invented per file.

### `menu-page`: category list and dish cards switch to a stacked (column) layout below 599px
`.menu-layout` gets `flex-direction: column` (from `row`) under the breakpoint, so the category
list no longer competes with the dish list for horizontal space — it becomes a full-width,
horizontally-wrapping row of buttons above the dish list instead of a 180px fixed sidebar.
`.dish-card` gets `flex-direction: column` under the same breakpoint, with `.dish-image` switching
from a fixed `160px` square to `width: 100%; height: auto; max-height: 200px` — image above, text
below, the standard responsive-card pattern. Alternative considered: shrinking the fixed widths
instead of stacking (e.g. a smaller image, narrower sidebar) — rejected because partial shrinking
still leaves two competing horizontal regions fighting over ~272px; stacking removes the
competition entirely rather than making it marginally less bad.

### `page-shell`: padding drops to one `--space-unit` (not three) below 599px
`.page-shell` (and `.page-shell.wide`, which only overrides `max-width`) gets
`padding: var(--space-unit, 8px)` under the breakpoint instead of `calc(var(--space-unit, 8px) * 3)`
— recovers 32px of width (16px/side) exactly where it's scarcest, while every wider viewport is
unaffected.

### Toolbar: tenant name gets `min-width: 0`, `white-space: nowrap`, `overflow: hidden`, `text-overflow: ellipsis`, and a `max-width`
Mirrors the standard CSS truncation triad, plus `min-width: 0` so the flex item is actually allowed
to shrink below its content size in the first place (a bare `max-width` alone doesn't shrink a flex
item without this). `max-width` is a `calc()` off `--space-unit` sized for the mobile toolbar's
known remaining budget (~240px after the hamburger button and gaps), not a magic number.

### Admin tables: each wrapped in a `div.table-scroll { overflow-x: auto }`, not redesigned
Per the explicit decision on how the admin tables should behave at 320px: horizontal scroll, not a
mobile-specific stacked-card layout. The table itself is untouched; only `categories-table.html`/
`dishes-table.html` gain a wrapping `<div>` so overflow is contained to the table's own scroll
region instead of bleeding onto the whole page (today, with no wrapper at all, it does the latter).

### `theme-settings-page`'s textarea: drop `cols="60"`, add `width: 100%; box-sizing: border-box`
The `cols` attribute gives the element an intrinsic character-based width completely independent
of its container; removing it and sizing via CSS instead makes the textarea responsive like every
other element on the page, with no change to its editing behavior.

### Dialogs: each gets a `.scss` reusing login/register's exact `<form>` flex idiom
`form { display: flex; flex-direction: column; gap: calc(var(--space-unit, 8px) * 2); }` in each of
`category-dialog.scss`, `dish-dialog.scss`, `confirm-dialog.scss` (added via each component's
`styleUrl`, which none currently has). This is the fix for `mat-form-field` stretching reliably,
not merely cosmetic breathing room — Material's dialog panel itself is already responsive (a
built-in small-viewport media query), so no change is needed there.

### A new `NotificationService` wraps `MatSnackBar` (success) and a new `ErrorDialog` (failure)
`shared/notification.service.ts`: `success(message: string)` opens a `MatSnackBar` with a short
auto-dismiss duration; `error(message: string)` opens `shared/ui/error-dialog/ErrorDialog` via
`MatDialog` — a title, the message, and a single "Close" button, distinct from `ConfirmDialog`
(which asks yes/no) and from `ErrorMessage` (which is inline, field-adjacent, and has no concept of
a transient async operation). Alternative considered: a snackbar for errors too (simpler, one
mechanism) — rejected because the user explicitly asked for errors "in popup," which reads as a
deliberate request for a modal the admin must acknowledge, not a transient toast that can be missed.

### Error messages: prefer the backend's own `{ error: "..." }` body, fall back to a generic message
A small `extractErrorMessage(err: unknown): string` helper (alongside `NotificationService`) reads
`(err as HttpErrorResponse)?.error?.error` first — the exact shape the Menu module's own
`BadRequest(new { error = "..." })` responses already use (e.g. "The referenced menu category does
not exist for this tenant.") — and falls back to a generic "Something went wrong. Please try
again." for anything else (network failure, 500s, unexpected shapes). No backend change needed;
this only reads a response shape the backend already produces.

### Menu CRUD call sites: replace `void menuService.X(...)` with `.then(onSuccess, onError)`
Each of the six call sites in `categories-table.ts`/`dishes-table.ts` becomes
`this.menuService.createCategory(...).then(() => notification.success('...'), (err) => notification.error(extractErrorMessage(err)))`
(same shape for update/delete, category/dish) — this is also the actual bug fix for the
previously-unhandled rejection, not purely additive UX.

### Logout: wrap in try/catch, always navigate to `/login`, toast or popup depending on outcome
```ts
protected async logout(): Promise<void> {
  try {
    await this.authService.logout();
    this.notification.success('Logged out successfully');
  } catch (err) {
    this.notification.error(extractErrorMessage(err));
  } finally {
    this.closeDrawer();
    await this.router.navigateByUrl('/login');
  }
}
```
Moving the navigation into `finally` is the fix for the bug in Risks: today, a thrown error from
`authService.logout()` (the server-side revoke call failing) prevents the subsequent
`navigateByUrl('/login')` from ever running, even though `AuthService.logout()`'s own `finally`
block has already cleared the local access token — leaving the UI in a confusing half-logged-out
state. With this change, the user always lands on `/login`; the only difference on failure is which
notification they see.

### Login: server-error path moves from inline `app-error-message` to the new error popup
`login-page.ts`'s existing `serverError` signal and `login-page.html`'s
`<app-error-message [message]="serverError()" .../>` are removed; the `catch` block in `onSubmit()`
calls `notification.error(extractErrorMessage(err))` instead, and the success path calls
`notification.success('Logged in successfully')` before navigating. Client-side Signal Forms
validation (required/`email` format) is untouched — it's a different, pre-submission concern, not
a server response. `register-page.ts` is explicitly not touched (see Non-Goals); its own inline
`serverError`/`ErrorMessage` stays exactly as-is.

## Risks / Trade-offs

- [The error-popup scope is read as "same list as the success toasts," not a blanket app-wide
  policy] → Explicit, stated assumption (see proposal.md); flagged for the user to correct if they
  meant something broader (e.g. register, theme-settings save).
- [Removing `login-page`'s inline error display changes an already-tested, already-shipped UX
  pattern] → Deliberate, since the user explicitly asked for popups for errors; `login-page.spec.ts`
  needs updating accordingly (tracked in tasks.md), and this is the one existing behavior this
  change knowingly changes rather than purely adds to.
- [Stacking `menu-page`'s layout at 599px is a visible design change on real mobile devices, not
  just an internal fix] → Accepted; the alternative (overflowing content) is strictly worse, and
  599px matches the breakpoint already in use for the toolbar, so nothing new is introduced
  conceptually.
- [`MatSnackBar`'s default styling may not pick up tenant colors as automatically as
  `--mat-sys-*`-driven components, since snackbars have their own theming tokens] → Low risk,
  verify visually during implementation; if tenant branding doesn't apply by default, that's a
  follow-up polish item, not a functional blocker for the core success/failure signal.
