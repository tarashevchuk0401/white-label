namespace WhiteLabel.Modules.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>At least 32 characters. Symmetric signing is fine — Host is the sole verifier.</summary>
    public required string Secret { get; set; }

    public string Issuer { get; set; } = "WhiteLabel";

    public string Audience { get; set; } = "WhiteLabel.Client";

    public int AccessTokenLifetimeMinutes { get; set; } = 15;

    public int RefreshTokenLifetimeDays { get; set; } = 14;
}
