using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Domain.Entities;

namespace DepositLedger.Application.Transactions.Interfaces;

public interface ITransactionService
{
    Task<LedgerTransaction?> CreateTransactionAsync(
        CreateTransactionRequest request,
        CancellationToken cancellationToken);
}