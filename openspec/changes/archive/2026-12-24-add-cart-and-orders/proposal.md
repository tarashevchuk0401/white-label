# Proposal

## Why

The toolbar's account menu already has Profile and Cart entries, but Cart is a static placeholder
with no data model behind it, and Profile's History of orders tab is the same kind of placeholder.
A signed-in user can browse the public menu but has no way to actually order anything, and nothing
exists yet to record that they did.

## What Changes

- **Backend — a new `Ordering` module** (`src/Modules/Ordering`), the one-directional pattern
  Menu already uses toward Identity: `Ordering` references `Menu` (for `IMenuDishService`, to
  validate a dish and snapshot its name/price) but `Menu` never references `Ordering`.
- **Backend — `Cart`/`CartItem` entities.** One cart per signed-in user per tenant, created lazily
  on first add. `CartItem` holds `MenuDishId` and `Quantity` only — price and availability are
  always read live from Menu at render/checkout time, never stored on the cart.
- **Backend — `Order`/`OrderItem` entities.** `OrderItem` snapshots `MenuDishName`/`UnitPrice` at
  the moment the order is placed, so a later menu-price change or dish deletion never rewrites
  order history. `Order` carries a `Status` (new enum, native Postgres enum like `Role`):
  `Submitted`, `InProgress`, `Completed`, `Cancelled`. A new order is always created as
  `Submitted`. **This change adds no UI or endpoint that changes an order's status after
  creation** — the enum and column exist so a future change (admin order management, or a
  user-facing cancel) has something to operate on; see design.md for why the column ships ahead of
  any writer.
- **Backend — cart API**: `GET/POST/PUT/DELETE /api/cart/items` (`[Authorize]`, no `[RequireModule]`
  — a cart is an account surface like Profile, not a tenant module) to list the caller's cart,
  add a dish (creating the cart on first use), change an item's quantity, and remove an item.
  Adding a dish that is not available, or does not exist in the resolved tenant, is rejected.
- **Backend — checkout API**: `POST /api/orders` creates an `Order` + its `OrderItem`s from the
  caller's current cart, snapshotting each item's current name/price, then empties the cart.
  Rejected (with the cart left untouched) if the cart is empty, or if any item in it now
  references an unavailable or deleted dish — the error names which item(s), so the frontend can
  tell the user what to remove.
- **Backend — order history API**: `GET /api/orders/me` returns the caller's own orders (each
  with its items, snapshotted name/price/quantity, status, and placement time), newest first.
- **Frontend — Add to Cart on the menu page.** Each available dish card gets an "Add to Cart"
  button, shown only when a user is signed in (Cart itself is already a signed-in-only
  destination — see design.md). Unavailable dishes keep showing their existing "Unavailable"
  badge and get no button.
- **Frontend — a real Cart page**, replacing the placeholder: lists cart items (name, live unit
  price, an editable quantity, a remove control) and a total; an "Order" button that calls
  checkout, shows a toast on success, clears the displayed cart, and shows an error popup (naming
  the offending item) if checkout is rejected.
- **Frontend — a real History of orders tab**, replacing the placeholder: lists the caller's past
  orders (placed-at time, status, items with quantity/snapshotted price, order total), newest
  first. Read-only — no status actions in this change.
- Out of scope, explicitly: real payments (per the request), any status-changing UI (admin or
  user-facing cancel), stock/inventory tracking, and e2e test coverage for any of this (per the
  request — covered instead by backend unit/integration tests and frontend unit tests).

## Capabilities

### New Capabilities
- `shopping-cart`: a signed-in user's persistent cart — adding a dish, adjusting an item's
  quantity, removing an item, and the Cart page that presents all of it.
- `order-management`: turning a cart into an Order (status, line-item snapshots, the Order
  button's checkout flow) and reading back a user's own order history.

### Modified Capabilities
- `account-navigation`: the existing "cart page shows placeholder content" requirement is
  replaced — the cart page now shows real cart contents.
- `user-profile`: the existing "History of orders tab shows placeholder content" requirement is
  replaced — the tab now shows the user's real order history.
- `operation-feedback`: adds the toast/popup cases for add-to-cart, quantity change, item removal,
  and placing an order, following the same success-toast/error-popup pattern every other
  create/update/delete operation in this app already uses.

## Impact

- **Backend, new module**: `src/Modules/Ordering/` — `Entities/` (`Cart`, `CartItem`, `Order`,
  `OrderItem`, `OrderStatus`), `Repositories/` (`ICartRepository`, `IOrderRepository`, interfaces
  only, implemented in Host as `EfCartRepository`/`EfOrderRepository`), `Services/`
  (`ICartService`/`CartService`, `IOrderService`/`OrderService`), `Controllers/`
  (`CartController`, `OrdersController`), `Contracts.cs`, `OrderingModule.cs`. Project references
  `SharedKernel` and `Menu` (one-directional — mirrors `Menu`'s existing reference to `Identity`).
- **Backend, modified**: `Program.cs` (module array gains `new OrderingModule()`, plus the native
  enum mapping for `OrderStatus` alongside the existing `Role` one), `AppDbContext` (new
  `HasPostgresEnum<OrderStatus>()`, new `ApplyConfigurationsFromAssembly` call, same pattern as
  `MenuModule`'s).
- **Backend, new tests**: `tests/WhiteLabel.Modules.Ordering.Tests/` (service-layer unit tests,
  same style as `WhiteLabel.Modules.Menu.Tests`), plus cart/order coverage in
  `tests/WhiteLabel.Host.IntegrationTests/`.
- **Backend, reused as-is**: `IMenuDishService` (cross-module dish lookups), `ITenantContext`,
  `TenantEntity`/`ITenantScoped`, the `sub`-claim pattern `ProfileController` already established
  for "identify the caller", `TenantSaveChangesInterceptor`.
- **Database**: one additive migration — four new tables (`Carts`, `CartItems`, `Orders`,
  `OrderItems`) and one new Postgres enum (`OrderStatus`). No changes to any existing table.
- **Frontend, new code**: `core/cart/` (cart model + service), `core/orders/` (order model +
  service), rewritten `shell/cart-page/` and `features/profile/profile-page/order-history-tab/`.
- **Frontend, modified**: `features/menu/menu-page/` (Add to Cart button per dish card, gated on
  `AuthService.isAuthenticated()`), `features/menu/menu.model.ts` unchanged (dish shape doesn't
  change).
- **Frontend, reused as-is**: `AuthService`, `NotificationService`, `extractErrorMessage`,
  `PageShell`, `authGuard` (already guards `/cart` and `/profile`).
- **E2E**: none — explicitly skipped per the request. Risk noted in design.md.
- **Assumption (recorded per the request's "etc" on order statuses)**: the status set is
  `Submitted`/`InProgress`/`Completed`/`Cancelled`; every order created by this change is
  `Submitted` and nothing in this change ever changes it. If a different set or an actual
  transition (e.g., a user-facing Cancel button) is wanted now rather than later, say so before
  implementation starts.
