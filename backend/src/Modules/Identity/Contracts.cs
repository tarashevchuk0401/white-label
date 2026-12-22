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

/// <summary>
/// Full-replace update of the editable branding fields — everything on <see cref="TenantConfigResponse"/>
/// except <c>Slug</c> (routing-sensitive) and <c>EnabledModules</c> (module management, not branding).
/// Null <see cref="HeadingFont"/>/<see cref="BodyFont"/>/<see cref="SpacingUnitPx"/> resets that field to
/// "not customized", same as an un-set <see cref="WhiteLabel.SharedKernel.Entities.TenantThemeExtras"/>.
/// No validation is applied to any field — see design.md.
/// </summary>
public sealed record UpdateTenantConfigRequest(
    string Name,
    string PrimaryColor,
    string SecondaryColor,
    string? LogoUrl,
    string? FaviconUrl,
    string? HeadingFont,
    string? BodyFont,
    int? SpacingUnitPx);
