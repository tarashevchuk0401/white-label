namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>
/// Just the resolved tenant Id, with zero EF Core/repository dependency. Exists as its own type
/// (separate from <see cref="ITenantContext"/>) specifically so <c>AppDbContext</c> can depend on
/// it directly: AppDbContext -> ITenantRepository's implementation also needs AppDbContext, so if
/// AppDbContext instead depended on the full ITenantContext (which needs ITenantRepository to look
/// up the full Tenant row), you'd get AppDbContext -> ITenantContext -> ITenantRepository ->
/// AppDbContext, a circular dependency. This type breaks that cycle.
/// </summary>
public interface ITenantIdAccessor
{
    Guid? TenantId { get; }
}
