using Microsoft.Extensions.Caching.Memory;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.SharedKernel.Multitenancy;

public sealed class CurrentTenantService(
    ITenantIdAccessor tenantIdAccessor,
    ITenantRepository tenantRepository,
    IMemoryCache cache) : ITenantContext
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    public Guid? TenantId => tenantIdAccessor.TenantId;

    public async Task<Tenant?> GetTenantAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = TenantId;
        if (tenantId is null)
        {
            return null;
        }

        var cacheKey = CacheKey(tenantId.Value);
        if (cache.TryGetValue(cacheKey, out Tenant? cached))
        {
            return cached;
        }

        var tenant = await tenantRepository.FindByIdAsync(tenantId.Value, cancellationToken);
        if (tenant is not null)
        {
            cache.Set(cacheKey, tenant, CacheDuration);
        }

        return tenant;
    }

    public void InvalidateTenantCache(Guid tenantId) => cache.Remove(CacheKey(tenantId));

    private static string CacheKey(Guid tenantId) => $"tenant:{tenantId}";
}
