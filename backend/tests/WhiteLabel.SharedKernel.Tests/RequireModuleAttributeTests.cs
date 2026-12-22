using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Modules;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.SharedKernel.Tests;

/// <summary>
/// Exercises RequireModuleAttribute's OnActionExecutionAsync directly — no HTTP pipeline, no
/// WebApplicationFactory — proving it's behaviorally equivalent to the retired minimal-API
/// RequireModule endpoint filter for 002-backend-layered-architecture's Behavioral contract.
/// </summary>
public class RequireModuleAttributeTests
{
    private sealed class FakeTenantContext(Tenant? tenant) : ITenantContext
    {
        public Guid? TenantId => tenant?.Id;

        public Task<Tenant?> GetTenantAsync(CancellationToken cancellationToken = default) => Task.FromResult(tenant);

        public void InvalidateTenantCache(Guid tenantId) { }
    }

    private static ActionExecutingContext CreateContext(ITenantContext tenantContext)
    {
        var services = new ServiceCollection();
        services.AddSingleton(tenantContext);
        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ControllerActionDescriptor());

        return new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?>(),
            controller: new object());
    }

    [Fact]
    public async Task OnActionExecutionAsync_TenantHasModuleEnabled_CallsNext()
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Slug = "acme", Name = "Acme", EnabledModules = ["Billing"] };
        var context = CreateContext(new FakeTenantContext(tenant));
        var attribute = new RequireModuleAttribute("Billing");
        var nextCalled = false;

        await attribute.OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(context, [], context.Controller));
        });

        nextCalled.ShouldBeTrue();
        context.Result.ShouldBeNull();
    }

    [Fact]
    public async Task OnActionExecutionAsync_TenantDoesNotHaveModuleEnabled_ReturnsNotFound()
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Slug = "acme", Name = "Acme", EnabledModules = [] };
        var context = CreateContext(new FakeTenantContext(tenant));
        var attribute = new RequireModuleAttribute("Billing");

        await attribute.OnActionExecutionAsync(context, () =>
            Task.FromResult(new ActionExecutedContext(context, [], context.Controller)));

        context.Result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task OnActionExecutionAsync_NoTenantResolved_ReturnsNotFound()
    {
        var context = CreateContext(new FakeTenantContext(null));
        var attribute = new RequireModuleAttribute("Billing");

        await attribute.OnActionExecutionAsync(context, () =>
            Task.FromResult(new ActionExecutedContext(context, [], context.Controller)));

        context.Result.ShouldBeOfType<NotFoundResult>();
    }
}
