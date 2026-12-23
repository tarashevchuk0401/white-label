using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Menu;

public sealed class MenuDish : TenantEntity
{
    public Guid MenuCategoryId { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public bool IsAvailable { get; set; } = true;

    public required string ImageUrl { get; set; }

    public int WeightGrams { get; set; }
}
