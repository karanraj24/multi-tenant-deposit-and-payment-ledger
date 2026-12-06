
using DepositLedger.Application.Accounts.DTOs;
using DepositLedger.Application.Accounts.Interfaces;
using DepositLedger.Application.Common.Exceptions;
using DepositLedger.Application.Transactions.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DepositLedger.Application.Transactions.DTOs;
using DepositLedger.Domain.Enums;

namespace DepositLedger.Api.Controllers;

[ApiController]
[Route("api/accounts")]
[Authorize]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;
    private readonly ITransactionService _transactionService;

    public AccountsController(
        IAccountService accountService,
        ITransactionService transactionService)
    {
        _accountService = accountService;
        _transactionService = transactionService;
    }

    [HttpGet]
    [Authorize(Policy = "CanCreateTransactions")]
    public async Task<IActionResult> GetAccounts(
        CancellationToken cancellationToken)
    {
        var accounts = await _accountService.GetAccountsAsync(
            cancellationToken);

        var response = accounts.Select(account => new
        {
            account.Id,
            account.AccountNumber,
            account.AccountHolderName,
            account.Balance,
            account.CreatedAt
        });

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "CanCreateTransactions")]
    public async Task<IActionResult> GetAccountById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var account = await _accountService.GetAccountByIdAsync(
            id,
            cancellationToken);

        if (account is null)
        {
            return NotFound(new
            {
                Message = "Account not found."
            });
        }

        return Ok(new
        {
            account.Id,
            account.AccountNumber,
            account.AccountHolderName,
            account.Balance,
            account.CreatedAt
        });
    }

    [HttpGet("{id:guid}/transactions")]
    [Authorize(Policy = "CanCreateTransactions")]
    public async Task<IActionResult> GetAccountTransactions(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            return BadRequest(new
            {
                Message = "Page must be greater than zero."
            });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                Message = "Page size must be between 1 and 100."
            });
        }

        var account = await _accountService.GetAccountByIdAsync(
            id,
            cancellationToken);

        if (account is null)
        {
            return NotFound(new
            {
                Message = "Account not found."
            });
        }

        var result = await _transactionService.GetAccountTransactionsAsync(
            id,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "RequireAdmin")]
    public async Task<IActionResult> CreateAccount(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var account = await _accountService.CreateAccountAsync(
                request,
                cancellationToken);

            if (account is null)
            {
                return Conflict(new
                {
                    Message = "An account with this account number already exists."
                });
            }

            return CreatedAtAction(
                nameof(GetAccountById),
                new { id = account.Id },
                new
                {
                    account.Id,
                    account.AccountNumber,
                    account.AccountHolderName,
                    account.Balance,
                    account.CreatedAt
                });
        }
        catch (ConcurrencyConflictException exception)
        {
            return Conflict(new
            {
                Message = exception.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "RequireAdmin")]
    public async Task<IActionResult> UpdateAccount(
        Guid id,
        [FromBody] UpdateAccountRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _accountService.UpdateAccountAsync(
            id,
            request,
            cancellationToken);

        if (account is null)
        {
            return NotFound(new
            {
                Message = "Account not found."
            });
        }

        return Ok(new
        {
            account.Id,
            account.AccountNumber,
            account.AccountHolderName,
            account.Balance,
            account.CreatedAt
        });
    }

    [HttpGet("search")]
    [Authorize(Policy = "CanCreateTransactions")]
    public async Task<IActionResult> SearchAccounts(
        [FromQuery] string name,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new
            {
                Message = "Search name is required."
            });
        }

        var accounts = await _accountService.SearchAccountsAsync(
            name,
            cancellationToken);

        var response = accounts.Select(account => new
        {
            account.Id,
            account.AccountNumber,
            account.AccountHolderName,
            account.Balance,
            account.CreatedAt
        });

        return Ok(response);
    }
    
    [HttpPost("{id:guid}/deposits")]
    [Authorize(Policy = "CanCreateTransactions")]
    public async Task<IActionResult> CreateDeposit(
        Guid id,
        [FromBody] AccountTransactionRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new
            {
                Message = "The Idempotency-Key header is required."
            });
        }

        var result = await _transactionService.CreateTransactionAsync(
            new CreateTransactionRequest
            {
                AccountId = id,
                Type = TransactionType.Deposit,
                Amount = request.Amount,
                Description = request.Description
            },
            idempotencyKey,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return MapTransactionError(result.ErrorCode, result.Error);
        }

        var transaction = result.Data!;

        return Ok(new TransactionResponse
        {
            Id = transaction.Id,
            AccountId = transaction.AccountId,
            CreatedByUserId = transaction.CreatedByUserId,
            AccountHolderName = transaction.AccountHolderName,
            Type = (int)transaction.Type,
            Amount = transaction.Amount,
            BalanceBefore = transaction.BalanceBefore,
            BalanceAfter = transaction.BalanceAfter,
            Description = transaction.Description,
            CreatedAt = transaction.CreatedAt
        });
    }
    
    [HttpPost("{id:guid}/payments")]
    [Authorize(Policy = "CanCreateTransactions")]
    public async Task<IActionResult> CreatePayment(
        Guid id,
        [FromBody] AccountTransactionRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new
            {
                Message = "The Idempotency-Key header is required."
            });
        }

        var result = await _transactionService.CreateTransactionAsync(
            new CreateTransactionRequest
            {
                AccountId = id,
                Type = TransactionType.Payment,
                Amount = request.Amount,
                Description = request.Description
            },
            idempotencyKey,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return MapTransactionError(result.ErrorCode, result.Error);
        }

        var transaction = result.Data!;

        return Ok(new TransactionResponse
        {
            Id = transaction.Id,
            AccountId = transaction.AccountId,
            CreatedByUserId = transaction.CreatedByUserId,
            AccountHolderName = transaction.AccountHolderName,
            Type = (int)transaction.Type,
            Amount = transaction.Amount,
            BalanceBefore = transaction.BalanceBefore,
            BalanceAfter = transaction.BalanceAfter,
            Description = transaction.Description,
            CreatedAt = transaction.CreatedAt
        });
    }

    private IActionResult MapTransactionError(
    string? errorCode,
    string? error)
    {
        return errorCode switch
        {
            "UNAUTHENTICATED" => Unauthorized(new { Message = error }),
            "ACCOUNT_NOT_FOUND" => NotFound(new { Message = error }),
            "CONCURRENCY_CONFLICT" => Conflict(new { Message = error }),
            "IDEMPOTENCY_KEY_REUSED" => Conflict(new { Message = error }),
            "INVALID_IDEMPOTENCY_KEY" => BadRequest(new { Message = error }),
            _ => BadRequest(new { Message = error })
        };
    }

}
