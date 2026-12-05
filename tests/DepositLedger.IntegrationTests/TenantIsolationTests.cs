using DepositLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Domain.Enums;
using DepositLedger.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace DepositLedger.IntegrationTests;

public class TenantIsolationTests
{
    [Fact]
    public async Task Accounts_ShouldOnlyReturnAccountsBelongingToCurrentTenant()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        var tenantBId = Guid.NewGuid();

        // Seed Tenant B and its account.
        await using (var seedContext = database.CreateContext())
        {
            seedContext.Tenants.Add(new Tenant
            {
                Id = tenantBId,
                Name = "Tenant B"
            });

            seedContext.Accounts.Add(new Account
            {
                TenantId = tenantBId,
                AccountNumber = "TENANT-B-001",
                AccountHolderName = "Tenant B Account",
                Balance = 500m
            });

            await seedContext.SaveChangesAsync();
        }

        // Seed Tenant A's account.
        var accountA = await database.CreateAccountAsync(
            1000m,
            "TENANT-A-001");

        // Tenant A should only see its own account.
        await using var tenantAContext =
            database.CreateContextForTenant(database.TenantId);

        var tenantAAccounts = await tenantAContext.Accounts
            .AsNoTracking()
            .ToListAsync();

        Assert.Single(tenantAAccounts);
        Assert.Equal(accountA.Id, tenantAAccounts[0].Id);

        // Tenant B should only see its own account.
        await using var tenantBContext =
            database.CreateContextForTenant(tenantBId);

        var tenantBAccounts = await tenantBContext.Accounts
            .AsNoTracking()
            .ToListAsync();

