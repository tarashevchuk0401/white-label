namespace WhiteLabel.Modules.Identity;

public sealed class ProfileService(IUserRepository userRepository) : IProfileService
{
    public async Task<ProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.FindByIdAsync(userId, cancellationToken);
        return user is null ? null : ToResponse(user);
    }

    public async Task<ProfileResponse?> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        // No explicit TenantId comparison here: FindByIdAsync already runs through AppDbContext's
        // global query filter, which binds to the current tenant resolved from the caller's own
        // JWT. A hand-written second check would just be a second place for "current tenant" to
        // disagree with the first — see design.md Decision 3.
        user.FirstName = Normalize(request.FirstName);
        user.LastName = Normalize(request.LastName);
        user.PhoneNumber = Normalize(request.PhoneNumber);

        await userRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(user);
    }

    /// <summary>Empty/whitespace-only clears the field — see design.md Decision 5.</summary>
    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static ProfileResponse ToResponse(ApplicationUser user) =>
        new(user.Id, user.Email, user.Role.ToString(), user.FirstName, user.LastName, user.PhoneNumber);
}
