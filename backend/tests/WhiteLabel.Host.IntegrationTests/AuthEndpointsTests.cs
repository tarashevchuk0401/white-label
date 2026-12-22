using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using Shouldly;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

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
    public async Task RegisterThenLogin_CaseInsensitiveEmail_Succeeds()
    {
        var tenant = NewTenant("Case Insensitive Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var email = $"Mixed.Case-{Guid.NewGuid():N}@Example.com";

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = email.ToUpperInvariant(), password = Password });

        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_DuplicateEmail_DifferentCasing_IsRejected()
    {
        var tenant = NewTenant("Duplicate Case Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var email = $"dup-{Guid.NewGuid():N}@example.com";

        var first = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        var second = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = email.ToUpperInvariant(), password = Password });

        second.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_Success_AccessTokenContainsExactlyOneRoleClaim()
    {
        var tenant = NewTenant("Single Role Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var email = $"user-{Guid.NewGuid():N}@example.com";
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(auth!.AccessToken);
        var roleClaims = jwt.Claims.Where(c => c.Type == TenantClaimTypes.Role).ToList();

        roleClaims.Count.ShouldBe(1);
        roleClaims[0].Value.ShouldBe("Member");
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
