# Tasks

## 1. Module-gating directive

- [x] 1.1 Add `frontend/src/app/core/tenant/module-enabled.directive.ts` (`AppModuleEnabledDirective`, selector `[appModuleEnabled]`, input `appModuleEnabled: string`), injecting `TenantConfigService`/`TemplateRef`/`ViewContainerRef` and reactively showing/clearing the view via `effect()` over `isModuleEnabled(...)`. Add `module-enabled.directive.spec.ts` covering: renders host content when the module is enabled, omits it when disabled, and updates correctly if the underlying config signal changes after the initial render. Verify: `ng test` passes for the new spec.

## 2. Responsive app shell and toolbar

- [x] 2.1 Convert `frontend/src/app/app.ts` from its inline template to external `app.html`/`app.scss`, mounting `<app-toolbar><router-outlet /></app-toolbar>` (the outlet nested inside the toolbar, not a sibling — see design.md). Verify: `ng test` still passes for existing specs and `ng serve` boots with routes still rendering inside the toolbar's content area.
- [x] 2.2 Add `frontend/src/app/shell/app-toolbar/` (`.ts`/`.html`/`.scss`/`.spec.ts`): a `mat-sidenav-container` shell. Inject `BreakpointObserver` (`@angular/cdk/layout`) and derive an `isMobile` signal from `Breakpoints.Handset`. Render a `mat-sidenav` (`mode="over"`, opened via a local toggle signal, shown only on mobile) and a `mat-toolbar` top bar (shown only on desktop) — both presenting the same ordered nav-button list (Menu, About us, Contact, Info; each wrapped in `*appModuleEnabled="moduleName"`) and the same auth-actions section (task 2.3). Add `data-testid` on the drawer toggle, the logo/name, and each nav button. Verify: `ng test` passes.
- [x] 2.3 In `app-toolbar`, inject `AuthService` and render: Login + Register buttons when `!authService.isAuthenticated()`; a Logout button (`authService.logout()` then navigate to `/login`) when `authService.isAuthenticated()`; and, additionally only when `authService.isAdmin()`, a Theme Settings link to `/theme-settings` — the same three fragments `HomePage` used to render, relocated here. Add `data-testid`s matching `HomePage`'s former ones (`logout-button`, `theme-settings-link`) so existing e2e selectors keep working where reasonable. Extend `app-toolbar.spec.ts` to cover: Login/Register shown when signed out, Logout shown when signed in, Theme Settings link shown only for an authenticated admin, activating Logout calls `authService.logout()` and navigates to `/login`. Verify: `ng test` passes.
- [x] 2.4 Render the tenant's `logoUrl` image (or tenant name text when `logoUrl` is null) in `app-toolbar`, from `TenantConfigService`. Verify: covered by `app-toolbar.spec.ts` (logo rendered when set, name fallback when not) and `ng test` passes.

## 3. Retire HomePage; routes and stub pages

- [x] 3.1 Delete `frontend/src/app/shell/home-page/` (component, template, styles, spec) now that its content has moved into the toolbar (tasks 2.3/2.4) with no other replacement for its theme-preview block (accepted per design.md). Verify: no remaining reference to `HomePage`/`home-page` anywhere in `frontend/src` (`grep`).
- [x] 3.2 Add `frontend/src/app/shell/about-us-page/`, `shell/contact-page/`, `shell/info-page/` — each a minimal standalone component (`<app-page-shell>` + a single `<h1>`), with a `.spec.ts` confirming the heading renders. Verify: `ng test` passes.
- [x] 3.3 Rewrite `frontend/src/app/app.routes.ts`: remove the old `''`/`HomePage` route; add `{ path: 'menu', loadComponent: ... MenuPage, canMatch: [featureEnabledGuard('Menu')] }`, `{ path: 'about-us', ... canMatch: [featureEnabledGuard('About us')] }`, `{ path: 'contact', ... canMatch: [featureEnabledGuard('Contact')] }`, `{ path: 'info', ... canMatch: [featureEnabledGuard('Info')] }` (all public, no `authGuard`); add `{ path: '', pathMatch: 'full', redirectTo: 'menu' }` and `{ path: '**', redirectTo: 'menu' }`. Keep `/login`, `/register`, `/theme-settings` as they are. Add/extend a routing spec confirming: a module route does not match when its module is disabled and does when enabled, `''` redirects to `/menu`, and an unmatched path redirects to `/menu`. Verify: `ng test` passes.

## 4. Menu feature: model, service, page

- [x] 4.1 Add `frontend/src/app/core/menu/menu.model.ts`: `MenuCategory` (`id`, `name`) and `MenuDish` (`id`, `menuCategoryId`, `name`, `description`, `price`, `isAvailable`, `imageUrl`, `weightGrams`) interfaces, mirroring the backend's `MenuCategoryResponse`/`MenuDishResponse` exactly.
- [x] 4.2 Add `frontend/src/app/core/menu/menu.service.ts`: `httpResource`-based fetch of `GET ${environment.apiBaseUrl}/api/menu/categories` and `GET ${environment.apiBaseUrl}/api/menu/dishes` (no query param — fetch all, filter client-side per design.md). Add `menu.service.spec.ts` verifying the requested URLs and that the resources expose the fetched arrays. Verify: `ng test` passes.
- [x] 4.3 Add `frontend/src/app/core/menu/menu-page/` (`.ts`/`.html`/`.scss`/`.spec.ts`): left-side category list (including an "All" option) backed by a `selectedCategoryId` signal, a `computed()` filtering the fetched dishes by that id, and one `mat-card` per dish showing image/name/description/price/weight, with an "Unavailable" badge when `isAvailable` is false. Spec covers: every category listed, selecting a category filters the shown dishes, "All"/no selection shows every dish, an unavailable dish still renders with its badge. Verify: `ng test` passes.

## 5. Update existing e2e coverage affected by the route change

- [x] 5.1 Update `e2e/pages/home-page.ts` and any tests using it (`e2e/tests/auth.spec.ts`, `e2e/tests/theme-settings.spec.ts`) to match the new reality: `/` (and post-login navigation) now lands on the menu page, not `HomePage`; the "Sign out"/"Theme settings" assertions move to target the toolbar's new elements instead. Verify: `cd e2e && npm test -- --grep "auth|theme-settings"` passes.

## 6. New end-to-end coverage

- [ ] 6.1 Add a Playwright spec under `e2e/` seeding a tenant via `createTenant(request, { enabledModules: ['Menu'] })`, creating a category and a dish through the existing Menu admin API, then verifying: the toolbar shows a Menu button and no About us/Contact/Info buttons, navigating to `/` and to an unmatched path both show the menu page, navigating to `/menu` shows that category and dish, and — for a second tenant without `Menu` enabled — the toolbar shows no Menu button. Verify: `cd e2e && npm test -- --grep menu` passes.
- [ ] 6.2 Add a Playwright spec covering the toolbar's responsive behavior (set a mobile viewport size, confirm the drawer toggle is present and the top bar is not; set a desktop viewport size, confirm the reverse) and its auth-state-driven content (Login/Register visible when signed out; Logout, and Theme Settings only for an admin, visible when signed in). Verify: `cd e2e && npm test -- --grep toolbar` passes.

## 7. Full verification sweep

- [ ] 7.1 Run `npm run lint`, `npm test`, and `npm run build` in `frontend/`, and the full e2e suite in `e2e/`. Verify: all four succeed with no regressions to any remaining existing spec (login/register/theme-settings/guards).
