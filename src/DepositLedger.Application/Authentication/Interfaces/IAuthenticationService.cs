using DepositLedger.Application.Authentication.DTOs;

namespace DepositLedger.Application.Authentication.Interfaces;

public interface IAuthenticationService
{
    Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);
}