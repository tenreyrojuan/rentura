using Rentura.Application.Abstractions;
using Rentura.Domain.Identity;

namespace Rentura.Application.UnitTests.Auth.Fakes;

internal sealed class FakeAccessTokenIssuer : IAccessTokenIssuer
{
    private readonly TimeProvider _timeProvider;

    public FakeAccessTokenIssuer(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public AccessTokenResult Issue(Guid userId, Guid organizationId, UserRole role) =>
        new(
            $"access:{userId}:{organizationId}:{role}",
            _timeProvider.GetUtcNow().AddMinutes(15));
}
