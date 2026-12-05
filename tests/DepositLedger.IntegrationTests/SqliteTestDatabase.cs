using DepositLedger.Domain.Entities;
using DepositLedger.Infrastructure.Data;
using DepositLedger.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DepositLedger.IntegrationTests;

public sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly SqliteConnection _keepAliveConnection;

    public Guid TenantId { get; } = Guid.NewGuid();
    public Guid UserId { get; } = Guid.NewGuid();

    public SqliteTestDatabase()
    {
        _connectionString =
            $"Data Source=DepositLedgerTests_{Guid.NewGuid()};Mode=Memory;Cache=Shared";

        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
    }

    public async Task InitializeAsync()
    {
        await using var dbContext = CreateContext();

        await dbContext.Database.EnsureCreatedAsync();

        var tenant = new Tenant
        {
            Id = TenantId,
            Name = "Integration Test Tenant"
        };

        var user = new User
        {
            Id = UserId,
            TenantId = TenantId,
            Email = "integration-test@example.com",
            PasswordHash = "test-hash",
            IsActive = true
        };

        dbContext.Tenants.Add(tenant);
        dbContext.Users.Add(user);

        await dbContext.SaveChangesAsync();
    }

    public AppDbContext CreateContext(
    params Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[] interceptors)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connectionString);

        if (interceptors.Length > 0)
        {
            optionsBuilder.AddInterceptors(interceptors);
        }

        return new AppDbContext(
            optionsBuilder.Options,
            new TestCurrentTenant { TenantId = TenantId });
    }

    public TransactionService CreateTransactionService(
        AppDbContext dbContext)
    {
        return new TransactionService(
            dbContext,
            new TestCurrentTenant { TenantId = TenantId },
            new TestCurrentUser { UserId = UserId },
            Microsoft.Extensions.Logging.Abstractions.NullLogger<TransactionService>.Instance);
    }

    public async Task<Account> CreateAccountAsync(
        decimal openingBalance,
        string accountNumber = "TEST-001")
    {
        await using var dbContext = CreateContext();

        var account = new Account
        {
            TenantId = TenantId,
            AccountNumber = accountNumber,
            AccountHolderName = "Integration Test Account",
            Balance = openingBalance
        };

        dbContext.Accounts.Add(account);
        await dbContext.SaveChangesAsync();

        return account;
    }

    public async ValueTask DisposeAsync()
    {
        await _keepAliveConnection.DisposeAsync();
    }

    public AppDbContext CreateContextForTenant(
    Guid? tenantId,
    params Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[] interceptors)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connectionString);

        if (interceptors.Length > 0)
        {
            optionsBuilder.AddInterceptors(interceptors);
        }

        return new AppDbContext(
            optionsBuilder.Options,
            new TestCurrentTenant { TenantId = tenantId });
    }
}