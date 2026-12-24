using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// Orders is an account surface, like Profile and Cart — no
/// <see cref="WhiteLabel.SharedKernel.Modules.RequireModuleAttribute"/> here (design.md Decision
/// 4). The caller is always identified by their own "sub" claim.
/// </summary>
[ApiController]
[Route("api/orders")]
[Authorize]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Place an order from the caller's own cart")]
    [EndpointDescription("Requires a bearer access token. Creates the order from the caller's current cart and empties it. Rejected if the cart is empty or contains an item that is no longer available.")]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        var result = await orderService.CheckoutAsync(GetUserId(), cancellationToken);
        return result.Outcome switch
        {
            CheckoutOutcome.EmptyCart => BadRequest(new { error = "Your cart is empty." }),
            CheckoutOutcome.InvalidItems => BadRequest(new
            {
                error = "One or more items in your cart are no longer available.",
                menuDishIds = result.InvalidMenuDishIds,
            }),
            _ => StatusCode(StatusCodes.Status201Created, result.Order),
        };
    }

    [HttpGet("me")]
    [EndpointSummary("List the caller's own order history")]
    [EndpointDescription("Requires a bearer access token. Returns the caller's orders newest first, or an empty list if they have never placed one.")]
    public async Task<IActionResult> ListMine(CancellationToken cancellationToken)
    {
        var orders = await orderService.ListForUserAsync(GetUserId(), cancellationToken);
        return Ok(orders);
    }

    // Same approach as ProfileController.GetUserId()/CartController.GetUserId().
    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(TenantClaimTypes.Sub)!);
}
