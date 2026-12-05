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

    public async Task<List<LedgerTransaction>> GetTransactionsAsync(
        Guid? accountId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Transactions
            .AsNoTracking()
            .AsQueryable();

        if (accountId.HasValue)
        {
            query = query.Where(
                transaction => transaction.AccountId == accountId.Value);
        }

        return await query
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ToListAsync(cancellationToken);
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

    public async Task<Result<LedgerTransaction>> CreateTransactionAsync(
    CreateTransactionRequest request,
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

            return Result<LedgerTransaction>.Failure(
                "The account balance was modified by another transaction. Please refresh and try again.",
                "CONCURRENCY_CONFLICT");
        }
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