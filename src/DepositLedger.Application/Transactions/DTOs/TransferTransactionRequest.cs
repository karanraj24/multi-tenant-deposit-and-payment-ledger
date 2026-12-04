using System.ComponentModel.DataAnnotations;

namespace DepositLedger.Application.Transactions.DTOs;

public class TransferTransactionRequest
{
    [Required]
    public Guid SourceAccountId { get; set; }

    [Required]
    public Guid DestinationAccountId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Amount { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}