using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Menu;

public sealed class MenuCategoryService(IMenuCategoryRepository categoryRepository, ITenantContext tenantContext) : IMenuCategoryService
{
    public async Task<MenuCategoryResponse> CreateAsync(CreateMenuCategoryRequest request, CancellationToken cancellationToken = default)
    {
        // [RequireModule("Menu")] already rejected the request with 404 if no tenant was resolved,
        // so TenantId is guaranteed non-null here.
        var category = new MenuCategory { TenantId = tenantContext.TenantId!.Value, Name = request.Name };

        await categoryRepository.AddAsync(category, cancellationToken);
        await categoryRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(category);
    }

    public async Task<IReadOnlyCollection<MenuCategoryResponse>> ListAsync(CancellationToken cancellationToken = default)
    {
        var categories = await categoryRepository.ListAsync(cancellationToken);
        return categories.Select(ToResponse).ToList();
    }

    public async Task<MenuCategoryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.FindByIdAsync(id, cancellationToken);
        return category is null ? null : ToResponse(category);
    }

    public async Task<MenuCategoryResponse?> UpdateAsync(Guid id, UpdateMenuCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.FindByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return null;
        }

        category.Name = request.Name;
        await categoryRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(category);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.FindByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return false;
        }

        // Cascades to every MenuDish in this category via the FK's OnDelete(DeleteBehavior.Cascade)
        // mapping (MenuDishConfiguration) — no application-level loop over dishes needed.
        categoryRepository.Remove(category);
        await categoryRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static MenuCategoryResponse ToResponse(MenuCategory category) => new(category.Id, category.Name);
}
