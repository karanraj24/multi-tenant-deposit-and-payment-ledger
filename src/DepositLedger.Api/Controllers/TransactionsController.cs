using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Application.Transactions.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DepositLedger.Application.Common.Exceptions;

namespace DepositLedger.Api.Controllers;

[ApiController]
[Route("api/transactions")]
[Authorize(Policy = "CanCreateTransactions")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;

    public TransactionsController(
        ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpGet]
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
        try
        {
            var transaction = await _transactionService.CreateTransactionAsync(
                request,
                cancellationToken);

            if (transaction is null)
            {
                return NotFound(new
                {
                    Message = "Account not found."
                });
            }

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
        catch (ConcurrencyConflictException exception)
        {
            return Conflict(new
            {
                Message = exception.Message
            });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new
            {
                Message = exception.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                Message = exception.Message
            });
        }
    }
}