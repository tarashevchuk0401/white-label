using Moq;
using Shouldly;
using WhiteLabel.Modules.Menu;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering.Tests;

public class CartServiceTests
{
    private sealed class Fixture
    {
        public Mock<ICartRepository> CartRepository { get; } = new();
        public Mock<IMenuDishService> DishService { get; } = new();
        public Mock<ITenantContext> TenantContext { get; } = new();

        public Fixture() => TenantContext.SetupGet(t => t.TenantId).Returns(Guid.NewGuid());

        public CartService CreateService() => new(CartRepository.Object, DishService.Object, TenantContext.Object);
    }

    private static MenuDishResponse AvailableDish(Guid id, string name = "Burger", decimal price = 9.99m) =>
        new(id, Guid.NewGuid(), name, null, price, true, "https://example.com/dish.jpg", 350);

    [Fact]
    public async Task AddItemAsync_FirstAdd_CreatesCartAtQuantityOne()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(AvailableDish(dishId));
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((Cart?)null);
        fixture.CartRepository
            .Setup(r => r.ListItemsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await fixture.CreateService().AddItemAsync(userId, new AddCartItemRequest(dishId));

        result.Outcome.ShouldBe(AddCartItemOutcome.Success);
        result.Item!.Quantity.ShouldBe(1);
        fixture.CartRepository.Verify(r => r.AddAsync(It.Is<Cart>(c => c.UserId == userId), It.IsAny<CancellationToken>()), Times.Once);
        fixture.CartRepository.Verify(
            r => r.AddItemAsync(It.Is<CartItem>(i => i.MenuDishId == dishId && i.Quantity == 1), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_DishAlreadyInCart_IncrementsQuantityInsteadOfDuplicating()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        var cart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = userId };
        var existingItem = new CartItem { Id = Guid.NewGuid(), TenantId = cart.TenantId, CartId = cart.Id, MenuDishId = dishId, Quantity = 2 };
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(AvailableDish(dishId));
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.CartRepository.Setup(r => r.ListItemsAsync(cart.Id, It.IsAny<CancellationToken>())).ReturnsAsync([existingItem]);

        var result = await fixture.CreateService().AddItemAsync(userId, new AddCartItemRequest(dishId));

        result.Outcome.ShouldBe(AddCartItemOutcome.Success);
        existingItem.Quantity.ShouldBe(3);
        fixture.CartRepository.Verify(r => r.AddItemAsync(It.IsAny<CartItem>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.CartRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_DishDoesNotExist_RejectsAndPersistsNothing()
    {
        var fixture = new Fixture();
        fixture.DishService.Setup(s => s.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((MenuDishResponse?)null);

        var result = await fixture.CreateService().AddItemAsync(Guid.NewGuid(), new AddCartItemRequest(Guid.NewGuid()));

        result.Outcome.ShouldBe(AddCartItemOutcome.DishNotFound);
        fixture.CartRepository.Verify(r => r.AddAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.CartRepository.Verify(r => r.AddItemAsync(It.IsAny<CartItem>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.CartRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_DishUnavailable_RejectsAndPersistsNothing()
    {
        var fixture = new Fixture();
        var dishId = Guid.NewGuid();
        var unavailableDish = AvailableDish(dishId) with { IsAvailable = false };
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(unavailableDish);

        var result = await fixture.CreateService().AddItemAsync(Guid.NewGuid(), new AddCartItemRequest(dishId));

        result.Outcome.ShouldBe(AddCartItemOutcome.DishUnavailable);
        fixture.CartRepository.Verify(r => r.AddAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateQuantityAsync_NonPositiveQuantity_IsRejected()
    {
        var fixture = new Fixture();

        var result = await fixture.CreateService().UpdateQuantityAsync(Guid.NewGuid(), Guid.NewGuid(), new UpdateCartItemRequest(0));

        result.Outcome.ShouldBe(UpdateCartItemOutcome.InvalidQuantity);
        fixture.CartRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateQuantityAsync_ItemBelongsToDifferentUser_IsRejected()
    {
        var fixture = new Fixture();
        var owningUser = Guid.NewGuid();
        var callingUser = Guid.NewGuid();
        var ownerCart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = owningUser };
        var item = new CartItem { Id = Guid.NewGuid(), TenantId = ownerCart.TenantId, CartId = ownerCart.Id, MenuDishId = Guid.NewGuid(), Quantity = 1 };
        fixture.CartRepository.Setup(r => r.FindItemByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);
        // The calling user has their own, different cart.
        fixture.CartRepository
            .Setup(r => r.FindByUserIdAsync(callingUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cart { Id = Guid.NewGuid(), TenantId = ownerCart.TenantId, UserId = callingUser });

        var result = await fixture.CreateService().UpdateQuantityAsync(callingUser, item.Id, new UpdateCartItemRequest(5));

        result.Outcome.ShouldBe(UpdateCartItemOutcome.ItemNotFound);
        item.Quantity.ShouldBe(1);
    }

    [Fact]
    public async Task UpdateQuantityAsync_OwnItem_UpdatesQuantity()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        var cart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = userId };
        var item = new CartItem { Id = Guid.NewGuid(), TenantId = cart.TenantId, CartId = cart.Id, MenuDishId = dishId, Quantity = 1 };
        fixture.CartRepository.Setup(r => r.FindItemByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(AvailableDish(dishId));

        var result = await fixture.CreateService().UpdateQuantityAsync(userId, item.Id, new UpdateCartItemRequest(4));

        result.Outcome.ShouldBe(UpdateCartItemOutcome.Success);
        item.Quantity.ShouldBe(4);
    }

    [Fact]
    public async Task RemoveItemAsync_OwnItem_RemovesOnlyThatItem()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var cart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = userId };
        var item = new CartItem { Id = Guid.NewGuid(), TenantId = cart.TenantId, CartId = cart.Id, MenuDishId = Guid.NewGuid(), Quantity = 1 };
        fixture.CartRepository.Setup(r => r.FindItemByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);

        var outcome = await fixture.CreateService().RemoveItemAsync(userId, item.Id);

        outcome.ShouldBe(RemoveCartItemOutcome.Success);
        fixture.CartRepository.Verify(r => r.RemoveItem(item), Times.Once);
        fixture.CartRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveItemAsync_ItemBelongsToDifferentUser_IsRejected()
    {
        var fixture = new Fixture();
        var owningUser = Guid.NewGuid();
        var callingUser = Guid.NewGuid();
        var ownerCart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = owningUser };
        var item = new CartItem { Id = Guid.NewGuid(), TenantId = ownerCart.TenantId, CartId = ownerCart.Id, MenuDishId = Guid.NewGuid(), Quantity = 1 };
        fixture.CartRepository.Setup(r => r.FindItemByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);
        fixture.CartRepository
            .Setup(r => r.FindByUserIdAsync(callingUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cart { Id = Guid.NewGuid(), TenantId = ownerCart.TenantId, UserId = callingUser });

        var outcome = await fixture.CreateService().RemoveItemAsync(callingUser, item.Id);

        outcome.ShouldBe(RemoveCartItemOutcome.ItemNotFound);
        fixture.CartRepository.Verify(r => r.RemoveItem(It.IsAny<CartItem>()), Times.Never);
    }

    [Fact]
    public async Task ListAsync_ReadsLiveNameAndPrice_NotAStoredValue()
    {
        var fixture = new Fixture();
        var userId = Guid.NewGuid();
        var dishId = Guid.NewGuid();
        var cart = new Cart { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), UserId = userId };
        var item = new CartItem { Id = Guid.NewGuid(), TenantId = cart.TenantId, CartId = cart.Id, MenuDishId = dishId, Quantity = 2 };
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(cart);
        fixture.CartRepository.Setup(r => r.ListItemsAsync(cart.Id, It.IsAny<CancellationToken>())).ReturnsAsync([item]);
        fixture.DishService.Setup(s => s.GetByIdAsync(dishId, It.IsAny<CancellationToken>())).ReturnsAsync(AvailableDish(dishId, "Updated Name", 15.50m));

        var result = await fixture.CreateService().ListAsync(userId);

        result.Count.ShouldBe(1);
        result.First().MenuDishName.ShouldBe("Updated Name");
        result.First().UnitPrice.ShouldBe(15.50m);
        result.First().Quantity.ShouldBe(2);
    }

    [Fact]
    public async Task ListAsync_NoCartYet_ReturnsEmpty()
    {
        var fixture = new Fixture();
        fixture.CartRepository.Setup(r => r.FindByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Cart?)null);

        var result = await fixture.CreateService().ListAsync(Guid.NewGuid());

        result.ShouldBeEmpty();
    }
}
