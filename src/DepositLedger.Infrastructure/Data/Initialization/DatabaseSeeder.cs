using DepositLedger.Domain.Entities;
using DepositLedger.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using DepositLedger.Infrastructure.Authentication;

namespace DepositLedger.Infrastructure.Data.Initialization;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Tenants.AnyAsync())
            return;

        var passwordHasher = new PasswordHasher();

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

        User CreateUser(Guid tenantId, string email, string password, UserRole role)
        {
            return new User
            {
                TenantId = tenantId,
                Email = email,
                PasswordHash = passwordHasher.HashPassword(password),
                Role = role
            };
        }

        var users = new[]
        {
            // Acme users
            CreateUser(acmeId, "admin@acme.test", "AcmeAdmin!123", UserRole.Admin),
            CreateUser(acmeId, "cashier1@acme.test", "AcmeCashier1!123", UserRole.Cashier),
            CreateUser(acmeId, "cashier2@acme.test", "AcmeCashier2!123", UserRole.Cashier),
            CreateUser(acmeId, "cashier3@acme.test", "AcmeCashier3!123", UserRole.Cashier),

            // Globex users
            CreateUser(globexId, "admin@globex.test", "GlobexAdmin!123", UserRole.Admin),
            CreateUser(globexId, "cashier1@globex.test", "GlobexCashier1!123", UserRole.Cashier),
            CreateUser(globexId, "cashier2@globex.test", "GlobexCashier2!123", UserRole.Cashier),
            CreateUser(globexId, "cashier3@globex.test", "GlobexCashier3!123", UserRole.Cashier)
        };

        var accounts = new[]
        {
            // Acme accounts
            new Account { TenantId = acmeId, AccountNumber = "ACM-1001", AccountHolderName = "John Smith", Balance = 5000m },
            new Account { TenantId = acmeId, AccountNumber = "ACM-1002", AccountHolderName = "Sarah Johnson", Balance = 3000m },
            new Account { TenantId = acmeId, AccountNumber = "ACM-1003", AccountHolderName = "Michael Davis", Balance = 1250m },
            new Account { TenantId = acmeId, AccountNumber = "ACM-1004", AccountHolderName = "Emily Wilson", Balance = 0m },
            new Account { TenantId = acmeId, AccountNumber = "ACM-1005", AccountHolderName = "James Anderson", Balance = 8500m },
            new Account { TenantId = acmeId, AccountNumber = "ACM-1006", AccountHolderName = "Olivia Thomas", Balance = 450m },
            new Account { TenantId = acmeId, AccountNumber = "ACM-1007", AccountHolderName = "William Taylor", Balance = 12000m },
            new Account { TenantId = acmeId, AccountNumber = "ACM-1008", AccountHolderName = "Sophia Martinez", Balance = 2750m },

            // Globex accounts
            new Account { TenantId = globexId, AccountNumber = "GLX-2001", AccountHolderName = "David Brown", Balance = 7000m },
            new Account { TenantId = globexId, AccountNumber = "GLX-2002", AccountHolderName = "Emma Wilson", Balance = 2500m },
            new Account { TenantId = globexId, AccountNumber = "GLX-2003", AccountHolderName = "Daniel White", Balance = 1500m },
            new Account { TenantId = globexId, AccountNumber = "GLX-2004", AccountHolderName = "Ava Martin", Balance = 0m },
            new Account { TenantId = globexId, AccountNumber = "GLX-2005", AccountHolderName = "Benjamin Lee", Balance = 9500m },
            new Account { TenantId = globexId, AccountNumber = "GLX-2006", AccountHolderName = "Mia Clark", Balance = 800m },
            new Account { TenantId = globexId, AccountNumber = "GLX-2007", AccountHolderName = "Ethan Lewis", Balance = 15000m },
            new Account { TenantId = globexId, AccountNumber = "GLX-2008", AccountHolderName = "Isabella Walker", Balance = 3200m }
        };

        context.Tenants.AddRange(tenants);
        context.Users.AddRange(users);
        context.Accounts.AddRange(accounts);

        await context.SaveChangesAsync();
    }
}
