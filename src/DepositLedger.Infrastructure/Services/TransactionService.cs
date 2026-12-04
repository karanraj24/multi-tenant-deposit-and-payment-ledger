using DepositLedger.Application.Common.Interfaces;
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Application.Transactions.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Domain.Enums;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using DepositLedger.Application.Common.Exceptions;

namespace DepositLedger.Infrastructure.Services;

public class TransactionService : ITransactionService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;

    public TransactionService(
        AppDbContext dbContext,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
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

        if (!Enum.IsDefined(typeof(TransactionType), request.Type))
        {
            throw new ArgumentException("Invalid transaction type.");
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
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException(
                "The account balance was modified by another transaction. Please refresh and try again.");
        }

        return transaction;
    }
}