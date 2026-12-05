
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DepositLedger.IntegrationTests;

public class ConcurrentPaymentTests
{
    [Fact]
    public async Task FiftyConcurrentPayments_ShouldPreserveBalanceAndDetectConflicts()
    {
        // Arrange
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        const int requestCount = 50;
        const decimal openingBalance = 1000m;
        const decimal paymentAmount = 10m;

        var account = await database.CreateAccountAsync(openingBalance);
        var interceptor = new ConcurrencyTestInterceptor();

        var successfulPayments = 0;
        var rejectedPayments = 0;
        var concurrencyConflicts = 0;

        var failureCodes =
            new System.Collections.Concurrent.ConcurrentBag<string>();

        // Act
        var requests = Enumerable.Range(0, requestCount)
            .Select(async _ =>
            {
                await using var context = database.CreateContext(interceptor);

                var service = database.CreateTransactionService(context);

                var result = await service.CreateTransactionAsync(
                    new CreateTransactionRequest
                    {
                        AccountId = account.Id,
                        Type = TransactionType.Payment,
                        Amount = paymentAmount,
                        Description = "Concurrent payment test"
                    },
                    CancellationToken.None);

                if (result.IsSuccess)
                {
                    Interlocked.Increment(ref successfulPayments);
                }
                else
                {
                    Interlocked.Increment(ref rejectedPayments);

                    failureCodes.Add(
                        result.ErrorCode ?? "NO_ERROR_CODE");

                    if (result.ErrorCode == "CONCURRENCY_CONFLICT")
                    {
                        Interlocked.Increment(ref concurrencyConflicts);
                    }
                }
            });

        await Task.WhenAll(requests).WaitAsync(
            TimeSpan.FromSeconds(30));

        // Assert
        await using var verificationContext = database.CreateContext();

        var finalAccount = await verificationContext.Accounts
            .AsNoTracking()
            .SingleAsync(a => a.Id == account.Id);

        Assert.Equal(
            requestCount,
            successfulPayments + rejectedPayments);

        Assert.True(
            concurrencyConflicts > 0,
            $"Expected at least one genuine concurrency conflict. " +
            $"Successful: {successfulPayments}, " +
            $"Rejected: {rejectedPayments}, " +
            $"Conflicts: {concurrencyConflicts}, " +
            $"Failure codes: {string.Join(", ", failureCodes)}");

        Assert.True(
            finalAccount.Balance >= 0,
            $"Account balance became negative: {finalAccount.Balance}");

        Assert.Equal(
            openingBalance - (successfulPayments * paymentAmount),
            finalAccount.Balance);
    }
}
