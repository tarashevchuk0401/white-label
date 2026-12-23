using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Menu;

namespace WhiteLabel.Host.Persistence;

public sealed class EfMenuDishRepository(AppDbContext db) : IMenuDishRepository
{
    public Task<MenuDish?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<MenuDish>().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyCollection<MenuDish>> ListAsync(Guid? categoryId, CancellationToken cancellationToken = default)
    {
        var query = db.Set<MenuDish>().AsQueryable();
        if (categoryId is { } id)
        {
            query = query.Where(d => d.MenuCategoryId == id);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(MenuDish dish, CancellationToken cancellationToken = default) =>
        await db.Set<MenuDish>().AddAsync(dish, cancellationToken);

    public void Remove(MenuDish dish) => db.Set<MenuDish>().Remove(dish);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
