namespace EtlService.Infrastructure.Persistence.Configurations;

using EtlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class SessionErrorConfiguration : IEntityTypeConfiguration<SessionError>
{
    public void Configure(EntityTypeBuilder<SessionError> builder)
    {
        builder.ToTable("session_errors");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id").UseIdentityColumn();
        builder.Property(e => e.SessionId).HasColumnName("session_id").HasMaxLength(64).IsRequired();
        builder.Property(e => e.StoreId).HasColumnName("store_id").HasMaxLength(50).IsRequired();
        builder.Property(e => e.ErrorType).HasColumnName("error_type").HasMaxLength(100).IsRequired();
        builder.Property(e => e.ErrorMessage).HasColumnName("error_message").HasMaxLength(2000);
        builder.Property(e => e.SourceEventId).HasColumnName("source_event_id").HasMaxLength(100).IsRequired();
        builder.Property(e => e.EventTimestampUtc).HasColumnName("event_timestamp_utc");
        builder.Property(e => e.BusinessDate).HasColumnName("business_date").HasColumnType("date");
        builder.Property(e => e.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.HasIndex(e => e.StoreId).HasDatabaseName("ix_errors_store_id");
        builder.HasIndex(e => e.SessionId).HasDatabaseName("ix_errors_session_id");
        builder.HasIndex(e => e.BusinessDate).HasDatabaseName("ix_errors_business_date");
    }
}
