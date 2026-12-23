using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Menu;

namespace WhiteLabel.Host.Persistence;

public sealed class EfMenuCategoryRepository(AppDbContext db) : IMenuCategoryRepository
{
    public Task<MenuCategory?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<MenuCategory>().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyCollection<MenuCategory>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Set<MenuCategory>().ToListAsync(cancellationToken);

    public async Task AddAsync(MenuCategory category, CancellationToken cancellationToken = default) =>
        await db.Set<MenuCategory>().AddAsync(category, cancellationToken);

    public void Remove(MenuCategory category) => db.Set<MenuCategory>().Remove(category);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
