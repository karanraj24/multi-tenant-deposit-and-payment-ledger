using DepositLedger.Application.Authentication.DTOs;
using DepositLedger.Application.Authentication.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using Microsoft.Extensions.Logging;
using DepositLedger.Application.Common.Models;

namespace DepositLedger.Infrastructure.Authentication;

public class AuthenticationService : IAuthenticationService
{
    private const int MaxFailedAttempts = 5;

    private static readonly TimeSpan LockoutDuration =
        TimeSpan.FromMinutes(15);

    private static readonly TimeSpan RefreshTokenDuration =
        TimeSpan.FromDays(7);

    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly JwtTokenGenerator _tokenGenerator;
    private readonly RefreshTokenGenerator _refreshTokenGenerator;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        JwtTokenGenerator tokenGenerator,
        RefreshTokenGenerator refreshTokenGenerator,
        ILogger<AuthenticationService> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
        _refreshTokenGenerator = refreshTokenGenerator;
        _logger = logger;
    }

    public async Task<Result<LoginResponse>> LoginAsync(
    LoginRequest request,
    CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var user = await _context.Users
            .SingleOrDefaultAsync(
                u => EF.Functions.Collate(u.Email, "NOCASE") == email,
                cancellationToken);

        if (user is null || !user.IsActive)
        {
            _logger.LogWarning(
                "Login failed because the user was not found or is inactive.");

            return Result<LoginResponse>.Failure(
                "Invalid email or password.",
                "INVALID_CREDENTIALS");
        }

        if (user.LockoutUntil.HasValue &&
            user.LockoutUntil.Value > DateTime.UtcNow)
        {
            _logger.LogWarning(
                "Login attempt rejected because user {UserId} is locked out. Tenant: {TenantId}.",
                user.Id,
                user.TenantId);

            return Result<LoginResponse>.Failure(
                "Account temporarily locked. Please try again later.",
                "ACCOUNT_LOCKED");
        }

        if (!_passwordHasher.VerifyPassword(
                request.Password,
                user.PasswordHash))
        {
            user.FailedLoginAttempts++;

            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutUntil = DateTime.UtcNow.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;

                _logger.LogWarning(
                    "User {UserId} was locked out after reaching the maximum failed login attempts. Tenant: {TenantId}.",
                    user.Id,
                    user.TenantId);
            }
            else
            {
                _logger.LogWarning(
                    "Failed login attempt for user {UserId}. Failed attempts: {FailedAttempts}.",
                    user.Id,
                    user.FailedLoginAttempts);
            }

            await _context.SaveChangesAsync(cancellationToken);

            return Result<LoginResponse>.Failure(
                "Invalid email or password.",
                "INVALID_CREDENTIALS");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;

        var (accessToken, accessTokenExpiry) =
            _tokenGenerator.GenerateToken(user);

        var refreshToken = _refreshTokenGenerator.GenerateToken();
        var refreshTokenExpiry = DateTime.UtcNow.Add(RefreshTokenDuration);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            FamilyId = Guid.NewGuid(),
            TokenHash = _refreshTokenGenerator.HashToken(refreshToken),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = refreshTokenExpiry
        };

        _context.RefreshTokens.Add(refreshTokenEntity);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "User {UserId} successfully logged in. Tenant: {TenantId}.",
            user.Id,
            user.TenantId);

        return Result<LoginResponse>.Success(new LoginResponse
        {
            AccessToken = accessToken,
            ExpiresAtUtc = accessTokenExpiry,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAtUtc = refreshTokenExpiry
        });
    }

    public async Task<Result<RefreshTokenResponse>> RefreshAsync(
    RefreshTokenRequest request,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result<RefreshTokenResponse>.Failure(
                "Refresh token is required.",
                "INVALID_REFRESH_TOKEN");
        }

        var tokenHash = _refreshTokenGenerator.HashToken(
            request.RefreshToken);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var existingToken = await _context.RefreshTokens
            .Include(rt => rt.User)
            .SingleOrDefaultAsync(
                rt => rt.TokenHash == tokenHash,
                cancellationToken);

        if (existingToken is null)
        {
            _logger.LogWarning(
                "Refresh token validation failed because the token was not found.");

            return Result<RefreshTokenResponse>.Failure(
                "Invalid or expired refresh token.",
                "INVALID_REFRESH_TOKEN");
        }

        var now = DateTime.UtcNow;

        if (existingToken.RevokedAtUtc.HasValue)
        {
            await RevokeTokenFamilyAsync(
                existingToken.FamilyId,
                now,
                cancellationToken);

            _logger.LogWarning(
                "Refresh token reuse detected for user {UserId}. Token family {FamilyId} has been revoked.",
                existingToken.UserId,
                existingToken.FamilyId);

            await transaction.CommitAsync(cancellationToken);

            return Result<RefreshTokenResponse>.Failure(
                "Invalid or expired refresh token.",
                "INVALID_REFRESH_TOKEN");
        }

        if (existingToken.ExpiresAtUtc <= now ||
            !existingToken.User.IsActive)
        {
            _logger.LogWarning(
                "Refresh rejected for user {UserId}: token expired or user inactive.",
                existingToken.UserId);

            return Result<RefreshTokenResponse>.Failure(
                "Invalid or expired refresh token.",
                "INVALID_REFRESH_TOKEN");
        }

        var newRefreshToken = _refreshTokenGenerator.GenerateToken();
        var newRefreshTokenExpiry = now.Add(RefreshTokenDuration);

        var replacement = new RefreshToken
        {
            UserId = existingToken.UserId,
            FamilyId = existingToken.FamilyId,
            TokenHash = _refreshTokenGenerator.HashToken(newRefreshToken),
            CreatedAtUtc = now,
            ExpiresAtUtc = newRefreshTokenExpiry
        };

        var affectedRows = await _context.RefreshTokens
            .Where(rt =>
                rt.Id == existingToken.Id &&
                rt.RevokedAtUtc == null &&
                rt.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(rt => rt.RevokedAtUtc, now)
                    .SetProperty(
                        rt => rt.ReplacedByTokenId,
                        replacement.Id),
                cancellationToken);

        if (affectedRows == 0)
        {
            await RevokeTokenFamilyAsync(
                existingToken.FamilyId,
                now,
                cancellationToken);

            _logger.LogWarning(
                "Concurrent refresh detected for user {UserId}. Token family {FamilyId} has been revoked.",
                existingToken.UserId,
                existingToken.FamilyId);

            await transaction.CommitAsync(cancellationToken);

            return Result<RefreshTokenResponse>.Failure(
                "Invalid or expired refresh token.",
                "INVALID_REFRESH_TOKEN");
        }

        var (accessToken, accessTokenExpiry) =
            _tokenGenerator.GenerateToken(existingToken.User);

        _context.RefreshTokens.Add(replacement);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Access and refresh tokens successfully renewed for user {UserId}.",
            existingToken.UserId);

        return Result<RefreshTokenResponse>.Success(
            new RefreshTokenResponse
            {
                AccessToken = accessToken,
                ExpiresAtUtc = accessTokenExpiry,
                RefreshToken = newRefreshToken,
                RefreshTokenExpiresAtUtc = newRefreshTokenExpiry
            });
    }  

    private async Task RevokeTokenFamilyAsync(
    Guid familyId,
    DateTime now,
    CancellationToken cancellationToken)
    {
        await _context.RefreshTokens
            .Where(rt =>
                rt.FamilyId == familyId &&
                rt.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(rt => rt.RevokedAtUtc, now),
                cancellationToken);
    }

    public async Task<Result> LogoutAsync(
    RefreshTokenRequest request,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result.Failure(
                "Invalid refresh token.",
                "INVALID_REFRESH_TOKEN");
        }

        var tokenHash = _refreshTokenGenerator.HashToken(
            request.RefreshToken);

        var token = await _context.RefreshTokens
            .SingleOrDefaultAsync(
                rt => rt.TokenHash == tokenHash,
                cancellationToken);

        if (token is null)
        {
            return Result.Failure(
                "Invalid refresh token.",
                "INVALID_REFRESH_TOKEN");
        }

        if (token.RevokedAtUtc is null)
        {
            token.RevokedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Refresh token revoked during logout for user {UserId}.",
                token.UserId);
        }

        return Result.Success();
    }
}