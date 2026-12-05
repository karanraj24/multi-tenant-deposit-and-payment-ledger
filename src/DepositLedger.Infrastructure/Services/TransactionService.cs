using DepositLedger.Application.Common.Interfaces;
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Application.Transactions.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Domain.Enums;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using DepositLedger.Application.Common.Exceptions;
using Microsoft.Extensions.Logging;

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
    public async Task<LedgerTransaction?> CreateTransactionAsync(
        CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId;
        var userId = _currentUser.UserId;

        if (!userId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "Authenticated user could not be identified.");
        }

        if (!tenantId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "Authenticated tenant could not be identified.");
        }

        if (request.Amount <= 0)
        {
            throw new ArgumentException(
                "Transaction amount must be greater than zero.");
        }

        if (request.Type is not (TransactionType.Deposit or TransactionType.Payment))
        {
            throw new ArgumentException(
                "Only Deposit and Payment are supported by this endpoint. Use the transfer endpoint for transfers.");
        }
        
        var account = await _dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == request.AccountId,
                cancellationToken);
                
        if (account is null)
        {
            return null;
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
                    throw new InvalidOperationException(
                        "Insufficient account balance.");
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
        }
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogWarning(
                exception,
                "Concurrency conflict while processing transaction for account {AccountId} in tenant {TenantId}.",
                account.Id,
                tenantId.Value);

            throw new ConcurrencyConflictException(
                "The account balance was modified by another transaction. Please refresh and try again.");
        }

        return transaction;
    }

    public async Task<bool> TransferAsync(
    TransferTransactionRequest request,
    CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId
            ?? throw new UnauthorizedAccessException("Tenant not found.");

        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("User not found.");

        if (request.SourceAccountId == Guid.Empty ||
            request.DestinationAccountId == Guid.Empty)
        {
            throw new ArgumentException("Both account IDs are required.");
        }

        if (request.SourceAccountId == request.DestinationAccountId)
        {
            throw new ArgumentException(
                "Source and destination accounts must be different.");
        }

        if (request.Amount <= 0)
        {
            throw new ArgumentException("Transfer amount must be greater than zero.");
        }

        await using var dbTransaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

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
            return false;
        }

        if (sourceAccount.Balance < request.Amount)
        {
            throw new InvalidOperationException(
                "Insufficient account balance.");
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
            TenantId = tenantId,
            AccountId = sourceAccount.Id,
            TransferId = transferId,
            CreatedByUserId = userId,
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
            TenantId = tenantId,
            AccountId = destinationAccount.Id,
            TransferId = transferId,
            CreatedByUserId = userId,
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
                tenantId,
                userId);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogWarning(
                exception,
                "Concurrency conflict during transfer from account {SourceAccountId} to account {DestinationAccountId} in tenant {TenantId}.",
                request.SourceAccountId,
                request.DestinationAccountId,
                tenantId);
            throw new ConcurrencyConflictException(
                "One of the accounts was modified by another transaction. Refresh and try again.");
        }

        return true;
    }
}