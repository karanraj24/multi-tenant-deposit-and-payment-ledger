
using DepositLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DepositLedger.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Account> Accounts => Set<Account>();
}
