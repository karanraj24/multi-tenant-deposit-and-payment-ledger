using DepositLedger.Application.Common.Interfaces;
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Application.Transactions.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Domain.Enums;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using DepositLedger.Application.Common.Exceptions;
using Microsoft.Extensions.Logging;
using DepositLedger.Application.Common.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DepositLedger.Infrastructure.Services;

public class TransactionService : ITransactionService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(
        AppDbContext dbContext,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ILogger<TransactionService> logger)
    {
        _dbContext = dbContext;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<PagedResult<LedgerTransaction>> GetAccountTransactionsAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Transactions
            .AsNoTracking()
            .Where(transaction => transaction.AccountId == accountId);

        var totalCount = await query.CountAsync(cancellationToken);

        var transactions = await query
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ThenByDescending(transaction => transaction.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<LedgerTransaction>
        {
            Items = transactions,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    
    public Task<Result<LedgerTransaction>> CreateTransactionAsync(
        CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        // Preserve existing callers that do not use the API idempotency feature.
        return CreateTransactionAsync(
            request,
            idempotencyKey: null,
            cancellationToken);
    }

    public async Task<Result<LedgerTransaction>> CreateTransactionAsync(
        CreateTransactionRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId;
        var userId = _currentUser.UserId;

        if (!userId.HasValue || !tenantId.HasValue)
        {
            return Result<LedgerTransaction>.Failure(
                "Authenticated user or tenant could not be identified.",
                "UNAUTHENTICATED");
        }

        if (idempotencyKey is not null)
        {
            idempotencyKey = idempotencyKey.Trim();

            if (idempotencyKey.Length == 0 || idempotencyKey.Length > 128)
            {
                return Result<LedgerTransaction>.Failure(
                    "Idempotency-Key must contain between 1 and 128 characters.",
                    "INVALID_IDEMPOTENCY_KEY");
            }
        }

        if (request.Amount <= 0)
        {
            return Result<LedgerTransaction>.Failure(
                "Transaction amount must be greater than zero.",
                "INVALID_AMOUNT");
        }

        if (request.Type is not (
            TransactionType.Deposit or TransactionType.Payment))
        {
            return Result<LedgerTransaction>.Failure(
                "Only Deposit and Payment are supported. Use the transfer endpoint for transfers.",
                "INVALID_TRANSACTION_TYPE");
        }

        var requestHash = idempotencyKey is null
            ? null
            : CreateRequestHash(request);

        if (idempotencyKey is not null)
        {
            var existingRecord = await _dbContext.IdempotencyRecords
                .AsNoTracking()
                .Include(record => record.Transaction)
                .FirstOrDefaultAsync(
                    record => record.Key == idempotencyKey,
                    cancellationToken);

            if (existingRecord is not null &&
                existingRecord.ExpiresAt > DateTime.UtcNow)
            {
                if (existingRecord.RequestHash != requestHash)
                {
                    return Result<LedgerTransaction>.Failure(
                        "This idempotency key has already been used with a different request.",
                        "IDEMPOTENCY_KEY_REUSED");
                }

                return Result<LedgerTransaction>.Success(
                    existingRecord.Transaction);
            }

            if (existingRecord is not null)
            {
                await _dbContext.IdempotencyRecords
                    .Where(record => record.Id == existingRecord.Id)
                    .ExecuteDeleteAsync(cancellationToken);
            }
        }

        var account = await _dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == request.AccountId,
                cancellationToken);

        if (account is null)
        {
            return Result<LedgerTransaction>.Failure(
                "Account not found.",
                "ACCOUNT_NOT_FOUND");
        }

        var balanceBefore = account.Balance;

        switch (request.Type)
        {
            case TransactionType.Deposit:
                account.Balance += request.Amount;
                break;

            case TransactionType.Payment:
                if (account.Balance < request.Amount)
                {
                    return Result<LedgerTransaction>.Failure(
                        "Insufficient account balance.",
                        "INSUFFICIENT_BALANCE");
                }

                account.Balance -= request.Amount;
                break;
        }

        account.Version = Guid.NewGuid();

        var transaction = new LedgerTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId.Value,
            CreatedByUserId = userId.Value,
            AccountId = account.Id,
            AccountHolderName = account.AccountHolderName,
            Type = request.Type,
            Amount = request.Amount,
            BalanceBefore = balanceBefore,
            BalanceAfter = account.Balance,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Transactions.Add(transaction);

        if (idempotencyKey is not null)
        {
            _dbContext.IdempotencyRecords.Add(new IdempotencyRecord
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId.Value,
                Key = idempotencyKey,
                RequestHash = requestHash!,
                TransactionId = transaction.Id,
                Transaction = transaction,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            });
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Transaction {TransactionId} of type {TransactionType} completed for account {AccountId} in tenant {TenantId} by user {UserId}.",
                transaction.Id,
                transaction.Type,
                account.Id,
                tenantId.Value,
                userId.Value);

            return Result<LedgerTransaction>.Success(transaction);
        }
        
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogWarning(
                exception,
                "Concurrency conflict while processing transaction for account {AccountId} in tenant {TenantId}.",
                account.Id,
                tenantId.Value);

            // A concurrent request using the same idempotency key
            // may already have completed successfully.
            if (idempotencyKey is not null)
            {
                _dbContext.ChangeTracker.Clear();

                var existingRecord = await _dbContext.IdempotencyRecords
                    .AsNoTracking()
                    .Include(record => record.Transaction)
                    .FirstOrDefaultAsync(
                        record => record.Key == idempotencyKey,
                        cancellationToken);

                if (existingRecord is not null &&
                    existingRecord.ExpiresAt > DateTime.UtcNow)
                {
                    if (existingRecord.RequestHash != requestHash)
                    {
                        return Result<LedgerTransaction>.Failure(
                            "This idempotency key has already been used with a different request.",
                            "IDEMPOTENCY_KEY_REUSED");
                    }

                    return Result<LedgerTransaction>.Success(
                        existingRecord.Transaction);
                }
            }

            return Result<LedgerTransaction>.Failure(
                "The account balance was modified by another transaction. Please refresh and try again.",
                "CONCURRENCY_CONFLICT");
        }

        catch (DbUpdateException) when (idempotencyKey is not null)
        {
            // A concurrent request may have inserted the same unique key.
            // Reload after clearing entities left in the failed change tracker.
            _dbContext.ChangeTracker.Clear();

            var existingRecord = await _dbContext.IdempotencyRecords
                .AsNoTracking()
                .Include(record => record.Transaction)
                .FirstOrDefaultAsync(
                    record => record.Key == idempotencyKey,
                    cancellationToken);

            if (existingRecord is null ||
                existingRecord.ExpiresAt <= DateTime.UtcNow)
            {
                throw;
            }

            if (existingRecord.RequestHash != requestHash)
            {
                return Result<LedgerTransaction>.Failure(
                    "This idempotency key has already been used with a different request.",
                    "IDEMPOTENCY_KEY_REUSED");
            }

            return Result<LedgerTransaction>.Success(
                existingRecord.Transaction);
        }
    }

    private static string CreateRequestHash(
        CreateTransactionRequest request)
    {
        var canonicalRequest = JsonSerializer.Serialize(new
        {
            request.AccountId,
            Type = (int)request.Type,
            request.Amount,
            request.Description
        });

        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(canonicalRequest));

        return Convert.ToHexString(hash);
    }


    public async Task<Result> TransferAsync(
    TransferTransactionRequest request,
    CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId;
        var userId = _currentUser.UserId;

        if (!tenantId.HasValue || !userId.HasValue)
        {
            return Result.Failure(
                "Authenticated user or tenant could not be identified.",
                "UNAUTHENTICATED");
        }

        if (request.SourceAccountId == Guid.Empty ||
            request.DestinationAccountId == Guid.Empty)
        {
            return Result.Failure(
                "Both account IDs are required.",
                "INVALID_ACCOUNT_IDS");
        }

        if (request.SourceAccountId == request.DestinationAccountId)
        {
            return Result.Failure(
                "Source and destination accounts must be different.",
                "SAME_ACCOUNT");
        }

        if (request.Amount <= 0)
        {
            return Result.Failure(
                "Transfer amount must be greater than zero.",
                "INVALID_AMOUNT");
        }

        await using var dbTransaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var sourceAccount = await _dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == request.SourceAccountId,
                cancellationToken);

        var destinationAccount = await _dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == request.DestinationAccountId,
                cancellationToken);

        if (sourceAccount is null || destinationAccount is null)
        {
            return Result.Failure(
                "Source or destination account was not found.",
                "ACCOUNT_NOT_FOUND");
        }

        if (sourceAccount.Balance < request.Amount)
        {
            return Result.Failure(
                "Insufficient account balance.",
                "INSUFFICIENT_BALANCE");
        }

        var sourceBalanceBefore = sourceAccount.Balance;
        var destinationBalanceBefore = destinationAccount.Balance;

        sourceAccount.Balance -= request.Amount;
        destinationAccount.Balance += request.Amount;

        sourceAccount.Version = Guid.NewGuid();
        destinationAccount.Version = Guid.NewGuid();

        var transferId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;

        var transferOut = new LedgerTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId.Value,
            AccountId = sourceAccount.Id,
            TransferId = transferId,
            CreatedByUserId = userId.Value,
            AccountHolderName = sourceAccount.AccountHolderName,
            Type = TransactionType.TransferOut,
            Amount = request.Amount,
            BalanceBefore = sourceBalanceBefore,
            BalanceAfter = sourceAccount.Balance,
            Description = request.Description,
            CreatedAt = createdAt
        };

        var transferIn = new LedgerTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId.Value,
            AccountId = destinationAccount.Id,
            TransferId = transferId,
            CreatedByUserId = userId.Value,
            AccountHolderName = destinationAccount.AccountHolderName,
            Type = TransactionType.TransferIn,
            Amount = request.Amount,
            BalanceBefore = destinationBalanceBefore,
            BalanceAfter = destinationAccount.Balance,
            Description = request.Description,
            CreatedAt = createdAt
        };

        _dbContext.Transactions.AddRange(transferOut, transferIn);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Transfer {TransferId} completed from account {SourceAccountId} to account {DestinationAccountId} in tenant {TenantId} by user {UserId}.",
                transferId,
                sourceAccount.Id,
                destinationAccount.Id,
                tenantId.Value,
                userId.Value);

            return Result.Success();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogWarning(
                exception,
                "Concurrency conflict during transfer from account {SourceAccountId} to account {DestinationAccountId} in tenant {TenantId}.",
                request.SourceAccountId,
                request.DestinationAccountId,
                tenantId.Value);

            return Result.Failure(
                "One of the accounts was modified by another transaction. Refresh and try again.",
                "CONCURRENCY_CONFLICT");
        }
    }
}