# Tasks

## 1. Shared UI components

- [x] 1.1 Create `shared/ui/page-shell/page-shell.ts` (+ `.html`, `.scss`) per design.md Decision 1 (centered max-width container, `--space-unit`-based padding, single `<ng-content />`); add `page-shell.spec.ts` asserting projected content renders inside the component.
- [x] 1.2 Create `shared/ui/error-message/error-message.ts` (+ `.html`, `.scss`) per design.md Decision 2 (`message`/`testId` inputs, renders nothing when `message` is null); add `error-message.spec.ts` covering both the null case (nothing rendered) and the set case (text and `data-testid` both present).

## 2. Extract home-page into its own folder

- [x] 2.1 Move `shell/home-page.ts` into `shell/home-page/home-page.ts`, extracting its inline `template` into `home-page.html` and inline `styles` into `home-page.scss` (`templateUrl`/`styleUrl`), wrapping the page content in `<app-page-shell>` and adding the card treatment from design.md Decision 4 to the "Your theme" section; verify `npm run build` succeeds and every existing `data-testid` in the rendered output is unchanged (`home-heading`, `logout-button`, `theme-settings-link`, `theme-summary`, `theme-primary-color`, `theme-secondary-color`, `theme-heading-font`, `theme-body-font`, `theme-spacing-unit`, `theme-spacing-demo`).
- [x] 2.2 Add `home-page.spec.ts`: renders the tenant name/colors/fonts/spacing from a seeded `TenantConfigService`, shows the "Theme settings" link only when `AuthService.isAdmin()` is true, and calls `AuthService.logout()` + navigates to `/login` on sign-out.

## 3. Extract theme-settings-page into its own folder

- [x] 3.1 Move `shell/theme-settings-page.ts` into `shell/theme-settings-page/theme-settings-page.ts`, extracting inline `template`/`styles` into `theme-settings-page.html`/`.scss`, wrapping content in `<app-page-shell>`, replacing the inline error `<p>` with `<app-error-message [message]="errorMessage()" testId="theme-settings-error" />`, and adding the card treatment from design.md Decision 4 around the JSON editor; move `theme-settings-page.spec.ts` alongside it, updating its import path only (assertions unchanged).
- [x] 3.2 Update `app.routes.ts`'s lazy `import('./shell/theme-settings-page')` to the new path; verify `npm run build` succeeds and `theme-settings-page.spec.ts` still passes from its new location.

## 4. Error-state consistency in the auth pages

- [x] 4.1 Replace `login-page.html`'s `<p class="form-error" data-testid="login-error">` with `<app-error-message [message]="serverError()" testId="login-error" />`; wrap the form in `<app-page-shell>`; add `login-page.spec.ts` covering: required/invalid-email validation messages appear, a failed login shows the server error via the new component, and a successful login navigates to `/`.
- [x] 4.2 Replace `register-page.html`'s unstyled, untagged `<p class="form-error">` with `<app-error-message [message]="serverError()" testId="register-error" />` (new testid — none existed before); wrap the form in `<app-page-shell>`; add `register-page.spec.ts` mirroring 4.1's cases (validation messages, server-error display, successful register-then-login navigates to `/`). Also added `register-email`/`register-password`/`register-submit` testids (previously none existed), matching `login-page`'s pattern and needed to target the fields cleanly in the new spec.

## 5. Coverage for existing guards, interceptor, and tenant-config state

- [x] 5.1 Add `auth.guard.spec.ts` (mirroring `admin.guard.spec.ts`'s `TestBed.runInInjectionContext` shape): authenticated → `true`; not authenticated → a `UrlTree` to `/login`.
- [x] 5.2 Add `feature-enabled.guard.spec.ts`: module present in `TenantConfigService`'s held config's `enabledModules` → `true`; absent → `false`.
- [x] 5.3 Add `auth.interceptor.spec.ts` using `HttpTestingController` per design.md Decision 5: a request gets `Authorization: Bearer <token>` attached when `AuthService.accessToken` is set; a response with status 401 triggers exactly one call to `AuthService.refresh()` followed by one retry of the original request; if `refresh()` resolves to `null`, the original 401 propagates to the caller (no retry loop).
- [x] 5.4 Add `tenant-config.service.spec.ts`: `setConfig` updates the `config` signal; `isModuleEnabled` returns `true`/`false` correctly for a module present/absent in `enabledModules`, and `false` before any config is set.

## 6. Final verification

- [x] 6.1 Run `npm test -- --watch=false`, `npm run build`, and `npm run lint` from `frontend/`; all must pass with the new/moved files.
- [x] 6.2 Run the full Playwright suite from `e2e/` (`npx playwright test`) unmodified; confirm `auth.spec.ts` and `theme-settings.spec.ts` still pass, since every `data-testid` they depend on is unchanged — this is the acceptance check that the layout/extraction work introduced no behavior change.
