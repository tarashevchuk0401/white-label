using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WhiteLabel.Host.Persistence;
using WhiteLabel.SharedKernel.Entities;

namespace WhiteLabel.Host;

/// <summary>
/// Dev/test-only tenant provisioning — only ever mapped when IsDevelopment() (see Program.cs),
/// so it never ships in a deployed environment. Exists so local manual testing and the e2e suite
/// both have a way to seed a tenant through the API, rather than reaching into the database
/// directly or going through the UI (see e2e/fixtures' seedTenant fixture).
/// </summary>
internal static class DevEndpoints
{
    public static void MapDevEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/dev/tenants", async (
            CreateTenantRequest request,
            AppDbContext db,
            CancellationToken cancellationToken) =>
        {
            var tenant = new Tenant
            {
                Id = Guid.NewGuid(),
                Slug = request.Slug,
                Name = request.Name,
                PrimaryColor = request.PrimaryColor ?? "#3f51b5",
                SecondaryColor = request.SecondaryColor ?? "#ff4081",
                EnabledModules = request.EnabledModules?.ToList() ?? [],
            };

            db.Set<Tenant>().Add(tenant);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/dev/tenants/{tenant.Id}", new { tenant.Id, tenant.Slug });
        })
        .AllowAnonymous()
        .WithSummary("Dev-only: seed a tenant")
        .WithDescription("Only mapped when IsDevelopment(); used by local manual testing and the e2e suite.");
    }
}

internal sealed record CreateTenantRequest(
    string Slug,
    string Name,
    string? PrimaryColor,
    string? SecondaryColor,
    string[]? EnabledModules);
