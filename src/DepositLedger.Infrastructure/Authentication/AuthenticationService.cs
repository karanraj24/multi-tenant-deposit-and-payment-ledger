using DepositLedger.Application.Authentication.DTOs;
using DepositLedger.Application.Authentication.Interfaces;
using DepositLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DepositLedger.Infrastructure.Authentication;

public class AuthenticationService : IAuthenticationService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration =
        TimeSpan.FromMinutes(15);

    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly JwtTokenGenerator _tokenGenerator;

    public AuthenticationService(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        JwtTokenGenerator tokenGenerator)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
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

        await _context.SaveChangesAsync(cancellationToken);

        var (token, expiresAt) = _tokenGenerator.GenerateToken(user);

        return new LoginResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAt
        };
    }
}