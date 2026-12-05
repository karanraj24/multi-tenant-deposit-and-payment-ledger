using DepositLedger.Application.Authentication.DTOs;
using DepositLedger.Application.Common.Models;

namespace DepositLedger.Application.Authentication.Interfaces;

public interface IAuthenticationService
{
    Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<RefreshTokenResponse>> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> LogoutAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);
}