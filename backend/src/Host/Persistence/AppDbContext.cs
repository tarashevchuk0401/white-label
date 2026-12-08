using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Host.Persistence;

/// <summary>
/// The one shared DbContext for the whole app. Lives in Host (not SharedKernel) specifically
/// because it needs to see every module's entity types (ApplicationUser/ApplicationRole today,
/// future modules' entities too) — only the composition root is allowed to know about every
/// module, so this is where that knowledge has to live. Modules query it via
/// <c>Set&lt;TEntity&gt;()</c> rather than DbSet properties, so AppDbContext itself never needs
/// to expose module-specific DbSets back to them.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ITenantIdAccessor tenantIdAccessor)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IHasCurrentTenant
{
    public Guid? CurrentTenantId => tenantIdAccessor.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Same explicit module-assembly list as Program.cs's module array — intentional symmetry.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(Tenant).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityModule).Assembly);

        // Identity's base configuration puts a *global* unique index on NormalizedUserName.
        // Usernames/emails only need to be unique within a tenant, not across all tenants.
        modelBuilder.Entity<ApplicationUser>(b =>
        {
            b.HasIndex(u => u.NormalizedUserName).IsUnique(false);
            b.HasIndex(u => new { u.TenantId, u.NormalizedUserName }).IsUnique();
        });

        // Gives every ITenantScoped entity (ApplicationUser, RefreshToken, and any future
        // module's entities that inherit TenantEntity) a global query filter for free.
        modelBuilder.ApplyTenantQueryFilters(this);
    }
}
