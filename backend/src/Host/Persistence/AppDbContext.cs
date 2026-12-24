using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Identity;
using WhiteLabel.Modules.Menu;
using WhiteLabel.Modules.Ordering;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Host.Persistence;

/// <summary>
/// The one shared DbContext for the whole app. Lives in Host (not SharedKernel) specifically
/// because it needs to see every module's entity types (ApplicationUser today, future modules'
/// entities too) — only the composition root is allowed to know about every module, so this is
/// where that knowledge has to live. Modules query it via <c>Set&lt;TEntity&gt;()</c> rather
/// than DbSet properties, so AppDbContext itself never needs to expose module-specific DbSets
/// back to them.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ITenantIdAccessor tenantIdAccessor)
    : DbContext(options), IHasCurrentTenant
{
    public Guid? CurrentTenantId => tenantIdAccessor.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Maps WhiteLabel.Modules.Identity.Role and WhiteLabel.Modules.Ordering.OrderStatus to
        // native Postgres enum types — must agree with the MapEnum<Role>()/MapEnum<OrderStatus>()
        // calls in Program.cs.
        modelBuilder.HasPostgresEnum<Role>();
        modelBuilder.HasPostgresEnum<OrderStatus>();

        // Same explicit module-assembly list as Program.cs's module array — intentional symmetry.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(Tenant).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityModule).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MenuModule).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderingModule).Assembly);

        // Gives every ITenantScoped entity (ApplicationUser, RefreshToken, and any future
        // module's entities that inherit TenantEntity) a global query filter for free.
        modelBuilder.ApplyTenantQueryFilters(this);
    }
}
