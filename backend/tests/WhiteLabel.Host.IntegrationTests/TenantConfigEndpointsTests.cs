using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using WhiteLabel.Host.Persistence;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host.IntegrationTests;

public class TenantConfigEndpointsTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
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

    private async Task<string> RegisterAndLoginAsync(HttpClient client, string email, bool promoteToAdmin)
    {
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        if (promoteToAdmin)
        {
            using var scope = factory.Services.CreateScope();
            // FindByEmailAsync goes through the tenant-scoped global query filter, which has
            // nothing to resolve against outside a real HTTP request — read the user directly,
            // bypassing the filter, instead.
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Email == email);
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await userManager.AddToRoleAsync(user, AppRoles.Admin);
        }

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.AccessToken;
    }

    private static UpdateTenantConfigRequest NewUpdateRequest() => new(
        Name: "Updated Name",
        PrimaryColor: "not-a-real-color",
        SecondaryColor: "#445566",
        LogoUrl: "https://example.com/logo.png",
        FaviconUrl: "https://example.com/favicon.ico",
        HeadingFont: "Comic Sans MS",
        BodyFont: "Comic Sans MS",
        SpacingUnitPx: 999);

    [Fact]
    public async Task UpdateTenantConfig_AsAdmin_PersistsAndReturnsUpdatedValues()
    {
        var tenant = NewTenant("Admin Update Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var accessToken = await RegisterAndLoginAsync(client, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true);

        // Primes ITenantContext's 60-second tenant cache with the pre-update row, the same way a
        // real anonymous tenant-config fetch would before an Admin ever saves a change — without
        // invalidating that cache on update, the GET below would keep serving this stale snapshot.
        (await client.GetAsync("/api/tenant-config")).StatusCode.ShouldBe(HttpStatusCode.OK);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var request = NewUpdateRequest();
        var response = await client.PutAsJsonAsync("/api/tenant-config", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TenantConfigResponse>();
        updated!.Name.ShouldBe(request.Name);
        updated.PrimaryColor.ShouldBe(request.PrimaryColor);
        updated.SecondaryColor.ShouldBe(request.SecondaryColor);
        updated.LogoUrl.ShouldBe(request.LogoUrl);
        updated.FaviconUrl.ShouldBe(request.FaviconUrl);
        updated.HeadingFont.ShouldBe(request.HeadingFont);
        updated.BodyFont.ShouldBe(request.BodyFont);
        updated.SpacingUnitPx.ShouldBe(request.SpacingUnitPx!.Value);

        var fetchResponse = await client.GetAsync("/api/tenant-config");
        var fetched = await fetchResponse.Content.ReadFromJsonAsync<TenantConfigResponse>();
        fetched!.Name.ShouldBe(request.Name);
        fetched.PrimaryColor.ShouldBe(request.PrimaryColor);
    }

    [Fact]
    public async Task UpdateTenantConfig_AsNonAdmin_ReturnsForbidden()
    {
        var tenant = NewTenant("Non-Admin Update Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);
        var accessToken = await RegisterAndLoginAsync(client, $"member-{Guid.NewGuid():N}@example.com", promoteToAdmin: false);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.PutAsJsonAsync("/api/tenant-config", NewUpdateRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateTenantConfig_Unauthenticated_ReturnsUnauthorized()
    {
        var tenant = NewTenant("Unauthenticated Update Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);

        var response = await client.PutAsJsonAsync("/api/tenant-config", NewUpdateRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
