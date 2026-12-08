using Microsoft.AspNetCore.Http;

namespace WhiteLabel.SharedKernel.Multitenancy;

public sealed class TenantIdAccessor(IHttpContextAccessor httpContextAccessor) : ITenantIdAccessor
{
    public Guid? TenantId
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext is null)
            {
                return null;
            }

            // Authenticated requests: the JWT claim is authoritative. Trusting a header/subdomain
            // instead post-auth would let a forged header spoof another tenant's context.
            if (httpContext.User.Identity?.IsAuthenticated == true)
            {
                var claim = httpContext.User.FindFirst(TenantClaimTypes.TenantId)?.Value;
                return Guid.TryParse(claim, out var claimTenantId) ? claimTenantId : null;
            }

            // Pre-auth: whatever TenantResolutionMiddleware resolved from the subdomain/dev header.
            return httpContext.Items.TryGetValue("ResolvedTenantId", out var value) && value is Guid resolvedId
                ? resolvedId
                : null;
        }
    }
}
