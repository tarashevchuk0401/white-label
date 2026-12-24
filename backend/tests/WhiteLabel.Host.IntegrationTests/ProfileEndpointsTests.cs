using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Shouldly;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host.IntegrationTests;

/// <summary>
/// Exercises the real JWT auth pipeline end to end (register/login through the actual API, then
/// a real bearer token against ProfileController) rather than a hand-built ClaimsPrincipal — see
/// design.md Risks on IdentityModule's MapInboundClaims = false being load-bearing for the "sub"
/// claim this controller reads.
/// </summary>
public class ProfileEndpointsTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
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

    private async Task<string> RegisterAndLoginAsync(HttpClient client, string email)
    {
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.AccessToken;
    }

    [Fact]
    public async Task GetMe_NewlyRegisteredUser_ReturnsEmailAndRoleWithNullDetails()
    {
        var tenant = NewTenant("Profile Get Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var accessToken = await RegisterAndLoginAsync(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync("/api/profile/me");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ProfileResponse>();
        profile!.Email.ShouldBe(email.ToLowerInvariant());
        profile.Role.ShouldBe("Member");
        profile.FirstName.ShouldBeNull();
        profile.LastName.ShouldBeNull();
        profile.PhoneNumber.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateMe_ValidValues_ReturnsUpdatedValues_AndSubsequentGetStillReturnsThem()
    {
        var tenant = NewTenant("Profile Update Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var accessToken = await RegisterAndLoginAsync(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var updateRequest = new UpdateProfileRequest("Jane", "Doe", "555-1234");
        var updateResponse = await client.PutAsJsonAsync("/api/profile/me", updateRequest);

        updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ProfileResponse>();
        updated!.FirstName.ShouldBe("Jane");
        updated.LastName.ShouldBe("Doe");
        updated.PhoneNumber.ShouldBe("555-1234");

        var getResponse = await client.GetAsync("/api/profile/me");
        var fetched = await getResponse.Content.ReadFromJsonAsync<ProfileResponse>();
        fetched!.FirstName.ShouldBe("Jane");
        fetched.LastName.ShouldBe("Doe");
        fetched.PhoneNumber.ShouldBe("555-1234");
    }

    [Fact]
    public async Task UpdateMe_EmptyStrings_ClearsPreviouslySetFields()
    {
        var tenant = NewTenant("Profile Clear Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var accessToken = await RegisterAndLoginAsync(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        await client.PutAsJsonAsync("/api/profile/me", new UpdateProfileRequest("Jane", "Doe", "555-1234"));

        var clearResponse = await client.PutAsJsonAsync("/api/profile/me", new UpdateProfileRequest("", "", ""));

        clearResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cleared = await clearResponse.Content.ReadFromJsonAsync<ProfileResponse>();
        cleared!.FirstName.ShouldBeNull();
        cleared.LastName.ShouldBeNull();
        cleared.PhoneNumber.ShouldBeNull();
    }

    [Fact]
    public async Task GetMe_NoBearerToken_ReturnsUnauthorized()
    {
        var tenant = NewTenant("Profile Unauth Get Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);

        var response = await client.GetAsync("/api/profile/me");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateMe_NoBearerToken_ReturnsUnauthorized()
    {
        var tenant = NewTenant("Profile Unauth Update Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);

        var response = await client.PutAsJsonAsync("/api/profile/me", new UpdateProfileRequest("Jane", "Doe", "555-1234"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_TwoUsersInSameTenant_EachSeeOnlyTheirOwnProfile()
    {
        var tenant = NewTenant("Profile Isolation Tenant");
        await factory.SeedTenantAsync(tenant);

        var clientA = CreateClientForTenant(tenant.Slug);
        var emailA = $"user-a-{Guid.NewGuid():N}@example.com";
        var tokenA = await RegisterAndLoginAsync(clientA, emailA);
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
        await clientA.PutAsJsonAsync("/api/profile/me", new UpdateProfileRequest("Alice", null, null));

        var clientB = CreateClientForTenant(tenant.Slug);
        var emailB = $"user-b-{Guid.NewGuid():N}@example.com";
        var tokenB = await RegisterAndLoginAsync(clientB, emailB);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);
        await clientB.PutAsJsonAsync("/api/profile/me", new UpdateProfileRequest("Bob", null, null));

        var profileA = await (await clientA.GetAsync("/api/profile/me")).Content.ReadFromJsonAsync<ProfileResponse>();
        var profileB = await (await clientB.GetAsync("/api/profile/me")).Content.ReadFromJsonAsync<ProfileResponse>();

        profileA!.Email.ShouldBe(emailA.ToLowerInvariant());
        profileA.FirstName.ShouldBe("Alice");
        profileB!.Email.ShouldBe(emailB.ToLowerInvariant());
        profileB.FirstName.ShouldBe("Bob");
    }

    [Fact]
    public async Task GetMe_TokenFromOneTenant_WithAnotherTenantsHeader_StillResolvesIssuingTenantsOwnUser()
    {
        // Post-auth, CurrentTenantService always trusts the JWT's tenant_id claim over any
        // X-Tenant-Id header (see TenantIdAccessor) — so a token issued for tenant A cannot be
        // redirected at tenant B's data by sending tenant B's header alongside it. This proves
        // the profile endpoint never ends up resolving to, or leaking, a different tenant.
        var tenantA = NewTenant("Profile Tenant A");
        var tenantB = NewTenant("Profile Tenant B");
        await factory.SeedTenantAsync(tenantA);
        await factory.SeedTenantAsync(tenantB);

        var clientA = CreateClientForTenant(tenantA.Slug);
        var emailA = $"user-a-{Guid.NewGuid():N}@example.com";
        var tokenA = await RegisterAndLoginAsync(clientA, emailA);

        var emailB = $"user-b-{Guid.NewGuid():N}@example.com";
        await RegisterAndLoginAsync(CreateClientForTenant(tenantB.Slug), emailB);

        clientA.DefaultRequestHeaders.Remove("X-Tenant-Id");
        clientA.DefaultRequestHeaders.Add("X-Tenant-Id", tenantB.Slug);
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var response = await clientA.GetAsync("/api/profile/me");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ProfileResponse>();
        profile!.Email.ShouldBe(emailA.ToLowerInvariant());
    }
}
