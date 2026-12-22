using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Host.Persistence;

/// <summary>
/// Used only by `dotnet ef migrations add`/`database update` (never by the running app — see
/// Program.cs for the real registration). Those tools need a syntactically valid connection
/// string to build an AppDbContext instance (Npgsql's MapEnum&lt;Role&gt;() constructs a real
/// NpgsqlDataSource, which validates the connection string eagerly), but `migrations add` only
/// diffs the model — it never opens a connection — so this placeholder never needs to resolve to
/// a reachable Postgres instance. The real connection string (committed as empty in
/// appsettings.json, injected via env var at runtime) is deliberately not read here.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Database=design-time-only",
            npgsqlOptions => npgsqlOptions.MapEnum<Role>());

        return new AppDbContext(optionsBuilder.Options, new DesignTimeTenantIdAccessor());
    }

    private sealed class DesignTimeTenantIdAccessor : ITenantIdAccessor
    {
        public Guid? TenantId => null;
    }
}
