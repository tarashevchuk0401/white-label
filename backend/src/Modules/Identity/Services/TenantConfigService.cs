using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

public sealed class TenantConfigService(ITenantContext tenantContext, ITenantRepository tenantRepository) : ITenantConfigService
{
    public async Task<TenantConfigResponse?> GetCurrentTenantConfigAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await tenantContext.GetTenantAsync(cancellationToken);
        return tenant is null ? null : ToResponse(tenant);
    }

    public async Task<TenantConfigResponse?> UpdateCurrentTenantConfigAsync(UpdateTenantConfigRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId;
        if (tenantId is null)
        {
            return null;
        }

        // Tracked, not the cached read-only entity from ITenantContext.GetTenantAsync, because
        // this call mutates and saves it.
        var tenant = await tenantRepository.FindTrackedByIdAsync(tenantId.Value, cancellationToken);
        if (tenant is null)
        {
            return null;
        }

        tenant.Name = request.Name;
        tenant.PrimaryColor = request.PrimaryColor;
        tenant.SecondaryColor = request.SecondaryColor;
        tenant.LogoUrl = request.LogoUrl;
        tenant.FaviconUrl = request.FaviconUrl;
        tenant.ThemeExtras.HeadingFont = request.HeadingFont;
        tenant.ThemeExtras.BodyFont = request.BodyFont;
        tenant.ThemeExtras.SpacingUnitPx = request.SpacingUnitPx;

        await tenantRepository.SaveChangesAsync(cancellationToken);

        // This write went straight through ITenantRepository, bypassing GetTenantAsync's cache
        // entirely — without this, anonymous GET /api/tenant-config (and anyone else's
        // GetTenantAsync call) could keep serving the pre-update row for up to that cache's
        // lifetime.
        tenantContext.InvalidateTenantCache(tenantId.Value);

        return ToResponse(tenant);
    }

    private static TenantConfigResponse ToResponse(Tenant tenant) =>
        new(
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

    // Defaults are applied here, not stored on Tenant.ThemeExtras, so a null field there keeps
    // meaning "tenant hasn't customized this" rather than "tenant chose Roboto/8px".
    private const string DefaultFont = "Roboto";
    private const int DefaultSpacingUnitPx = 8;
}
