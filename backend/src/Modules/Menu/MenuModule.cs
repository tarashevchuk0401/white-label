using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WhiteLabel.SharedKernel.Modules;

namespace WhiteLabel.Modules.Menu;

public sealed class MenuModule : IWhiteLabelModule
{
    public string Name => "Menu";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IMenuCategoryService, MenuCategoryService>();
        services.AddScoped<IMenuDishService, MenuDishService>();
    }
}
