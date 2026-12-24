namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// <see cref="MenuDishName"/>/<see cref="UnitPrice"/> are read live from Menu at response time,
/// never stored on the cart item itself — see design.md Decision 2.
/// </summary>
public sealed record CartItemResponse(Guid Id, Guid MenuDishId, string MenuDishName, decimal UnitPrice, int Quantity);

public sealed record AddCartItemRequest(Guid MenuDishId);

public sealed record UpdateCartItemRequest(int Quantity);

public sealed record OrderItemResponse(Guid MenuDishId, string MenuDishName, decimal UnitPrice, int Quantity);

/// <summary>
/// <see cref="Status"/> is a string, not the <see cref="OrderStatus"/> enum — same reasoning as
/// <see cref="WhiteLabel.Modules.Identity.Role"/>'s split in `ProfileResponse.Role`: no
/// JsonStringEnumConverter is registered, so an enum-typed property would serialize as a bare
/// integer. <see cref="Total"/> is computed server-side (Σ UnitPrice × Quantity), never stored.
/// </summary>
public sealed record OrderResponse(
    Guid Id,
    string Status,
    DateTimeOffset PlacedAt,
    IReadOnlyCollection<OrderItemResponse> Items,
    decimal Total);
