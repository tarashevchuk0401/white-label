using Moq;
using Shouldly;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Menu.Tests;

public class MenuCategoryServiceTests
{
    private sealed class Fixture
    {
        public Mock<IMenuCategoryRepository> CategoryRepository { get; } = new();
        public Mock<ITenantContext> TenantContext { get; } = new();

        public Fixture() => TenantContext.SetupGet(t => t.TenantId).Returns(Guid.NewGuid());

        public MenuCategoryService CreateService() => new(CategoryRepository.Object, TenantContext.Object);
    }

    [Fact]
    public async Task CreateAsync_Success_AddsCategoryForCurrentTenant()
    {
        var fixture = new Fixture();
        var tenantId = Guid.NewGuid();
        fixture.TenantContext.SetupGet(t => t.TenantId).Returns(tenantId);

        var result = await fixture.CreateService().CreateAsync(new CreateMenuCategoryRequest("Starters"));

        result.Name.ShouldBe("Starters");
        fixture.CategoryRepository.Verify(
            r => r.AddAsync(It.Is<MenuCategory>(c => c.TenantId == tenantId && c.Name == "Starters"), It.IsAny<CancellationToken>()),
            Times.Once);
        fixture.CategoryRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ExistingCategory_RenamesAndSaves()
    {
        var fixture = new Fixture();
        var category = new MenuCategory { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), Name = "Old Name" };
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(category.Id, It.IsAny<CancellationToken>())).ReturnsAsync(category);

        var result = await fixture.CreateService().UpdateAsync(category.Id, new UpdateMenuCategoryRequest("New Name"));

        result.ShouldNotBeNull();
        result!.Name.ShouldBe("New Name");
        category.Name.ShouldBe("New Name");
        fixture.CategoryRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_UnknownCategory_ReturnsNull()
    {
        var fixture = new Fixture();
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((MenuCategory?)null);

        var result = await fixture.CreateService().UpdateAsync(Guid.NewGuid(), new UpdateMenuCategoryRequest("New Name"));

        result.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteAsync_ExistingCategory_RemovesAndReturnsTrue()
    {
        var fixture = new Fixture();
        var category = new MenuCategory { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), Name = "Mains" };
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(category.Id, It.IsAny<CancellationToken>())).ReturnsAsync(category);

        var result = await fixture.CreateService().DeleteAsync(category.Id);

        result.ShouldBeTrue();
        fixture.CategoryRepository.Verify(r => r.Remove(category), Times.Once);
        fixture.CategoryRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_UnknownCategory_ReturnsFalseWithoutSaving()
    {
        var fixture = new Fixture();
        fixture.CategoryRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((MenuCategory?)null);

        var result = await fixture.CreateService().DeleteAsync(Guid.NewGuid());

        result.ShouldBeFalse();
        fixture.CategoryRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
