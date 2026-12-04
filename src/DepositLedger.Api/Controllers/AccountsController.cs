using DepositLedger.Application.Accounts.DTOs;
using DepositLedger.Application.Accounts.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DepositLedger.Application.Common.Exceptions;

namespace DepositLedger.Api.Controllers;

[ApiController]
[Route("api/accounts")]
[Authorize]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;

    public AccountsController(IAccountService accountService)
    {
        _accountService = accountService;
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
                nameof(CreateAccount),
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
}