namespace DepositLedger.Application.Accounts.DTOs;

public class CreateAccountRequest
{
    public string AccountNumber { get; set; } = string.Empty;

    public string AccountHolderName { get; set; } = string.Empty;
}