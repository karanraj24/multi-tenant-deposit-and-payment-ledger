
namespace DepositLedger.Application.Transactions.DTOs;

public class TransactionResponse
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid CreatedByUserId { get; set; }

    public string AccountHolderName { get; set; } = string.Empty;

    public int Type { get; set; }

    public decimal Amount { get; set; }

    public decimal BalanceBefore { get; set; }

    public decimal BalanceAfter { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }
}
