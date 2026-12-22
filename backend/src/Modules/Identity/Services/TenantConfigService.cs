using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

public sealed class TenantConfigService(ITenantContext tenantContext) : ITenantConfigService
{
    public async Task<TenantConfigResponse?> GetCurrentTenantConfigAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await tenantContext.GetTenantAsync(cancellationToken);
        if (tenant is null)
        {
            return null;
        }

        return new TenantConfigResponse(
            tenant.Slug,
            tenant.Name,
            tenant.PrimaryColor,
            tenant.SecondaryColor,
            tenant.LogoUrl,
            tenant.FaviconUrl,
            tenant.ThemeExtras.HeadingFont ?? DefaultFont,
            tenant.ThemeExtras.BodyFont ?? DefaultFont,
            tenant.ThemeExtras.SpacingUnitPx ?? DefaultSpacingUnitPx,
            tenant.EnabledModules);
    }

    // Defaults are applied here, not stored on Tenant.ThemeExtras, so a null field there keeps
    // meaning "tenant hasn't customized this" rather than "tenant chose Roboto/8px".
    private const string DefaultFont = "Roboto";
    private const int DefaultSpacingUnitPx = 8;
}
