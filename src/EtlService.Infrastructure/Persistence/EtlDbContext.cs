namespace EtlService.Infrastructure.Persistence;

using EtlService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public class EtlDbContext : DbContext
{
    public EtlDbContext(DbContextOptions<EtlDbContext> options) : base(options) { }

    public DbSet<Store> Stores => Set<Store>();
    public DbSet<CustomerSession> Sessions => Set<CustomerSession>();
    public DbSet<SessionError> SessionErrors => Set<SessionError>();
    public DbSet<DailyStoreMetrics> DailyStoreMetrics => Set<DailyStoreMetrics>();
    public DbSet<ProcessingAuditLog> ProcessingAuditLogs => Set<ProcessingAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EtlDbContext).Assembly);
    }
}
