using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace WhiteLabel.Modules.Identity;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, ITenantConfigService tenantConfigService) : ControllerBase
{
    private const string RefreshTokenCookieName = "refresh_token";

    [HttpPost("register")]
    [AllowAnonymous]
    [EndpointSummary("Register a new user for the current tenant")]
    [EndpointDescription("Creates a user scoped to the tenant resolved for this request (subdomain/X-Tenant-Id in development).")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request.Email, request.Password, cancellationToken);

        return result.Outcome switch
        {
            RegisterOutcome.TenantUnresolved => BadRequest(new { error = "Unable to resolve a tenant for this request." }),
            RegisterOutcome.ValidationFailed => BadRequest(result.Errors),
            _ => Created($"/api/auth/users/{result.UserId}", new { Id = result.UserId, result.Email }),
        };
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EndpointSummary("Authenticate and receive an access token")]
    [EndpointDescription("Returns a short-lived access token in the response body and sets the rotating refresh-token cookie.")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request.Email, request.Password, cancellationToken);
        if (result.Outcome != LoginOutcome.Success)
        {
            return Unauthorized();
        }

        SetRefreshTokenCookie(result.RawRefreshToken!, result.RefreshTokenExpiresAt!.Value);

        return Ok(new AuthResponse(result.AccessToken!, result.AccessTokenExpiresAt!.Value));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EndpointSummary("Exchange the refresh-token cookie for a new access token")]
    [EndpointDescription("Reads the httpOnly refresh_token cookie, rotates it, and returns a new access token.")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshTokenCookieName, out var rawToken) || string.IsNullOrEmpty(rawToken))
        {
            return Unauthorized();
        }

        var result = await authService.RefreshAsync(rawToken, cancellationToken);

        if (result.Outcome == RefreshOutcome.ReuseDetected)
        {
            ClearRefreshTokenCookie();
            return Unauthorized();
        }

        if (result.Outcome != RefreshOutcome.Success)
        {
            return Unauthorized();
        }

        SetRefreshTokenCookie(result.RawRefreshToken!, result.RefreshTokenExpiresAt!.Value);

        return Ok(new AuthResponse(result.AccessToken!, result.AccessTokenExpiresAt!.Value));
    }

    [HttpPost("logout")]
    [Authorize]
    [EndpointSummary("Revoke the current refresh-token chain")]
    [EndpointDescription("Requires a bearer access token. Revokes the refresh-token chain tied to the current session.")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(RefreshTokenCookieName, out var rawToken) && !string.IsNullOrEmpty(rawToken))
        {
            await authService.LogoutAsync(rawToken, cancellationToken);
        }

        ClearRefreshTokenCookie();
        return NoContent();
    }

    [HttpGet("/api/tenant-config")]
    [AllowAnonymous]
    [EndpointSummary("Fetch the current tenant's public branding/config")]
    [EndpointDescription("Anonymous endpoint used to theme the frontend before a user signs in.")]
    public async Task<IActionResult> GetTenantConfig(CancellationToken cancellationToken)
    {
        var config = await tenantConfigService.GetCurrentTenantConfigAsync(cancellationToken);
        return config is null ? NotFound() : Ok(config);
    }

    [HttpPut("/api/tenant-config")]
    [Authorize(Roles = RoleNames.Admin)]
    [EndpointSummary("Replace the current tenant's branding/config")]
    [EndpointDescription("Requires the Admin role. Replaces name, colors, logo, favicon, fonts, and spacing unit; no validation is applied to the submitted values.")]
    public async Task<IActionResult> UpdateTenantConfig(UpdateTenantConfigRequest request, CancellationToken cancellationToken)
    {
        var config = await tenantConfigService.UpdateCurrentTenantConfigAsync(request, cancellationToken);
        return config is null ? NotFound() : Ok(config);
    }

    private void SetRefreshTokenCookie(string rawToken, DateTimeOffset expiresAt) =>
        Response.Cookies.Append(RefreshTokenCookieName, rawToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = expiresAt,
        });

    private void ClearRefreshTokenCookie() => Response.Cookies.Delete(RefreshTokenCookieName);
}
