using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>
/// Looks up tenants. Implemented in Host (the only project that owns the EF Core DbContext),
/// so SharedKernel and every module stay free of a direct EF Core/AppDbContext dependency.
/// </summary>
public interface ITenantRepository
{
    Task<Tenant?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default);

    Task<Tenant?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Same lookup as <see cref="FindByIdAsync"/> but change-tracked, for callers that intend to
    /// mutate the result and persist it via <see cref="SaveChangesAsync"/>.
    /// </summary>
    Task<Tenant?> FindTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(Tenant tenant, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
