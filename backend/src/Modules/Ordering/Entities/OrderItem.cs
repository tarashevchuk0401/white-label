using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// <see cref="MenuDishName"/> and <see cref="UnitPrice"/> are snapshotted from Menu at the
/// moment checkout runs, so a later price change or dish deletion never rewrites order history —
/// see design.md Decision 2.
/// </summary>
public sealed class OrderItem : TenantEntity
{
    public required Guid OrderId { get; set; }

    public required Guid MenuDishId { get; set; }

    public required string MenuDishName { get; set; }

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}
