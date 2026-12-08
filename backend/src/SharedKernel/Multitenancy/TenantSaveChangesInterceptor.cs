using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>
/// Stamps TenantId onto newly added <see cref="ITenantScoped"/> entities from the current tenant
/// context, and rejects any attempt to move an existing entity to a different tenant.
///
/// Depends on <see cref="ITenantIdAccessor"/>, not the richer <see cref="ITenantContext"/> — this
/// interceptor is resolved from inside AppDbContext's own AddDbContext factory callback, so
/// depending on ITenantContext (whose implementation resolves ITenantRepository, which resolves
/// AppDbContext) would mean constructing AppDbContext from inside its own construction. Using the
/// dependency-free accessor instead avoids that reentrancy.
/// </summary>
public sealed class TenantSaveChangesInterceptor(ITenantIdAccessor tenantIdAccessor) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<ITenantScoped>())
        {
            if (entry.State == EntityState.Added)
            {
                var tenantId = tenantIdAccessor.TenantId
                    ?? throw new InvalidOperationException(
                        "Cannot create a tenant-scoped entity without a resolved tenant context.");
                entry.Entity.TenantId = tenantId;
            }
            else if (entry.State == EntityState.Modified)
            {
                var original = (Guid)entry.OriginalValues[nameof(ITenantScoped.TenantId)]!;
                if (entry.Entity.TenantId != original)
                {
                    throw new InvalidOperationException(
                        "Changing an entity's TenantId after creation is not allowed.");
                }
            }
        }
    }
}
