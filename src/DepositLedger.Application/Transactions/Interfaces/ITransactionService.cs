
using DepositLedger.Application.Common.Models;
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Domain.Entities;

namespace DepositLedger.Application.Transactions.Interfaces;

public interface ITransactionService
{
    Task<List<LedgerTransaction>> GetTransactionsAsync(
        Guid? accountId,
        CancellationToken cancellationToken);

    Task<PagedResult<LedgerTransaction>> GetAccountTransactionsAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<Result<LedgerTransaction>> CreateTransactionAsync(
        CreateTransactionRequest request,
        CancellationToken cancellationToken);

    Task<Result> TransferAsync(
        TransferTransactionRequest request,
        CancellationToken cancellationToken);
}
