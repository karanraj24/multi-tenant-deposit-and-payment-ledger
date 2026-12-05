using System.Security.Claims;
using DepositLedger.Application.Common.Interfaces;

namespace DepositLedger.Api.Services;

public class CurrentTenant : ICurrentTenant
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentTenant(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            var tenantId = _httpContextAccessor.HttpContext?
                .User.FindFirstValue("tenantId");

            return Guid.TryParse(tenantId, out var id)
                ? id
                : null;
        }
    }
}