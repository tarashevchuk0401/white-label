namespace WhiteLabel.Modules.Identity;

public interface ITenantConfigService
{
    Task<TenantConfigResponse?> GetCurrentTenantConfigAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the current tenant's editable branding fields. Null for the current tenant when
    /// it can't be resolved (same condition <see cref="GetCurrentTenantConfigAsync"/> reports).
    /// </summary>
    Task<TenantConfigResponse?> UpdateCurrentTenantConfigAsync(UpdateTenantConfigRequest request, CancellationToken cancellationToken = default);
}
