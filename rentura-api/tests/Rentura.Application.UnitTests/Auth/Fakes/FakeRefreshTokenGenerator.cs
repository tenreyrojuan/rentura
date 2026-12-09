using Rentura.Application.Abstractions;

namespace Rentura.Application.UnitTests.Auth.Fakes;

internal sealed class FakeRefreshTokenGenerator : IRefreshTokenGenerator
{
    private readonly Queue<string> _tokens;
    private int _counter;

    public FakeRefreshTokenGenerator(params string[] tokens)
    {
        _tokens = new Queue<string>(tokens);
    }

    public string Generate() =>
        _tokens.Count > 0
            ? _tokens.Dequeue()
            : $"refresh-token-{++_counter}";
}
