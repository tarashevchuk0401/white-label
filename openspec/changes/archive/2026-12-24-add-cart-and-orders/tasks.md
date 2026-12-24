# Tasks

## 1. Backend: Ordering module scaffold and entities

- [x] 1.1 Create `backend/src/Modules/Ordering/WhiteLabel.Modules.Ordering.csproj` (same shape as
  `Menu`'s: `TargetFramework net10.0`, `FrameworkReference Microsoft.AspNetCore.App`,
  `PackageReference Microsoft.EntityFrameworkCore.Relational`), with a `ProjectReference` to
  `SharedKernel` and one to `Menu` (commented, mirroring `Menu`'s own comment toward `Identity`,
  explaining this is one-directional — see design.md Decision 1). Add it to
  `backend/WhiteLabel.slnx` under a new `/src/Modules/Ordering/` folder. Verify: `dotnet build`
  succeeds and `dotnet sln` (or opening `WhiteLabel.slnx`) shows the new project.
- [x] 1.2 Add `backend/src/Modules/Ordering/Entities/OrderStatus.cs` (`Submitted`, `InProgress`,
  `Completed`, `Cancelled`), `Cart.cs` (`TenantEntity`, `UserId: Guid`), `CartItem.cs`
  (`TenantEntity`, `CartId: Guid`, `MenuDishId: Guid`, `Quantity: int`), `Order.cs` (`TenantEntity`,
  `UserId: Guid`, `Status: OrderStatus` defaulting to `Submitted`, `PlacedAt: DateTimeOffset`),
  `OrderItem.cs` (`TenantEntity`, `OrderId: Guid`, `MenuDishId: Guid`, `MenuDishName: string`,
  `UnitPrice: decimal`, `Quantity: int`). Verify: `dotnet build` succeeds.
- [x] 1.3 Add `CartConfiguration`, `CartItemConfiguration`, `OrderConfiguration`,
  `OrderItemConfiguration` (`IEntityTypeConfiguration<T>`, same shape as `MenuDishConfiguration`):
  table names `Carts`/`CartItems`/`Orders`/`OrderItems`; `CartItem.CartId` →
  `HasOne<Cart>().WithMany().OnDelete(Cascade)`; `OrderItem.OrderId` →
  `HasOne<Order>().WithMany().OnDelete(Cascade)`. No FK to `MenuDish` (different module — see
  design.md Decision 1; `MenuDishId` is a plain, unconstrained `Guid`). Verify: `dotnet build`
  succeeds.
- [x] 1.4 Add `backend/src/Modules/Ordering/OrderingModule.cs` (`IWhiteLabelModule`, `Name =>
  "Ordering"`, registers `ICartService`/`CartService` and `IOrderService`/`OrderService` as scoped
  — both added in tasks 2 and 4 below). Add `new OrderingModule()` to `Program.cs`'s module
  array. Add `modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderingModule).Assembly)` to
  `AppDbContext.OnModelCreating`, next to the existing `MenuModule` line. Add
  `modelBuilder.HasPostgresEnum<OrderStatus>()` next to the existing `HasPostgresEnum<Role>()`,
  and `npgsqlOptions.MapEnum<OrderStatus>()` next to `MapEnum<Role>()` in `Program.cs`'s
  `AddDbContext` callback (design.md Decision 3). Verify: `dotnet build` succeeds (service
  interfaces not added yet — comment them out or add stub interfaces first if build order
  requires it; resolve by the end of task 2).
- [x] 1.5 Generate the migration:
  `dotnet ef migrations add AddOrderingModule --project src/Host/WhiteLabel.Host.csproj --startup-project src/Host/WhiteLabel.Host.csproj`.
  Verify: the generated `Up` creates the `OrderStatus` Postgres enum and the four new tables with
  no change to any existing table/enum; `Down` reverses it cleanly; `dotnet build` succeeds; check
  the generated files for a stray UTF-8 BOM the way `add-user-profile`'s migration had one, and
  strip it if present so `dotnet format --verify-no-changes` stays clean.

## 2. Backend: Cart service and repository

- [x] 2.1 Add `backend/src/Modules/Ordering/Repositories/ICartRepository.cs`
  (`FindByUserIdAsync(Guid userId, ...)`, `FindItemByIdAsync(Guid itemId, ...)`, `AddAsync(Cart,
  ...)`, `AddItemAsync(CartItem, ...)`, `RemoveItem(CartItem)`, `SaveChangesAsync(...)`) and its
  Host implementation `backend/src/Host/Persistence/EfCartRepository.cs`, same pattern as
  `EfMenuDishRepository`. Verify: `dotnet build` succeeds.
