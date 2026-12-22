# Design

## Context

See proposal.md - Why. Relevant current state:

- `login-page/` and `register-page/` already use `templateUrl` + their own folder; neither has any
  `styles`/`styleUrl` at all, so both render with zero layout beyond Angular Material's own
  defaults and the global reset in `styles.scss`.
- `home-page.ts` and `theme-settings-page.ts` are flat files directly under `shell/`, each with a
  large inline `template`/`styles` template-literal pair.
- `shared/ui/` and `features/` exist as empty directories (`ls` shows no files in either). Nothing
  in the codebase imports from `shared/ui/` yet. `features/` is documented in `app.routes.ts`'s own
  comment as reserved for future per-tenant pluggable modules (gated by
  `canMatch: [featureEnabledGuard(...)]`) — none exist yet, since the backend has only the
  always-on Identity module today.
- Three places duplicate near-identical "show a server/validation error" markup:
  `login-page.html` (`<p class="form-error" data-testid="login-error">`, styled nowhere),
  `register-page.html` (`<p class="form-error">`, no `data-testid`, styled nowhere), and
  `theme-settings-page.ts`'s inline template (`<p data-testid="theme-settings-error" class="error">`,
  styled inline with `color: #b00020`).
- Test coverage today: `app.spec.ts` (smoke test), `admin.guard.spec.ts`, `auth.service.spec.ts`,
  `tenant-theme.service.spec.ts`, `theme-settings-page.spec.ts`. Nothing else has a spec file —
  notably both auth pages (the only places with real form-validation logic), `auth.guard.ts`,
  `feature-enabled.guard.ts`, `auth.interceptor.ts` (the silent-refresh-on-401 retry logic), and
  `tenant-config.service.ts`.
- `data-testid`s already in use and read elsewhere, which must survive this refactor unchanged:
  `home-heading`, `logout-button`, `theme-settings-link` (read by `e2e/pages/home-page.ts`);
  `login-email`, `login-password`, `login-submit`, `login-error` (not currently read by any test,
  but pre-existing and worth preserving); `theme-settings-json`, `theme-settings-save`,
  `theme-settings-error` (read by `theme-settings-page.spec.ts`).

## Goals / Non-Goals

**Goals:**
- Every component whose template is more than ~2 lines gets its own `templateUrl`/`styleUrl` files
  in its own folder, matching the convention `login-page/`/`register-page/` already established.
- A visibly better, consistent layout across all four routed pages (login, register, home,
  theme-settings) from two small, genuinely reusable `shared/ui` components — not a redesign, not a
  new design system, not per-page bespoke CSS.
- Close the test-coverage gap on existing, already-shipped logic (forms, guards, interceptor,
  tenant-config state) and on the new shared components — not on bootstrap-only initializers (see
  Non-Goals).
- Zero behavior change: identical routes, identical API calls, identical `data-testid`s (one
  addition: `register-error`, since none exists today), identical guard decisions.

**Non-Goals:**
- No visual redesign beyond layout/spacing/grouping — no new color palette, no new fonts, no
  changes to `TenantThemeService`/tenant branding behavior.
- No restructuring of `core/auth`, `core/tenant`, or `core/routing`'s existing files beyond the two
  moves named above — `admin.guard.ts`/`auth.guard.ts` staying in `core/auth/` and
  `feature-enabled.guard.ts` staying in `core/routing/` both already match CLAUDE.md's documented
  paths; moving them would contradict durable project documentation for no behavioral gain.
- No filler content in `features/` — it is correctly empty today (no pluggable module exists yet on
  the frontend); inventing one to "use" the folder would be scope the user didn't ask for. The
  Architecture Review below records this as a non-issue, not a gap.
- No tests for `auth-session-init.ts`/`tenant-init.ts`. Both are one-shot `provideAppInitializer`
  functions that just glue together `HttpClient`, `TenantConfigService`/`AuthService`, and
  `TenantThemeService` — already exercised end-to-end by `e2e/tests/auth.spec.ts`'s
  "survives a page reload" test. A unit test here would mostly re-mock `HttpClient` to assert the
  same two lines the e2e test already proves work together.
