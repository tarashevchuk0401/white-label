namespace WhiteLabel.Modules.Menu;

public interface IMenuCategoryService
{
    Task<MenuCategoryResponse> CreateAsync(CreateMenuCategoryRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<MenuCategoryResponse>> ListAsync(CancellationToken cancellationToken = default);

    Task<MenuCategoryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MenuCategoryResponse?> UpdateAsync(Guid id, UpdateMenuCategoryRequest request, CancellationToken cancellationToken = default);

    /// <returns><c>true</c> if a category was found and deleted (cascading to its dishes); <c>false</c> if it didn't exist for the current tenant.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
