using Rentura.Application.Abstractions;

namespace Rentura.Application.UnitTests.Auth.Fakes;

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hash::{password}";

    public bool Verify(string passwordHash, string providedPassword) =>
        string.Equals(passwordHash, Hash(providedPassword), StringComparison.Ordinal);
}
