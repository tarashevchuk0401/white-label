using Microsoft.AspNetCore.Identity;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ITenantContext tenantContext,
    ITokenService tokenService,
    IRefreshTokenStore refreshTokenStore) : IAuthService
{
    public async Task<RegisterResult> RegisterAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var tenantId = tenantContext.TenantId;
        if (tenantId is null)
        {
            return new RegisterResult(RegisterOutcome.TenantUnresolved);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            TenantId = tenantId.Value,
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return new RegisterResult(RegisterOutcome.ValidationFailed, Errors: result.Errors.Select(e => e.Description).ToList());
        }

        await userManager.AddToRoleAsync(user, AppRoles.Member);

        return new RegisterResult(RegisterOutcome.Success, user.Id, user.Email);
    }

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return new LoginResult(LoginOutcome.InvalidCredentials);
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return new LoginResult(LoginOutcome.InvalidCredentials);
        }

        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user, roles);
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

        var user = await userManager.FindByIdAsync(existing.UserId.ToString());
        if (user is null)
        {
            return new RefreshResult(RefreshOutcome.InvalidOrExpiredToken);
        }

        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user, roles);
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
}
