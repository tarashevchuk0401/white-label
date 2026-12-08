using System.Net;
using System.Net.Http.Json;
using Shouldly;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host.IntegrationTests;

public class AuthEndpointsTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
{
    private const string Password = "Password123!";

    private static Tenant NewTenant(string name) =>
        new() { Id = Guid.NewGuid(), Slug = $"tenant-{Guid.NewGuid():N}", Name = name };

    private HttpClient CreateClientForTenant(string slug)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", slug);
        return client;
    }

    [Fact]
    public async Task RegisterThenLogin_RoundTrips_WithinSameTenant()
    {
        var tenant = NewTenant("Round Trip Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        auth!.AccessToken.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task SameEmail_CanRegisterInDifferentTenants()
    {
        var tenantA = NewTenant("Tenant A");
        var tenantB = NewTenant("Tenant B");
        await factory.SeedTenantAsync(tenantA);
        await factory.SeedTenantAsync(tenantB);
        var email = $"shared-{Guid.NewGuid():N}@example.com";

        var resultA = await CreateClientForTenant(tenantA.Slug)
            .PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        var resultB = await CreateClientForTenant(tenantB.Slug)
            .PostAsJsonAsync("/api/auth/register", new { email, password = Password });

        // If tenant isolation were broken, the second registration would collide on email/username.
        resultA.StatusCode.ShouldBe(HttpStatusCode.Created);
        resultB.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Login_Fails_ForUserRegisteredInADifferentTenant()
    {
        var tenantA = NewTenant("Tenant A");
        var tenantB = NewTenant("Tenant B");
        await factory.SeedTenantAsync(tenantA);
        await factory.SeedTenantAsync(tenantB);
        var email = $"isolated-{Guid.NewGuid():N}@example.com";

        await CreateClientForTenant(tenantA.Slug)
            .PostAsJsonAsync("/api/auth/register", new { email, password = Password });

        var loginFromB = await CreateClientForTenant(tenantB.Slug)
            .PostAsJsonAsync("/api/auth/login", new { email, password = Password });

        loginFromB.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TenantConfig_ReturnsSeededBranding()
    {
        var tenant = NewTenant("Branded Tenant");
        tenant.PrimaryColor = "#123456";
        tenant.EnabledModules.Add("SomeModule");
        await factory.SeedTenantAsync(tenant);

        var response = await CreateClientForTenant(tenant.Slug).GetAsync("/api/tenant-config");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var config = await response.Content.ReadFromJsonAsync<TenantConfigResponse>();
        config!.PrimaryColor.ShouldBe("#123456");
        config.EnabledModules.ShouldContain("SomeModule");
    }
}
