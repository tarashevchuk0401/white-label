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
            tenant.EnabledModules);
    }
}
