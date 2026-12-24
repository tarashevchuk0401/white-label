using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Ordering;

/// <summary>One per signed-in user, created lazily on their first add-to-cart — see design.md Decision 1.</summary>
public sealed class Cart : TenantEntity
{
    public required Guid UserId { get; set; }
}
