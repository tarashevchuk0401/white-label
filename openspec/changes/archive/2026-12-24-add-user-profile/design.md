# Design

## Context

See proposal.md — Why. Constraints that shape the approach:

- `ApplicationUser` is a plain entity implementing `ITenantScoped`, persisted to a `Users` table
  through Host's single `AppDbContext`. The Identity module reaches it only via its own
  `IUserRepository` interface, implemented in Host as `EfUserRepository` — a module may not
  reference Host directly.
- Every `ITenantScoped` query is already filtered to the current tenant by
  `ApplyTenantQueryFilters`, and once a request is authenticated the JWT's `tenant_id` claim is the
  tenant (`CurrentTenantService`). Tenant isolation therefore needs no new code here.
- The access token carries `sub` (user id), `tenant_id`, `role`, and `email`.
  `JwtBearerOptions.MapInboundClaims = false` is set deliberately in `IdentityModule`, so `sub`
  arrives on the `ClaimsPrincipal` as `sub` rather than being rewritten to the long
  `ClaimTypes.NameIdentifier` URI.
- The toolbar renders one set of branding/nav/auth fragments through `ngTemplateOutlet` into two
  mutually exclusive containers (desktop `mat-toolbar`, mobile `mat-sidenav`), chosen by an
  `isMobile` signal from CDK's `BreakpointObserver`.
- Frontend conventions (CLAUDE.md): standalone components, Signal Forms for forms,
  `resource`/`httpResource` for reactive server data in components.

## Goals / Non-Goals

**Goals:**

- One place in the data model for per-user personal details, additive and reversible.
- A profile endpoint that is structurally incapable of serving another user's data, without adding
  a second tenant/ownership check that could drift from the existing one.
- An account menu whose entry list is driven purely by existing `AuthService` signals, so no new
  state is introduced for navigation.
- The User Info tab loads and saves through the same resource, so a successful save leaves the tab
  showing server truth rather than local form state.

**Non-Goals:**

- Password change, email change, avatar upload, or admin-side editing of another user's profile.
- Any order or cart data model — both placeholders render static text and call nothing.
- Server-side format validation of names or phone numbers (see Decision 6).
- Reworking how the toolbar chooses between its desktop and mobile presentations.

## Decisions

### 1. The profile API lives in the Identity module, not a new module

`ApplicationUser`, `IUserRepository`, and the JWT that identifies the caller all belong to
Identity. A new `Profile` module would need its own interface over the same entity and a second
Host-side repository implementation for the same table, for no isolation benefit.

Identity is the one module that is always enabled for every tenant, so `ProfileController` carries
no `[RequireModule]` attribute — same as `AuthController`. Routing is a plain
`[Route("api/profile")]` with the caller's own profile at `me`, giving `GET`/`PUT /api/profile/me`.
`me` rather than `{id}` makes "you can only ever address yourself" visible in the URL itself.

*Alternative considered*: a `Profile` module under `src/Modules/Profile`, for symmetry with Menu.
Rejected — it would either reference Identity's entity (coupling two modules) or duplicate the
user entity.

### 2. The caller is identified by the `sub` claim, through a shared constant

`ProfileService` resolves the caller as `IUserRepository.FindByIdAsync(sub)`. The claim type string
is not inlined in the controller: `TenantClaimTypes` already exists as the shared home for
"claim types this app issues and reads", so the `sub` read goes through the same kind of named
constant rather than a magic `"sub"` in two places.

*Alternative considered*: looking the user up by the `email` claim. Rejected — the id is the
canonical key, the email claim is absent for a user with no email, and an email lookup would need
the same normalization dance as login for no gain.

### 3. Tenant and ownership isolation is inherited, not re-implemented

`FindByIdAsync` runs through `AppDbContext`'s global query filter, which binds to
`ITenantIdAccessor` — which post-auth reads the token's own `tenant_id`. A token minted for tenant
A therefore cannot resolve a user row in tenant B even if the id were guessed, and `sub` can only
ever name the caller. `ProfileService` adds no explicit `user.TenantId == …` comparison: a second,
hand-written check would be a place for the two notions of "current tenant" to disagree.

A profile request whose `sub` resolves to no row (deleted user holding a still-valid token)
returns `404`, not `500`.

### 4. Three nullable columns on `Users`, not a separate profile table

First name, last name, and phone number are 1:1 with the user, have no independent lifecycle, and
are read on exactly the request that already loads the user. A `UserProfiles` table would add a
join and a "does the row exist yet?" branch to every read for no benefit.

They follow the codebase's existing string-column convention — no `IsRequired`, no explicit max
length — so `ApplicationUserConfiguration` needs no change at all. One additive migration,
`AddUserProfileFields`.

### 5. `PUT` replaces all three editable fields; empty means cleared

The update contract is a full replace of the editable set, matching `PUT /api/tenant-config`'s
existing shape rather than introducing a second update idiom (`PATCH`, merge semantics) for the
same kind of operation. The service trims each submitted value and stores a whitespace-only or
empty string as `null`, so "cleared" has one representation in the database rather than two.

`ProfileResponse` carries `Email` and `Role` but `UpdateProfileRequest` does not — the endpoint
cannot be asked to change them, rather than accepting and ignoring them.

### 6. `Role` is serialized as a string, built explicitly in the contract

