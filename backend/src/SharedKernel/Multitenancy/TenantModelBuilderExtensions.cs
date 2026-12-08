using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace WhiteLabel.SharedKernel.Multitenancy;

public static class TenantModelBuilderExtensions
{
    private static readonly MethodInfo ApplyFilterMethod = typeof(TenantModelBuilderExtensions)
        .GetMethod(nameof(ApplyFilter), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>
    /// Applies <c>HasQueryFilter(e => e.TenantId == context.CurrentTenantId)</c> to every entity
    /// type implementing <see cref="ITenantScoped"/>, automatically. New modules get tenant
    /// isolation just by having their entities inherit <see cref="TenantEntity"/> — nothing to
    /// wire up per entity. Call as <c>modelBuilder.ApplyTenantQueryFilters(this)</c> from
    /// OnModelCreating, passing the context instance itself (see <see cref="IHasCurrentTenant"/>).
    /// </summary>
    public static void ApplyTenantQueryFilters<TContext>(this ModelBuilder modelBuilder, TContext context)
        where TContext : DbContext, IHasCurrentTenant
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantScoped).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            ApplyFilterMethod
                .MakeGenericMethod(entityType.ClrType, typeof(TContext))
                .Invoke(null, [modelBuilder, context]);
        }
    }

    private static void ApplyFilter<TEntity, TContext>(ModelBuilder modelBuilder, TContext context)
        where TEntity : class, ITenantScoped
        where TContext : DbContext, IHasCurrentTenant
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == context.CurrentTenantId);
    }
}
