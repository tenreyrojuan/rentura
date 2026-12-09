using Microsoft.AspNetCore.Identity;
using Rentura.Application.Abstractions;

namespace Rentura.Infrastructure.Security;

internal sealed class AspNetPasswordHasher : IPasswordHasher
{
    private static readonly object DummyUser = new();

    private readonly PasswordHasher<object> _passwordHasher;

    public AspNetPasswordHasher()
    {
        _passwordHasher = new PasswordHasher<object>();
    }

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        return _passwordHasher.HashPassword(DummyUser, password);
    }

    public bool Verify(string passwordHash, string providedPassword)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrWhiteSpace(providedPassword))
        {
            return false;
        }

        var result = _passwordHasher.VerifyHashedPassword(DummyUser, passwordHash, providedPassword);
        return result != PasswordVerificationResult.Failed;
    }
}
