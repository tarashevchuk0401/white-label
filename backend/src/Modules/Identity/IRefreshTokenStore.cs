namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Persists refresh tokens. Implemented in Host against AppDbContext so this module stays free of
/// a direct EF Core/AppDbContext dependency — same pattern as SharedKernel's ITenantRepository.
/// </summary>
public interface IRefreshTokenStore
{
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default);

    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task RevokeChainAsync(RefreshToken token, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
