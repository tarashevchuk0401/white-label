# Tasks

## 1. `MenuService` gains CRUD methods

- [ ] 1.1 Add `createCategory`, `updateCategory`, `deleteCategory`, `createDish`, `updateDish`, `deleteDish` methods to `frontend/src/app/core/menu/menu.service.ts`, each a plain `firstValueFrom(this.http.post/put/delete(...))` call against the existing Menu admin endpoints, matching `AuthService`'s shape. After each mutation resolves, call `.reload()` on `categories` and/or `dishes` as appropriate (a category mutation reloads both since dish-to-category associations can be affected by cascade delete; a dish mutation reloads only `dishes`). Add unit tests (mocking `HttpTestingController`) covering: each method sends the right method/URL/body, and each reloads the expected resource(s) afterward. Verify: `ng test` passes.

## 2. Create/update dialogs

- [ ] 2.1 Add `frontend/src/app/core/menu/category-dialog/` (`CategoryDialog`, `.html`/`.scss`/`.spec.ts`): a `MatDialog` component taking `MAT_DIALOG_DATA` of `MenuCategory | null` (null = create), a Signal Forms form with a required `name` field pre-filled when editing, closing with the submitted value via `MatDialogRef.close(...)` on success. Spec covers: pre-fills existing name when editing, empty when creating, does not close/submit when name is empty. Verify: `ng test` passes.
- [ ] 2.2 Add `frontend/src/app/core/menu/dish-dialog/` (`DishDialog`, `.html`/`.scss`/`.spec.ts`): same shape as 2.1 but for `MenuDish | null`, with a `mat-select` for `menuCategoryId` populated from `MenuService.categories.value()`, and fields for name, description, price, availability (checkbox/slide-toggle), image URL, and weight in grams — required: name, price, menuCategoryId, weightGrams; everything else optional, matching the backend's own minimal-validation stance. Spec covers: pre-fills existing values when editing, empty/default when creating, category select lists the tenant's categories, does not submit when a required field is empty. Verify: `ng test` passes.

## 3. Menu tab: sub-navigation, tables, and wiring

- [ ] 3.1 Add `frontend/src/app/core/menu/menu-admin/menu-admin.ts` (`.html`/`.scss`/`.spec.ts`): a `mat-button-toggle-group` with "Categories"/"Dishes" toggles backed by an `activeSection = signal<'categories' | 'dishes'>('categories')`, rendering the corresponding sub-component (tasks 3.2/3.3) below it. Spec covers: defaults to Categories, switching the toggle shows the other section and hides the first. Verify: `ng test` passes.
- [ ] 3.2 Add `frontend/src/app/core/menu/menu-admin/categories-table/` (`.ts`/`.html`/`.scss`/`.spec.ts`): a `mat-table` over `MenuService.categories.value()` (Name column + Edit/Delete action buttons), a "+" button opening `CategoryDialog` in create mode, Edit opening it in edit mode, Delete opening a confirmation (computing the affected dish count from `MenuService.dishes.value()` before showing it, warning only when that count is greater than zero) before calling `menuService.deleteCategory(...)`. Spec covers: table lists existing categories, create dialog result calls `createCategory`, edit dialog result calls `updateCategory`, delete confirmation shows the correct dish count for a category that has dishes and shows none for one that doesn't, confirming calls `deleteCategory`, canceling calls neither. Verify: `ng test` passes.
- [ ] 3.3 Add `frontend/src/app/core/menu/menu-admin/dishes-table/` (`.ts`/`.html`/`.scss`/`.spec.ts`): a `mat-table` over `MenuService.dishes.value()` (thumbnail, Name, Category name — resolved from `MenuService.categories.value()` by id —, Price, Weight, Available, Edit/Delete action columns), a "+" button opening `DishDialog` in create mode, Edit opening it in edit mode pre-filled, Delete opening a plain confirmation before calling `menuService.deleteDish(...)`. Spec covers: table lists existing dishes with resolved category names, create dialog result calls `createDish`, edit dialog result (including a changed category) calls `updateDish`, confirming delete calls `deleteDish`, canceling calls neither. Verify: `ng test` passes.

