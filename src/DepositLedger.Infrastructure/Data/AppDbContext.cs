
using DepositLedger.Application.Common.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace DepositLedger.Infrastructure.Data;

public class AppDbContext : DbContext
{
    private readonly ICurrentTenant _currentTenant;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ICurrentTenant currentTenant)
        : base(options)
    {
        _currentTenant = currentTenant;
    }

    public Guid? CurrentTenantId => _currentTenant.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<LedgerTransaction> Transactions => Set<LedgerTransaction>();
    public DbSet<IdempotencyRecord> IdempotencyRecords
    => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Account>()
            .HasQueryFilter(account =>
            CurrentTenantId.HasValue &&
            account.TenantId == CurrentTenantId);

        modelBuilder.Entity<LedgerTransaction>()
            .HasQueryFilter(transaction =>
            CurrentTenantId.HasValue &&
            transaction.TenantId == CurrentTenantId);
            
        modelBuilder.Entity<IdempotencyRecord>()
            .HasQueryFilter(record =>
                CurrentTenantId.HasValue &&
                record.TenantId == CurrentTenantId);
    }
}
