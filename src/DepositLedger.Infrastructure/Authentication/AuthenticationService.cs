using DepositLedger.Application.Authentication.DTOs;
using DepositLedger.Application.Authentication.Interfaces;
using DepositLedger.Domain.Entities;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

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
}