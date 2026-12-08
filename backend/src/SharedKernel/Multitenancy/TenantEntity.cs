namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>Base class future module entities inherit from to get tenant isolation for free.</summary>
public abstract class TenantEntity : ITenantScoped
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
}
