using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DepositLedger.IntegrationTests;

public sealed class ConcurrencyTestInterceptor : SaveChangesInterceptor
{
    private readonly TaskCompletionSource _secondRequestArrived =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _firstRequestFinished =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _requestCount;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var requestNumber = Interlocked.Increment(ref _requestCount);

        if (requestNumber == 1)
        {
            await _secondRequestArrived.Task.WaitAsync(cancellationToken);
        }
        else if (requestNumber == 2)
        {
            _secondRequestArrived.TrySetResult();

            await _firstRequestFinished.Task.WaitAsync(cancellationToken);
        }
        else
        {
            await _firstRequestFinished.Task.WaitAsync(cancellationToken);
        }

        return result;
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        _firstRequestFinished.TrySetResult();

        return ValueTask.FromResult(result);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _firstRequestFinished.TrySetResult();

        return Task.CompletedTask;
    }
}