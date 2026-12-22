using Moq;
using Shouldly;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity.Tests;

public class TenantConfigServiceTests
{
    private static Tenant CreateTenant() => new()
    {
        Id = Guid.NewGuid(),
        Slug = "acme",
        Name = "Acme",
    };

    [Fact]
    public async Task GetCurrentTenantConfigAsync_NoThemeExtrasConfigured_ReturnsDefaults()
    {
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(t => t.GetTenantAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateTenant());
        var service = new TenantConfigService(tenantContext.Object);

        var result = await service.GetCurrentTenantConfigAsync();

        result.ShouldNotBeNull();
        result.HeadingFont.ShouldBe("Roboto");
        result.BodyFont.ShouldBe("Roboto");
        result.SpacingUnitPx.ShouldBe(8);
    }

    [Fact]
    public async Task GetCurrentTenantConfigAsync_ThemeExtrasConfigured_ReturnsConfiguredValues()
    {
        var tenant = CreateTenant();
        tenant.ThemeExtras.HeadingFont = "Playfair Display";
        tenant.ThemeExtras.BodyFont = "Lato";
        tenant.ThemeExtras.SpacingUnitPx = 10;
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(t => t.GetTenantAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
        var service = new TenantConfigService(tenantContext.Object);

        var result = await service.GetCurrentTenantConfigAsync();

        result.ShouldNotBeNull();
        result.HeadingFont.ShouldBe("Playfair Display");
        result.BodyFont.ShouldBe("Lato");
        result.SpacingUnitPx.ShouldBe(10);
    }

    [Fact]
    public async Task GetCurrentTenantConfigAsync_NoTenantResolved_ReturnsNull()
    {
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(t => t.GetTenantAsync(It.IsAny<CancellationToken>())).ReturnsAsync((Tenant?)null);
        var service = new TenantConfigService(tenantContext.Object);

        var result = await service.GetCurrentTenantConfigAsync();

        result.ShouldBeNull();
    }
}
