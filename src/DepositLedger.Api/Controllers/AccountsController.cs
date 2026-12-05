
using DepositLedger.Application.Accounts.DTOs;
using DepositLedger.Application.Accounts.Interfaces;
using DepositLedger.Application.Common.Exceptions;
using DepositLedger.Application.Transactions.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    [Authorize(Policy = "RequireAdmin")]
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
    [Authorize(Policy = "RequireAdmin")]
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
    [Authorize(Policy = "RequireAdmin")]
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
[   Authorize(Policy = "RequireAdmin")]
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
}
