using DepositLedger.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DepositLedger.Api.Controllers;

[ApiController]
[Route("api/test-auth")]
public class TestAuthController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public TestAuthController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [Authorize]
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Message = "You are authenticated!",
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub"),
            Email = User.FindFirstValue(ClaimTypes.Email),
            TenantId = User.FindFirstValue("tenantId"),
            Role = User.FindFirstValue(ClaimTypes.Role)
        });
    }

    [Authorize(Policy = "RequireAdmin")]
    [HttpGet("admin")]
    public IActionResult AdminOnly()
    {
        return Ok("Admin access granted.");
    }

    [Authorize(Policy = "CanCreateTransactions")]
    [HttpGet("transactions")]
    public IActionResult TransactionAccess()
    {
        return Ok("Transaction access granted.");
    }

    [Authorize]
    [HttpGet("accounts")]
    public async Task<IActionResult> GetAccounts(
        CancellationToken cancellationToken)
    {
        var accounts = await _dbContext.Accounts
            .Select(account => new
            {
                account.Id,
                account.AccountNumber,
                account.AccountHolderName,
                account.Balance
            })
            .ToListAsync(cancellationToken);

        return Ok(accounts);
    }
}
