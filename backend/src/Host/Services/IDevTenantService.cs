using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host.Services;

/// <summary>Dev/test-only tenant provisioning — see DevTenantsController for the IsDevelopment() gate.</summary>
public interface IDevTenantService
{
    Task<Tenant> CreateTenantAsync(
        string slug,
        string name,
        string? primaryColor,
        string? secondaryColor,
        IReadOnlyCollection<string>? enabledModules,
        string? headingFont = null,
        string? bodyFont = null,
        int? spacingUnitPx = null,
        CancellationToken cancellationToken = default);
}
