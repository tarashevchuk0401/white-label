using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WhiteLabel.SharedKernel.Modules;

/// <summary>
/// Contract every feature module implements. The Host project holds the single explicit list of
/// modules (see Program.cs) — this interface is what each module plugs into that list with.
/// </summary>
public interface IWhiteLabelModule
{
    /// <summary>Must match a value tenants can list in <see cref="Entities.Tenant.EnabledModules"/>.</summary>
    string Name { get; }

    /// <summary>
    /// Registers this module's services. Called for every module unconditionally at startup —
    /// one process serves every tenant, so there is no per-tenant decision to make at DI composition time.
    /// </summary>
    void RegisterServices(IServiceCollection services, IConfiguration configuration);

    /// <summary>
    /// Maps this module's endpoints. Routes always exist at the routing level; per-tenant enablement
    /// is enforced per request via <see cref="ModuleEndpointExtensions.RequireModule"/>.
    /// </summary>
    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
