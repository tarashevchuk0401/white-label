using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Plain entity — not an ASP.NET Core Identity type. Implements <see cref="ITenantScoped"/>
/// directly (not via TenantEntity, which would collide with the <see cref="Id"/> property
/// below) so the global query filter and tenant-stamping interceptor both apply to users too —
/// e.g. so email lookups only ever see the current tenant's users, and emails only need to be
/// unique per tenant (see AppDbContext).
/// </summary>
public sealed class ApplicationUser : ITenantScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public required Guid TenantId { get; set; }

    /// <summary>Stored lowercased — see <see cref="WhiteLabel.Modules.Identity.EmailNormalization"/>.</summary>
    public required string Email { get; set; }

    public required string PasswordHash { get; set; }

    public Role Role { get; set; } = Role.Member;

    /// <summary>Consecutive failed login attempts since the last success or lockout reset.</summary>
    public int AccessFailedCount { get; set; }

    /// <summary>Set when locked out; login is rejected while this is in the future.</summary>
    public DateTimeOffset? LockoutEnd { get; set; }

    /// <summary>
    /// Optional personal details, editable only through the profile endpoints — never set by
    /// registration (which asks only for email and password) and absent from every user created
    /// so far. See openspec/changes/add-user-profile/design.md Decision 4.
    /// </summary>
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? PhoneNumber { get; set; }
}
