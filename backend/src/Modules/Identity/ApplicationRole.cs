using Microsoft.AspNetCore.Identity;

namespace WhiteLabel.Modules.Identity;

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() { }

    public ApplicationRole(string roleName) : base(roleName) { }
}
