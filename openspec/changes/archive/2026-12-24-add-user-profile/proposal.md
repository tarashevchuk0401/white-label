# Proposal

## Why

A signed-in user currently has no view of their own account: the only thing the app knows about a
user is the email and role it decodes out of the access token, and the toolbar's auth area is a
flat row of Login/Register/Configuration/Logout buttons that grows every time an account-related
destination is added. There is no place to put per-user information, and nothing to attach future
account-scoped features (order history, cart) to.

## What Changes

- **Backend — profile fields on the user.** `ApplicationUser` gains three nullable columns —
  `FirstName`, `LastName`, `PhoneNumber` — with an EF Core migration. Nullable because every user
  registered so far has none, and registration still asks only for email and password.
- **Backend — a profile API in the Identity module.** New `ProfileController` (`/api/profile/me`)
  with `GET` (read the caller's own profile) and `PUT` (replace the editable fields), behind a new
  `IProfileService`/`ProfileService`, reusing the existing `IUserRepository`. Both actions are
  `[Authorize]`; the caller is identified by the access token's `sub` claim, and the existing
  tenant query filter keeps a token from one tenant from reaching another tenant's user. Email and
  role are returned but **not** editable through this endpoint, and there is no password change in
  this change.
- **Frontend — an account menu in the toolbar.** The toolbar's separate Login/Register/Logout
  buttons are replaced by one `mat-menu` opened from an account icon button: Login and Register
  when signed out; Profile, Cart, and Logout when signed in. The admin-only Configuration link
  stays a separate toolbar button, unchanged. The menu is available in both the desktop top bar and
  the mobile drawer, same as the buttons it replaces.
- **Frontend — a Profile page.** New authenticated route `/profile` rendering a `mat-tab-group`
  with two tabs: **User Info** (implemented) and **History of orders** (placeholder text, the same
  way the admin config page's About us/Info tabs are placeholders today).
- **Frontend — User Info tab.** A Signal Form over first name, last name, and phone number, with
  email and role shown read-only, loading from `GET /api/profile/me` and saving via
  `PUT /api/profile/me`, with a success toast / error popup through the existing
  `NotificationService`.
- **Frontend — a Cart placeholder.** New route `/cart` rendering placeholder text only, so the
  menu's Cart entry navigates somewhere real. No cart model, no backend, no API.
- No change to registration, login, refresh, logout, lockout, or role assignment.

## Capabilities

### New Capabilities
- `user-profile`: a signed-in user reading and updating their own profile — the profile fields
  themselves, the API that serves them to their owner only, and the profile page that presents
  them alongside placeholders for future account-scoped areas.
- `account-navigation`: how a user reaches authentication actions and account-scoped destinations
  from the app shell — one consolidated account menu rather than a growing row of toolbar buttons,
  plus the reachability rules for the destinations behind it.

### Modified Capabilities
- `operation-feedback`: adds the profile-save case to the existing "every operation gets a visible
  success or failure signal" family — a success toast on a saved profile, an error popup on a
  failed save. No existing requirement in that spec changes.

Note on an unsynced overlap: the in-progress `add-menu-frontend` change carries a not-yet-synced
delta for a `tenant-module-navigation` capability whose "Toolbar shows authentication actions based
on sign-in state" requirement describes Login/Register/Logout as toolbar actions. That requirement
stays satisfied — those actions remain in the toolbar, now inside its account menu — but when that
change is synced or archived, its auth-actions requirement and `account-navigation`'s menu
requirements will need reconciling into one. No requirement in `openspec/specs/` describes the
toolbar's auth actions today, so there is nothing to write a delta against in this change.

## Impact

- **Backend, new code**: `src/Modules/Identity/Controllers/ProfileController.cs`,
  `src/Modules/Identity/Services/IProfileService.cs` + `ProfileService.cs`, profile request/response
  records in `src/Modules/Identity/Contracts.cs`, one DI line in `IdentityModule.RegisterServices`,
  a new migration under `src/Host/Migrations/`, and
  `tests/WhiteLabel.Modules.Identity.Tests/ProfileServiceTests.cs` plus profile coverage in
  `tests/WhiteLabel.Host.IntegrationTests/`.
- **Backend, modified**: `src/Modules/Identity/Entities/ApplicationUser.cs` (three new properties).
  `ApplicationUserConfiguration` needs no change — the new columns follow EF's default nullable-text
  convention, matching how every other string column in this codebase is mapped.
- **Backend, reused as-is**: `IUserRepository` (already has `FindByIdAsync`/`SaveChangesAsync`),
  the tenant global query filter, `TenantSaveChangesInterceptor`, JWT bearer auth.
- **Frontend, new code**: `core/profile/` (profile model + service),
  `features/profile/profile-page/` (tab shell), its `user-info-tab/` and `order-history-tab/`,
  `shell/cart-page/`, two new route entries in `app.routes.ts`.
- **Frontend, modified**: `shell/app-toolbar/` (`.ts`/`.html`/`.scss`/`.spec.ts`) — the auth-actions
  template fragment becomes a `mat-menu`.
- **Frontend, reused as-is**: `AuthService` (`isAuthenticated`/`isAdmin`/`logout`), `authGuard`,
  `auth.interceptor`, `PageShell`, `NotificationService`, `extractErrorMessage`, Material's
  existing theming.
- **E2E, modified**: `e2e/pages/toolbar.ts` (its `loginLink`/`registerLink`/`logoutButton`
  locators now sit behind a menu trigger) and any test asserting on them
  (`e2e/tests/auth.spec.ts`, `e2e/tests/admin-config.spec.ts`).
- **E2E, new**: a profile spec covering the account menu and the User Info save round-trip.
- **Database**: one additive migration (three nullable columns on `Users`). No data backfill, no
  breaking change.
- **Dependencies**: none added — `MatMenuModule` and `MatTabsModule` both ship with the already
  installed `@angular/material`.
