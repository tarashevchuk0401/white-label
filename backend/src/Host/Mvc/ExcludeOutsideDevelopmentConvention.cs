using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace WhiteLabel.Host.Mvc;

/// <summary>
/// Removes the given controller from the route table entirely when applied — used to keep a
/// dev-only controller (e.g. tenant-seeding) truly absent outside <c>IsDevelopment()</c>, the same
/// class of mechanism (conditional mapping decided once at startup) as the retired
/// <c>if (IsDevelopment()) { app.MapDevEndpoints(); }</c> pattern, not a per-request runtime check.
/// </summary>
public sealed class ExcludeOutsideDevelopmentConvention(Type controllerType) : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        var toRemove = application.Controllers
            .Where(controller => controller.ControllerType.AsType() == controllerType)
            .ToList();

        foreach (var controller in toRemove)
        {
            application.Controllers.Remove(controller);
        }
    }
}
