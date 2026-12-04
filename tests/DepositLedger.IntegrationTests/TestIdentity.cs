using DepositLedger.Application.Common.Interfaces;

namespace DepositLedger.IntegrationTests;

public class TestCurrentTenant : ICurrentTenant
{
    public Guid? TenantId { get; set; }
}

public class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
}