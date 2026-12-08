namespace WhiteLabel.SharedKernel.Multitenancy;

/// <summary>
/// Implemented by the DbContext so the global query filter can bind to the context instance
/// itself (<c>this</c>) rather than to a scoped service captured in a closure. EF Core's query
/// filter compilation re-evaluates members reached through the context instance per query
/// execution, even though OnModelCreating only runs once — the model-building captures the
/// *member access*, not a frozen value, as long as the root of that access is the DbContext
/// instance passed to it. Binding to any other scoped service directly would instead freeze
/// whichever instance happened to exist the first time the model was built.
/// </summary>
public interface IHasCurrentTenant
{
    Guid? CurrentTenantId { get; }
}
