using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Menu;

public sealed class MenuCategory : TenantEntity
{
    public required string Name { get; set; }
}
