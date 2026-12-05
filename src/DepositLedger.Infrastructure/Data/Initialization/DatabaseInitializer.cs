
using Microsoft.EntityFrameworkCore;

namespace DepositLedger.Infrastructure.Data.Initialization;

public static class DatabaseInitializer
{
    private static readonly SemaphoreSlim InitializationLock = new(1, 1);

    public static async Task InitializeAsync(AppDbContext context)
    {
        await InitializationLock.WaitAsync();

        try
        {
            await context.Database.EnsureCreatedAsync();
            await DatabaseSeeder.SeedAsync(context);
        }
        finally
        {
            InitializationLock.Release();
        }
    }
}
