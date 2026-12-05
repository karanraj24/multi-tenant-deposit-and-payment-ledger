using DepositLedger.Application.Accounts.DTOs;
using DepositLedger.Domain.Entities;

namespace DepositLedger.Application.Accounts.Interfaces;

public interface IAccountService
{
    Task<List<Account>> GetAccountsAsync(
        CancellationToken cancellationToken);

    Task<Account?> GetAccountByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken);
    Task<Account?> CreateAccountAsync(
        CreateAccountRequest request,
        CancellationToken cancellationToken);

    Task<Account?> UpdateAccountAsync(
        Guid accountId,
        UpdateAccountRequest request,
        CancellationToken cancellationToken);

    Task<List<Account>> SearchAccountsAsync(
        string name,
        CancellationToken cancellationToken);
}