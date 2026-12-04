using DepositLedger.Application.Common.Exceptions;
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

        // Act
        var requests = Enumerable.Range(0, requestCount)
            .Select(async _ =>
            {
                await using var context = database.CreateContext(interceptor);

                var service = database.CreateTransactionService(context);

                try
                {
                    var transaction = await service.CreateTransactionAsync(
                        new CreateTransactionRequest
                        {
                            AccountId = account.Id,
                            Type = TransactionType.Payment,
                            Amount = paymentAmount,
                            Description = "Concurrent payment test"
                        },
                        CancellationToken.None);

                    if (transaction is null)
                    {
                        Interlocked.Increment(ref rejectedPayments);
                        return;
                    }

                    Interlocked.Increment(ref successfulPayments);
                }
                catch (ConcurrencyConflictException)
                {
                    Interlocked.Increment(ref concurrencyConflicts);
                    Interlocked.Increment(ref rejectedPayments);
                }
                catch (InvalidOperationException)
                {
                    Interlocked.Increment(ref rejectedPayments);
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
            "At least one genuine concurrency conflict should occur.");

        Assert.True(finalAccount.Balance >= 0);

        Assert.Equal(
            openingBalance - (successfulPayments * paymentAmount),
            finalAccount.Balance);
    }
}