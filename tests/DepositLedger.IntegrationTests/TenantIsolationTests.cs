using DepositLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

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
}