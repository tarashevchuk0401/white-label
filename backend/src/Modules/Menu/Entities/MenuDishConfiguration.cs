using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WhiteLabel.Modules.Menu;

public sealed class MenuDishConfiguration : IEntityTypeConfiguration<MenuDish>
{
    public void Configure(EntityTypeBuilder<MenuDish> builder)
    {
        builder.ToTable("MenuDishes");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Name).IsRequired();
        builder.Property(d => d.ImageUrl).IsRequired();

        // Deleting a category deletes every dish in it (design.md - "Category deletion cascades
        // to its dishes"), enforced at the database level so the service doesn't need to loop
        // over dishes itself.
        builder.HasOne<MenuCategory>()
            .WithMany()
            .HasForeignKey(d => d.MenuCategoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
