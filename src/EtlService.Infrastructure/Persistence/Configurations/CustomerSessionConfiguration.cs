namespace EtlService.Infrastructure.Persistence.Configurations;

using EtlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class CustomerSessionConfiguration : IEntityTypeConfiguration<CustomerSession>
{
    public void Configure(EntityTypeBuilder<CustomerSession> builder)
    {
        builder.ToTable("customer_sessions");
        builder.HasKey(s => s.SessionId);
        builder.Property(s => s.SessionId).HasColumnName("session_id").HasMaxLength(64).IsRequired();
        builder.Property(s => s.StoreId).HasColumnName("store_id").HasMaxLength(50).IsRequired();
        builder.Property(s => s.UserId).HasColumnName("user_id").HasMaxLength(100);
        builder.Property(s => s.Email).HasColumnName("email").HasMaxLength(256);
        builder.Property(s => s.SessionStartUtc).HasColumnName("session_start_utc");
        builder.Property(s => s.SessionEndUtc).HasColumnName("session_end_utc");
        builder.Property(s => s.DurationSeconds).HasColumnName("duration_seconds");
        builder.Property(s => s.TotalEvents).HasColumnName("total_events");
        builder.Property(s => s.DeviceCount).HasColumnName("device_count");
        builder.Property(s => s.HasCheckout).HasColumnName("has_checkout");
        builder.Property(s => s.HasPurchase).HasColumnName("has_purchase");
        builder.Property(s => s.HasError).HasColumnName("has_error");
        builder.Property(s => s.BusinessDate).HasColumnName("business_date").HasColumnType("date");
        builder.Property(s => s.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.HasIndex(s => s.StoreId).HasDatabaseName("ix_sessions_store_id");
        builder.HasIndex(s => s.BusinessDate).HasDatabaseName("ix_sessions_business_date");
        builder.HasIndex(new[] { "StoreId", "BusinessDate" }).HasDatabaseName("ix_sessions_store_date");
    }
}
