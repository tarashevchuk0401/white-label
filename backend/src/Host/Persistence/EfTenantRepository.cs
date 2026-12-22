using Microsoft.EntityFrameworkCore;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Host.Persistence;

public sealed class EfTenantRepository(AppDbContext db) : ITenantRepository
{
    public Task<Tenant?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        db.Set<Tenant>().AsNoTracking().FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);

    public Task<Tenant?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<Tenant>().AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<Tenant?> FindTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<Tenant>().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task AddAsync(Tenant tenant, CancellationToken cancellationToken = default) =>
        await db.Set<Tenant>().AddAsync(tenant, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
