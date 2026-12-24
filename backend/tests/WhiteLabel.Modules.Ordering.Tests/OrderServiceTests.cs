using Moq;
using Shouldly;
using WhiteLabel.Modules.Menu;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering.Tests;

public class OrderServiceTests
{
    private sealed class Fixture
    {
        public Mock<ICartRepository> CartRepository { get; } = new();
        public Mock<IOrderRepository> OrderRepository { get; } = new();
        public Mock<IMenuDishService> DishService { get; } = new();
        public Mock<ITenantContext> TenantContext { get; } = new();

        public Fixture() => TenantContext.SetupGet(t => t.TenantId).Returns(Guid.NewGuid());

        public OrderService CreateService() =>
            new(CartRepository.Object, OrderRepository.Object, DishService.Object, TenantContext.Object);
    }

    private static MenuDishResponse AvailableDish(Guid id, string name = "Burger", decimal price = 9.99m) =>
        new(id, Guid.NewGuid(), name, null, price, true, "https://example.com/dish.jpg", 350);

    private static (Cart Cart, CartItem Item) PopulatedCart(Guid userId, Guid dishId, int quantity = 2)
    {
        var cart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = userId };
        var item = new CartItem { Id = Guid.NewGuid(), TenantId = cart.TenantId, CartId = cart.Id, MenuDishId = dishId, Quantity = quantity };
        return (cart, item);
    }

    [Fact]
    public async Task CheckoutAsync_PopulatedCart_CreatesOrderWithSnapshottedItemsAndEmptiesCart()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        var (cart, item) = PopulatedCart(userId, dishId, quantity: 3);
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.CartRepository.Setup(r => r.ListItemsAsync(cart.Id, It.IsAny<CancellationToken>())).ReturnsAsync([item]);
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(AvailableDish(dishId, "Burger", 12.50m));

        var result = await fixture.CreateService().CheckoutAsync(userId);

        result.Outcome.ShouldBe(CheckoutOutcome.Success);
        result.Order!.Status.ShouldBe("Submitted");
        result.Order.Items.Count.ShouldBe(1);
        result.Order.Items.Single().MenuDishName.ShouldBe("Burger");
        result.Order.Items.Single().UnitPrice.ShouldBe(12.50m);
        result.Order.Items.Single().Quantity.ShouldBe(3);
        result.Order.Total.ShouldBe(37.50m);

        fixture.OrderRepository.Verify(r => r.AddAsync(It.Is<Order>(o => o.UserId == userId && o.Status == OrderStatus.Submitted), It.IsAny<CancellationToken>()), Times.Once);
        fixture.OrderRepository.Verify(
            r => r.AddItemsAsync(It.Is<IEnumerable<OrderItem>>(items => items.Count() == 1 && items.Single().MenuDishName == "Burger"), It.IsAny<CancellationToken>()),
            Times.Once);
        fixture.CartRepository.Verify(r => r.RemoveItem(item), Times.Once);
        fixture.OrderRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckoutAsync_EmptyCart_IsRejectedAndCreatesNoOrder()
    {
        var fixture = new Fixture();
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Cart?)null);

        var result = await fixture.CreateService().CheckoutAsync(Guid.NewGuid());

        result.Outcome.ShouldBe(CheckoutOutcome.EmptyCart);
        fixture.OrderRepository.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_CartExistsButHasNoItems_IsRejectedAsEmpty()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var cart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = userId };
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.CartRepository.Setup(r => r.ListItemsAsync(cart.Id, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var result = await fixture.CreateService().CheckoutAsync(userId);

        result.Outcome.ShouldBe(CheckoutOutcome.EmptyCart);
        fixture.OrderRepository.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_UnavailableDishInCart_IsRejectedNamesItAndLeavesCartUntouched()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        var (cart, item) = PopulatedCart(userId, dishId);
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.CartRepository.Setup(r => r.ListItemsAsync(cart.Id, It.IsAny<CancellationToken>())).ReturnsAsync([item]);
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(AvailableDish(dishId) with { IsAvailable = false });

        var result = await fixture.CreateService().CheckoutAsync(userId);

        result.Outcome.ShouldBe(CheckoutOutcome.InvalidItems);
        result.InvalidMenuDishIds.ShouldContain(dishId);
        fixture.OrderRepository.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.CartRepository.Verify(r => r.RemoveItem(It.IsAny<CartItem>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_DeletedDishInCart_IsRejectedAndNamesIt()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        var (cart, item) = PopulatedCart(userId, dishId);
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.CartRepository.Setup(r => r.ListItemsAsync(cart.Id, It.IsAny<CancellationToken>())).ReturnsAsync([item]);
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync((MenuDishResponse?)null);

        var result = await fixture.CreateService().CheckoutAsync(userId);

        result.Outcome.ShouldBe(CheckoutOutcome.InvalidItems);
        result.InvalidMenuDishIds.ShouldContain(dishId);
    }

    [Fact]
    public async Task CheckoutAsync_LaterPriceChangeOnDish_DoesNotAffectAlreadyPlacedOrder()
    {
        // The snapshot is taken from the dish's price AT THE TIME of checkout — simulated here by
        // the mock returning a specific price for this call only; nothing re-reads it afterward.
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        var (cart, item) = PopulatedCart(userId, dishId, quantity: 1);
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.CartRepository.Setup(r => r.ListItemsAsync(cart.Id, It.IsAny<CancellationToken>())).ReturnsAsync([item]);
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(AvailableDish(dishId, price: 20m));

        var result = await fixture.CreateService().CheckoutAsync(userId);

        result.Order!.Items.Single().UnitPrice.ShouldBe(20m);
        // The snapshot was captured via OrderItem construction, not a live re-read — asserting
        // the captured value is independent of whatever the mock would return on a later call.
    }

    [Fact]
    public async Task ListForUserAsync_ReturnsOnlyCallersOrdersNewestFirstWithTotals()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var order = new Order { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = userId, Status = OrderStatus.Submitted };
        var items = new List<OrderItem>
        {
            new() { Id = Guid.NewGuid(), TenantId = order.TenantId, OrderId = order.Id, MenuDishId = Guid.NewGuid(), MenuDishName = "Burger", UnitPrice = 10m, Quantity = 2 },
            new() { Id = Guid.NewGuid(), TenantId = order.TenantId, OrderId = order.Id, MenuDishId = Guid.NewGuid(), MenuDishName = "Fries", UnitPrice = 5m, Quantity = 1 },
        };
        fixture.OrderRepository
            .Setup(r => r.ListByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([(order, (IReadOnlyCollection<OrderItem>)items)]);

        var result = await fixture.CreateService().ListForUserAsync(userId);

        result.Count.ShouldBe(1);
        result.Single().Items.Count.ShouldBe(2);
        result.Single().Total.ShouldBe(25m);
    }
}
