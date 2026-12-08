using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>
/// Resolves a tenant for pre-auth requests (tenant-config, register, login) and stashes its Id in
/// <see cref="HttpContext.Items"/> under "ResolvedTenantId" for <see cref="CurrentTenantService"/>
/// to pick up. Production resolves by subdomain; local development additionally accepts an
/// "X-Tenant-Id" header or "?tenant=" query value (slug or Guid) — real subdomains don't exist
/// against localhost. Once a request is authenticated, the JWT's tenant_id claim always wins over
/// anything resolved here (see CurrentTenantService) — this middleware never runs after auth
/// decides the outcome, it only fills in the pre-auth gap.
/// </summary>
public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantRepository tenantRepository, IWebHostEnvironment environment)
    {
        var tenant = await ResolveAsync(context, tenantRepository, environment);
        if (tenant is not null)
        {
            context.Items["ResolvedTenantId"] = tenant.Id;
        }

        await next(context);
    }

    private static async Task<Entities.Tenant?> ResolveAsync(
        HttpContext context,
        ITenantRepository tenantRepository,
        IWebHostEnvironment environment)
    {
        var cancellationToken = context.RequestAborted;

        if (environment.IsDevelopment())
        {
            var devValue = context.Request.Headers["X-Tenant-Id"].FirstOrDefault()
                ?? context.Request.Query["tenant"].FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(devValue))
            {
                return Guid.TryParse(devValue, out var devTenantId)
                    ? await tenantRepository.FindByIdAsync(devTenantId, cancellationToken)
                    : await tenantRepository.FindBySlugAsync(devValue, cancellationToken);
            }
        }

        var host = context.Request.Host.Host;
        var labels = host.Split('.');

        // e.g. "acme.whitelabel.app" -> "acme"; bare domains/localhost have no tenant subdomain.
        return labels.Length > 2
            ? await tenantRepository.FindBySlugAsync(labels[0], cancellationToken)
            : null;
    }
}