`Role` is a native Postgres enum with no `JsonStringEnumConverter` registered anywhere, so a
`Role`-typed response property would serialize as `0`/`1`. `ProfileResponse.Role` is therefore a
`string`, set from `user.Role.ToString()` — the same spelling the frontend already reads out of the
JWT's `role` claim, so the profile page and `AuthService.isAdmin()` agree.

*Alternative considered*: registering `JsonStringEnumConverter` globally. Rejected — it would
change serialization for every present and future endpoint as a side effect of adding one field.

### 7. No server-side format validation

Consistent with `UpdateTenantConfigRequest`'s documented "no validation is applied to any field":
a white-label product's tenants span locales, so an imposed phone format would be wrong somewhere.
The frontend form marks all three fields optional and applies length hints only. Trimming (Decision
5) is normalization, not validation.

### 8. The User Info tab reads through `httpResource` and seeds its form with `linkedSignal`

The tab needs both server data and an editable model, and CLAUDE.md makes `httpResource` the
default for the former and Signal Forms mandatory for the latter. Wiring:

- `httpResource<ProfileResponse>` on `GET /api/profile/me` in a `ProfileService` under
  `core/profile/`.
- `linkedSignal` derives the form model (first/last/phone) from the resource's value, so the model
  re-seeds whenever the server value changes but keeps the user's local edits in between.
- Save issues `PUT` via `HttpClient` and writes the returned profile back into the resource
  (`ResourceRef.set`), which re-seeds the model from server truth — no second fetch, and no
  divergence between what was saved and what is shown.
- A failed save leaves the resource value untouched, so the `linkedSignal` keeps the user's typed
  values — exactly what the `operation-feedback` delta requires.
- The template gates on the resource's status: existing `ErrorMessage` component on failure, the
  form once it has a value.

*Alternative considered*: fetching with `HttpClient` into a plain signal, as
`theme-settings-page` effectively does. Rejected — that page reads an already-bootstrapped
store; here there is a genuine per-component fetch with loading and error states, which is what
`httpResource` exists for.

### 9. One `mat-menu` declared once, triggered from the existing auth fragment

The desktop and mobile branches are mutually exclusive (`@if (isMobile())`), so a single
`<mat-menu #accountMenu>` at the template root can be triggered from the account button inside the
existing `authActionsTpl` fragment without the two outlets ever both rendering a trigger. The
fragment's Login/Register/Logout buttons become `mat-menu-item`s; the admin Configuration link
stays a sibling `mat-button` outside the menu, leaving the `admin-configuration` capability's
toolbar requirement satisfied as written.

Logout keeps its current behavior exactly — `authService.logout()`, toast or error popup, then
navigate to `/login` — only its host element changes.

### 10. `/profile` and `/cart` are `authGuard` routes, not `featureEnabledGuard` routes

Both are account surfaces, not tenant modules: there is no `"Profile"` or `"Cart"` entry in any
tenant's `enabledModules`, and gating them on one would make them silently unreachable for every
existing tenant. They use `canActivate: [authGuard]`, like `/configuration` does.

### 11. Placeholders mirror the existing placeholder-tab pattern

`order-history-tab` and `cart-page` are bare standalone components rendering one line of text with
a `data-testid`, exactly like `info-tab` — so when they are implemented, the change is localized to
one component each.

## Risks / Trade-offs

- **Existing e2e selectors break**: `toolbar.ts`'s `loginLink`, `registerLink`, and `logoutButton`
  resolve to elements that are no longer rendered until the account menu is opened, which would
  fail `auth.spec.ts` and `admin-config.spec.ts` → the page object gains an account-menu trigger
  and an `openAccountMenu()` step, and both specs are updated in this same change (tasks include
  running them).
- **The `sub` read depends on `MapInboundClaims = false`**: if that line is ever removed from
  `IdentityModule`, `sub` becomes `ClaimTypes.NameIdentifier` and every profile request 404s →
  mitigated by an integration test that authenticates with a real token through
  `WhiteLabelApiFactory` rather than a unit test with a hand-built `ClaimsPrincipal`, so the
  coupling is covered end to end. The same line already underpins `[Authorize(Roles = …)]`, so it
  is not newly load-bearing.
- **Unvalidated free text in name/phone** (Decision 7): a tenant can end up with junk profile data,
  and nothing prevents a very long value → accepted, matching tenant-config; a future change can
  add constraints without touching the endpoint's shape.
- **Placeholder tabs ship as visible dead ends**: a user clicking Cart or History of orders learns
  only that it is coming → accepted and specified; it is the explicit scope the request asked for.
- **Email is exposed in a response body for the first time outside auth**: it was previously only in
  the token. The endpoint returns it only to its own owner over the authenticated channel, so this
  reveals nothing the caller's own token did not already carry.

## Migration Plan

- One EF Core migration, `AddUserProfileFields`: three nullable text columns on `Users`. No
  backfill, no index, no data movement.
- Deployment follows the existing split — applied automatically at startup in `IsDevelopment()`,
  and as the explicit `deploy.yml` migration step in production (so scaled-out instances don't race).
- Rollback: the columns are additive and nullable, so the previous application version runs
  unchanged against the migrated database. Reverting the migration is only necessary if the columns
  must actually be removed, and loses any profile data entered in the meantime.
