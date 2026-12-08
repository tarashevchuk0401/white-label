using Microsoft.AspNetCore.Identity;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Implements <see cref="ITenantScoped"/> directly (not via TenantEntity, which would collide
/// with IdentityUser's own Id property) so the global query filter and tenant-stamping
/// interceptor both apply to users too — e.g. so FindByEmailAsync only ever sees the current
/// tenant's users, and usernames/emails only need to be unique per tenant (see AppDbContext).
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>, ITenantScoped
{
    public required Guid TenantId { get; set; }
}
