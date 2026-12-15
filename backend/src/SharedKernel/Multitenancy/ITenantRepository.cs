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

    Task AddAsync(Tenant tenant, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
