using System.ComponentModel.DataAnnotations;

namespace DepositLedger.Application.Accounts.DTOs;

public class UpdateAccountRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string AccountHolderName { get; set; } = string.Empty;
}