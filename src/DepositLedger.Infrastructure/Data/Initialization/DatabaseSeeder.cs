using DepositLedger.Domain.Entities;
using DepositLedger.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using DepositLedger.Infrastructure.Authentication;

namespace DepositLedger.Infrastructure.Data.Initialization;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        var passwordHasher = new PasswordHasher();
        if (await context.Tenants.AnyAsync())
            return;

        var acmeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var globexId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var tenants = new[]
        {
            new Tenant
            {
                Id = acmeId,
                Name = "Acme",
                IsActive = true
            },
            new Tenant
            {
                Id = globexId,
                Name = "Globex",
                IsActive = true
            }
        };

        var users = new[]
        {
            new User
            {
                TenantId = acmeId,
                Email = "admin@acme.test",
                PasswordHash = passwordHasher.HashPassword("AcmeAdmin!123"),
                Role = UserRole.Admin
            },
            new User
            {
                TenantId = acmeId,
                Email = "cashier@acme.test",
                PasswordHash = passwordHasher.HashPassword("AcmeCashier!123"),
                Role = UserRole.Cashier
            },
            new User
            {
                TenantId = globexId,
                Email = "admin@globex.test",
                PasswordHash = passwordHasher.HashPassword("GlobexAdmin!123"),
                Role = UserRole.Admin
            },
            new User
            {
                TenantId = globexId,
                Email = "cashier@globex.test",
                PasswordHash = passwordHasher.HashPassword("GlobexCashier!123"),
                Role = UserRole.Cashier
            }
        };

        var accounts = new[]
        {
            new Account
            {
                TenantId = acmeId,
                AccountNumber = "ACM-1001",
                AccountHolderName = "John Smith",
                Balance = 5000m
            },
            new Account
            {
                TenantId = acmeId,
                AccountNumber = "ACM-1002",
                AccountHolderName = "Sarah Johnson",
                Balance = 3000m
            },
            new Account
            {
                TenantId = globexId,
                AccountNumber = "GLX-2001",
                AccountHolderName = "David Brown",
                Balance = 7000m
            },
            new Account
            {
                TenantId = globexId,
                AccountNumber = "GLX-2002",
                AccountHolderName = "Emma Wilson",
                Balance = 2500m
            }
        };

        context.Tenants.AddRange(tenants);
        context.Users.AddRange(users);
        context.Accounts.AddRange(accounts);

        await context.SaveChangesAsync();
    }
}
