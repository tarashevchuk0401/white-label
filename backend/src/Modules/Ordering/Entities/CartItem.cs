using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// No price/availability stored here — always read live from Menu's <c>IMenuDishService</c> at
/// render/checkout time, so a cart never shows a stale price. See design.md Decision 2.
/// </summary>
public sealed class CartItem : TenantEntity
{
    public required Guid CartId { get; set; }

    public required Guid MenuDishId { get; set; }

    public int Quantity { get; set; }
}
