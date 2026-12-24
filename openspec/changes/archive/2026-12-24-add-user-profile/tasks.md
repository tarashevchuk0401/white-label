# Tasks

## 1. Backend: profile fields on the user

- [x] 1.1 Add `FirstName`, `LastName`, `PhoneNumber` (all `string?`) to
  `backend/src/Modules/Identity/Entities/ApplicationUser.cs`, with an XML comment noting they are
  optional and never set by registration (design.md Decision 4). Leave
  `ApplicationUserConfiguration` untouched — the default nullable-text mapping is intended.
  Verify: `cd backend && dotnet build` succeeds.
- [x] 1.2 Generate the migration:
  `dotnet ef migrations add AddUserProfileFields --project src/Host/WhiteLabel.Host.csproj --startup-project src/Host/WhiteLabel.Host.csproj`.
  Verify: the generated `Up` adds exactly three nullable `text` columns to `Users` with no other
  schema change, `Down` drops them, and `dotnet build` succeeds.

## 2. Backend: profile service and contracts

- [x] 2.1 Add `ProfileResponse(Guid Id, string Email, string Role, string? FirstName, string? LastName, string? PhoneNumber)`
  and `UpdateProfileRequest(string? FirstName, string? LastName, string? PhoneNumber)` to
  `backend/src/Modules/Identity/Contracts.cs`, with a comment on `Role` explaining it is a string
  rather than the `Role` enum (design.md Decision 6) and on `UpdateProfileRequest` that email and
  role are deliberately absent (Decision 5). Verify: `dotnet build` succeeds.