- [x] 2.2 Add cart contracts to `backend/src/Modules/Ordering/Contracts.cs`:
  `CartItemResponse(Guid Id, Guid MenuDishId, string MenuDishName, decimal UnitPrice, int
  Quantity)`, `AddCartItemRequest(Guid MenuDishId)`, `UpdateCartItemRequest(int Quantity)`. Verify:
  `dotnet build` succeeds.
- [x] 2.3 Add `backend/src/Modules/Ordering/Services/ICartService.cs` + `CartService.cs`
  (depends on `ICartRepository`, `IMenuDishService` from `Menu`, `ITenantContext`):
  `ListAsync(Guid userId)` (creates no cart — returns empty when none exists yet; joins each
  `CartItem.MenuDishId` against `IMenuDishService.GetByIdAsync` live for name/price, per
  design.md Decision 2); `AddItemAsync(Guid userId, AddCartItemRequest)` (creates the cart
  lazily on first use per the `shopping-cart` spec; rejects when the dish doesn't exist or is
  unavailable; increments quantity if the dish is already in the cart); `UpdateQuantityAsync(Guid
  userId, Guid itemId, UpdateCartItemRequest)` (rejects a quantity ≤ 0; rejects acting on an item
  that isn't the caller's own); `RemoveItemAsync(Guid userId, Guid itemId)` (rejects acting on an
  item that isn't the caller's own). Verify: `dotnet build` succeeds.
- [x] 2.4 Wire `ICartService`/`CartService` into `OrderingModule.RegisterServices`. Verify:
  `dotnet build` succeeds.
- [x] 2.5 Add `backend/tests/WhiteLabel.Modules.Ordering.Tests/` (new test project, same shape as
  `WhiteLabel.Modules.Menu.Tests.csproj`, added to `WhiteLabel.slnx`) with `CartServiceTests.cs`
  (Moq + Shouldly, service-layer only). Cover: first add creates the cart at quantity 1; adding an
  already-present dish increments quantity instead of duplicating the line; adding a
  nonexistent/unavailable dish is rejected and nothing is persisted; setting quantity to 0 or
  below is rejected; updating/removing an item that belongs to a different user's cart is
  rejected; removing one item leaves the rest of the cart unchanged; listing reads live
  name/price via `IMenuDishService`, not a stored value. Verify:
  `dotnet test --filter "FullyQualifiedName~CartServiceTests"` passes.

## 3. Backend: Cart API

- [x] 3.1 Add `backend/src/Modules/Ordering/Controllers/CartController.cs`
  (`[ApiController] [Route("api/cart")]`, no `[RequireModule]`, `[Authorize]` throughout —
  design.md Decision 4): `GET items` (list), `POST items` (add), `PUT items/{itemId}` (update
  quantity), `DELETE items/{itemId}` (remove); each resolves the caller via the `sub` claim
  (same approach as `ProfileController.GetUserId()`) and translates service outcomes to
  `200`/`201`/`400`/`404` with no business logic in the controller body. Verify: `dotnet build`
  and `dotnet format --verify-no-changes` both pass.
- [x] 3.2 Add `backend/tests/WhiteLabel.Host.IntegrationTests/CartEndpointsTests.cs` against
  `WhiteLabelApiFactory` (real Postgres, real JWT auth, seeding a tenant + a menu category/dish
  through the existing dev/admin APIs). Cover: add creates the cart and returns it; add an
  already-present dish increments quantity; add a nonexistent or unavailable dish is rejected;
  listing shows live price after an admin changes the dish's price; updating quantity to 0 is
  rejected; removing an item removes only that item; every action requires a bearer token
  (`401` without one); a token from one user cannot update or remove another user's cart item.
  Verify:
  `dotnet test tests/WhiteLabel.Host.IntegrationTests --filter "FullyQualifiedName~CartEndpointsTests"`
  passes (Docker required).

## 4. Backend: Order service and repository

- [x] 4.1 Add `backend/src/Modules/Ordering/Repositories/IOrderRepository.cs`
  (`AddAsync(Order, ...)`, `AddItemsAsync(IEnumerable<OrderItem>, ...)`, `ListByUserIdAsync(Guid
  userId, ...)` — newest first, including items, `SaveChangesAsync(...)`) and its Host
  implementation `backend/src/Host/Persistence/EfOrderRepository.cs`. Verify: `dotnet build`
  succeeds.
