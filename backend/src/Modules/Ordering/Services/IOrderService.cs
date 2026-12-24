namespace WhiteLabel.Modules.Ordering;

public enum CheckoutOutcome
{
    Success,
    EmptyCart,
    InvalidItems,
}

/// <summary>
/// <see cref="InvalidMenuDishIds"/> names which cart items blocked checkout — the dish's id, not
/// its name, since a dish that no longer exists has no name left to show; the frontend already
/// knows each cart item's displayed name from its own live cart listing and can match it back.
/// </summary>
public sealed record CheckoutResult(CheckoutOutcome Outcome, OrderResponse? Order = null, IReadOnlyCollection<Guid>? InvalidMenuDishIds = null);

/// <summary>
/// Turns the caller's cart into a placed order, and reads back their order history. See
/// design.md Decision 5 for why checkout re-validates and writes in one pass.
/// </summary>
public interface IOrderService
{
    Task<CheckoutResult> CheckoutAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyCollection<OrderResponse>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
