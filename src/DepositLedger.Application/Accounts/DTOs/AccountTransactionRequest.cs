
namespace DepositLedger.Application.Accounts.DTOs;

public class AccountTransactionRequest
{
    public decimal Amount { get; set; }

    public string? Description { get; set; }
}
