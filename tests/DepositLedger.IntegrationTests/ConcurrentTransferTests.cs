using DepositLedger.Application.Transactions.DTOs;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DepositLedger.IntegrationTests;

public class ConcurrentTransferTests
{
    [Fact]
    public async Task OppositeDirectionTransfers_ShouldPreserveCombinedBalance()
    {
        // Arrange
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        const decimal sourceOpeningBalance = 1000m;
        const decimal destinationOpeningBalance = 500m;

        var accountA = await database.CreateAccountAsync(
            sourceOpeningBalance,
            "ACCOUNT-A");

        var accountB = await database.CreateAccountAsync(
            destinationOpeningBalance,
            "ACCOUNT-B");

        var initialCombinedBalance =
            sourceOpeningBalance + destinationOpeningBalance;

        var startGate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        async Task<bool> ExecuteTransferAsync(
            Guid sourceId,
            Guid destinationId,
            decimal amount)
        {
            await startGate.Task;

            await using var context = database.CreateContext();

            var service = database.CreateTransactionService(context);

            var result = await service.TransferAsync(
            new TransferTransactionRequest
            {
                SourceAccountId = sourceId,
                DestinationAccountId = destinationId,
                Amount = amount,
                Description = "Concurrent transfer test"
            },
            CancellationToken.None);

            return result.IsSuccess;
        }

        var transferAToB = ExecuteTransferAsync(
            accountA.Id,
            accountB.Id,
            100m);

        var transferBToA = ExecuteTransferAsync(
            accountB.Id,
            accountA.Id,
            50m);

        startGate.SetResult();

        var results = await Task.WhenAll(
            transferAToB,
            transferBToA).WaitAsync(TimeSpan.FromSeconds(30));

        // Assert
        Assert.All(results, Assert.True);

        await using var verificationContext = database.CreateContext();

        var finalAccountA = await verificationContext.Accounts
            .AsNoTracking()
            .SingleAsync(account => account.Id == accountA.Id);

        var finalAccountB = await verificationContext.Accounts
            .AsNoTracking()
            .SingleAsync(account => account.Id == accountB.Id);

        var finalCombinedBalance =
            finalAccountA.Balance + finalAccountB.Balance;

        Assert.Equal(initialCombinedBalance, finalCombinedBalance);

        Assert.Equal(950m, finalAccountA.Balance);
        Assert.Equal(550m, finalAccountB.Balance);

        var transferRecords = await verificationContext.Transactions
            .AsNoTracking()
            .ToListAsync();

        Assert.Equal(4, transferRecords.Count);

        Assert.Equal(
            2,
            transferRecords.Select(transaction => transaction.TransferId)
                .Distinct()
                .Count());
    }
}