namespace WhiteLabel.Modules.Menu;

public sealed record MenuCategoryResponse(Guid Id, string Name);

public sealed record CreateMenuCategoryRequest(string Name);

public sealed record UpdateMenuCategoryRequest(string Name);

public sealed record MenuDishResponse(
    Guid Id,
    Guid MenuCategoryId,
    string Name,
    string? Description,
    decimal Price,
    bool IsAvailable,
    string ImageUrl,
    int WeightGrams);

/// <summary><see cref="ImageUrl"/> null/empty means "assign the default placeholder" — see design.md.</summary>
public sealed record CreateMenuDishRequest(
    Guid MenuCategoryId,
    string Name,
    string? Description,
    decimal Price,
    bool IsAvailable,
    string? ImageUrl,
    int WeightGrams);

public sealed record UpdateMenuDishRequest(
    Guid MenuCategoryId,
    string Name,
    string? Description,
    decimal Price,
    bool IsAvailable,
    string ImageUrl,
    int WeightGrams);
