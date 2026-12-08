namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>
/// Marker for any entity that belongs to exactly one tenant. Implementing this is what gets an
/// entity a global EF Core query filter for free — see TenantModelBuilderExtensions.
/// </summary>
public interface ITenantScoped
{
    Guid TenantId { get; set; }
}
