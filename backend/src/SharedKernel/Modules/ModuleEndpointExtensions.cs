using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.SharedKernel.Modules;

public static class ModuleEndpointExtensions
{
    /// <summary>
    /// Gates every endpoint in this group behind the tenant's enabled-modules list. A module author
    /// wraps their own route group with this using their own <see cref="IWhiteLabelModule.Name"/>,
    /// so gating can't be forgotten — it's self-enforcing by convention.
    /// </summary>
    public static RouteGroupBuilder RequireModule(this RouteGroupBuilder group, string moduleName)
    {
        group.AddEndpointFilter(async (ctx, next) =>
        {
            var tenantContext = ctx.HttpContext.RequestServices.GetRequiredService<ITenantContext>();
            var tenant = await tenantContext.GetTenantAsync();

            return tenant is not null && tenant.EnabledModules.Contains(moduleName)
                ? await next(ctx)
                : Results.NotFound();
        });

        return group;
    }
}
