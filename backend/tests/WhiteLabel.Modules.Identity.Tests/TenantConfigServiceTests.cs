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

    private static TenantConfigService CreateService(
        Mock<ITenantContext>? tenantContext = null,
        Mock<ITenantRepository>? tenantRepository = null) =>
        new((tenantContext ?? new Mock<ITenantContext>()).Object, (tenantRepository ?? new Mock<ITenantRepository>()).Object);

    [Fact]
    public async Task GetCurrentTenantConfigAsync_NoThemeExtrasConfigured_ReturnsDefaults()
    {
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(t => t.GetTenantAsync(It.IsAny<CancellationToken>())).ReturnsAsync(CreateTenant());
        var service = CreateService(tenantContext);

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
        var service = CreateService(tenantContext);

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
        var service = CreateService(tenantContext);

        var result = await service.GetCurrentTenantConfigAsync();

        result.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateCurrentTenantConfigAsync_FullUpdate_ReplacesAllEditableFields()
    {
        var tenant = CreateTenant();
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(t => t.TenantId).Returns(tenant.Id);
        var tenantRepository = new Mock<ITenantRepository>();
        tenantRepository.Setup(r => r.FindTrackedByIdAsync(tenant.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
        var service = CreateService(tenantContext, tenantRepository);

        var request = new UpdateTenantConfigRequest(
            Name: "Renamed Tenant",
            PrimaryColor: "#112233",
            SecondaryColor: "#445566",
            LogoUrl: "https://example.com/logo.png",
            FaviconUrl: "https://example.com/favicon.ico",
            HeadingFont: "Playfair Display",
            BodyFont: "Lato",
            SpacingUnitPx: 12);

        var result = await service.UpdateCurrentTenantConfigAsync(request);

        result.ShouldNotBeNull();
        result.Name.ShouldBe("Renamed Tenant");
        result.PrimaryColor.ShouldBe("#112233");
        result.SecondaryColor.ShouldBe("#445566");
        result.LogoUrl.ShouldBe("https://example.com/logo.png");
        result.FaviconUrl.ShouldBe("https://example.com/favicon.ico");
        result.HeadingFont.ShouldBe("Playfair Display");
        result.BodyFont.ShouldBe("Lato");
        result.SpacingUnitPx.ShouldBe(12);
        tenantRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateCurrentTenantConfigAsync_NullFontAndSpacingFields_FallBackToDefaultsOnNextRead()
    {
        var tenant = CreateTenant();
        tenant.ThemeExtras.HeadingFont = "Playfair Display";
        tenant.ThemeExtras.BodyFont = "Lato";
        tenant.ThemeExtras.SpacingUnitPx = 12;
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(t => t.TenantId).Returns(tenant.Id);
        tenantContext.Setup(t => t.GetTenantAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
        var tenantRepository = new Mock<ITenantRepository>();
        tenantRepository.Setup(r => r.FindTrackedByIdAsync(tenant.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
        var service = CreateService(tenantContext, tenantRepository);

        var request = new UpdateTenantConfigRequest(
            Name: tenant.Name,
            PrimaryColor: tenant.PrimaryColor,
            SecondaryColor: tenant.SecondaryColor,
            LogoUrl: null,
            FaviconUrl: null,
            HeadingFont: null,
            BodyFont: null,
            SpacingUnitPx: null);

        var updateResult = await service.UpdateCurrentTenantConfigAsync(request);
        updateResult.ShouldNotBeNull();
        updateResult.HeadingFont.ShouldBe("Roboto");
        updateResult.BodyFont.ShouldBe("Roboto");
        updateResult.SpacingUnitPx.ShouldBe(8);

        var readResult = await service.GetCurrentTenantConfigAsync();
        readResult.ShouldNotBeNull();
        readResult.HeadingFont.ShouldBe("Roboto");
        readResult.BodyFont.ShouldBe("Roboto");
        readResult.SpacingUnitPx.ShouldBe(8);
    }

    [Fact]
    public async Task UpdateCurrentTenantConfigAsync_NoTenantResolved_ReturnsNull()
    {
        var tenantContext = new Mock<ITenantContext>();
        tenantContext.Setup(t => t.TenantId).Returns((Guid?)null);
        var service = CreateService(tenantContext);

        var result = await service.UpdateCurrentTenantConfigAsync(new UpdateTenantConfigRequest(
            "Name", "#000000", "#ffffff", null, null, null, null, null));

        result.ShouldBeNull();
    }
}
