
using Microsoft.EntityFrameworkCore;

namespace DepositLedger.Infrastructure.Data.Initialization;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        await DatabaseSeeder.SeedAsync(context);
    }
}
