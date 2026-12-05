using DepositLedger.Application.Authentication.DTOs;
using DepositLedger.Application.Authentication.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DepositLedger.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.LoginAsync(
            request,
            cancellationToken);

        if (!result.IsSuccess)
        {
            if (result.ErrorCode == "ACCOUNT_LOCKED")
            {
                return StatusCode(StatusCodes.Status423Locked, new
                {
                    message = result.Error
                });
            }

            return Unauthorized(new
            {
                message = result.Error
            });
        }

        return Ok(result.Data);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.RefreshAsync(
            request,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return Unauthorized(new
            {
                message = result.Error
            });
        }

        return Ok(result.Data);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
    [FromBody] RefreshTokenRequest request,
    CancellationToken cancellationToken)
    {
        var result = await _authenticationService.LogoutAsync(
            request,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return Unauthorized(new
            {
                message = result.Error
            });
        }

        return Ok(new
        {
            message = "Logged out successfully."
        });
    }
}