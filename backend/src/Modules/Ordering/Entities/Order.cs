using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

public sealed class Order : TenantEntity
{
    public required Guid UserId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Submitted;

    public DateTimeOffset PlacedAt { get; set; } = DateTimeOffset.UtcNow;
}
