using DepositLedger.Application.Authentication.DTOs;
using DepositLedger.Application.Authentication.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;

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

    public AuthenticationService(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        JwtTokenGenerator tokenGenerator,
        RefreshTokenGenerator refreshTokenGenerator)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
        _refreshTokenGenerator = refreshTokenGenerator;
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var user = await _context.Users
            .SingleOrDefaultAsync(
                u => EF.Functions.Collate(u.Email, "NOCASE") == email,
                cancellationToken);

        if (user is null || !user.IsActive)
            return null;

        if (user.LockoutUntil.HasValue &&
            user.LockoutUntil.Value > DateTime.UtcNow)
        {
            return null;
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
            }

            await _context.SaveChangesAsync(cancellationToken);
            return null;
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

        return new LoginResponse
        {
            AccessToken = accessToken,
            ExpiresAtUtc = accessTokenExpiry,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAtUtc = refreshTokenExpiry
        };
    }

    public async Task<RefreshTokenResponse?> RefreshAsync(
    RefreshTokenRequest request,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return null;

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
            return null;

        var now = DateTime.UtcNow;

        // Detect reuse of an already consumed token.
        if (existingToken.RevokedAtUtc.HasValue)
        {
            await RevokeTokenFamilyAsync(
                existingToken.FamilyId,
                now,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        if (existingToken.ExpiresAtUtc <= now ||
            !existingToken.User.IsActive)
        {
            return null;
        }

        var newRefreshToken = _refreshTokenGenerator.GenerateToken();
        var newRefreshTokenExpiry = now.AddDays(7);

        var replacement = new RefreshToken
        {
            UserId = existingToken.UserId,
            FamilyId = existingToken.FamilyId,
            TokenHash = _refreshTokenGenerator.HashToken(newRefreshToken),
            CreatedAtUtc = now,
            ExpiresAtUtc = newRefreshTokenExpiry
        };

        // Atomically consume the existing token.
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

        // Another request may already have consumed this token.
        if (affectedRows == 0)
        {
            await RevokeTokenFamilyAsync(
                existingToken.FamilyId,
                now,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var (accessToken, accessTokenExpiry) =
            _tokenGenerator.GenerateToken(existingToken.User);

        _context.RefreshTokens.Add(replacement);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RefreshTokenResponse
        {
            AccessToken = accessToken,
            ExpiresAtUtc = accessTokenExpiry,
            RefreshToken = newRefreshToken,
            RefreshTokenExpiresAtUtc = newRefreshTokenExpiry
        };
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

    public async Task<bool> LogoutAsync(
    RefreshTokenRequest request,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return false;

        var tokenHash = _refreshTokenGenerator.HashToken(
            request.RefreshToken);

        var token = await _context.RefreshTokens
            .SingleOrDefaultAsync(
                rt => rt.TokenHash == tokenHash,
                cancellationToken);

        if (token is null)
            return false;

        if (token.RevokedAtUtc is null)
        {
            token.RevokedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
        }

        return true;
    }
}