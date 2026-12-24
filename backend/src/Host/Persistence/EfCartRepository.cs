using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Ordering;

namespace WhiteLabel.Host.Persistence;

public sealed class EfCartRepository(AppDbContext db) : ICartRepository
{
    public Task<Cart?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.Set<Cart>().FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

    public async Task<IReadOnlyCollection<CartItem>> ListItemsAsync(Guid cartId, CancellationToken cancellationToken = default) =>
        await db.Set<CartItem>().Where(i => i.CartId == cartId).ToListAsync(cancellationToken);

    public Task<CartItem?> FindItemByIdAsync(Guid itemId, CancellationToken cancellationToken = default) =>
        db.Set<CartItem>().FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);

    public async Task AddAsync(Cart cart, CancellationToken cancellationToken = default) =>
        await db.Set<Cart>().AddAsync(cart, cancellationToken);

    public async Task AddItemAsync(CartItem item, CancellationToken cancellationToken = default) =>
        await db.Set<CartItem>().AddAsync(item, cancellationToken);

    public void RemoveItem(CartItem item) => db.Set<CartItem>().Remove(item);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
