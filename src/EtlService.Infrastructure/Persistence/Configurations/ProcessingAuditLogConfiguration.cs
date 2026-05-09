namespace EtlService.Infrastructure.Persistence.Configurations;

using EtlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProcessingAuditLogConfiguration : IEntityTypeConfiguration<ProcessingAuditLog>
{
    public void Configure(EntityTypeBuilder<ProcessingAuditLog> builder)
    {
        builder.ToTable("processing_audit_logs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).HasColumnName("id").UseIdentityColumn();
        builder.Property(l => l.StoreId).HasColumnName("store_id").HasMaxLength(50).IsRequired();
        builder.Property(l => l.BusinessDate).HasColumnName("business_date").HasColumnType("date");
        builder.Property(l => l.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
        builder.Property(l => l.EventsRead).HasColumnName("events_read");
        builder.Property(l => l.SessionsCreated).HasColumnName("sessions_created");
        builder.Property(l => l.ErrorsExtracted).HasColumnName("errors_extracted");
        builder.Property(l => l.ErrorMessage).HasColumnName("error_message").HasMaxLength(4000);
        builder.Property(l => l.StartedAtUtc).HasColumnName("started_at_utc");
        builder.Property(l => l.CompletedAtUtc).HasColumnName("completed_at_utc");
        builder.Property(l => l.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.HasIndex(new[] { "StoreId", "BusinessDate" }).HasDatabaseName("ix_audit_store_date");
    }
}