- [x] 2.2 Add `backend/src/Modules/Identity/Services/IProfileService.cs` +
  `ProfileService.cs`: `GetAsync(Guid userId, CancellationToken)` and
  `UpdateAsync(Guid userId, UpdateProfileRequest, CancellationToken)`, both returning
  `ProfileResponse?` (null = no such user in the resolved tenant → the controller's `404`).
  `UpdateAsync` trims each submitted value and stores whitespace-only/empty as `null`, then
  `SaveChangesAsync`. Depends only on `IUserRepository`, and adds no explicit tenant comparison —
  comment why (design.md Decision 3). Verify: `dotnet build` succeeds.
- [x] 2.3 Register `IProfileService`/`ProfileService` as scoped in
  `IdentityModule.RegisterServices`, next to the existing `IAuthService` line. Verify:
  `dotnet build` succeeds.
- [x] 2.4 Add `backend/tests/WhiteLabel.Modules.Identity.Tests/ProfileServiceTests.cs` in the
  existing Moq + Shouldly, service-layer-only style of `AuthServiceTests` (no HttpContext, no
  HTTP pipeline). Cover: read returns email/role/details for an existing user; read returns null
  for an unknown id; update replaces all three fields and saves; update with empty or
  whitespace-only values clears them to `null`; update leaves `Email`, `Role`, `PasswordHash`,
  `AccessFailedCount`, and `LockoutEnd` untouched; update returns null for an unknown id and does
  not call `SaveChangesAsync`. Verify:
  `dotnet test --filter "FullyQualifiedName~ProfileServiceTests"` passes.

## 3. Backend: profile endpoints

- [x] 3.1 Add a `Sub` constant alongside the existing claim-type constants in
  `backend/src/SharedKernel/Multitenancy/TenantClaimTypes.cs` (or a sibling constant class in
  SharedKernel if that file's name no longer fits), documenting that it stays the short `sub`
  only because `MapInboundClaims = false` is set in `IdentityModule` (design.md Decision 2).
  Verify: `dotnet build` succeeds.
- [x] 3.2 Add `backend/src/Modules/Identity/Controllers/ProfileController.cs`:
  `[ApiController] [Route("api/profile")]`, no `[RequireModule]`, with `[Authorize]`
  `GET me` and `PUT me` actions carrying `[EndpointSummary]`/`[EndpointDescription]` like
  `AuthController`'s. Each action reads the caller's id from the `sub` claim, returns `401` via
  the framework when unauthenticated, `404` when the service returns null, and `200` with the
  `ProfileResponse` otherwise — the action body does nothing but translate claim → service call →
  response. Verify: `dotnet build` and `dotnet format --verify-no-changes` both pass.
- [x] 3.3 Add `backend/tests/WhiteLabel.Host.IntegrationTests/ProfileEndpointsTests.cs` against
  `WhiteLabelApiFactory` (real Postgres, real JWT auth — deliberately not a hand-built
  `ClaimsPrincipal`, see design.md Risks). Cover: register + login, then `GET /api/profile/me`
  returns that user's email and role with null details; `PUT /api/profile/me` returns the updated
  values and a subsequent `GET` still returns them; `PUT` with empty strings clears the fields;
  both verbs return `401` with no bearer token; two users in one tenant each see only their own
  profile; a token issued for tenant A used against tenant B returns `404`/`401` rather than
  tenant B data. Verify:
  `dotnet test tests/WhiteLabel.Host.IntegrationTests --filter "FullyQualifiedName~ProfileEndpointsTests"`
  passes (Docker required).

## 4. Frontend: profile model and service

- [x] 4.1 Add `frontend/src/app/core/profile/profile.model.ts`: `Profile`
  (`id`, `email`, `role`, `firstName`, `lastName`, `phoneNumber`) and `ProfileUpdate`
  (`firstName`, `lastName`, `phoneNumber`), mirroring `ProfileResponse`/`UpdateProfileRequest`
  exactly. Verify: `cd frontend && npm run build` succeeds.
- [x] 4.2 Add `frontend/src/app/core/profile/profile.service.ts`: an `httpResource<Profile>` over
  `GET ${environment.apiBaseUrl}/api/profile/me` plus an `update(profile: ProfileUpdate)` that
  `PUT`s to the same URL and writes the returned profile back into the resource (design.md
  Decision 8). Add `profile.service.spec.ts` covering the requested URL and method for both, and
  that a successful update replaces the resource's value without re-fetching. Verify:
  `npm test` passes for the new spec.

## 5. Frontend: profile page and tabs

- [x] 5.1 Add `frontend/src/app/features/profile/profile-page/` (`.ts`/`.html`/`.spec.ts`): a
  `mat-tab-group` inside `app-page-shell` with a "User Info" tab (first, selected) and a
  "History of orders" tab, each with a `data-testid`, following `admin-config-page`'s structure.
  Spec covers: both tabs present, User Info selected initially. Verify: `npm test` passes.
- [x] 5.2 Add `frontend/src/app/features/profile/profile-page/order-history-tab/` as a bare
  placeholder component mirroring `shell/admin-config-page/info-tab/` (one line of text with a
  `data-testid`, no injected services), with a spec asserting the placeholder renders. Verify:
  `npm test` passes.
- [x] 5.3 Add `frontend/src/app/features/profile/profile-page/user-info-tab/`
  (`.ts`/`.html`/`.scss`/`.spec.ts`): injects `ProfileService`, derives the Signal Forms model from
  the resource via `linkedSignal`, builds the form with `form()` over first name / last name /
  phone number (all optional, length hints only — design.md Decision 7), renders email and role
  read-only, and gates the template on the resource's status (existing `ErrorMessage` component on
  failure). Save calls `ProfileService.update`, then `NotificationService.success` on success or
  `NotificationService.error(extractErrorMessage(err))` on failure. Spec covers: fetched values
  populate the fields; email and role render read-only (no input bound to them); saving sends the
  edited values; a successful save shows a success toast and the tab shows the server's returned
  values; a failed save shows an error popup and leaves the user's entered values in the form; a
  failed load shows the error component instead of an empty form. Verify: `npm test` passes.

## 6. Frontend: cart placeholder and routes

- [x] 6.1 Add `frontend/src/app/shell/cart-page/` as a bare placeholder component (same pattern as
  task 5.2) with a spec asserting the placeholder renders. Verify: `npm test` passes.
- [x] 6.2 Add `{ path: 'profile', loadComponent: … ProfilePage, canActivate: [authGuard] }` and
  `{ path: 'cart', loadComponent: … CartPage, canActivate: [authGuard] }` to
  `frontend/src/app/app.routes.ts`, above the `''`/`**` redirects and deliberately without
  `featureEnabledGuard` (design.md Decision 10 — add a brief comment saying so). Extend
  `app.routes.spec.ts`: both routes exist with `authGuard` and no `canMatch`, and both are
  lazy-loaded. Verify: `npm test` passes.

## 7. Frontend: toolbar account menu

- [x] 7.1 Rework `frontend/src/app/shell/app-toolbar/app-toolbar.html`: declare one
  `<mat-menu #accountMenu>` at template root and replace `authActionsTpl`'s Login/Register/Logout
  buttons with a single account icon button (`[matMenuTriggerFor]="accountMenu"`, an accessible
  label, `data-testid="toolbar-account-menu-trigger"`) whose menu holds Login + Register when
  signed out and Profile + Cart + Logout when signed in — keeping the existing
  `toolbar-login-link`, `toolbar-register-link`, and `logout-button` test ids on the corresponding
  `mat-menu-item`s, and adding `toolbar-profile-link`/`toolbar-cart-link`. Leave the admin
  `configuration-link` a sibling `mat-button` outside the menu (design.md Decision 9). Add
  `MatMenuModule` to the component's imports and keep `logout()` unchanged. Verify:
  `npm run build` succeeds and the menu opens in `npm start`.
- [x] 7.2 Update `app-toolbar.spec.ts` for the new structure: account trigger always present;
  Login and Register in the opened menu when signed out with no Profile/Cart/Logout; Profile,
  Cart, and Logout when signed in with no Login/Register; Configuration still rendered outside the
  menu for an authenticated admin and absent for a non-admin; activating Logout still calls
  `authService.logout()` and navigates to `/login`. Verify: `npm test` passes.
- [x] 7.3 Adjust `app-toolbar.scss` only as far as the icon-button trigger needs (the drawer's
  stacked auth column now holds one control). Verify: at a 320px viewport the toolbar still does
  not overflow horizontally (`responsive-layout` spec), checked in the running dev server.

## 8. End-to-end coverage

- [x] 8.1 Update `e2e/pages/toolbar.ts`: add `accountMenuTrigger` and an `openAccountMenu()`
  helper, add `profileLink`/`cartLink` locators, and keep `loginLink`/`registerLink`/`logoutButton`
  pointing at their (now menu-hosted) test ids. Update `e2e/tests/auth.spec.ts` and
  `e2e/tests/admin-config.spec.ts` to open the account menu before asserting on those entries,
  leaving the `configurationLink` assertions as they are. Also updates
  `e2e/tests/theme-settings.spec.ts` (not named in the original task but it also asserts on
  `toolbar.logoutButton` directly, same fix) since task 9.3 requires it still passing. Verify:
  `cd e2e && npm test -- --grep "auth|admin-config|theme-settings"` passes.
- [x] 8.2 Add `e2e/tests/profile.spec.ts` using the existing `authenticatedPage`/`tenant`/
  `credentials` fixtures: open the account menu and navigate to Profile; confirm the User Info and
  History of orders tabs; fill first name, last name, and phone number, save, confirm the success
  toast; reload the page and confirm the saved values are still shown; confirm the email field
  shows the registered email and is not editable; select History of orders and confirm the
  placeholder; navigate to Cart from the menu and confirm its placeholder. Also assert a
  signed-out visitor navigating directly to `/profile` lands on the login page. Verify:
  `cd e2e && npm test -- --grep profile` passes.

## 9. Full verification sweep

- [x] 9.1 Backend: `cd backend && dotnet build`, `dotnet format --verify-no-changes`,
  `dotnet test`, and `dotnet test tests/WhiteLabel.Host.IntegrationTests` (Docker up). Verify: all
  four succeed with no regression in `AuthEndpointsTests`, `AuthServiceTests`, or
  `OpenApiDocumentTests`.
- [x] 9.2 Frontend: `cd frontend && npm run lint`, `npm test`, `npm run build`. Verify: all three
  succeed with no regression in the login/register/guard/toolbar/admin-config specs.
- [x] 9.3 Full e2e suite: `docker compose up -d`, then `cd e2e && npm test`. Verify: the whole
  suite passes, including the previously existing auth, theme-settings, and admin-config specs.
