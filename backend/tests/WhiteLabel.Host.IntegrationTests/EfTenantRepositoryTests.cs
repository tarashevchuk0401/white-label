using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Host.IntegrationTests;

public class EfTenantRepositoryTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
{
    [Fact]
    public async Task FindBySlugAsync_MatchesRegardlessOfCasing()
    {
        var slug = $"tenant-{Guid.NewGuid():N}";
        var tenant = new Tenant { Id = Guid.NewGuid(), Slug = slug, Name = "Mixed Case Tenant" };
        await factory.SeedTenantAsync(tenant);

        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();

        var found = await repository.FindBySlugAsync(slug.ToUpperInvariant());

        found.ShouldNotBeNull();
        found.Id.ShouldBe(tenant.Id);
    }

    [Fact]
    public async Task FindTrackedByIdAsync_MutationPersists_AfterSaveChanges()
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Slug = $"tenant-{Guid.NewGuid():N}", Name = "Original Name" };
        await factory.SeedTenantAsync(tenant);

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
            var tracked = await repository.FindTrackedByIdAsync(tenant.Id);
            tracked.ShouldNotBeNull();

            tracked.Name = "Updated Name";
            await repository.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
            var reloaded = await repository.FindByIdAsync(tenant.Id);
            reloaded!.Name.ShouldBe("Updated Name");
        }
    }
}