- No change to `AuthResponse`'s location/naming (`auth.models.ts` vs. `tenant-config.model.ts`'s
  singular `.model.ts`) — a real, tiny naming inconsistency, noted in the Architecture Review, not
  worth a file rename for a two-type file.

## Decisions

**1. `PageShell` is a structural wrapper component, not a layout directive or a CSS class.**
`shared/ui/page-shell/page-shell.ts`: a standalone component with a single `<ng-content />`,
`selector: 'app-page-shell'`, applied at the top of each page's template:
`<app-page-shell><h1>...</h1>...</app-page-shell>`. Its own template/style set `max-width: 640px`,
`margin: 0 auto`, and padding of `calc(var(--space-unit, 8px) * 3)` on all sides — one place to
tune "how the app's content area is framed" instead of four.
*Alternative considered*: a global CSS class (e.g. `.page`) applied via each page's host element.
Rejected — Angular Material's own convention in this codebase is components, not utility classes
(see `MatButtonModule` etc.), and a component gives a single typed place to grow (e.g. a future
`title` input) without touching every page's CSS again.

**2. `ErrorMessage` takes a nullable `message` input and an optional `testId` input, rendering
nothing when `message` is null.**
`shared/ui/error-message/error-message.ts`: `@Input() message: string | null = null;` and
`@Input() testId: string | null = null`, template `@if (message) { <p [attr.data-testid]="testId"
class="error-message">{{ message }}</p> }`. Replaces all three duplicated error blocks:
`<app-error-message [message]="serverError()" testId="login-error" />`,
`[message]="serverError()" testId="register-error"` (new testid), and
`[message]="errorMessage()" testId="theme-settings-error"`.
*Alternative considered*: a structural directive (`*appError="message"`). Rejected — a component
is simpler here and matches the project's existing pattern (everything else in this codebase is a
component, no custom structural directives exist).

**3. Folder-per-component moves are mechanical renames, not rewrites.**
`home-page.ts`'s `template`/`styles` strings become `home-page.html`/`home-page.scss` verbatim
(adjusted only to use `<app-page-shell>` and `<app-error-message>` where applicable — home-page has
no error state today, so only the `PageShell` wrap applies there), same for `theme-settings-page`.
Both move into their own folder (`shell/home-page/`, `shell/theme-settings-page/`), importing
`PageShell`/`ErrorMessage` into each component's `imports` array. No logic in either component's
`.ts` file changes.

**4. Card grouping reuses `--space-unit`, not a new spacing scale.**
The home page's "Your theme" section and the theme-settings textarea both get a light card
treatment: `border: 1px solid var(--mat-sys-outline-variant, rgba(0,0,0,0.12))`,
`border-radius: calc(var(--space-unit, 8px) / 2)`, padding `calc(var(--space-unit, 8px) * 2)`. Reads
as a grouped block without introducing a third styling mechanism alongside Material's system tokens
and the project's own `--space-unit`/`--color-*`/`--font-*` custom properties.

**5. Tests are added at the level each piece is already tested at elsewhere in this codebase.**
Page components (`login-page`, `register-page`, `home-page`) get `TestBed.createComponent` +
`HttpTestingController` specs mirroring `theme-settings-page.spec.ts`'s existing shape. Guards
(`auth.guard`, `feature-enabled.guard`) get `TestBed.runInInjectionContext` specs mirroring
`admin.guard.spec.ts`. `auth.interceptor.spec.ts` uses `HttpTestingController` to assert: a request
gets the bearer token attached when one exists; a 401 triggers exactly one call to
`AuthService.refresh()` and a single retry; a failed refresh lets the 401 propagate (no infinite
retry loop). `tenant-config.service.spec.ts` is a plain constructor test (no DI needed) mirroring
`tenant-theme.service.spec.ts`'s style.

## Architecture Review

