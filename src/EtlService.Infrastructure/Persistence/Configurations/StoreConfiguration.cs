namespace EtlService.Infrastructure.Persistence.Configurations;

using EtlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StoreConfiguration : IEntityTypeConfiguration<Store>
{
    public void Configure(EntityTypeBuilder<Store> builder)
    {
        builder.ToTable("stores");
        builder.HasKey(s => s.StoreId);
        builder.Property(s => s.StoreId).HasColumnName("store_id").HasMaxLength(50).IsRequired();
        builder.Property(s => s.StoreName).HasColumnName("store_name").HasMaxLength(200).IsRequired();
        builder.Property(s => s.Timezone).HasColumnName("timezone").HasMaxLength(100).HasDefaultValue("UTC");
        builder.Property(s => s.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(s => s.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(s => s.ModifiedAtUtc).HasColumnName("modified_at_utc");
        builder.HasIndex(s => s.IsActive).HasDatabaseName("ix_stores_is_active");
    }
}
