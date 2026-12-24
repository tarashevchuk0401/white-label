using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WhiteLabel.SharedKernel.Modules;

namespace WhiteLabel.Modules.Ordering;

/// <summary>
/// Cart and Orders are account surfaces (like Profile), not a tenant-configurable module — no
/// controller in this module carries <see cref="WhiteLabel.SharedKernel.Modules.RequireModuleAttribute"/>,
/// see design.md Decision 4.
/// </summary>
public sealed class OrderingModule : IWhiteLabelModule
{
    public string Name => "Ordering";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
    }
}
