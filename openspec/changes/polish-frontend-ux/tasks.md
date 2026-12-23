# Tasks

## 1. Shared notification infrastructure

- [x] 1.1 Add `frontend/src/app/shared/extract-error-message.ts`: `extractErrorMessage(err: unknown): string`, reading `(err as HttpErrorResponse)?.error?.error` first (the shape the Menu module's `BadRequest(new { error = "..." })` responses already use), falling back to `"Something went wrong. Please try again."` for anything else. Add `.spec.ts` covering: an `HttpErrorResponse` with `error.error` set returns that message; any other shape (network error, no body, unexpected structure) returns the generic fallback. Verify: `ng test` passes.
- [x] 1.2 Add `frontend/src/app/shared/ui/error-dialog/` (`ErrorDialog`, `.html`/`.spec.ts`): a `MatDialog` component taking `MAT_DIALOG_DATA` of `{ title: string; message: string }`, rendering them with a single "Close" button that calls `MatDialogRef.close()`. Spec covers: renders the given title/message, Close calls `dialogRef.close()`. Verify: `ng test` passes.
- [x] 1.3 Add `frontend/src/app/shared/notification.service.ts`: `success(message: string)` opens a `MatSnackBar` (short auto-dismiss duration); `error(message: string, title?: string)` opens `ErrorDialog` via `MatDialog` with a sensible default title (e.g. "Something went wrong"). Add `.spec.ts` covering: `success` calls `MatSnackBar.open` with the given message; `error` calls `MatDialog.open` with `ErrorDialog` and the given message/title. Verify: `ng test` passes.

## 2. Login and logout feedback

- [x] 2.1 In `login-page.ts`/`.html`: on successful login, call `notification.success('Logged in successfully')` before navigating; remove the `serverError` signal and `<app-error-message>` usage, replacing the `catch` block with `notification.error(extractErrorMessage(err))`. Update `login-page.spec.ts`'s "shows the server error when login fails" test to assert the notification service's `error` method was called instead of checking inline DOM text; add a case asserting `success` is called on the happy path. Verify: `ng test` passes.
- [x] 2.2 In `app-toolbar.ts`'s `logout()`: wrap in `try { await authService.logout(); notification.success('Logged out successfully'); } catch (err) { notification.error(extractErrorMessage(err)); } finally { closeDrawer(); await router.navigateByUrl('/login'); }` — fixing the bug where a failed server-side logout currently prevents navigation. Extend `app-toolbar.spec.ts`'s existing logout test and add a case where `authService.logout` rejects, asserting navigation to `/login` still happens and the error path is used instead of success. Verify: `ng test` passes.

## 3. Menu CRUD feedback

- [x] 3.1 In `categories-table.ts`: replace each of the three `void this.menuService.X(...)` calls (create/update/delete) with `.then(() => notification.success('...'), (err) => notification.error(extractErrorMessage(err)))`. Extend `categories-table.spec.ts` with cases for each operation's success (notification `success` called) and failure (notification `error` called with the extracted message, table state unchanged). Verify: `ng test` passes.
- [x] 3.2 In `dishes-table.ts`: same change for its three create/update/delete call sites. Extend `dishes-table.spec.ts` the same way. Verify: `ng test` passes.

## 4. Dialog spacing

- [x] 4.1 Add `category-dialog.scss`, `dish-dialog.scss`, and `confirm-dialog.scss` (none currently exist), each with `form { display: flex; flex-direction: column; gap: calc(var(--space-unit, 8px) * 2); }`, and wire each via `styleUrl` on its component. Verify: visually in browser — open each dialog and confirm fields stack with visible, even spacing (per-component unit tests don't assert computed CSS; this is a visual check, noted here rather than skipped).

## 5. Responsive layout (320px)

- [x] 5.1 In `app-toolbar.scss`: give `.tenant-name` `min-width: 0; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;` and a `max-width` sized to the mobile toolbar's remaining budget. Verify: visually in browser at a 320px viewport with a long tenant name — name truncates with an ellipsis, toolbar does not overflow.
- [x] 5.2 In `page-shell.scss`: add `@media (max-width: 599px) { padding: var(--space-unit, 8px); }` under both the base and `.wide` rules (or a single rule covering both, since `.wide` only overrides `max-width`). Verify: visually in browser at 320px — content area padding visibly shrinks, no page-level horizontal scrollbar introduced by padding alone.
- [x] 5.3 In `menu-page.scss`: add `@media (max-width: 599px)` rules — `.menu-layout` to `flex-direction: column`, `.category-list` to full-width with wrapping buttons (drop the fixed `180px`), `.dish-card` to `flex-direction: column`, `.dish-image` to `width: 100%; height: auto; max-height: 200px` (drop the fixed `160px` square). Verify: visually in browser at 320px — category list and dish cards stack vertically, no horizontal overflow, images render above dish text.
- [x] 5.4 In `categories-table.html`/`dishes-table.html`: wrap the `<table mat-table>` in `<div class="table-scroll">` with `overflow-x: auto` in each component's `.scss`. Verify: visually in browser at 320px — each table scrolls horizontally within its own bounded region; the rest of the admin configuration page does not scroll horizontally.
- [x] 5.5 In `theme-settings-page.html`/`.scss`: remove the `cols="60"` attribute from the textarea; add `width: 100%; box-sizing: border-box;` in its `.scss`. Verify: visually in browser at 320px — textarea fits within the Theme tab's width with no horizontal overflow; editing behavior unchanged.

## 6. Full verification sweep

- [x] 6.1 Run `npm run lint`, `npm test`, and `npm run build` in `frontend/`, and the full e2e suite in `e2e/`. Verify: all four succeed with no regressions to any existing spec.
- [x] 6.2 Manually verify in a browser at a 320px viewport width (devtools responsive mode or equivalent): the public menu page, the admin configuration page (all four tabs, both Categories and Dishes views), and the create/edit dialogs — confirm no unintended horizontal page-level overflow anywhere, and that the success toast / error popup both render legibly at that width too.
