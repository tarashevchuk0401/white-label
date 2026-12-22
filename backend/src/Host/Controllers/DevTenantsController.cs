using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WhiteLabel.Host.Services;

namespace WhiteLabel.Host.Controllers;

/// <summary>
/// Dev/test-only tenant provisioning. Unreachable outside IsDevelopment() — see
/// ExcludeOutsideDevelopmentConvention, registered conditionally in Program.cs — so it never ships
/// in a deployed environment. Exists so local manual testing and the e2e suite both have a way to
/// seed a tenant through the API, rather than reaching into the database directly or going
/// through the UI (see e2e/fixtures' seedTenant fixture).
/// </summary>
[ApiController]
[Route("api/dev/tenants")]
public sealed class DevTenantsController(IDevTenantService devTenantService) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [EndpointSummary("Dev-only: seed a tenant")]
    [EndpointDescription("Only reachable when IsDevelopment(); used by local manual testing and the e2e suite.")]
    public async Task<IActionResult> Create(CreateTenantRequest request, CancellationToken cancellationToken)
    {
        var tenant = await devTenantService.CreateTenantAsync(
            request.Slug,
            request.Name,
            request.PrimaryColor,
            request.SecondaryColor,
            request.EnabledModules,
            request.HeadingFont,
            request.BodyFont,
            request.SpacingUnitPx,
            cancellationToken);

        return Created($"/api/dev/tenants/{tenant.Id}", new { tenant.Id, tenant.Slug });
    }
}

public sealed record CreateTenantRequest(
    string Slug,
    string Name,
    string? PrimaryColor,
    string? SecondaryColor,
    string[]? EnabledModules,
    string? HeadingFont = null,
    string? BodyFont = null,
    int? SpacingUnitPx = null);
