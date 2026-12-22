namespace WhiteLabel.Modules.Identity;

public sealed record RegisterRequest(string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshRequest(string RefreshToken);

public sealed record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt);

/// <summary>Branding-safe tenant fields only — never anything sensitive. Served anonymously.</summary>
public sealed record TenantConfigResponse(
    string Slug,
    string Name,
    string PrimaryColor,
    string SecondaryColor,
    string? LogoUrl,
    string? FaviconUrl,
    string HeadingFont,
    string BodyFont,
    int SpacingUnitPx,
    IReadOnlyCollection<string> EnabledModules);
