using DepositLedger.Domain.Enums;

namespace DepositLedger.Domain.Entities;

public class LedgerTransaction
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid AccountId { get; set; }

    public TransactionType Type { get; set; }

    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;

    public Account Account { get; set; } = null!;
}