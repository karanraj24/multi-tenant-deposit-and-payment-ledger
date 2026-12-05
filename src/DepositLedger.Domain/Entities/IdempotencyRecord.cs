
namespace DepositLedger.Domain.Entities;

public class IdempotencyRecord
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Key { get; set; } = string.Empty;

    public string RequestHash { get; set; } = string.Empty;

    public Guid TransactionId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public Tenant Tenant { get; set; } = null!;

    public LedgerTransaction Transaction { get; set; } = null!;
}
