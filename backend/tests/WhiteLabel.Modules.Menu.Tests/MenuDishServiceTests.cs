using Moq;
using Shouldly;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Menu.Tests;

public class MenuDishServiceTests
{
    private sealed class Fixture
    {
        public Mock<IMenuDishRepository> DishRepository { get; } = new();
        public Mock<IMenuCategoryRepository> CategoryRepository { get; } = new();
        public Mock<ITenantContext> TenantContext { get; } = new();

        public Fixture() => TenantContext.SetupGet(t => t.TenantId).Returns(Guid.NewGuid());

        public MenuDishService CreateService() => new(DishRepository.Object, CategoryRepository.Object, TenantContext.Object);
    }

    private static CreateMenuDishRequest CreateRequest(Guid categoryId, string? imageUrl = null) =>
        new(categoryId, "Burger", "Beef burger", 9.99m, true, imageUrl, 350);

    [Fact]
    public async Task CreateAsync_NoImageUrlSupplied_AssignsDefaultPlaceholder()
    {
        var fixture = new Fixture();
        var categoryId = Guid.NewGuid();
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MenuCategory { Id = categoryId, TenantId = Guid.NewGuid(), Name = "Mains" });

        var result = await fixture.CreateService().CreateAsync(CreateRequest(categoryId));

        result.Outcome.ShouldBe(CreateMenuDishOutcome.Success);
        result.Dish!.ImageUrl.ShouldStartWith("https://picsum.photos/seed/");
        result.Dish.ImageUrl.ShouldContain(result.Dish.Id.ToString());
    }

    [Fact]
    public async Task CreateAsync_ExplicitImageUrlSupplied_StoresItUnchanged()
    {
        var fixture = new Fixture();
        var categoryId = Guid.NewGuid();
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(categoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MenuCategory { Id = categoryId, TenantId = Guid.NewGuid(), Name = "Mains" });

        var result = await fixture.CreateService().CreateAsync(CreateRequest(categoryId, "https://example.com/burger.jpg"));

        result.Outcome.ShouldBe(CreateMenuDishOutcome.Success);
        result.Dish!.ImageUrl.ShouldBe("https://example.com/burger.jpg");
    }

    [Fact]
    public async Task CreateAsync_CategoryNotOwnedByTenant_RejectsAndDoesNotAddDish()
    {
        var fixture = new Fixture();
        var categoryId = Guid.NewGuid();
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(categoryId, It.IsAny<CancellationToken>())).ReturnsAsync((MenuCategory?)null);

        var result = await fixture.CreateService().CreateAsync(CreateRequest(categoryId));

        result.Outcome.ShouldBe(CreateMenuDishOutcome.CategoryNotFound);
        result.Dish.ShouldBeNull();
        fixture.DishRepository.Verify(r => r.AddAsync(It.IsAny<MenuDish>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_MovingToCategoryBelongingToTenant_ReassignsDish()
    {
        var fixture = new Fixture();
        var dish = new MenuDish
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            MenuCategoryId = Guid.NewGuid(),
            Name = "Old",
            ImageUrl = "https://example.com/old.jpg",
        };
        var newCategoryId = Guid.NewGuid();
        fixture.DishRepository.Setup(r => r.FindByIdAsync(dish.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dish);
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(newCategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MenuCategory { Id = newCategoryId, TenantId = Guid.NewGuid(), Name = "Desserts" });

        var request = new UpdateMenuDishRequest(newCategoryId, "New Name", null, 5.5m, true, "https://example.com/new.jpg", 200);
        var result = await fixture.CreateService().UpdateAsync(dish.Id, request);

        result.Outcome.ShouldBe(UpdateMenuDishOutcome.Success);
        result.Dish!.MenuCategoryId.ShouldBe(newCategoryId);
        dish.MenuCategoryId.ShouldBe(newCategoryId);
    }

    [Fact]
    public async Task UpdateAsync_MovingToCategoryNotOwnedByTenant_RejectsAndLeavesDishUnchanged()
    {
        var fixture = new Fixture();
        var originalCategoryId = Guid.NewGuid();
        var dish = new MenuDish
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            MenuCategoryId = originalCategoryId,
            Name = "Old",
            ImageUrl = "https://example.com/old.jpg",
        };
        var otherTenantsCategoryId = Guid.NewGuid();
        fixture.DishRepository.Setup(r => r.FindByIdAsync(dish.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dish);
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(otherTenantsCategoryId, It.IsAny<CancellationToken>())).ReturnsAsync((MenuCategory?)null);

        var request = new UpdateMenuDishRequest(otherTenantsCategoryId, "New Name", null, 5.5m, true, "https://example.com/new.jpg", 200);
        var result = await fixture.CreateService().UpdateAsync(dish.Id, request);

        result.Outcome.ShouldBe(UpdateMenuDishOutcome.CategoryNotFound);
        dish.MenuCategoryId.ShouldBe(originalCategoryId);
        fixture.DishRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_UnknownDish_ReturnsDishNotFound()
    {
        var fixture = new Fixture();
        fixture.DishRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((MenuDish?)null);

        var request = new UpdateMenuDishRequest(Guid.NewGuid(), "New Name", null, 5.5m, true, "https://example.com/new.jpg", 200);
        var result = await fixture.CreateService().UpdateAsync(Guid.NewGuid(), request);

        result.Outcome.ShouldBe(UpdateMenuDishOutcome.DishNotFound);
    }
}
