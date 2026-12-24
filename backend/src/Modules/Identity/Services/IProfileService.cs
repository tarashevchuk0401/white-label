namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Reads and updates the caller's own profile. Takes and returns plain values only — never
/// HttpContext or any ASP.NET Core MVC type — so it's callable from a unit test with no web host
/// involved, matching <see cref="IAuthService"/>.
/// </summary>
public interface IProfileService
{
    /// <summary>Null when no user with <paramref name="userId"/> exists in the resolved tenant.</summary>
    Task<ProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Null when no user with <paramref name="userId"/> exists in the resolved tenant.</summary>
    Task<ProfileResponse?> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}
