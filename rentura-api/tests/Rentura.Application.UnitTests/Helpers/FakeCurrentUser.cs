using Rentura.Application.Abstractions;
using Rentura.Domain.Identity;

namespace Rentura.Application.UnitTests.Helpers;

public sealed class FakeCurrentUser : ICurrentUser
{
    public FakeCurrentUser()
    {
        IsAuthenticated = false;
        UserId = Guid.Empty;
        OrganizationId = Guid.Empty;
        Role = default;
    }

    public FakeCurrentUser(
        Guid userId,
        Guid organizationId,
        UserRole role,
        bool isAuthenticated = true)
    {
        IsAuthenticated = isAuthenticated;
        UserId = userId;
        OrganizationId = organizationId;
        Role = role;
    }

    public bool IsAuthenticated { get; }

    public Guid UserId { get; }

    public Guid OrganizationId { get; }

    public UserRole Role { get; }
}
