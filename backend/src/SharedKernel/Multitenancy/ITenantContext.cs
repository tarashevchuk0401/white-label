using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>Scoped (per-request) resolved tenant identity.</summary>
public interface ITenantContext
{
    /// <summary>
    /// Synchronous, already resolved for this request: the JWT <c>tenant_id</c> claim when
    /// authenticated, otherwise whatever <see cref="TenantResolutionMiddleware"/> resolved from
    /// the subdomain/dev header for pre-auth endpoints. Null if no tenant could be resolved.
    /// </summary>
    Guid? TenantId { get; }

    /// <summary>The full tenant row for <see cref="TenantId"/>, cached briefly. Null if unresolved.</summary>
    Task<Tenant?> GetTenantAsync(CancellationToken cancellationToken = default);
}
