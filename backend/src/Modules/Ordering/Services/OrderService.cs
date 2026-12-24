using WhiteLabel.Modules.Menu;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

public sealed class OrderService(
    ICartRepository cartRepository,
    IOrderRepository orderRepository,
    IMenuDishService dishService,
    ITenantContext tenantContext) : IOrderService
{
    public async Task<CheckoutResult> CheckoutAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.FindByUserIdAsync(userId, cancellationToken);
        var cartItems = cart is null
            ? []
            : await cartRepository.ListItemsAsync(cart.Id, cancellationToken);

        if (cart is null || cartItems.Count == 0)
        {
            return new CheckoutResult(CheckoutOutcome.EmptyCart);
        }

        // Re-validate every item against Menu's own live data — a cart item's dish may have
        // become unavailable or been deleted since it was added (design.md Decision 5).
        var invalidDishIds = new List<Guid>();
        var validated = new List<(CartItem CartItem, MenuDishResponse Dish)>();
        foreach (var item in cartItems)
        {
            var dish = await dishService.GetByIdAsync(item.MenuDishId, cancellationToken);
            if (dish is null || !dish.IsAvailable)
            {
                invalidDishIds.Add(item.MenuDishId);
            }
            else
            {
                validated.Add((item, dish));
            }
        }

        if (invalidDishIds.Count > 0)
        {
            return new CheckoutResult(CheckoutOutcome.InvalidItems, InvalidMenuDishIds: invalidDishIds);
        }

        var order = new Order { Id = Guid.NewGuid(), TenantId = tenantContext.TenantId!.Value, UserId = userId };
        await orderRepository.AddAsync(order, cancellationToken);

        var orderItems = validated
            .Select(v => new OrderItem
            {
                Id = Guid.NewGuid(),
                TenantId = order.TenantId,
                OrderId = order.Id,
                MenuDishId = v.Dish.Id,
                MenuDishName = v.Dish.Name,
                UnitPrice = v.Dish.Price,
                Quantity = v.CartItem.Quantity,
            })
            .ToList();
        await orderRepository.AddItemsAsync(orderItems, cancellationToken);

        foreach (var item in cartItems)
        {
            cartRepository.RemoveItem(item);
        }

        // ICartRepository and IOrderRepository are both backed by the same scoped AppDbContext
        // instance, so this one call commits the new order, its items, and the emptied cart
        // together — see design.md Decision 5.
        await orderRepository.SaveChangesAsync(cancellationToken);

        return new CheckoutResult(CheckoutOutcome.Success, ToResponse(order, orderItems));
    }

    public async Task<IReadOnlyCollection<OrderResponse>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var orders = await orderRepository.ListByUserIdAsync(userId, cancellationToken);
        return orders.Select(o => ToResponse(o.Order, o.Items)).ToList();
    }

    private static OrderResponse ToResponse(Order order, IReadOnlyCollection<OrderItem> items)
    {
        var itemResponses = items
            .Select(i => new OrderItemResponse(i.MenuDishId, i.MenuDishName, i.UnitPrice, i.Quantity))
            .ToList();
        var total = itemResponses.Sum(i => i.UnitPrice * i.Quantity);

        return new OrderResponse(order.Id, order.Status.ToString(), order.PlacedAt, itemResponses, total);
    }
}
