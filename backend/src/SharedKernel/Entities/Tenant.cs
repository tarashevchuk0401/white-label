namespace WhiteLabel.SharedKernel.Entities;

/// <summary>
/// The tenant itself. Deliberately does NOT implement <see cref="Multitenancy.ITenantScoped"/> —
/// a tenant isn't scoped to itself, so it carries no global query filter.
/// </summary>
public sealed class Tenant
{
    public Guid Id { get; set; }

    /// <summary>Used for subdomain-based resolution in production, e.g. "acme" for acme.whitelabel.app.</summary>
    public required string Slug { get; set; }

    public required string Name { get; set; }

    public string PrimaryColor { get; set; } = "#3f51b5";

    public string SecondaryColor { get; set; } = "#ff4081";

    public string? LogoUrl { get; set; }

    public string? FaviconUrl { get; set; }

    /// <summary>Module names (see <see cref="WhiteLabel.SharedKernel.Modules.IWhiteLabelModule.Name"/>) this tenant has turned on.</summary>
    public List<string> EnabledModules { get; set; } = [];

    /// <summary>
    /// Theme fields added after the initial color/logo/favicon set. Kept in its own owned/JSON
    /// column rather than more flat columns like <see cref="PrimaryColor"/>, so future theme
    /// additions don't need another migration. Null per-field means "tenant hasn't customized
    /// this" — defaults are applied where this is read, not stored here.
    /// </summary>
    public TenantThemeExtras ThemeExtras { get; set; } = new();
}

/// <summary>See <see cref="Tenant.ThemeExtras"/>.</summary>
public sealed class TenantThemeExtras
{
    public string? HeadingFont { get; set; }

    public string? BodyFont { get; set; }

    public int? SpacingUnitPx { get; set; }
}
