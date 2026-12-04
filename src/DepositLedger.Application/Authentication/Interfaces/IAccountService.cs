using DepositLedger.Application.Accounts.DTOs;
using DepositLedger.Domain.Entities;

namespace DepositLedger.Application.Accounts.Interfaces;

public interface IAccountService
{
    Task<Account?> CreateAccountAsync(
        CreateAccountRequest request,
        CancellationToken cancellationToken);
}