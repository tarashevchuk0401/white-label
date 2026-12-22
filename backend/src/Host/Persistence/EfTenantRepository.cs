using Microsoft.EntityFrameworkCore;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;
using WhiteLabel.SharedKernel.Text;

namespace WhiteLabel.Host.Persistence;

public sealed class EfTenantRepository(AppDbContext db) : ITenantRepository
{
    public Task<Tenant?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var lookupKey = IdentifierNormalization.ToLookupKey(slug);
        return db.Set<Tenant>().AsNoTracking().FirstOrDefaultAsync(t => t.Slug == lookupKey, cancellationToken);
    }

    public Task<Tenant?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<Tenant>().AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<Tenant?> FindTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<Tenant>().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task AddAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        tenant.Slug = IdentifierNormalization.ToLookupKey(tenant.Slug);
        await db.Set<Tenant>().AddAsync(tenant, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
