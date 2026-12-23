namespace WhiteLabel.Modules.Menu;

public enum CreateMenuDishOutcome
{
    Success,
    CategoryNotFound,
}

public sealed record CreateMenuDishResult(CreateMenuDishOutcome Outcome, MenuDishResponse? Dish = null);

public enum UpdateMenuDishOutcome
{
    Success,
    DishNotFound,
    CategoryNotFound,
}

public sealed record UpdateMenuDishResult(UpdateMenuDishOutcome Outcome, MenuDishResponse? Dish = null);

public interface IMenuDishService
{
    Task<CreateMenuDishResult> CreateAsync(CreateMenuDishRequest request, CancellationToken cancellationToken = default);

    /// <summary>When <paramref name="categoryId"/> is null, lists every dish for the current tenant.</summary>
    Task<IReadOnlyCollection<MenuDishResponse>> ListAsync(Guid? categoryId, CancellationToken cancellationToken = default);

    Task<MenuDishResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UpdateMenuDishResult> UpdateAsync(Guid id, UpdateMenuDishRequest request, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
