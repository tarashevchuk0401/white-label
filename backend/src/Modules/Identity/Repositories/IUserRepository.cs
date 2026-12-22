namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Persists <see cref="ApplicationUser"/>. Implemented in Host against AppDbContext so this
/// module stays free of a direct EF Core/AppDbContext dependency — same pattern as
/// <see cref="IRefreshTokenStore"/> and SharedKernel's ITenantRepository. Queries are
/// automatically scoped to the current tenant by AppDbContext's global query filter, the same
/// way the ASP.NET Core Identity store this replaces was.
///
/// Email matching is case-insensitive: both <see cref="AddAsync"/> and
/// <see cref="FindByEmailAsync"/> normalize the address internally (see
/// WhiteLabel.SharedKernel.Text.IdentifierNormalization), so callers never need to normalize it
/// themselves.
/// </summary>
public interface IUserRepository
{
    Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<ApplicationUser?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(ApplicationUser user, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
