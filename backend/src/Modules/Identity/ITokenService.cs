namespace WhiteLabel.Modules.Identity;

public interface ITokenService
{
    (string AccessToken, DateTimeOffset ExpiresAt) CreateAccessToken(ApplicationUser user, IEnumerable<string> roles);

    /// <summary>Returns the raw opaque token (to return to the client) alongside its hash (to store).</summary>
    (string RawToken, string TokenHash, DateTimeOffset ExpiresAt) CreateRefreshToken();

    string Hash(string rawToken);
}
