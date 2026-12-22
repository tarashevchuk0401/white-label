using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Shouldly;
using WhiteLabel.Modules.Identity;

namespace WhiteLabel.Host.IntegrationTests;

public class DevTenantsControllerTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
{
    [Fact]
    public async Task Create_ReturnsCreated_WithTenantIdAndSlug()
    {
        var client = factory.CreateClient();
        var slug = $"dev-controller-{Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync("/api/dev/tenants", new { slug, name = "Dev Controller Tenant" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreatedTenantResponse>();
        body!.Slug.ShouldBe(slug);
        body.Id.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task Create_IsUnreachable_OutsideDevelopment()
    {
        await using var productionFactory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        var client = productionFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/dev/tenants", new { slug = "should-not-exist", name = "Should Not Exist" });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_WithThemeExtras_PersistsAndReturnsThemViaTenantConfig()
    {
        var client = factory.CreateClient();
        var slug = $"dev-controller-{Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync(
            "/api/dev/tenants",
            new
            {
                slug,
                name = "Themed Dev Tenant",
                headingFont = "Playfair Display",
                bodyFont = "Lato",
                spacingUnitPx = 10,
            });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var configClient = factory.CreateClient();
        configClient.DefaultRequestHeaders.Add("X-Tenant-Id", slug);
        var config = await configClient.GetFromJsonAsync<TenantConfigResponse>("/api/tenant-config");

        config!.HeadingFont.ShouldBe("Playfair Display");
        config.BodyFont.ShouldBe("Lato");
        config.SpacingUnitPx.ShouldBe(10);
    }

    [Fact]
    public async Task Create_WithoutThemeExtras_DefaultsViaTenantConfig()
    {
        var client = factory.CreateClient();
        var slug = $"dev-controller-{Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync("/api/dev/tenants", new { slug, name = "Unthemed Dev Tenant" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var configClient = factory.CreateClient();
        configClient.DefaultRequestHeaders.Add("X-Tenant-Id", slug);
        var config = await configClient.GetFromJsonAsync<TenantConfigResponse>("/api/tenant-config");

        config!.HeadingFont.ShouldBe("Roboto");
        config.BodyFont.ShouldBe("Roboto");
        config.SpacingUnitPx.ShouldBe(8);
    }

    private sealed record CreatedTenantResponse(Guid Id, string Slug);
}
