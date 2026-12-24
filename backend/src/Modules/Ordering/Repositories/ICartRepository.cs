namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// Persists <see cref="Cart"/>/<see cref="CartItem"/>. Implemented in Host against AppDbContext,
/// same reasoning as <see cref="WhiteLabel.Modules.Menu.IMenuDishRepository"/>.
/// </summary>
public interface ICartRepository
{
    Task<Cart?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CartItem>> ListItemsAsync(Guid cartId, CancellationToken cancellationToken = default);

    Task<CartItem?> FindItemByIdAsync(Guid itemId, CancellationToken cancellationToken = default);

    Task AddAsync(Cart cart, CancellationToken cancellationToken = default);

    Task AddItemAsync(CartItem item, CancellationToken cancellationToken = default);

    void RemoveItem(CartItem item);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
