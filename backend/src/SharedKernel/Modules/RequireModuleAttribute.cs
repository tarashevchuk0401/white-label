using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.SharedKernel.Modules;

/// <summary>
/// Gates every action on the controller (or action) it's applied to behind the tenant's
/// enabled-modules list. A module author applies this using their own
/// <see cref="IWhiteLabelModule.Name"/>, so gating can't be forgotten — it's self-enforcing by
/// convention, the same role the retired minimal-API <c>RequireModule</c> endpoint filter played.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireModuleAttribute(string moduleName) : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var tenantContext = context.HttpContext.RequestServices.GetRequiredService<ITenantContext>();
        var tenant = await tenantContext.GetTenantAsync();

        if (tenant is not null && tenant.EnabledModules.Contains(moduleName))
        {
            await next();
        }
        else
        {
            context.Result = new NotFoundResult();
        }
    }
}
