namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// Persists <see cref="Order"/>/<see cref="OrderItem"/>. Implemented in Host against AppDbContext,
/// same reasoning as <see cref="ICartRepository"/>.
/// </summary>
public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    Task AddItemsAsync(IEnumerable<OrderItem> items, CancellationToken cancellationToken = default);

    /// <summary>Newest first, with each order's items.</summary>
    Task<IReadOnlyCollection<(Order Order, IReadOnlyCollection<OrderItem> Items)>> ListByUserIdAsync(
        Guid userId, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
