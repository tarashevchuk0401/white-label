namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Business logic for registration/login/refresh/logout. Takes and returns plain values only —
/// never HttpContext, cookies, IResult, or any ASP.NET Core MVC type — so it's callable from a
/// unit test with no web host involved. Cookie reading/writing stays in AuthController.
/// </summary>
public interface IAuthService
{
    Task<RegisterResult> RegisterAsync(string email, string password, CancellationToken cancellationToken = default);

    Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default);

    /// <summary>Called only when the caller already has a non-empty raw refresh token to present.</summary>
    Task<RefreshResult> RefreshAsync(string rawRefreshToken, CancellationToken cancellationToken = default);

    /// <summary>Called only when the caller already has a non-empty raw refresh token to present.</summary>
    Task LogoutAsync(string rawRefreshToken, CancellationToken cancellationToken = default);
}

public enum RegisterOutcome
{
    Success,
    TenantUnresolved,
    ValidationFailed,
}

public sealed record RegisterResult(
    RegisterOutcome Outcome,
    Guid? UserId = null,
    string? Email = null,
    IReadOnlyCollection<string>? Errors = null);

public enum LoginOutcome
{
    Success,
    InvalidCredentials,
}

public sealed record LoginResult(
    LoginOutcome Outcome,
    string? AccessToken = null,
    DateTimeOffset? AccessTokenExpiresAt = null,
    string? RawRefreshToken = null,
    DateTimeOffset? RefreshTokenExpiresAt = null);

public enum RefreshOutcome
{
    Success,

    /// <summary>Unknown hash, inactive (expired), or the user no longer exists.</summary>
    InvalidOrExpiredToken,

    /// <summary>An already-rotated-out token was presented; the rest of its chain was revoked.</summary>
    ReuseDetected,
}

public sealed record RefreshResult(
    RefreshOutcome Outcome,
    string? AccessToken = null,
    DateTimeOffset? AccessTokenExpiresAt = null,
    string? RawRefreshToken = null,
    DateTimeOffset? RefreshTokenExpiresAt = null);
