using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WhiteLabel.SharedKernel.Entities;

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Slug).IsRequired();
        builder.HasIndex(t => t.Slug).IsUnique();
        builder.Property(t => t.Name).IsRequired();

        // Npgsql maps List<string> to a native Postgres text[] column by convention.
        builder.Property(t => t.EnabledModules);

        // EF Core's native JSON-column mapping (ToJson): backed by a real jsonb column, not a
        // manually-serialized string. Keeps newer theme fields out of flat columns like
        // PrimaryColor, so adding more later doesn't need another migration.
        builder.OwnsOne(t => t.ThemeExtras, extras => extras.ToJson());
    }
}
