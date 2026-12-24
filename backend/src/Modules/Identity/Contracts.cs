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

/// <summary>
/// The caller's own profile. <see cref="Role"/> is a string, not the <see cref="Identity.Role"/>
/// enum: <see cref="Identity.Role"/> is mapped to a native Postgres enum with no
/// JsonStringEnumConverter registered, so an enum-typed property here would serialize as a bare
/// integer. A string matches the spelling the frontend already reads out of the JWT's "role"
/// claim (see design.md Decision 6).
/// </summary>
public sealed record ProfileResponse(
    Guid Id,
    string Email,
    string Role,
    string? FirstName,
    string? LastName,
    string? PhoneNumber);

/// <summary>
/// Full-replace update of the editable profile fields only. Email and role are deliberately
/// absent — this endpoint cannot be asked to change them, rather than accepting and ignoring
/// such a request (see design.md Decision 5). An empty/whitespace-only value clears that field.
/// </summary>
public sealed record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    string? PhoneNumber);
