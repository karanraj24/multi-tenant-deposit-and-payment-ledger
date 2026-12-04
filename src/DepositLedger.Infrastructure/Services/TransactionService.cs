using DepositLedger.Application.Common.Interfaces;
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Application.Transactions.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Domain.Enums;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DepositLedger.Infrastructure.Services;

public class TransactionService : ITransactionService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentTenant _currentTenant;

    public TransactionService(
        AppDbContext dbContext,
        ICurrentTenant currentTenant)
    {
        _dbContext = dbContext;
        _currentTenant = currentTenant;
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

        var transaction = new LedgerTransaction
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId.Value,
            AccountId = account.Id,
            Type = request.Type,
            Amount = request.Amount,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Transactions.Add(transaction);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return transaction;
    }
}