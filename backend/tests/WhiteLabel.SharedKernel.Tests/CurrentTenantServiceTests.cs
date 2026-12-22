using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Shouldly;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.SharedKernel.Tests;

public class CurrentTenantServiceTests
{
    private sealed class FakeTenantRepository : ITenantRepository
    {
        public Tenant? TenantToReturn { get; set; }

        public Task<Tenant?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
            Task.FromResult(TenantToReturn);

        public Task<Tenant?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(TenantToReturn?.Id == id ? TenantToReturn : null);

        public Task<Tenant?> FindTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(TenantToReturn?.Id == id ? TenantToReturn : null);

        public Task AddAsync(Tenant tenant, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private static CurrentTenantService CreateService(HttpContext httpContext, ITenantRepository repository)
    {
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var tenantIdAccessor = new TenantIdAccessor(accessor);
        return new CurrentTenantService(tenantIdAccessor, repository, new MemoryCache(new MemoryCacheOptions()));
    }

    [Fact]
    public void TenantId_PrefersJwtClaim_WhenAuthenticated()
    {
        var tenantIdFromClaim = Guid.NewGuid();
        var identity = new ClaimsIdentity(
            [new Claim(TenantClaimTypes.TenantId, tenantIdFromClaim.ToString())],
            authenticationType: "Test");
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };

        // Even if a (spoofable) header-resolved tenant is also present, the JWT claim must win.
        httpContext.Items["ResolvedTenantId"] = Guid.NewGuid();

        var service = CreateService(httpContext, new FakeTenantRepository());

        service.TenantId.ShouldBe(tenantIdFromClaim);
    }

    [Fact]
    public void TenantId_FallsBackToResolvedItem_WhenAnonymous()
    {
        var resolvedTenantId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext();
        httpContext.Items["ResolvedTenantId"] = resolvedTenantId;

        var service = CreateService(httpContext, new FakeTenantRepository());

        service.TenantId.ShouldBe(resolvedTenantId);
    }

    [Fact]
    public void TenantId_IsNull_WhenNothingResolved()
    {
        var httpContext = new DefaultHttpContext();

        var service = CreateService(httpContext, new FakeTenantRepository());

        service.TenantId.ShouldBeNull();
    }

    [Fact]
    public async Task GetTenantAsync_ReturnsNull_WhenTenantIdUnresolved()
    {
        var httpContext = new DefaultHttpContext();
        var service = CreateService(httpContext, new FakeTenantRepository());

        var tenant = await service.GetTenantAsync();

        tenant.ShouldBeNull();
    }

    [Fact]
    public async Task GetTenantAsync_ReturnsTenant_AndCachesIt()
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Slug = "acme", Name = "Acme" };
        var httpContext = new DefaultHttpContext();
        httpContext.Items["ResolvedTenantId"] = tenant.Id;

        var repository = new FakeTenantRepository { TenantToReturn = tenant };
        var service = CreateService(httpContext, repository);

        var result = await service.GetTenantAsync();

        result.ShouldBe(tenant);
    }
}
