using DepositLedger.Domain.Enums;

namespace DepositLedger.Domain.Entities;

public class LedgerTransaction
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid AccountId { get; set; }

    public string AccountHolderName { get; set; } = string.Empty;

    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }

    public decimal BalanceBefore { get; set; }
    public decimal BalanceAfter { get; set; }

    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public Account Account { get; set; } = null!;

    public Guid CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public Guid? TransferId { get; set; }
}