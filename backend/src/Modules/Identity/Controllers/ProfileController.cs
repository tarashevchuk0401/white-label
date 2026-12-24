using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Profile is part of Identity, the one module always enabled for every tenant, so this
/// controller carries no <see cref="WhiteLabel.SharedKernel.Modules.RequireModuleAttribute"/> —
/// same as AuthController. "me" rather than "{id}" makes "you can only ever address yourself"
/// visible in the route itself; see design.md Decision 1.
/// </summary>
[ApiController]
[Route("api/profile")]
[Authorize]
public sealed class ProfileController(IProfileService profileService) : ControllerBase
{
    [HttpGet("me")]
    [EndpointSummary("Fetch the caller's own profile")]
    [EndpointDescription("Requires a bearer access token. Returns the caller's email, role, and personal details.")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var profile = await profileService.GetAsync(GetUserId(), cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("me")]
    [EndpointSummary("Replace the caller's own personal details")]
    [EndpointDescription("Requires a bearer access token. Replaces first name, last name, and phone number; email and role cannot be changed through this endpoint.")]
    public async Task<IActionResult> UpdateMe(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var profile = await profileService.UpdateAsync(GetUserId(), request, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    // The "sub" claim is guaranteed present and well-formed on any request that satisfies
    // [Authorize] against this app's own JWT bearer scheme — TokenService always sets it, and
    // ASP.NET Core would already have rejected an invalid/missing token before this action runs.
    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(TenantClaimTypes.Sub)!);
}
