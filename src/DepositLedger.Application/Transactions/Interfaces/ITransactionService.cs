using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Domain.Entities;

namespace DepositLedger.Application.Transactions.Interfaces;

public interface ITransactionService
{
    Task<List<LedgerTransaction>> GetTransactionsAsync(
        Guid? accountId,
        CancellationToken cancellationToken);
    Task<LedgerTransaction?> CreateTransactionAsync(
        CreateTransactionRequest request,
        CancellationToken cancellationToken);

    Task<bool> TransferAsync(
        TransferTransactionRequest request,
        CancellationToken cancellationToken);
}