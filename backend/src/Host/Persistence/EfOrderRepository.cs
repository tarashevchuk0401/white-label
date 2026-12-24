using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Ordering;

namespace WhiteLabel.Host.Persistence;

public sealed class EfOrderRepository(AppDbContext db) : IOrderRepository
{
    public async Task AddAsync(Order order, CancellationToken cancellationToken = default) =>
        await db.Set<Order>().AddAsync(order, cancellationToken);

    public async Task AddItemsAsync(IEnumerable<OrderItem> items, CancellationToken cancellationToken = default) =>
        await db.Set<OrderItem>().AddRangeAsync(items, cancellationToken);

    public async Task<IReadOnlyCollection<(Order Order, IReadOnlyCollection<OrderItem> Items)>> ListByUserIdAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var orders = await db.Set<Order>()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync(cancellationToken);

        var orderIds = orders.Select(o => o.Id).ToList();
        var items = await db.Set<OrderItem>()
            .Where(i => orderIds.Contains(i.OrderId))
            .ToListAsync(cancellationToken);

        return orders
            .Select(o => (o, (IReadOnlyCollection<OrderItem>)items.Where(i => i.OrderId == o.Id).ToList()))
            .ToList();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
