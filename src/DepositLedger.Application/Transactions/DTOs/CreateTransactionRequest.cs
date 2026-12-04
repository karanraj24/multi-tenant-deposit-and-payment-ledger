using System.ComponentModel.DataAnnotations;
using DepositLedger.Domain.Enums;

namespace DepositLedger.Application.Transactions.DTOs;

public class CreateTransactionRequest
{
    [Required]
    public Guid AccountId { get; set; }

    [Required]
    [EnumDataType(typeof(TransactionType))]
    public TransactionType Type { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Amount { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}