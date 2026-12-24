using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using WhiteLabel.Modules.Identity;
using WhiteLabel.Modules.Ordering;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Host.Persistence;

/// <summary>
/// Used only by `dotnet ef migrations add`/`database update` (never by the running app — see
/// Program.cs for the real registration). Those tools need a syntactically valid connection
/// string to build an AppDbContext instance (Npgsql's MapEnum&lt;T&gt;() constructs a real
/// NpgsqlDataSource, which validates the connection string eagerly), but `migrations add` only
/// diffs the model — it never opens a connection — so this placeholder never needs to resolve to
/// a reachable Postgres instance. The real connection string (committed as empty in
/// appsettings.json, injected via env var at runtime) is deliberately not read here.
///
/// Every native-Postgres-enum type must be mapped here exactly as it is in Program.cs's real
/// registration (currently Role and OrderStatus) — missing one here makes the design-time model's
/// fingerprint diverge from the runtime model's, which surfaces at runtime as a spurious
/// PendingModelChangesWarning even though `dotnet ef migrations has-pending-model-changes` reports
/// none.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Database=design-time-only",
            npgsqlOptions => npgsqlOptions.MapEnum<Role>().MapEnum<OrderStatus>());

        return new AppDbContext(optionsBuilder.Options, new DesignTimeTenantIdAccessor());
    }

    private sealed class DesignTimeTenantIdAccessor : ITenantIdAccessor
    {
        public Guid? TenantId => null;
    }
}
