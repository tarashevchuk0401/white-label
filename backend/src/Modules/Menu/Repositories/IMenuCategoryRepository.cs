namespace WhiteLabel.Modules.Menu;

/// <summary>
/// Persists <see cref="MenuCategory"/>. Implemented in Host against AppDbContext so this module
/// stays free of a direct EF Core/AppDbContext dependency — same pattern as Identity's
/// IUserRepository. Queries are automatically scoped to the current tenant by AppDbContext's
/// global query filter.
/// </summary>
public interface IMenuCategoryRepository
{
    Task<MenuCategory?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<MenuCategory>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(MenuCategory category, CancellationToken cancellationToken = default);

    void Remove(MenuCategory category);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
