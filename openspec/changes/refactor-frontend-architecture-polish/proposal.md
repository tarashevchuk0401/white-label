# Proposal

## Why

The frontend has accumulated inconsistency as it grew: two pages (`home-page`, `theme-settings-page`)
carry large inline templates/styles instead of following the `templateUrl` + folder-per-component
pattern the auth pages already use, several pages are completely unstyled (no layout container, no
spacing system, no card grouping — content runs flush to the browser edge), the planned `shared/ui`
and `features/` layers exist but are empty, and test coverage is concentrated only in the most
recently-touched files (`auth.service`, `admin.guard`, `tenant-theme.service`,
`theme-settings-page`), leaving the rest of the app (both auth pages, `home-page`, both guards, the
auth interceptor, `tenant-config.service`) with none. This is a cleanup pass to fix those four things
together, since the template-extraction and folder-per-component work is also what makes the
styling and testing work land cleanly.

## What Changes

- **Template/style extraction**: `home-page` and `theme-settings-page` move out of their large
  inline `template`/`styles` strings into `templateUrl`/`styleUrl` files, each getting its own
  folder (`home-page/`, `theme-settings-page/`) to match the existing `login-page/`/`register-page/`
  convention. `app.ts`'s one-line `<router-outlet />` template is left inline — it's the one
  genuinely trivial case.
- **Two new shared presentational components** (populating the previously-empty `shared/ui/`):
  - `PageShell`: a centered, max-width, consistently-padded container (using `--space-unit`) wrapped
    around every routed page's content, replacing the current flush-left, unconstrained layout.
  - `ErrorMessage`: replaces the three independently-styled (two of them entirely unstyled)
    `<p class="form-error">`/`<p class="error">` blocks in `login-page`, `register-page`, and
    `theme-settings-page` with one consistently-styled component, preserving existing
    `data-testid`s and adding one to `register-page` (today the only one of the three with none).
  - A light card treatment for the home page's "Your theme" summary and the theme-settings editor,
    using the same spacing system, so related content reads as a grouped block instead of a flat
    stack of text.
- **Folder structure**: `shell/home-page.ts` and `shell/theme-settings-page.ts` (plus
  `theme-settings-page.spec.ts`) move into their own folders as above. `shared/ui/` gains the two
  components above. `features/` is left empty — it's reserved for future per-tenant pluggable
  modules per `app.routes.ts`'s own documented convention, and none exist yet; populating it with
  anything now would be inventing scope, so this change explicitly leaves it alone (recorded in
  design.md's architecture review, not filled with a placeholder).
- **Test coverage**: adds unit tests for `login-page`, `register-page`, `home-page`, `auth.guard`,
  `feature-enabled.guard`, `auth.interceptor`, `tenant-config.service`, and the two new shared
  components. `auth-session-init.ts`/`tenant-init.ts` (bootstrap-only `provideAppInitializer`
  functions) are explicitly out of scope — see design.md's Non-Goals.
- **No behavior changes**: every existing `data-testid`, route, guard decision, and API call stays
  identical; this is presentation/structure/test-coverage only. **Backend is untouched.**
- This change also delivers a written architecture review and rating of the current frontend
  (design.md), covering layering, state-management conventions, and the gaps this change does and
  doesn't address — advisory content, not something "done" via a checkbox.

## Capabilities

### New Capabilities
(none — this is a structural/presentational/test-coverage refactor with no new or changed
system-level behavior. `skip_specs: true` is set in this change's `.openspec.yaml`.)

### Modified Capabilities
(none)

## Impact

- **Frontend only** (explicitly no backend changes): `src/app/shell/home-page.ts` →
  `src/app/shell/home-page/`, `src/app/shell/theme-settings-page.ts` (+ its spec) →
  `src/app/shell/theme-settings-page/`, new `src/app/shared/ui/page-shell/` and
  `src/app/shared/ui/error-message/`, updated `login-page.html`/`register-page.html` to use
  `ErrorMessage`, new spec files for the components/guards/interceptor/service listed above.
- **No API, route, or data-model changes.** `e2e/pages/home-page.ts`'s locators (by `data-testid`)
  continue to resolve to the same elements, so the existing e2e suite needs no changes.
