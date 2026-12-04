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
        var response = await _authenticationService.LoginAsync(
            request,
            cancellationToken);

        if (response is null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        return Ok(response);
    }
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
    [FromBody] RefreshTokenRequest request,
    CancellationToken cancellationToken)
    {
        var response = await _authenticationService.RefreshAsync(
            request,
            cancellationToken);

        if (response is null)
        {
            return Unauthorized(new
            {
                message = "Invalid or expired refresh token."
            });
        }

        return Ok(response);
    }

    [HttpPost("logout")]
public async Task<IActionResult> Logout(
    [FromBody] RefreshTokenRequest request,
    CancellationToken cancellationToken)
    {
        var success = await _authenticationService.LogoutAsync(
            request,
            cancellationToken);

        if (!success)
        {
            return Unauthorized(new
            {
                message = "Invalid refresh token."
            });
        }

        return Ok(new
        {
            message = "Logged out successfully."
        });
    }
}