- [x] 4.2 Add order contracts to `Contracts.cs`: `OrderItemResponse(Guid MenuDishId, string
  MenuDishName, decimal UnitPrice, int Quantity)`, `OrderResponse(Guid Id, string Status,
  DateTimeOffset PlacedAt, IReadOnlyCollection<OrderItemResponse> Items, decimal Total)` (`Status`
  as a string, not the enum — same reasoning as `ProfileResponse.Role`, see
  `add-user-profile`'s design.md Decision 6 — and `Total` computed server-side as
  `Σ UnitPrice × Quantity`, not stored). Verify: `dotnet build` succeeds.
- [x] 4.3 Add `backend/src/Modules/Ordering/Services/IOrderService.cs` + `OrderService.cs`
  (depends on `ICartRepository`, `IOrderRepository`, `IMenuDishService`, `ITenantContext`):
  `CheckoutAsync(Guid userId)` — loads the cart, rejects an empty cart, re-validates every item
  against `IMenuDishService` and rejects (naming the offending item(s), cart left untouched) if
  any is now missing/unavailable, otherwise creates the `Order` + snapshotted `OrderItem`s and
  removes every `CartItem` in one `SaveChangesAsync` (design.md Decision 5); `ListForUserAsync(Guid
  userId)` — the caller's orders newest first. Verify: `dotnet build` succeeds.
- [x] 4.4 Wire `IOrderService`/`OrderService` into `OrderingModule.RegisterServices`. Verify:
  `dotnet build` succeeds.
- [x] 4.5 Add `OrderServiceTests.cs` to `WhiteLabel.Modules.Ordering.Tests`. Cover: checkout from a
  populated cart creates one order item per cart item with the dish's current name/price
  snapshotted, sets status to `Submitted`, and empties the cart; checkout with an empty cart is
  rejected and creates no order; checkout with a now-unavailable or deleted dish in the cart is
  rejected, names that item, creates no order, and leaves the cart untouched; a later price change
  on a dish does not affect an already-placed order's snapshotted item; listing returns only the
  calling user's orders, newest first, with each item's quantity/name/price and the order's total.
  Verify: `dotnet test --filter "FullyQualifiedName~OrderServiceTests"` passes.

## 5. Backend: Orders API

- [x] 5.1 Add `backend/src/Modules/Ordering/Controllers/OrdersController.cs`
  (`[ApiController] [Route("api/orders")]`, no `[RequireModule]`, `[Authorize]`): `POST` (checkout)
  returning `201` with the created order or `400` naming the rejected item(s)/empty-cart reason;
  `GET me` (history) returning `200` with the list. Verify: `dotnet build` and
  `dotnet format --verify-no-changes` both pass.
- [x] 5.2 Add `backend/tests/WhiteLabel.Host.IntegrationTests/OrdersEndpointsTests.cs` against
  `WhiteLabelApiFactory`. Cover: checkout from a cart with items returns `201` with the correct
  snapshotted items/total and empties the cart (confirmed via a follow-up `GET /api/cart/items`);
  checkout with an empty cart returns `400`; checkout with an unavailable dish in the cart returns
  `400` naming it and leaves the cart populated; `GET /api/orders/me` returns the caller's orders
  newest first and an empty list for a user with none; a token from one user cannot see another
  user's orders; both endpoints require a bearer token. Verify:
  `dotnet test tests/WhiteLabel.Host.IntegrationTests --filter "FullyQualifiedName~OrdersEndpointsTests"`
  passes (Docker required).

## 6. Frontend: cart model, service, and Add to Cart

- [x] 6.1 Add `frontend/src/app/core/cart/cart.model.ts`: `CartItem` (`id`, `menuDishId`,
  `menuDishName`, `unitPrice`, `quantity`), `AddCartItemRequest` (`menuDishId`),
  `UpdateCartItemRequest` (`quantity`) — mirroring the backend contracts from task 2.2 exactly.
  Verify: `npm run build` succeeds.
- [x] 6.2 Add `frontend/src/app/core/cart/cart.service.ts`: an `httpResource<CartItem[]>` over
  `GET ${environment.apiBaseUrl}/api/cart/items` (`defaultValue: []`), plus `addItem`,
  `updateQuantity`, `removeItem` methods that call the matching endpoint and then
  `.reload()` the cart resource (design.md Decision 7 — same "mutate then reload" shape
  `MenuService`'s admin methods already use). Add `cart.service.spec.ts` (same
  `HttpTestingController` style as `menu.service.spec.ts`) covering the requested URL/method for
  each of the four operations and that a successful mutation triggers a reload. Verify: `npm test`
  passes for the new spec.