*(Descriptive — not a spec requirement, not tracked as a task. A snapshot of where the frontend
stands, for the user's own judgment call on what to prioritize next.)*

**What's working well:**
- The `core`/`shared`/`shell`/`features` split matches what CLAUDE.md documents, and the frontend
  hasn't drifted from it — `core` genuinely holds only cross-cutting concerns (auth, tenant,
  routing), nothing feature-specific has leaked in.
- Signals end-to-end, no stray `BehaviorSubject`/`Subject` state management competing with it — the
  codebase picked one reactive primitive and stayed consistent.
- The guard pattern (`authGuard`, `adminGuard`, `featureEnabledGuard`) is small, composable,
  functional `CanActivateFn`/`CanMatchFn`s with no shared base class or framework — easy to read in
  isolation, easy to compose on a route.
- `TenantThemeService`/`TenantConfigService`'s separation (one owns "what is the theme", the other
  owns "how is it applied to the DOM") is a clean single-responsibility split that's held up as the
  theming feature grew (colors → +fonts/spacing → +admin editing) without needing a rewrite.

**What this change fixes:**
- `shared/ui` existed but was never used — every page re-implemented its own ad-hoc spacing/error
  styling. Two real components now live there.
- Two components (`home-page`, `theme-settings-page`) had drifted from the project's own
  `templateUrl`-per-folder convention; now consistent.
- Test coverage was concentrated in whatever was touched most recently; the gap on long-standing,
  already-shipped logic (both auth forms, both original guards, the interceptor, tenant-config
  state) is closed.

**What's still worth watching (not addressed here, by design — see Non-Goals):**
- `features/` staying empty is fine *today*, but it's the one piece of the documented architecture
  with zero real-world validation — the first actual pluggable module will be the real test of
  whether `canMatch: [featureEnabledGuard(...)]` plus a lazy route is enough, or whether it needs
  more scaffolding (a shared feature-module base, a registration manifest, etc.).
- `auth.models.ts` (plural) vs. `tenant-config.model.ts` (singular) is a small naming
  inconsistency — harmless, but worth picking one convention before a third `*.model(s).ts` file
  shows up and the inconsistency has to be chosen between three times instead of two.
- No app-level navigation/header shell exists yet (`home-page` and `theme-settings-page` each
  render their own "Sign out"/"Theme settings" controls independently rather than sharing one).
  That's out of scope here — `PageShell` deliberately only solves content framing, not navigation —
  but it's the natural next `shared/ui` component once there's a second authenticated page that
  also needs the same nav controls (there already are two: this is close to being worth it).

**Overall rating: solid foundation, execution hadn't fully caught up to the plan.** The layering,
state-management choices, and guard/routing conventions are all sound and consistently applied —
nothing here needed unwinding. What had drifted was page-level consistency (styling, file layout)
and test coverage, both of which are naturally uneven on a codebase built incrementally feature-by-
feature; this change is exactly that catch-up pass, not a sign of a deeper architectural problem.

## Risks / Trade-offs

- **Moving `theme-settings-page.ts`/`.spec.ts` into a new folder** → Mitigated: it's a pure file
  move plus an import-path update in `app.routes.ts`'s lazy `import()`; the component's public
  behavior (and its existing spec's assertions) don't change.
- **`PageShell`/`ErrorMessage` touch every routed page's template** → Mitigated by keeping both
  components presentation-only (no injected services, no logic) and by preserving every existing
  `data-testid`, so the existing e2e suite (`auth.spec.ts`, `theme-settings.spec.ts`) continues to
  pass unmodified — run it as the acceptance check for this change's layout work, not new e2e
  assertions.
- **New `register-error` testid wasn't there before** → Purely additive; nothing currently asserts
  the absence of a testid.

## Migration Plan

- No data/API migration — frontend-only, additive component files plus moved/renamed existing
  files. No backend touched, per the user's explicit instruction.
- Order of work (also tasks.md's order): shared components first (nothing depends on them existing
  yet, and they're needed by the moves that follow) → folder moves + template/style extraction →
  page updates to use the new shared components → new tests → full suite + e2e as the final check.
- Rollback is a plain revert; no migrations, no schema, no deployment step beyond the normal
  frontend build.
