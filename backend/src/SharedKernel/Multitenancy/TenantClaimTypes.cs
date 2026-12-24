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

    /// <summary>
    /// The standard JWT "sub" claim, naming the token's own user id. Kept here as a named
    /// constant — rather than the string "sub" inlined wherever it's read — only because
    /// IdentityModule sets <c>JwtBearerOptions.MapInboundClaims = false</c>; without that, the
    /// handler's default inbound claim map would rewrite "sub" to the long
    /// ClaimTypes.NameIdentifier URI before building the request's ClaimsPrincipal, the same
    /// rewrite <see cref="Role"/> is defined here to avoid.
    /// </summary>
    public const string Sub = "sub";
}
