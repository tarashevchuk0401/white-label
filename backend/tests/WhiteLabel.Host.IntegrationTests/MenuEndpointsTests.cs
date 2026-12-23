using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using WhiteLabel.Host.Persistence;
using WhiteLabel.Modules.Identity;
using WhiteLabel.Modules.Menu;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host.IntegrationTests;

public class MenuEndpointsTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
{
    private const string Password = "Password123!";

    private static Tenant NewTenant(string name, bool menuEnabled = true)
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Slug = $"tenant-{Guid.NewGuid():N}", Name = name };
        if (menuEnabled)
        {
            tenant.EnabledModules.Add("Menu");
        }

        return tenant;
    }

    private HttpClient CreateClientForTenant(string slug)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", slug);
        return client;
    }

    private async Task<string> RegisterAndLoginAdminAsync(HttpClient client, string email)
    {
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        using (var scope = factory.Services.CreateScope())
        {
            // The repository's lookups go through the tenant-scoped global query filter, which
            // has nothing to resolve against outside a real HTTP request — read the user
            // directly, bypassing the filter, instead (same approach as TenantConfigEndpointsTests).
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Set<ApplicationUser>().IgnoreQueryFilters().SingleAsync(u => u.Email == email);
            user.Role = Role.Admin;
            await db.SaveChangesAsync();
        }

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.AccessToken;
    }

    private static HttpClient AsBearer(HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    [Fact]
    public async Task CategoryCrudLifecycle_AsAdmin_Succeeds()
    {
        var tenant = NewTenant("Category Lifecycle Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        var accessToken = await RegisterAndLoginAdminAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com");
        AsBearer(adminClient, accessToken);

        var createResponse = await adminClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Starters"));
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<MenuCategoryResponse>();

        // Anonymous read: a fresh client with no Authorization header at all.
        var anonymousClient = CreateClientForTenant(tenant.Slug);
        var listResponse = await anonymousClient.GetAsync("/api/menu/categories");
        listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var categories = await listResponse.Content.ReadFromJsonAsync<List<MenuCategoryResponse>>();
        categories!.ShouldContain(c => c.Id == created!.Id && c.Name == "Starters");

        var updateResponse = await adminClient.PutAsJsonAsync($"/api/menu/categories/{created!.Id}", new UpdateMenuCategoryRequest("Appetizers"));
        updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<MenuCategoryResponse>();
        updated!.Name.ShouldBe("Appetizers");

        var getResponse = await anonymousClient.GetAsync($"/api/menu/categories/{created.Id}");
        (await getResponse.Content.ReadFromJsonAsync<MenuCategoryResponse>())!.Name.ShouldBe("Appetizers");

        var deleteResponse = await adminClient.DeleteAsync($"/api/menu/categories/{created.Id}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await anonymousClient.GetAsync($"/api/menu/categories/{created.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DishCrudLifecycle_AsAdmin_Succeeds()
    {
        var tenant = NewTenant("Dish Lifecycle Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        var accessToken = await RegisterAndLoginAdminAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com");
        AsBearer(adminClient, accessToken);

        var category = await (await adminClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Mains")))
            .Content.ReadFromJsonAsync<MenuCategoryResponse>();
        var otherCategory = await (await adminClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Desserts")))
            .Content.ReadFromJsonAsync<MenuCategoryResponse>();

        var createRequest = new CreateMenuDishRequest(category!.Id, "Burger", "Beef burger", 9.99m, true, null, 350);
        var createResponse = await adminClient.PostAsJsonAsync("/api/menu/dishes", createRequest);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<MenuDishResponse>();
        created!.ImageUrl.ShouldStartWith("https://picsum.photos/seed/");

        var anonymousClient = CreateClientForTenant(tenant.Slug);
        var listResponse = await anonymousClient.GetAsync($"/api/menu/dishes?categoryId={category.Id}");
        var dishes = await listResponse.Content.ReadFromJsonAsync<List<MenuDishResponse>>();
        dishes!.ShouldContain(d => d.Id == created.Id);

        var updateRequest = new UpdateMenuDishRequest(otherCategory!.Id, "Veggie Burger", "Plant-based burger", 10.99m, false, "https://example.com/veggie.jpg", 300);
        var updateResponse = await adminClient.PutAsJsonAsync($"/api/menu/dishes/{created.Id}", updateRequest);
        updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<MenuDishResponse>();
        updated!.MenuCategoryId.ShouldBe(otherCategory.Id);
        updated.Name.ShouldBe("Veggie Burger");
        updated.ImageUrl.ShouldBe("https://example.com/veggie.jpg");

        var deleteResponse = await adminClient.DeleteAsync($"/api/menu/dishes/{created.Id}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await anonymousClient.GetAsync($"/api/menu/dishes/{created.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeletingCategory_WithDishes_CascadesToDishes()
    {
        var tenant = NewTenant("Cascade Delete Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        var accessToken = await RegisterAndLoginAdminAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com");
        AsBearer(adminClient, accessToken);

        var category = await (await adminClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Soon Deleted")))
            .Content.ReadFromJsonAsync<MenuCategoryResponse>();
        var dish = await (await adminClient.PostAsJsonAsync(
                "/api/menu/dishes",
                new CreateMenuDishRequest(category!.Id, "Soup", null, 4.5m, true, null, 400)))
            .Content.ReadFromJsonAsync<MenuDishResponse>();

        var deleteResponse = await adminClient.DeleteAsync($"/api/menu/categories/{category.Id}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var anonymousClient = CreateClientForTenant(tenant.Slug);
        (await anonymousClient.GetAsync($"/api/menu/categories/{category.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await anonymousClient.GetAsync($"/api/menu/dishes/{dish!.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Reads_AreAnonymous_ButWritesRequireAdmin()
    {
        var tenant = NewTenant("Read Write Split Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        var accessToken = await RegisterAndLoginAdminAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com");
        AsBearer(adminClient, accessToken);
        var category = await (await adminClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Drinks")))
            .Content.ReadFromJsonAsync<MenuCategoryResponse>();

        var anonymousClient = CreateClientForTenant(tenant.Slug);
        (await anonymousClient.GetAsync("/api/menu/categories")).StatusCode.ShouldBe(HttpStatusCode.OK);

        var unauthenticatedCreate = await anonymousClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Hacked"));
        unauthenticatedCreate.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var memberClient = CreateClientForTenant(tenant.Slug);
        var memberEmail = $"member-{Guid.NewGuid():N}@example.com";
        (await memberClient.PostAsJsonAsync("/api/auth/register", new { email = memberEmail, password = Password })).StatusCode
            .ShouldBe(HttpStatusCode.Created);
        var memberLogin = await memberClient.PostAsJsonAsync("/api/auth/login", new { email = memberEmail, password = Password });
        var memberAuth = await memberLogin.Content.ReadFromJsonAsync<AuthResponse>();
        AsBearer(memberClient, memberAuth!.AccessToken);

        var memberCreate = await memberClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Hacked"));
        memberCreate.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var memberDelete = await memberClient.DeleteAsync($"/api/menu/categories/{category!.Id}");
        memberDelete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ReadEndpoints_404_WhenMenuModuleNotEnabledForTenant()
    {
        var tenant = NewTenant("Menu Disabled Tenant", menuEnabled: false);
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);

        (await client.GetAsync("/api/menu/categories")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync($"/api/menu/dishes")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task WriteEndpoints_WhenMenuModuleNotEnabledForTenant_404sForAdminBut401sForUnauthenticated()
    {
        var tenant = NewTenant("Menu Disabled Tenant", menuEnabled: false);
        await factory.SeedTenantAsync(tenant);

        // Unauthenticated: [Authorize(Roles = RoleNames.Admin)] short-circuits with 401 before
        // [RequireModule]'s action filter ever runs — see design.md's note on filter ordering.
        var anonymousClient = CreateClientForTenant(tenant.Slug);
        (await anonymousClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Anything")))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // An authenticated admin clears authorization, so the module-disabled check is reached.
        var adminClient = CreateClientForTenant(tenant.Slug);
        var accessToken = await RegisterAndLoginAdminAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com");
        AsBearer(adminClient, accessToken);
        (await adminClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Anything")))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CrossTenantIsolation_CategoriesAndDishesAreNeverVisibleToAnotherTenant()
    {
        var tenantA = NewTenant("Tenant A");
        var tenantB = NewTenant("Tenant B");
        await factory.SeedTenantAsync(tenantA);
        await factory.SeedTenantAsync(tenantB);

        var adminA = CreateClientForTenant(tenantA.Slug);
        var tokenA = await RegisterAndLoginAdminAsync(adminA, $"admin-a-{Guid.NewGuid():N}@example.com");
        AsBearer(adminA, tokenA);
        var categoryA = await (await adminA.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Tenant A Only")))
            .Content.ReadFromJsonAsync<MenuCategoryResponse>();
        var dishA = await (await adminA.PostAsJsonAsync(
                "/api/menu/dishes",
                new CreateMenuDishRequest(categoryA!.Id, "Tenant A Dish", null, 1m, true, null, 100)))
            .Content.ReadFromJsonAsync<MenuDishResponse>();

        // Anonymous reads from tenant B never see tenant A's rows.
        var anonymousB = CreateClientForTenant(tenantB.Slug);
        var categoriesB = await (await anonymousB.GetAsync("/api/menu/categories")).Content.ReadFromJsonAsync<List<MenuCategoryResponse>>();
        categoriesB!.ShouldNotContain(c => c.Id == categoryA.Id);
        (await anonymousB.GetAsync($"/api/menu/categories/{categoryA.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await anonymousB.GetAsync($"/api/menu/dishes/{dishA!.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Tenant B's own admin can't edit or delete tenant A's category/dish either.
        var adminB = CreateClientForTenant(tenantB.Slug);
        var tokenB = await RegisterAndLoginAdminAsync(adminB, $"admin-b-{Guid.NewGuid():N}@example.com");
        AsBearer(adminB, tokenB);
        (await adminB.PutAsJsonAsync($"/api/menu/categories/{categoryA.Id}", new UpdateMenuCategoryRequest("Hijacked")))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await adminB.DeleteAsync($"/api/menu/categories/{categoryA.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
