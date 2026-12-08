using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

internal static class AuthEndpoints
{
    private const string RefreshTokenCookieName = "refresh_token";

    public static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        UserManager<ApplicationUser> userManager,
        ITenantContext tenantContext,
        CancellationToken cancellationToken)
    {
        var tenantId = tenantContext.TenantId;
        if (tenantId is null)
        {
            return Results.BadRequest(new { error = "Unable to resolve a tenant for this request." });
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            TenantId = tenantId.Value,
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return Results.BadRequest(result.Errors.Select(e => e.Description));
        }

        await userManager.AddToRoleAsync(user, AppRoles.Member);

        return Results.Created($"/api/auth/users/{user.Id}", new { user.Id, user.Email });
    }

    public static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return Results.Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user, roles);
        var (rawRefreshToken, tokenHash, refreshExpiresAt) = tokenService.CreateRefreshToken();

        await refreshTokenStore.AddAsync(
            new RefreshToken { UserId = user.Id, TokenHash = tokenHash, ExpiresAt = refreshExpiresAt },
            cancellationToken);
        await refreshTokenStore.SaveChangesAsync(cancellationToken);

        SetRefreshTokenCookie(httpContext, rawRefreshToken, refreshExpiresAt);

        return Results.Ok(new AuthResponse(accessToken, accessExpiresAt));
    }

    public static async Task<IResult> RefreshAsync(
        HttpContext httpContext,
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore,
        CancellationToken cancellationToken)
    {
        if (!httpContext.Request.Cookies.TryGetValue(RefreshTokenCookieName, out var rawToken) ||
            string.IsNullOrEmpty(rawToken))
        {
            return Results.Unauthorized();
        }

        var tokenHash = tokenService.Hash(rawToken);
        var existing = await refreshTokenStore.FindByHashAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            return Results.Unauthorized();
        }

        if (existing.RevokedAt is not null)
        {
            // Someone presented an already-rotated-out token: treat as potential theft and kill
            // the rest of the chain, forcing a fresh login.
            await refreshTokenStore.RevokeChainAsync(existing, cancellationToken);
            await refreshTokenStore.SaveChangesAsync(cancellationToken);
            ClearRefreshTokenCookie(httpContext);
            return Results.Unauthorized();
        }

        if (!existing.IsActive)
        {
            return Results.Unauthorized();
        }

        var user = await userManager.FindByIdAsync(existing.UserId.ToString());
        if (user is null)
        {
            return Results.Unauthorized();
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

        SetRefreshTokenCookie(httpContext, newRawToken, newExpiresAt);

        return Results.Ok(new AuthResponse(accessToken, accessExpiresAt));
    }

    public static async Task<IResult> LogoutAsync(
        HttpContext httpContext,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore,
        CancellationToken cancellationToken)
    {
        if (httpContext.Request.Cookies.TryGetValue(RefreshTokenCookieName, out var rawToken) &&
            !string.IsNullOrEmpty(rawToken))
        {
            var existing = await refreshTokenStore.FindByHashAsync(tokenService.Hash(rawToken), cancellationToken);
            if (existing is { RevokedAt: null })
            {
                existing.RevokedAt = DateTimeOffset.UtcNow;
                await refreshTokenStore.SaveChangesAsync(cancellationToken);
            }
        }

        ClearRefreshTokenCookie(httpContext);
        return Results.NoContent();
    }

    public static async Task<IResult> GetTenantConfigAsync(ITenantContext tenantContext, CancellationToken cancellationToken)
    {
        var tenant = await tenantContext.GetTenantAsync(cancellationToken);
        if (tenant is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new TenantConfigResponse(
            tenant.Slug,
            tenant.Name,
            tenant.PrimaryColor,
            tenant.SecondaryColor,
            tenant.LogoUrl,
            tenant.FaviconUrl,
            tenant.EnabledModules));
    }

    private static void SetRefreshTokenCookie(HttpContext httpContext, string rawToken, DateTimeOffset expiresAt) =>
        httpContext.Response.Cookies.Append(RefreshTokenCookieName, rawToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = expiresAt,
        });

    private static void ClearRefreshTokenCookie(HttpContext httpContext) =>
        httpContext.Response.Cookies.Delete(RefreshTokenCookieName);
}
