# Design

## Context

See proposal.md — Why. Constraints that shape the approach:

- Every module is its own class library under `src/Modules/<Name>`, implementing
  `IWhiteLabelModule`, registered unconditionally in `Program.cs`'s module array; per-tenant
  gating happens per request via `[RequireModule("Name")]`, not at startup.
- A module never references `AppDbContext` (that would create `Host → Module → Host`); it defines
  its own repository interfaces, implemented in Host as `Ef*` classes, same as `IUserRepository`/
  `IMenuCategoryRepository`.
- One module referencing another module's project **is** an established pattern: `Menu` already
  references `Identity` for `RoleNames.Admin` (`[Authorize(Roles = ...)]` needs a compile-time
  constant), explicitly one-directional and commented as such in `Menu`'s `.csproj`.
- `Role` is a C# enum mapped to a native Postgres enum, wired in two places that must agree:
  `modelBuilder.HasPostgresEnum<Role>()` (`AppDbContext.OnModelCreating`) and
  `npgsqlOptions.MapEnum<Role>()` (`Program.cs`'s `AddDbContext` factory callback).
- `ProfileController` established the pattern for "an account-scoped, always-available resource
  with no `[RequireModule]`, the caller identified by the JWT's `sub` claim via
  `TenantClaimTypes.Sub`" — Cart and Orders are the same kind of resource.
- `MenuDish`/`MenuCategory` are `TenantEntity` (tenant-scoped via a global query filter bound to
  `ITenantIdAccessor`, which post-auth always reads the JWT's `tenant_id` claim).
- Frontend: `resource`/`httpResource` is the default for reactive server data; `MenuService`
  already shows the "CRUD methods that call `.reload()` on the relevant resource(s) afterward"
  shape for admin mutations. `menu-page.ts` already renders dish cards and knows
  `AuthService.isAuthenticated()`.

## Goals / Non-Goals

**Goals:**
- A cart and its checkout survive exactly as long as the data says they should: no cart row
  disappears except by explicit removal or a successful checkout, and no order's line items ever
  change after the order is placed.
- Keep `Menu`'s existing public, anonymous browsing endpoints completely untouched — cart/order
  behavior is additive, reached only through the new `Ordering` module.
- One clear owner for "is this dish still orderable right now": `Menu`'s own
  `IMenuDishService.GetByIdAsync`, called fresh at add-to-cart time and again at checkout time,
  never cached or duplicated inside `Ordering`.

**Non-Goals:**
- Real payment processing of any kind (explicit, per the request).
- Any status transition after creation — no cancel button, no admin order board. The status
  column and enum exist for a future change to use.
- Stock/inventory limits on a dish — quantity is unbounded except "1 or more".
- Multiple concurrent carts, saved-for-later items, or cart sharing.
- E2E coverage (explicit, per the request) — backend unit + integration tests and frontend unit
  tests are this change's full test surface.

## Decisions

### 1. A new `Ordering` module, referencing `Menu` one-directionally

`Cart`/`CartItem`/`Order`/`OrderItem` don't belong in `Menu` (they're not catalog data) or in
`Identity` (they're not about authentication). A new module keeps the vertical-slice-per-feature
shape the rest of the backend already uses.

It needs to validate a `MenuDishId` and read a dish's current name/price/availability. Rather than
inventing a second lookup path, `Ordering`'s `.csproj` adds one `ProjectReference` to `Menu`
(alongside its existing `SharedKernel` reference) and calls `IMenuDishService.GetByIdAsync`
directly — exactly the shape `Menu → Identity` already established, with the same one-directional
guarantee (`Menu` and `Identity` never reference `Ordering`). No new cross-module interface is
invented; `IMenuDishService` already returns everything needed
(`Id`/`Name`/`Price`/`IsAvailable`).

*Alternative considered*: duplicate a minimal dish lookup inside `Ordering` via its own repository
reading `MenuDish` by a shared table name. Rejected — two modules reading the same table through
two different EF configurations is the kind of drift the repository-interface pattern exists to
prevent, and `IMenuDishService` already does exactly what's needed.

### 2. `CartItem` stores no price; `OrderItem` snapshots it

A cart is "what I'm thinking about ordering" — its items should always show today's price, so
`CartItem` is just `(CartId, MenuDishId, Quantity)`. An `Order`, once placed, is a historical
record — `OrderItem` adds `MenuDishName` and `UnitPrice`, copied from `IMenuDishService` at the
moment checkout runs, so a later price change or dish deletion can never rewrite what a user was
actually charged (or would have been, absent real payments).

*Alternative considered*: store a price on `CartItem` too, refreshed on every read. Rejected — it
would need to be kept in sync with `Menu` on every single cart read for no benefit over reading it
live, and would raise exactly the "which price is real" question that snapshotting on `OrderItem`
alone avoids.

### 3. `OrderStatus` is a native Postgres enum, following `Role`'s exact pattern

Same reasoning `Role` already established — a real column value (`Submitted`, not `0`), visible
directly in `SELECT * FROM "Orders"`. Wiring is the same two-place pattern: add
`npgsqlOptions.MapEnum<OrderStatus>()` next to the existing `MapEnum<Role>()` in `Program.cs`, and
`modelBuilder.HasPostgresEnum<OrderStatus>()` next to `HasPostgresEnum<Role>()` in
`AppDbContext.OnModelCreating`.

Values: `Submitted`, `InProgress`, `Completed`, `Cancelled` — the set the request named plus
`Completed` (a terminal non-cancelled state has to exist somewhere in a 4-ish-value status enum,
and "etc" in the request reads as "give it a believable finished state," not as license to leave
the lifecycle with no success terminal). Every order this change creates is `Submitted`; nothing
in this change writes `InProgress`, `Completed`, or `Cancelled` to any row. They exist only so a
later change has a column to write them to, instead of also needing a migration at that point.

*Alternative considered*: a plain `string` status column. Rejected for the same reason `Role`
isn't a string — a native enum makes an invalid status a schema-level impossibility rather than an
`if`-check someone has to remember to write.

### 4. `GET/POST/PUT/DELETE /api/cart/items`, `POST /api/orders`, `GET /api/orders/me` — no `[RequireModule]`

Cart and Orders are account surfaces, the same category `/api/profile` already established, not
tenant-configurable modules — there's no "CartEnabled" toggle, and gating them on one would make
them unreachable for every existing tenant the same way gating `/api/profile` would have been.
Every action is `[Authorize]`; the caller's cart/orders are found via their own `sub` claim,
reusing `ProfileController`'s `GetUserId()` approach (moved to a shared helper only if a third
controller needs it — with two controllers in one module, a private method in a shared base or
just duplicated two-liner is enough; see `backend/ARCHITECTURE.md`'s "add it to the interface"
guidance, which is about repositories, not this).

Routes: cart items are addressed as `/api/cart/items` and `/api/cart/items/{itemId}` (not
`/api/cart/{cartId}/items/...` — the cart is always "mine," so its own id is never part of the
caller-facing address, same reasoning as Profile's `/me`). Checkout is its own resource,
`POST /api/orders`, because placing an order is a distinct action from any cart CRUD verb, not a
"cart state" PUT. History is `GET /api/orders/me`, mirroring `/api/profile/me`.

### 5. Checkout re-validates the whole cart inside one transaction, cart-to-order in one service call

`OrderService.CheckoutAsync` loads the caller's cart, calls `IMenuDishService.GetByIdAsync` for
every item, and rejects the whole checkout (no partial order) if any lookup is null or
unavailable — naming the specific item(s) in the rejection, as the spec requires. Only if every
item passes does it build the `Order` + `OrderItem`s and then clear the cart, all inside one
`SaveChangesAsync`, so a crash between "order created" and "cart cleared" can't happen (a DB
constraint can't model "create here, delete there" atomically otherwise — one `SaveChanges` call
is what the interceptor-based tenant stamping already assumes elsewhere in this codebase, so this
isn't a new pattern).

*Alternative considered*: leave invalid items in the cart and order only the valid ones. Rejected
— silently dropping something the user explicitly chose to order is worse than asking them to fix
it, and the spec's "the rejection identifies which item(s)" scenario is explicit about not doing
this.

### 6. Add to Cart is gated on `AuthService.isAuthenticated()`, not hidden behind a route guard

The Menu page itself stays fully public (anonymous `GET /api/menu/*`, no change to
`menu-catalog`). The new "Add to Cart" button per dish card checks
`authService.isAuthenticated()` the same way the toolbar already decides what to show — when
signed out, no cart affordance appears on the menu page at all, consistent with Cart already being
reachable only via the signed-in-only account menu and `authGuard`-protected `/cart` route (see
the `add-user-profile` change's Decision 10). A signed-out visitor who still somehow POSTs to
`/api/cart/items` gets the framework's ordinary 401, same as any other `[Authorize]` endpoint.

*Alternative considered*: show the button always and redirect-to-login on click. Rejected — it's
extra frontend state (remembering "add this dish after login") for a demo feature that doesn't
need it; hiding the affordance is simpler and matches how Cart is surfaced everywhere else in the
app.

### 7. Frontend: `CartService`/`OrderService` follow `MenuService`'s shape

`core/cart/cart.service.ts`: one `httpResource<CartItem[]>` over `GET /api/cart/items`, plus
`addItem`/`updateQuantity`/`removeItem` methods that `POST`/`PUT`/`DELETE` and then call
`.reload()` on the cart resource — the same "mutate, then reload the resource" shape
`MenuService`'s admin methods already use, not the `httpResource.set()`-on-response shape
`ProfileService` uses (that one avoided a second round trip because the `PUT` response *was* the
full new state; a cart mutation's response is just the one changed/removed item, so reloading the
list is simpler than hand-merging it).

`core/orders/order.service.ts`: `checkout()` (`POST /api/orders`, then reloads the cart resource
that `CartService` exposes — `OrderService` depends on `CartService` for this one reload, the
only coupling between the two) and an `httpResource<Order[]>` over `GET /api/orders/me` for the
History of orders tab.

### 8. Cart page quantity control: a plain number input, not Signal Forms

The cart page's per-item quantity is a single bare value with one rule ("1 or greater"), edited
and saved inline per row — there's no multi-field form to validate as a unit the way the User Info
tab's name/phone fields are. A plain `<input type="number">` bound via `(change)` to
`cartService.updateQuantity(itemId, value)` matches the admin dishes/categories tables' existing
inline-edit affordances more closely than Signal Forms would, and avoids standing up a `form()`
instance per cart row.

## Risks / Trade-offs

- **No e2e coverage for a real purchase-like flow** (explicit per the request): a regression in
  the add → adjust → checkout → history round trip would only be caught by unit/integration
  tests, not a browser-level test → mitigated by integration tests that exercise the real HTTP
  pipeline end to end (`WhiteLabelApiFactory`), covering add/quantity/remove/checkout/history,
  the same depth `ProfileEndpointsTests` already established for Profile.
- **Checkout does two round-trips of work (dish re-validation, then write)** inside one request:
  acceptable at this scale (a user's own cart is never large), and the alternative (trusting
  cart-stored data without re-validating) would let a stale price or a deleted dish silently slip
  into an order.
- **`OrderStatus` ships with three values nothing in this change ever writes**: a later change
  adding real status transitions must be careful not to find `InProgress`/`Completed`/`Cancelled`
  wired to different meanings by then → mitigated by the explicit statement, here and in the
  requirement text, that this change is only the data model and `Submitted` default, nothing more.
- **`Ordering` module's reference to `Menu`** makes `Menu` harder to remove independently in a
  future white-label deployment that doesn't want ordering. Accepted — `Menu`→`Identity` already
  established that a module can have a hard dependency on another; if a tenant doesn't want
  ordering, the fix is not enabling the `Ordering`... except `Ordering` isn't itself
  `[RequireModule]`-gated (Decision 4) since Cart/Orders are account surfaces. A tenant that wants
  Menu without any ordering capability is out of scope for this change.

## Migration Plan

- One EF Core migration, `AddOrderingModule`: four new tables (`Carts`, `CartItems`, `Orders`,
  `OrderItems`) and one new Postgres enum (`OrderStatus`). No change to any existing table or
  enum.
- Deployment follows the existing split: auto-applied in `IsDevelopment()`, an explicit `deploy.yml`
  step in production.
- Rollback: the new tables/enum are wholly additive and referenced by nothing outside this
  change — reverting the migration is safe and loses only cart/order data, never existing data.