## 4. Admin configuration page shell

- [ ] 4.1 Add `frontend/src/app/shell/admin-config-page/about-us-tab/` and `.../info-tab/` (or similar — minimal standalone components rendering placeholder "content management coming soon" text), with specs confirming the placeholder text renders. Verify: `ng test` passes.
- [ ] 4.2 Add `frontend/src/app/shell/admin-config-page/admin-config-page.ts` (`.html`/`.scss`/`.spec.ts`): a `mat-tab-group` with a Theme tab (embeds `<app-theme-settings-page>` unchanged), a Menu tab (embeds `menu-admin` from task 3.1) wrapped in `*appModuleEnabled="'Menu'"`, an About-us tab wrapped in `*appModuleEnabled="'About us'"`, and an Info tab wrapped in `*appModuleEnabled="'Info'"`. Spec covers: Theme tab always present; Menu/About-us/Info tabs present only when their module is enabled (per `TenantConfigService` state), absent otherwise. Verify: `ng test` passes.

## 5. Routing and toolbar

- [ ] 5.1 In `frontend/src/app/app.routes.ts`, remove the `theme-settings` route entry and add a `configuration` route (`loadComponent` → `AdminConfigPage`, `canActivate: [authGuard, adminGuard]`, same guard pair the old route used). Verify: `dotnet`-equivalent `ng build` succeeds and no remaining import of the old route path exists (`grep` for `theme-settings` under `frontend/src/app/app.routes.ts`).
- [ ] 5.2 In `frontend/src/app/shell/app-toolbar/`, replace the existing admin-only "Theme Settings" link (`routerLink="/theme-settings"`, `data-testid="theme-settings-link"`) with a "Configuration" link to `/configuration`, keeping the same `*ngIf`-equivalent admin-only gating and ideally the same `data-testid` (`theme-settings-link` → rename to e.g. `configuration-link`, updating `app-toolbar.spec.ts` accordingly) so its intent stays clear. Verify: `ng test` passes for `app-toolbar.spec.ts`.
- [ ] 5.3 Delete `frontend/src/app/shell/theme-settings-page/theme-settings-page.spec.ts`'s route-level assumptions if any (the component itself is reused, not deleted — only its standalone route is gone); confirm no remaining reference to a `/theme-settings` route anywhere in `frontend/src` (`grep`). Verify: clean grep result and `ng test` passes.
- [ ] 5.4 Update `e2e/tests/theme-settings.spec.ts` (and its use of `Toolbar.themeSettingsLink` in `e2e/pages/toolbar.ts`) to target `/configuration` and the renamed testid instead of `/theme-settings`. Verify: `cd e2e && npm test -- --grep theme-settings` passes.

## 6. New end-to-end coverage

- [ ] 6.1 Add a Playwright spec seeding a tenant with `Menu` enabled and an Admin user (same DB-promotion approach already used for other admin-dependent e2e coverage — see `add-menu-frontend`'s own resolved e2e-admin question), then verifying: the toolbar shows a Configuration link, the configuration page shows Theme and Menu tabs but not About us/Info (module disabled), creating a category through the UI makes it appear in the Categories table, creating a dish under it makes it appear in the Dishes table, editing and deleting both work, and deleting a category with a dish shows the dish-count warning and removes both from their tables. Verify: `cd e2e && npm test -- --grep configuration` passes.
- [ ] 6.2 Add a Playwright spec (or extend an existing auth-focused one) confirming a non-Admin signed-in user does not see the Configuration toolbar link and is not shown the `/configuration` page when navigating directly. Verify: `cd e2e && npm test -- --grep configuration` passes with this case included.

## 7. Full verification sweep

- [ ] 7.1 Run `npm run lint`, `npm test`, and `npm run build` in `frontend/`, and the full e2e suite in `e2e/`. Verify: all four succeed with no regressions to any existing spec.

## Workflow follow-up

- Finish and archive `add-menu-frontend` before starting this change's apply workflow, per design.md's noted dependency risk.
