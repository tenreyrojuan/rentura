using Rentura.Application.Abstractions;

namespace Rentura.Application.UnitTests.Auth.Fakes;

internal sealed class FakeTokenHasher : ITokenHasher
{
    public string Hash(string token) => $"sha256::{token}";
}
