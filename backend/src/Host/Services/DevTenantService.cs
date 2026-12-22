using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Host.Services;

public sealed class DevTenantService(ITenantRepository tenantRepository) : IDevTenantService
{
    public async Task<Tenant> CreateTenantAsync(
        string slug,
        string name,
        string? primaryColor,
        string? secondaryColor,
        IReadOnlyCollection<string>? enabledModules,
        string? headingFont = null,
        string? bodyFont = null,
        int? spacingUnitPx = null,
        CancellationToken cancellationToken = default)
    {
        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Slug = slug,
            Name = name,
            PrimaryColor = primaryColor ?? "#3f51b5",
            SecondaryColor = secondaryColor ?? "#ff4081",
            EnabledModules = enabledModules?.ToList() ?? [],
            ThemeExtras = new TenantThemeExtras
            {
                HeadingFont = headingFont,
                BodyFont = bodyFont,
                SpacingUnitPx = spacingUnitPx,
            },
        };

        await tenantRepository.AddAsync(tenant, cancellationToken);
        await tenantRepository.SaveChangesAsync(cancellationToken);

        return tenant;
    }
}