- [x] 6.3 Add an "Add to Cart" button to each available dish card in
  `frontend/src/app/features/menu/menu-page/menu-page.html`, shown only when
  `authService.isAuthenticated()` (inject `AuthService` into `MenuPage`, design.md Decision 6);
  calls `cartService.addItem({ menuDishId: dish.id })`, then
  `notification.success('Added to cart')` or `notification.error(extractErrorMessage(err))` on
  failure (the `operation-feedback` delta's cart-add requirement). No button renders for an
  unavailable dish (it already shows the "Unavailable" badge). Extend `menu-page.spec.ts`: the
  button is shown for available dishes when signed in, hidden for unavailable dishes, hidden
  entirely when signed out, and clicking it calls `cartService.addItem` with the dish's id and
  shows the success/error notification appropriately. Verify: `npm test` passes.

## 7. Frontend: Cart page

- [x] 7.1 Rewrite `frontend/src/app/shell/cart-page/` (`.ts`/`.html`/`.scss`/`.spec.ts`): injects
  `CartService`, `OrderService` (task 8), `NotificationService`; renders each cart item (name,
  live unit price, a quantity `<input type="number" min="1">` bound via `(change)` to
  `cartService.updateQuantity` — design.md Decision 8 — a remove button, and a line subtotal), an
  overall total, and an "Order" button (disabled when the cart is empty) that calls
  `orderService.checkout()`; shows a success toast and relies on the cart resource's reload
  (already empty after a successful checkout) to clear the page, or an error popup naming the
  rejected item(s) on failure, leaving the cart's last-known contents visible (the
  `operation-feedback` delta's checkout requirements). Shows an "Your cart is empty" message when
  there are no items. Spec covers: items render with live name/price/quantity and a running total;
  changing quantity calls `updateQuantity` with the new value; removing calls `removeItem`;
  ordering with items calls `checkout`, shows a success toast; ordering fails shows an error popup
  naming the item and leaves the displayed items unchanged; an empty cart shows the empty message
  and a disabled Order button. Verify: `npm test` passes.

## 8. Frontend: order model, service, and order history

- [x] 8.1 Add `frontend/src/app/core/orders/order.model.ts`: `OrderItem` (`menuDishId`,
  `menuDishName`, `unitPrice`, `quantity`), `Order` (`id`, `status`, `placedAt`, `items`, `total`)
  — mirroring the backend contracts from task 4.2 exactly. Verify: `npm run build` succeeds.
- [x] 8.2 Add `frontend/src/app/core/orders/order.service.ts`: `checkout()` (`POST
  ${environment.apiBaseUrl}/api/orders`, then reloads `CartService`'s cart resource — the one
  coupling between the two services, design.md Decision 7) and an `httpResource<Order[]>` over
  `GET ${environment.apiBaseUrl}/api/orders/me` (`defaultValue: []`) for order history. Add
  `order.service.spec.ts` covering the requested URL/method for `checkout()` and that it triggers
  the cart resource's reload, and that the orders resource fetches from the right URL. Verify:
  `npm test` passes for the new spec.
- [x] 8.3 Rewrite `frontend/src/app/features/profile/profile-page/order-history-tab/`
  (`.ts`/`.html`/`.scss`/`.spec.ts`): injects `OrderService`; lists each order (placed-at time,
  status, its items with quantity and snapshotted price, and its total), newest first; shows a
  "No orders yet" message when the list is empty. Spec covers: orders render with their
  placed-at/status/items/total; an empty order history shows the empty message rather than a
  blank or broken list. Verify: `npm test` passes.

## 9. Full verification sweep

- [x] 9.1 Backend: `cd backend && dotnet build`, `dotnet format --verify-no-changes`,
  `dotnet test`, and `dotnet test tests/WhiteLabel.Host.IntegrationTests` (Docker up). Verify: all
  four succeed with no regression in any existing Identity/Menu/SharedKernel test.
- [x] 9.2 Frontend: `cd frontend && npm run lint`, `npm test`, `npm run build`. Verify: all three
  succeed with no regression in any existing spec.
- [x] 9.3 No e2e coverage is added for this change, per the request — skip `cd e2e && npm test`
  for this change's own scope, but if it's convenient to run it anyway, confirm it still passes
  unchanged (nothing in this change touches toolbar test ids, routes, or page objects the existing
  e2e suite depends on). This assumption was partly wrong: `e2e/tests/profile.spec.ts` (from
  `add-user-profile`) asserted on the old History-of-orders/Cart *placeholder* test ids, which
  this change's own real content replaced — updated its two assertions (not new coverage) to match
  the real empty-state test ids instead. No new e2e spec was added. Verify:
  `cd e2e && npm test` passes (9/9).
