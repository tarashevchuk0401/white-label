namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>Shared between the Identity module (issues the claim) and CurrentTenantService (reads it).</summary>
public static class TenantClaimTypes
{
    public const string TenantId = "tenant_id";

    /// <summary>
    /// Short claim type for the user's role(s), used instead of the default
    /// <see cref="System.Security.Claims.ClaimTypes.Role"/> (a long schemas.xmlsoap.org URI) so the
    /// frontend can decode a predictable key straight out of the JWT payload. Also set as
    /// JwtBearerOptions.TokenValidationParameters.RoleClaimType so [Authorize(Roles: ...)] keeps
    /// resolving against it server-side.
    /// </summary>
    public const string Role = "role";
}
