using System.ComponentModel.DataAnnotations;

namespace DepositLedger.Application.Accounts.DTOs;

public class CreateAccountRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string AccountNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string AccountHolderName { get; set; } = string.Empty;
}