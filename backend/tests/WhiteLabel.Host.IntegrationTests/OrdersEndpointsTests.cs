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

public class OrdersEndpointsTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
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
    public async Task Checkout_CartWithItems_CreatesOrderAndEmptiesCart()
    {
        var tenant = NewTenant("Checkout Success Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient, price: 10m);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));
        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));
        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id)); // quantity 2

        var checkoutResponse = await shopperClient.PostAsync("/api/orders", null);

        checkoutResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var order = await checkoutResponse.Content.ReadFromJsonAsync<OrderResponse>();
        order!.Status.ShouldBe("Submitted");
        order.Items.Single().Quantity.ShouldBe(2);
        order.Items.Single().UnitPrice.ShouldBe(10m);
        order.Total.ShouldBe(20m);

        var cartAfter = await (await shopperClient.GetAsync("/api/cart/items")).Content.ReadFromJsonAsync<List<CartItemResponse>>();
        cartAfter!.ShouldBeEmpty();
    }

    [Fact]
    public async Task Checkout_EmptyCart_ReturnsBadRequest()
    {
        var tenant = NewTenant("Checkout Empty Tenant");
        await factory.SeedTenantAsync(tenant);
        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));

        var response = await shopperClient.PostAsync("/api/orders", null);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Checkout_CartWithUnavailableDish_ReturnsBadRequestAndLeavesCartPopulated()
    {
        var tenant = NewTenant("Checkout Unavailable Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));
        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));

        await adminClient.PutAsJsonAsync(
            $"/api/menu/dishes/{dish.Id}",
            new UpdateMenuDishRequest(dish.MenuCategoryId, dish.Name, dish.Description, dish.Price, false, dish.ImageUrl, dish.WeightGrams));

        var checkoutResponse = await shopperClient.PostAsync("/api/orders", null);

        checkoutResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await checkoutResponse.Content.ReadFromJsonAsync<JsonElementErrorBody>();
        body!.menuDishIds.ShouldContain(dish.Id);

        var cartAfter = await (await shopperClient.GetAsync("/api/cart/items")).Content.ReadFromJsonAsync<List<CartItemResponse>>();
        cartAfter!.ShouldNotBeEmpty();
    }

    private sealed record JsonElementErrorBody(string error, List<Guid> menuDishIds);

    [Fact]
    public async Task ListMine_ReturnsOrdersNewestFirst_AndEmptyForUserWithNone()
    {
        var tenant = NewTenant("Order History Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);

        var shopperClient = CreateClientForTenant(tenant.Slug);
        AsBearer(shopperClient, await RegisterAndLoginAsync(shopperClient, $"shopper-{Guid.NewGuid():N}@example.com"));
        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));
        var firstOrder = await (await shopperClient.PostAsync("/api/orders", null)).Content.ReadFromJsonAsync<OrderResponse>();
        await shopperClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));
        var secondOrder = await (await shopperClient.PostAsync("/api/orders", null)).Content.ReadFromJsonAsync<OrderResponse>();

        var historyResponse = await shopperClient.GetAsync("/api/orders/me");
        var history = await historyResponse.Content.ReadFromJsonAsync<List<OrderResponse>>();

        history!.Count.ShouldBe(2);
        history[0].Id.ShouldBe(secondOrder!.Id); // newest first
        history[1].Id.ShouldBe(firstOrder!.Id);

        var newUserClient = CreateClientForTenant(tenant.Slug);
        AsBearer(newUserClient, await RegisterAndLoginAsync(newUserClient, $"newuser-{Guid.NewGuid():N}@example.com"));
        var emptyHistory = await (await newUserClient.GetAsync("/api/orders/me")).Content.ReadFromJsonAsync<List<OrderResponse>>();
        emptyHistory!.ShouldBeEmpty();
    }

    [Fact]
    public async Task ListMine_DoesNotReturnAnotherUsersOrders()
    {
        var tenant = NewTenant("Order Isolation Tenant");
        await factory.SeedTenantAsync(tenant);
        var adminClient = CreateClientForTenant(tenant.Slug);
        AsBearer(adminClient, await RegisterAndLoginAsync(adminClient, $"admin-{Guid.NewGuid():N}@example.com", promoteToAdmin: true));
        var dish = await SeedDishAsync(adminClient);

        var userAClient = CreateClientForTenant(tenant.Slug);
        AsBearer(userAClient, await RegisterAndLoginAsync(userAClient, $"usera-{Guid.NewGuid():N}@example.com"));
        await userAClient.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(dish.Id));
        await userAClient.PostAsync("/api/orders", null);

        var userBClient = CreateClientForTenant(tenant.Slug);
        AsBearer(userBClient, await RegisterAndLoginAsync(userBClient, $"userb-{Guid.NewGuid():N}@example.com"));

        var userBHistory = await (await userBClient.GetAsync("/api/orders/me")).Content.ReadFromJsonAsync<List<OrderResponse>>();

        userBHistory!.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("POST", "/api/orders")]
    [InlineData("GET", "/api/orders/me")]
    public async Task OrdersActions_NoBearerToken_ReturnUnauthorized(string method, string path)
    {
        var tenant = NewTenant("Orders Unauth Tenant");
        await factory.SeedTenantAsync(tenant);
        var client = CreateClientForTenant(tenant.Slug);

        var response = method == "GET" ? await client.GetAsync(path) : await client.PostAsync(path, null);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
