using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

public sealed class RefreshToken : TenantEntity
{
    public required Guid UserId { get; set; }

    /// <summary>SHA-256 hash of the opaque refresh token — the raw value is never stored.</summary>
    public required string TokenHash { get; set; }

    public required DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Set when this token was rotated out, enabling reuse-detection on the old hash.</summary>
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTimeOffset.UtcNow;
}
