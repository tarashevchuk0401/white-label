using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using WhiteLabel.Host.Persistence;
using WhiteLabel.Modules.Identity;
using WhiteLabel.Modules.Menu;
using WhiteLabel.Modules.Ordering;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host.IntegrationTests;

public class CartEndpointsTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
{
    private const string Password = "Password123!";

    private static Tenant NewTenant(string name)
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Slug = $"tenant-{Guid.NewGuid():N}", Name = name };
        tenant.EnabledModules.Add("Menu");
        return tenant;
    }

    private HttpClient CreateClientForTenant(string slug)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Tenant-Id", slug);
        return client;
    }

    private static HttpClient AsBearer(HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    private async Task<string> RegisterAndLoginAsync(HttpClient client, string email, bool promoteToAdmin = false)
    {
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        if (promoteToAdmin)
        {
            using var scope = factory.Services.CreateScope();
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

    /// <summary>Creates a category + an available dish through the real admin API, returns the dish.</summary>
    private async Task<MenuDishResponse> SeedDishAsync(HttpClient adminClient, decimal price = 9.99m)
    {
        var categoryResponse = await adminClient.PostAsJsonAsync("/api/menu/categories", new CreateMenuCategoryRequest("Mains"));
        var category = await categoryResponse.Content.ReadFromJsonAsync<MenuCategoryResponse>();

        var dishResponse = await adminClient.PostAsJsonAsync(
            "/api/menu/dishes",
            new CreateMenuDishRequest(category!.Id, "Burger", "Beef burger", price, true, null, 350));
        dishResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await dishResponse.Content.ReadFromJsonAsync<MenuDishResponse>())!;
    }

    [Fact]
    public async Task AddItem_FirstAdd_CreatesCartAndReturnsIt()
    {
        var tenant = NewTenant("Cart Add Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        var shopperToken = await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com");
        AsBearer(shopperClient, shopperToken);

        var response = await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var item = await response.Content.ReadFromJsonAsync<CartItemResponse>();
        item!.MenuDishId.ShouldBe(dish.Id);
        item.MenuDishName.ShouldBe("Burger");
        item.Quantity.ShouldBe(1);
    }

    [Fact]
    public async Task AddItem_AlreadyPresentDish_IncrementsQuantity()
    {
        var tenant = NewTenant("Cart Increment Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));

        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));
        var secondAdd = await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));

        var item = await secondAdd.Content.ReadFromJsonAsync<CartItemResponse>();
        item!.Quantity.ShouldBe(2);

        var listResponse = await shopperClient.GetAsync("/api/cart/items");
        var items = await listResponse.Content.ReadFromJsonAsync<List<CartItemResponse>>();
        items!.Count.ShouldBe(1);
    }

    [Fact]
    public async Task AddItem_NonexistentDish_IsRejected()
    {
        var tenant = NewTenant("Cart Nonexistent Dish Tenant");
        await factory.SeedTenantAsync(tenant);
        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));

        var response = await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(Guid.NewGuid()));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddItem_UnavailableDish_IsRejected()
    {
        var tenant = NewTenant("Cart Unavailable Dish Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);
        await adminClient.PutAsJsonAsync(
            $"/api/menu/dishes/{dish.Id}",
            new UpdateMenuDishRequest(dish.MenuCategoryId, dish.Name, dish.Description, dish.Price, false, dish.ImageUrl, dish.WeightGrams));

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));

        var response = await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ListItems_ShowsLivePriceAfterAdminChangesIt()
    {
        var tenant = NewTenant("Cart Live Price Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient, price: 10m);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));
        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));

        await adminClient.PutAsJsonAsync(
            $"/api/menu/dishes/{dish.Id}",
            new UpdateMenuDishRequest(dish.MenuCategoryId, dish.Name, dish.Description, 25m, true, dish.ImageUrl, dish.WeightGrams));

        var listResponse = await shopperClient.GetAsync("/api/cart/items");
        var items = await listResponse.Content.ReadFromJsonAsync<List<CartItemResponse>>();

        items!.Single().UnitPrice.ShouldBe(25m);
    }

    [Fact]
    public async Task UpdateItemQuantity_ToZero_IsRejected()
    {
        var tenant = NewTenant("Cart Zero Quantity Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));
        var addResponse = await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));
        var item = await addResponse.Content.ReadFromJsonAsync<CartItemResponse>();

        var response = await shopperClient.PutAsJsonAsync($"/api/cart/items/{item!.Id}", new UpdateCartItemRequest(0));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RemoveItem_RemovesOnlyThatItem()
    {
        var tenant = NewTenant("Cart Remove Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dishA = await SeedDishAsync(adminClient);
        var dishB = await SeedDishAsync(adminClient);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));
        var itemAResponse = await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dishA.Id));
        var itemA = await itemAResponse.Content.ReadFromJsonAsync<CartItemResponse>();
        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dishB.Id));

        var deleteResponse = await shopperClient.DeleteAsync($"/api/cart/items/{itemA!.Id}");

        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var remaining = await (await shopperClient.GetAsync("/api/cart/items")).Content.ReadFromJsonAsync<List<CartItemResponse>>();
        remaining!.Count.ShouldBe(1);
        remaining[0].MenuDishId.ShouldBe(dishB.Id);
    }

    [Theory]
    [InlineData("GET", "/api/cart/items")]
    [InlineData("POST", "/api/cart/items")]
    public async Task CartActions_NoBearerToken_ReturnUnauthorized(string method, string path)
    {
        var tenant = NewTenant("Cart Unauth Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);

        var response = method == "GET"
            ? await client.GetAsync(path)
            : await client.PostAsJsonAsync(path, new AddCartItemRequest(Guid.NewGuid()));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateAndRemove_ItemBelongingToAnotherUser_AreRejected()
    {
        var tenant = NewTenant("Cart Isolation Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);

        var ownerClient = CreateClientForTenant(tenant.Slug);
        AsBearer(ownerClient, await RegisterAndLoginAsync(ownerClient, $"owner-{Guid.NewGuid():N}@example.com"));
        var addResponse = await ownerClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));
        var item = await addResponse.Content.ReadFromJsonAsync<CartItemResponse>();

        var otherClient = CreateClientForTenant(tenant.Slug);
        AsBearer(otherClient, await RegisterAndLoginAsync(otherClient, $"other-{Guid.NewGuid():N}@example.com"));

        var updateResponse = await otherClient.PutAsJsonAsync($"/api/cart/items/{item!.Id}", new UpdateCartItemRequest(5));
        var deleteResponse = await otherClient.DeleteAsync($"/api/cart/items/{item.Id}");

        updateResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
