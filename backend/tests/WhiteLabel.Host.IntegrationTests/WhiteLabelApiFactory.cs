using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WhiteLabel.Host.Persistence;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host.IntegrationTests;

/// <summary>
/// Boots the real Host against a real, disposable Postgres (via Testcontainers) rather than an
/// in-memory/SQLite stand-in, so Postgres-specific behavior (the EnabledModules text[] column,
/// EF Core global query filters) is actually exercised.
/// </summary>
public sealed class WhiteLabelApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Forces the host (and Program.cs's dev-only auto-migrate + role seeding) to run now,
        // rather than lazily on the first test's first request.
        _ = Services;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _postgres.GetConnectionString(),
                ["Jwt:Secret"] = new string('t', 32),
            });
        });
    }

    public async Task SeedTenantAsync(Tenant tenant)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Set<Tenant>().Add(tenant);
        await db.SaveChangesAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }
}
