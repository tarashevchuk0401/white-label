using Microsoft.AspNetCore.Identity;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher<ApplicationUser> passwordHasher,
    ITenantContext tenantContext,
    ITokenService tokenService,
    IRefreshTokenStore refreshTokenStore) : IAuthService
{
    /// <summary>Identity's own defaults, made explicit now that there's no framework option backing them.</summary>
    private const int MaxFailedAccessAttempts = 5;

    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    public async Task<RegisterResult> RegisterAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId;
        if (tenantId is null)
        {
            return new RegisterResult(RegisterOutcome.TenantUnresolved);
        }

        if (await userRepository.FindByEmailAsync(email, cancellationToken) is not null)
        {
            return new RegisterResult(RegisterOutcome.ValidationFailed, Errors: ["Email is already in use."]);
        }

        var user = new ApplicationUser
        {
            TenantId = tenantId.Value,
            Email = email,
            PasswordHash = string.Empty,
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        await userRepository.AddAsync(user, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        return new RegisterResult(RegisterOutcome.Success, user.Id, user.Email);
    }

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.FindByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            return new LoginResult(LoginOutcome.InvalidCredentials);
        }

        if (user.LockoutEnd is { } lockoutEnd && lockoutEnd > DateTimeOffset.UtcNow)
        {
            return new LoginResult(LoginOutcome.InvalidCredentials);
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            await RegisterFailedAttemptAsync(user, cancellationToken);
            return new LoginResult(LoginOutcome.InvalidCredentials);
        }

        if (user.AccessFailedCount != 0 || user.LockoutEnd is not null)
        {
            user.AccessFailedCount = 0;
            user.LockoutEnd = null;
            await userRepository.SaveChangesAsync(cancellationToken);
        }

        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user, user.Role);
        var (rawRefreshToken, tokenHash, refreshExpiresAt) = tokenService.CreateRefreshToken();

        await refreshTokenStore.AddAsync(
            new RefreshToken { UserId = user.Id, TokenHash = tokenHash, ExpiresAt = refreshExpiresAt },
            cancellationToken);
        await refreshTokenStore.SaveChangesAsync(cancellationToken);

        return new LoginResult(LoginOutcome.Success, accessToken, accessExpiresAt, rawRefreshToken, refreshExpiresAt);
    }

    public async Task<RefreshResult> RefreshAsync(string rawRefreshToken, CancellationToken cancellationToken = default)
    {
        var tokenHash = tokenService.Hash(rawRefreshToken);
        var existing = await refreshTokenStore.FindByHashAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            return new RefreshResult(RefreshOutcome.InvalidOrExpiredToken);
        }

        if (existing.RevokedAt is not null)
        {
            // Someone presented an already-rotated-out token: treat as potential theft and kill
            // the rest of the chain, forcing a fresh login.
            await refreshTokenStore.RevokeChainAsync(existing, cancellationToken);
            await refreshTokenStore.SaveChangesAsync(cancellationToken);
            return new RefreshResult(RefreshOutcome.ReuseDetected);
        }

        if (!existing.IsActive)
        {
            return new RefreshResult(RefreshOutcome.InvalidOrExpiredToken);
        }

        var user = await userRepository.FindByIdAsync(existing.UserId, cancellationToken);
        if (user is null)
        {
            return new RefreshResult(RefreshOutcome.InvalidOrExpiredToken);
        }

        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user, user.Role);
        var (newRawToken, newTokenHash, newExpiresAt) = tokenService.CreateRefreshToken();

        existing.RevokedAt = DateTimeOffset.UtcNow;
        existing.ReplacedByTokenHash = newTokenHash;

        await refreshTokenStore.AddAsync(
            new RefreshToken { UserId = user.Id, TokenHash = newTokenHash, ExpiresAt = newExpiresAt },
            cancellationToken);
        await refreshTokenStore.SaveChangesAsync(cancellationToken);

        return new RefreshResult(RefreshOutcome.Success, accessToken, accessExpiresAt, newRawToken, newExpiresAt);
    }

    public async Task LogoutAsync(string rawRefreshToken, CancellationToken cancellationToken = default)
    {
        var existing = await refreshTokenStore.FindByHashAsync(tokenService.Hash(rawRefreshToken), cancellationToken);
        if (existing is { RevokedAt: null })
        {
            existing.RevokedAt = DateTimeOffset.UtcNow;
            await refreshTokenStore.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Mirrors ASP.NET Core Identity's own UserManager.AccessFailedAsync: increment the counter,
    /// and once it reaches the threshold, lock the account out and reset the counter.
    /// </summary>
    private async Task RegisterFailedAttemptAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        user.AccessFailedCount++;
        if (user.AccessFailedCount >= MaxFailedAccessAttempts)
        {
            user.LockoutEnd = DateTimeOffset.UtcNow.Add(LockoutDuration);
            user.AccessFailedCount = 0;
        }

        await userRepository.SaveChangesAsync(cancellationToken);
    }
}
