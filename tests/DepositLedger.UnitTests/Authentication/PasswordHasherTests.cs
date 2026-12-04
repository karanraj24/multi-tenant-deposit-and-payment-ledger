using DepositLedger.Infrastructure.Authentication;

namespace DepositLedger.UnitTests.Authentication;

public class PasswordHasherTests
{
    private readonly PasswordHasher _passwordHasher = new();

    [Fact]
    public void HashPassword_ShouldReturnHashedPassword()
    {
        const string password = "TestPassword123!";

        var hash = _passwordHasher.HashPassword(password);

        Assert.NotEqual(password, hash);
        Assert.StartsWith("PBKDF2-SHA256$", hash);
    }

    [Fact]
    public void VerifyPassword_ShouldReturnTrue_WhenPasswordIsCorrect()
    {
        const string password = "TestPassword123!";

        var hash = _passwordHasher.HashPassword(password);

        var result = _passwordHasher.VerifyPassword(password, hash);

        Assert.True(result);
    }

    [Fact]
    public void VerifyPassword_ShouldReturnFalse_WhenPasswordIsIncorrect()
    {
        var hash = _passwordHasher.HashPassword("CorrectPassword123!");

        var result = _passwordHasher.VerifyPassword(
            "WrongPassword123!",
            hash);

        Assert.False(result);
    }

    [Fact]
    public void HashPassword_ShouldGenerateDifferentHashes_ForSamePassword()
    {
        const string password = "TestPassword123!";

        var firstHash = _passwordHasher.HashPassword(password);
        var secondHash = _passwordHasher.HashPassword(password);

        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public void VerifyPassword_ShouldReturnFalse_ForInvalidHash()
    {
        var result = _passwordHasher.VerifyPassword(
            "TestPassword123!",
            "invalid-hash");

        Assert.False(result);
    }
}