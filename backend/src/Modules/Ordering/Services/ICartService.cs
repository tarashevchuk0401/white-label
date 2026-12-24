namespace WhiteLabel.Modules.Ordering;

public enum AddCartItemOutcome
{
    Success,
    DishNotFound,
    DishUnavailable,
}

public sealed record AddCartItemResult(AddCartItemOutcome Outcome, CartItemResponse? Item = null);

public enum UpdateCartItemOutcome
{
    Success,
    /// <summary>Covers both "no such item" and "belongs to a different user's cart" — a caller
    /// never learns which, so one cart's items can't be probed via another user's token.</summary>
    ItemNotFound,
    InvalidQuantity,
}

public sealed record UpdateCartItemResult(UpdateCartItemOutcome Outcome, CartItemResponse? Item = null);

public enum RemoveCartItemOutcome
{
    Success,
    ItemNotFound,
}

/// <summary>
/// Reads/writes the caller's own cart. Price/availability always come from Menu's own
/// <see cref="WhiteLabel.Modules.Menu.IMenuDishService"/>, never cached here — see design.md
/// Decision 2.
/// </summary>
public interface ICartService
{
    /// <summary>Empty list when the caller has no cart yet — no cart is created by a read.</summary>
    Task<IReadOnlyCollection<CartItemResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Creates the caller's cart on first use (see the `shopping-cart` spec).</summary>
    Task<AddCartItemResult> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default);

    Task<UpdateCartItemResult> UpdateQuantityAsync(Guid userId, Guid itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);

    Task<RemoveCartItemOutcome> RemoveItemAsync(Guid userId, Guid itemId, CancellationToken cancellationToken = default);
}
