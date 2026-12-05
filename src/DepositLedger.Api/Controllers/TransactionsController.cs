using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Application.Transactions.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepositLedger.Api.Controllers;

[ApiController]
[Route("api/transactions")]
[Authorize(Policy = "CanCreateTransactions")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;

    public TransactionsController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] Guid? accountId,
        CancellationToken cancellationToken)
    {
        var transactions = await _transactionService.GetTransactionsAsync(
            accountId,
            cancellationToken);

        var response = transactions.Select(transaction => new
        {
            transaction.Id,
            transaction.AccountId,
            transaction.CreatedByUserId,
            transaction.AccountHolderName,
            transaction.Type,
            transaction.Amount,
            transaction.BalanceBefore,
            transaction.BalanceAfter,
            transaction.Description,
            transaction.CreatedAt
        });

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTransaction(
        [FromBody] CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _transactionService.CreateTransactionAsync(
            request,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return MapFailure(result.ErrorCode, result.Error);
        }

        var transaction = result.Data!;

        return CreatedAtAction(
            nameof(CreateTransaction),
            new { id = transaction.Id },
            new
            {
                transaction.Id,
                transaction.AccountId,
                transaction.CreatedByUserId,
                transaction.AccountHolderName,
                transaction.Type,
                transaction.Amount,
                transaction.BalanceBefore,
                transaction.BalanceAfter,
                transaction.Description,
                transaction.CreatedAt
            });
    }

    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer(
        [FromBody] TransferTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _transactionService.TransferAsync(
            request,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return MapFailure(result.ErrorCode, result.Error);
        }

        return Ok(new
        {
            Message = "Transfer completed successfully."
        });
    }

    private IActionResult MapFailure(string? errorCode, string? error)
    {
        var response = new
        {
            Message = error
        };

        return errorCode switch
        {
            "UNAUTHENTICATED" => Unauthorized(response),

            "ACCOUNT_NOT_FOUND" => NotFound(response),

            "CONCURRENCY_CONFLICT" => Conflict(response),

            "INSUFFICIENT_BALANCE" => BadRequest(response),

            "INVALID_AMOUNT" => BadRequest(response),

            "INVALID_TRANSACTION_TYPE" => BadRequest(response),

            "INVALID_ACCOUNT_IDS" => BadRequest(response),

            "SAME_ACCOUNT" => BadRequest(response),

            _ => BadRequest(response)
        };
    }
}