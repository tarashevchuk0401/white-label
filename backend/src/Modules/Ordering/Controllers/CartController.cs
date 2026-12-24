using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// Cart is an account surface, like Profile, not a tenant-configurable module — no
/// <see cref="WhiteLabel.SharedKernel.Modules.RequireModuleAttribute"/> here (design.md Decision
/// 4). The caller is always identified by their own "sub" claim — there is no "cart id" in any
/// route, only "mine," same reasoning as Profile's "/me".
/// </summary>
[ApiController]
[Route("api/cart")]
[Authorize]
public sealed class CartController(ICartService cartService) : ControllerBase
{
    [HttpGet("items")]
    [EndpointSummary("List the caller's own cart items")]
    [EndpointDescription("Requires a bearer access token. Returns an empty list if the caller has no cart yet.")]
    public async Task<IActionResult> ListItems(CancellationToken cancellationToken)
    {
        var items = await cartService.ListAsync(GetUserId(), cancellationToken);
        return Ok(items);
    }

    [HttpPost("items")]
    [EndpointSummary("Add a dish to the caller's own cart")]
    [EndpointDescription("Requires a bearer access token. Creates the cart on first use. Increments quantity instead of duplicating the line if the dish is already in the cart.")]
    public async Task<IActionResult> AddItem(AddCartItemRequest request, CancellationToken cancellationToken)
    {
        var result = await cartService.AddItemAsync(GetUserId(), request, cancellationToken);
        return result.Outcome switch
        {
            AddCartItemOutcome.DishNotFound => BadRequest(new { error = "The referenced dish does not exist for this tenant." }),
            AddCartItemOutcome.DishUnavailable => BadRequest(new { error = "The referenced dish is unavailable." }),
            _ => StatusCode(StatusCodes.Status201Created, result.Item),
        };
    }

    [HttpPut("items/{itemId:guid}")]
    [EndpointSummary("Change a cart item's quantity")]
    [EndpointDescription("Requires a bearer access token. The item must belong to the caller's own cart.")]
    public async Task<IActionResult> UpdateItemQuantity(Guid itemId, UpdateCartItemRequest request, CancellationToken cancellationToken)
    {
        var result = await cartService.UpdateQuantityAsync(GetUserId(), itemId, request, cancellationToken);
        return result.Outcome switch
        {
            UpdateCartItemOutcome.ItemNotFound => NotFound(),
            UpdateCartItemOutcome.InvalidQuantity => BadRequest(new { error = "Quantity must be 1 or greater." }),
            _ => Ok(result.Item),
        };
    }

    [HttpDelete("items/{itemId:guid}")]
    [EndpointSummary("Remove an item from the caller's own cart")]
    [EndpointDescription("Requires a bearer access token. The item must belong to the caller's own cart.")]
    public async Task<IActionResult> RemoveItem(Guid itemId, CancellationToken cancellationToken)
    {
        var outcome = await cartService.RemoveItemAsync(GetUserId(), itemId, cancellationToken);
        return outcome == RemoveCartItemOutcome.Success ? NoContent() : NotFound();
    }

    // Same approach as ProfileController.GetUserId() — the "sub" claim is guaranteed present and
    // well-formed on any request that satisfies [Authorize] against this app's own JWT bearer
    // scheme.
    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(TenantClaimTypes.Sub)!);
}
