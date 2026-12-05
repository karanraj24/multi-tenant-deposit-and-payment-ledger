using DepositLedger.Application.Accounts.DTOs;
using DepositLedger.Application.Accounts.Interfaces;
using DepositLedger.Application.Common.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using DepositLedger.Application.Common.Exceptions;

namespace DepositLedger.Infrastructure.Services;

public class AccountService : IAccountService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentTenant _currentTenant;

    public AccountService(
        AppDbContext dbContext,
        ICurrentTenant currentTenant)
    {
        _dbContext = dbContext;
        _currentTenant = currentTenant;
    }

    public async Task<List<Account>> GetAccountsAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.Accounts
            .OrderBy(account => account.AccountNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task<Account?> GetAccountByIdAsync(
    Guid accountId,
    CancellationToken cancellationToken)
    {
        return await _dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == accountId,
                cancellationToken);
    }
    public async Task<Account?> CreateAccountAsync(
        CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId;

        if (!tenantId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "Authenticated tenant could not be identified.");
        }

        var accountExists = await _dbContext.Accounts
            .AnyAsync(
                account => account.AccountNumber == request.AccountNumber,
                cancellationToken);

        if (accountExists)
        {
            return null;
        }

        var account = new Account
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId.Value,
            AccountNumber = request.AccountNumber,
            AccountHolderName = request.AccountHolderName,
            Balance = 0,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Accounts.Add(account);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return account;
    }

    public async Task<Account?> UpdateAccountAsync(
    Guid accountId,
    UpdateAccountRequest request,
    CancellationToken cancellationToken)
    {
        var account = await _dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == accountId,
                cancellationToken);

        if (account is null)
        {
            return null;
        }
        account.Version = Guid.NewGuid();
        account.AccountHolderName = request.AccountHolderName;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException(
                "The account balance was modified by another transaction. Please refresh and try again.");
        }

        return account;
    }

    public async Task<List<Account>> SearchAccountsAsync(
    string name,
    CancellationToken cancellationToken)
    {
        var searchTerm = name.Trim().ToLower();

        return await _dbContext.Accounts
            .AsNoTracking()
            .Where(account =>
                account.AccountHolderName.ToLower().Contains(searchTerm))
            .OrderBy(account => account.AccountHolderName)
            .ToListAsync(cancellationToken);
    }
}