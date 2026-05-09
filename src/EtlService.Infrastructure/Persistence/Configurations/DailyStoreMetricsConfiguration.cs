namespace EtlService.Infrastructure.Persistence.Configurations;

using EtlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class DailyStoreMetricsConfiguration : IEntityTypeConfiguration<DailyStoreMetrics>
{
    public void Configure(EntityTypeBuilder<DailyStoreMetrics> builder)
    {
        builder.ToTable("daily_store_metrics");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id").UseIdentityColumn();
        builder.Property(m => m.StoreId).HasColumnName("store_id").HasMaxLength(50).IsRequired();
        builder.Property(m => m.BusinessDate).HasColumnName("business_date").HasColumnType("date");
        builder.Property(m => m.TotalSessions).HasColumnName("total_sessions");
        builder.Property(m => m.UniqueSessions).HasColumnName("unique_sessions");
        builder.Property(m => m.UniqueUsers).HasColumnName("unique_users");
        builder.Property(m => m.AverageSessionDurationSeconds).HasColumnName("avg_session_duration_seconds");
        builder.Property(m => m.TotalCheckouts).HasColumnName("total_checkouts");
        builder.Property(m => m.TotalPurchases).HasColumnName("total_purchases");
        builder.Property(m => m.TotalErrors).HasColumnName("total_errors");
        builder.Property(m => m.ConversionRate).HasColumnName("conversion_rate");
        builder.Property(m => m.ErrorRate).HasColumnName("error_rate");
        builder.Property(m => m.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(m => m.ModifiedAtUtc).HasColumnName("modified_at_utc");
        builder.HasIndex(new[] { "StoreId", "BusinessDate" }).IsUnique().HasDatabaseName("ix_metrics_store_date_unique");
    }
}
