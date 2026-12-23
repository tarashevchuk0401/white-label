namespace WhiteLabel.Modules.Menu;

/// <summary>
/// Persists <see cref="MenuDish"/>. Implemented in Host against AppDbContext, same reasoning as
/// <see cref="IMenuCategoryRepository"/>.
/// </summary>
public interface IMenuDishRepository
{
    Task<MenuDish?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>When <paramref name="categoryId"/> is null, returns every dish for the tenant.</summary>
    Task<IReadOnlyCollection<MenuDish>> ListAsync(Guid? categoryId, CancellationToken cancellationToken = default);

    Task AddAsync(MenuDish dish, CancellationToken cancellationToken = default);

    void Remove(MenuDish dish);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