        Assert.Single(tenantBAccounts);
        Assert.Equal("TENANT-B-001", tenantBAccounts[0].AccountNumber);
    }

    [Fact]
    public async Task Accounts_ShouldReturnNoRecords_WhenTenantIsMissing()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        await database.CreateAccountAsync(1000m);

        await using var context =
            database.CreateContextForTenant(null);

        var accounts = await context.Accounts
            .AsNoTracking()
            .ToListAsync();

        Assert.Empty(accounts);
    }

    [Fact]
    public async Task Transactions_ShouldOnlyReturnTransactionsBelongingToCurrentTenant()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        var tenantBId = Guid.NewGuid();
        var userBId = Guid.NewGuid();

        Account accountB;

        // Create Tenant B, its user, and its account.
        await using (var seedContext = database.CreateContext())
        {
            seedContext.Tenants.Add(new Tenant
            {
                Id = tenantBId,
                Name = "Tenant B"
            });

            seedContext.Users.Add(new User
            {
                Id = userBId,
                TenantId = tenantBId,
                Email = "tenant-b@example.com",
                PasswordHash = "test-hash",
                IsActive = true
            });

            accountB = new Account
            {
                TenantId = tenantBId,
                AccountNumber = "TENANT-B-001",
                AccountHolderName = "Tenant B Account",
                Balance = 500m
            };

            seedContext.Accounts.Add(accountB);

            await seedContext.SaveChangesAsync();
        }

        // Create a transaction under Tenant B.
        await using (var tenantBContext =
            database.CreateContextForTenant(tenantBId))
        {
            var tenantBService = new TransactionService(
                tenantBContext,
                new TestCurrentTenant { TenantId = tenantBId },
                new TestCurrentUser { UserId = userBId },
                NullLogger<TransactionService>.Instance);

            var result = await tenantBService.CreateTransactionAsync(
                new CreateTransactionRequest
                {
                    AccountId = accountB.Id,
                    Type = TransactionType.Payment,
                    Amount = 50m,
                    Description = "Tenant B payment"
                },
                CancellationToken.None);

            Assert.True(result.IsSuccess, result.Error);
        }

        // Tenant A must not see Tenant B's transaction.
        await using var tenantAContext =
            database.CreateContextForTenant(database.TenantId);

        var tenantAService = database.CreateTransactionService(tenantAContext);

       var pagedResult = await tenantAService.GetAccountTransactionsAsync(
            accountB.Id,
            page: 1,
            pageSize: 10,
            cancellationToken: CancellationToken.None);

        Assert.Equal(0, pagedResult.TotalCount);
        Assert.Empty(pagedResult.Items);
    }

    [Fact]
    public async Task Tenant_ShouldNotCreateTransactionAgainstAnotherTenantsAccount()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        var tenantBId = Guid.NewGuid();

        Account accountB;

        // Create Tenant B and its account.
        await using (var seedContext = database.CreateContext())
        {
            seedContext.Tenants.Add(new Tenant
            {
                Id = tenantBId,
                Name = "Tenant B"
            });

            accountB = new Account
            {
                TenantId = tenantBId,
                AccountNumber = "TENANT-B-001",
                AccountHolderName = "Tenant B Account",
                Balance = 500m
            };

            seedContext.Accounts.Add(accountB);

            await seedContext.SaveChangesAsync();
        }

        // Tenant A attempts to make a payment against Tenant B's account.
        await using var tenantAContext =
            database.CreateContextForTenant(database.TenantId);

        var tenantAService = database.CreateTransactionService(tenantAContext);

        var result = await tenantAService.CreateTransactionAsync(
            new CreateTransactionRequest
            {
                AccountId = accountB.Id,
                Type = TransactionType.Payment,
                Amount = 50m,
                Description = "Unauthorized cross-tenant payment"
            },
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("ACCOUNT_NOT_FOUND", result.ErrorCode);
    }
    [Fact]
    public async Task Transfer_ShouldReject_WhenDestinationAccountBelongsToAnotherTenant()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        var tenantBId = Guid.NewGuid();

        Account accountA;
        Account accountB;

        // Create Tenant B and both accounts.
        await using (var seedContext = database.CreateContext())
        {
            seedContext.Tenants.Add(new Tenant
            {
                Id = tenantBId,
                Name = "Tenant B"
            });

            accountB = new Account
            {
                TenantId = tenantBId,
                AccountNumber = "TENANT-B-001",
                AccountHolderName = "Tenant B Account",
                Balance = 500m
            };

            accountA = new Account
            {
                TenantId = database.TenantId,
                AccountNumber = "TENANT-A-001",
                AccountHolderName = "Tenant A Account",
                Balance = 1000m
            };

            seedContext.Accounts.AddRange(accountA, accountB);
            await seedContext.SaveChangesAsync();
        }

        // Tenant A attempts to transfer money to Tenant B.
        await using var tenantAContext =
            database.CreateContextForTenant(database.TenantId);

        var tenantAService = database.CreateTransactionService(tenantAContext);

        var result = await tenantAService.TransferAsync(
            new TransferTransactionRequest
            {
                SourceAccountId = accountA.Id,
                DestinationAccountId = accountB.Id,
                Amount = 100m,
                Description = "Cross-tenant transfer attempt"
            },
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("ACCOUNT_NOT_FOUND", result.ErrorCode);

        // Verify neither account balance changed.
        await using var verificationContext =
            database.CreateContextForTenant(database.TenantId);

        var updatedAccountA = await verificationContext.Accounts
            .AsNoTracking()
            .SingleAsync(a => a.Id == accountA.Id);

        Assert.Equal(1000m, updatedAccountA.Balance);

        await using var tenantBContext =
            database.CreateContextForTenant(tenantBId);

        var updatedAccountB = await tenantBContext.Accounts
            .AsNoTracking()
            .SingleAsync(a => a.Id == accountB.Id);

        Assert.Equal(500m, updatedAccountB.Balance);
    }
    [Fact]
    public async Task Transfer_ShouldReject_WhenSourceAccountBelongsToAnotherTenant()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        var tenantBId = Guid.NewGuid();

        Account accountA;
        Account accountB;

        await using (var seedContext = database.CreateContext())
        {
            seedContext.Tenants.Add(new Tenant
            {
                Id = tenantBId,
                Name = "Tenant B"
            });

            accountA = new Account
            {
                TenantId = database.TenantId,
                AccountNumber = "TENANT-A-001",
                AccountHolderName = "Tenant A Account",
                Balance = 1000m
            };

            accountB = new Account
            {
                TenantId = tenantBId,
                AccountNumber = "TENANT-B-001",
                AccountHolderName = "Tenant B Account",
                Balance = 500m
            };

            seedContext.Accounts.AddRange(accountA, accountB);
            await seedContext.SaveChangesAsync();
        }

        // Tenant B attempts to transfer from Tenant A to its own account.
        await using var tenantBContext =
            database.CreateContextForTenant(tenantBId);

        var tenantBService = new TransactionService(
            tenantBContext,
            new TestCurrentTenant { TenantId = tenantBId },
            new TestCurrentUser { UserId = Guid.NewGuid() },
            Microsoft.Extensions.Logging.Abstractions.NullLogger<TransactionService>.Instance);

        var result = await tenantBService.TransferAsync(
            new TransferTransactionRequest
            {
                SourceAccountId = accountA.Id,
                DestinationAccountId = accountB.Id,
                Amount = 100m,
                Description = "Unauthorized reverse transfer"
            },
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("ACCOUNT_NOT_FOUND", result.ErrorCode);

        // Verify both balances remain unchanged.
        await using var verificationContext =
            database.CreateContextForTenant(database.TenantId);

        var updatedAccountA = await verificationContext.Accounts
            .AsNoTracking()
            .SingleAsync(a => a.Id == accountA.Id);

        Assert.Equal(1000m, updatedAccountA.Balance);

        await using var tenantBVerificationContext =
            database.CreateContextForTenant(tenantBId);

        var updatedAccountB = await tenantBVerificationContext.Accounts
            .AsNoTracking()
            .SingleAsync(a => a.Id == accountB.Id);

        Assert.Equal(500m, updatedAccountB.Balance);
    }
}