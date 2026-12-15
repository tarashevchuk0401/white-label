namespace WhiteLabel.Modules.Identity;

public interface ITenantConfigService
{
    Task<TenantConfigResponse?> GetCurrentTenantConfigAsync(CancellationToken cancellationToken = default);
}
