namespace WhiteLabel.Modules.Identity;

public enum Role
{
    Member,
    Admin,
}

/// <summary>
/// Compile-time-constant mirrors of <see cref="Role"/>'s members, for the one place an enum
/// can't be used directly: <c>[Authorize(Roles = ...)]</c> requires a constant string. Every
/// other read/write site uses the <see cref="Role"/> enum itself.
/// </summary>
public static class RoleNames
{
    public const string Member = nameof(Role.Member);
    public const string Admin = nameof(Role.Admin);
}
