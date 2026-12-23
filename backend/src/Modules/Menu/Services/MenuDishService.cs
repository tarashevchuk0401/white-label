using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Menu;

public sealed class MenuDishService(IMenuDishRepository dishRepository, IMenuCategoryRepository categoryRepository, ITenantContext tenantContext)
    : IMenuDishService
{
    public async Task<CreateMenuDishResult> CreateAsync(CreateMenuDishRequest request, CancellationToken cancellationToken = default)
    {
        // The category query is scoped to the current tenant by AppDbContext's global query
        // filter, so this also rejects a category id that belongs to a different tenant.
        if (await categoryRepository.FindByIdAsync(request.MenuCategoryId, cancellationToken) is null)
        {
            return new CreateMenuDishResult(CreateMenuDishOutcome.CategoryNotFound);
        }

        var dishId = Guid.NewGuid();
        var dish = new MenuDish
        {
            Id = dishId,
            TenantId = tenantContext.TenantId!.Value, // Guaranteed non-null, see MenuCategoryService.
            MenuCategoryId = request.MenuCategoryId,
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            IsAvailable = request.IsAvailable,
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? DefaultImageUrl(dishId) : request.ImageUrl,
            WeightGrams = request.WeightGrams,
        };

        await dishRepository.AddAsync(dish, cancellationToken);
        await dishRepository.SaveChangesAsync(cancellationToken);

        return new CreateMenuDishResult(CreateMenuDishOutcome.Success, ToResponse(dish));
    }

    public async Task<IReadOnlyCollection<MenuDishResponse>> ListAsync(Guid? categoryId, CancellationToken cancellationToken = default)
    {
        var dishes = await dishRepository.ListAsync(categoryId, cancellationToken);
        return dishes.Select(ToResponse).ToList();
    }

    public async Task<MenuDishResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dish = await dishRepository.FindByIdAsync(id, cancellationToken);
        return dish is null ? null : ToResponse(dish);
    }

    public async Task<UpdateMenuDishResult> UpdateAsync(Guid id, UpdateMenuDishRequest request, CancellationToken cancellationToken = default)
    {
        var dish = await dishRepository.FindByIdAsync(id, cancellationToken);
        if (dish is null)
        {
            return new UpdateMenuDishResult(UpdateMenuDishOutcome.DishNotFound);
        }

        if (await categoryRepository.FindByIdAsync(request.MenuCategoryId, cancellationToken) is null)
        {
            return new UpdateMenuDishResult(UpdateMenuDishOutcome.CategoryNotFound);
        }

        dish.MenuCategoryId = request.MenuCategoryId;
        dish.Name = request.Name;
        dish.Description = request.Description;
        dish.Price = request.Price;
        dish.IsAvailable = request.IsAvailable;
        dish.ImageUrl = request.ImageUrl;
        dish.WeightGrams = request.WeightGrams;

        await dishRepository.SaveChangesAsync(cancellationToken);

        return new UpdateMenuDishResult(UpdateMenuDishOutcome.Success, ToResponse(dish));
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dish = await dishRepository.FindByIdAsync(id, cancellationToken);
        if (dish is null)
        {
            return false;
        }

        dishRepository.Remove(dish);
        await dishRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    // Picsum's seeded endpoint always returns the same image for the same seed — see design.md
    // "Default ImageUrl is a deterministic placeholder, not a hardcoded single URL".
    private static string DefaultImageUrl(Guid dishId) => $"https://picsum.photos/seed/{dishId}/640/480";

    private static MenuDishResponse ToResponse(MenuDish dish) => new(
        dish.Id,
        dish.MenuCategoryId,
        dish.Name,
        dish.Description,
        dish.Price,
        dish.IsAvailable,
        dish.ImageUrl,
        dish.WeightGrams);
}
