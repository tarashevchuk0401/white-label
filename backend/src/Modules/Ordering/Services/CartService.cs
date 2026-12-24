using WhiteLabel.Modules.Menu;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

public sealed class CartService(ICartRepository cartRepository, IMenuDishService dishService, ITenantContext tenantContext)
    : ICartService
{
    public async Task<IReadOnlyCollection<CartItemResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.FindByUserIdAsync(userId, cancellationToken);
        if (cart is null)
        {
            return [];
        }

        var items = await cartRepository.ListItemsAsync(cart.Id, cancellationToken);
        var responses = new List<CartItemResponse>();
        foreach (var item in items)
        {
            // A dish deleted after being added to the cart has nothing left to show a name/price
            // for — skip it here; checkout (OrderService) is where a stale item like this gets
            // surfaced and rejected explicitly, naming it.
            var dish = await dishService.GetByIdAsync(item.MenuDishId, cancellationToken);
            if (dish is not null)
            {
                responses.Add(new CartItemResponse(item.Id, item.MenuDishId, dish.Name, dish.Price, item.Quantity));
            }
        }

        return responses;
    }

    public async Task<AddCartItemResult> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var dish = await dishService.GetByIdAsync(request.MenuDishId, cancellationToken);
        if (dish is null)
        {
            return new AddCartItemResult(AddCartItemOutcome.DishNotFound);
        }

        if (!dish.IsAvailable)
        {
            return new AddCartItemResult(AddCartItemOutcome.DishUnavailable);
        }

        var cart = await cartRepository.FindByUserIdAsync(userId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart { Id = Guid.NewGuid(), TenantId = tenantContext.TenantId!.Value, UserId = userId };
            await cartRepository.AddAsync(cart, cancellationToken);
        }

        var existingItems = await cartRepository.ListItemsAsync(cart.Id, cancellationToken);
        var existing = existingItems.FirstOrDefault(i => i.MenuDishId == request.MenuDishId);

        if (existing is not null)
        {
            existing.Quantity += 1;
            await cartRepository.SaveChangesAsync(cancellationToken);
            return new AddCartItemResult(
                AddCartItemOutcome.Success,
                new CartItemResponse(existing.Id, existing.MenuDishId, dish.Name, dish.Price, existing.Quantity));
        }

        var newItem = new CartItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantContext.TenantId!.Value,
            CartId = cart.Id,
            MenuDishId = request.MenuDishId,
            Quantity = 1,
        };
        await cartRepository.AddItemAsync(newItem, cancellationToken);
        await cartRepository.SaveChangesAsync(cancellationToken);

        return new AddCartItemResult(
            AddCartItemOutcome.Success,
            new CartItemResponse(newItem.Id, newItem.MenuDishId, dish.Name, dish.Price, newItem.Quantity));
    }

    public async Task<UpdateCartItemResult> UpdateQuantityAsync(Guid userId, Guid itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Quantity < 1)
        {
            return new UpdateCartItemResult(UpdateCartItemOutcome.InvalidQuantity);
        }

        var item = await FindOwnedItemAsync(userId, itemId, cancellationToken);
        if (item is null)
        {
            return new UpdateCartItemResult(UpdateCartItemOutcome.ItemNotFound);
        }

        item.Quantity = request.Quantity;
        await cartRepository.SaveChangesAsync(cancellationToken);

        var dish = await dishService.GetByIdAsync(item.MenuDishId, cancellationToken);
        return new UpdateCartItemResult(
            UpdateCartItemOutcome.Success,
            new CartItemResponse(item.Id, item.MenuDishId, dish?.Name ?? string.Empty, dish?.Price ?? 0m, item.Quantity));
    }

    public async Task<RemoveCartItemOutcome> RemoveItemAsync(Guid userId, Guid itemId, CancellationToken cancellationToken = default)
    {
        var item = await FindOwnedItemAsync(userId, itemId, cancellationToken);
        if (item is null)
        {
            return RemoveCartItemOutcome.ItemNotFound;
        }

        cartRepository.RemoveItem(item);
        await cartRepository.SaveChangesAsync(cancellationToken);

        return RemoveCartItemOutcome.Success;
    }

    /// <summary>
    /// Null both when the item doesn't exist and when it belongs to a different user's cart —
    /// the caller can't distinguish the two, so one user's token can't be used to probe another
    /// user's cart contents (see the `shopping-cart` spec's isolation requirement).
    /// </summary>
    private async Task<CartItem?> FindOwnedItemAsync(Guid userId, Guid itemId, CancellationToken cancellationToken)
    {
        var item = await cartRepository.FindItemByIdAsync(itemId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        var cart = await cartRepository.FindByUserIdAsync(userId, cancellationToken);
        return cart is not null && item.CartId == cart.Id ? item : null;
    }
}
