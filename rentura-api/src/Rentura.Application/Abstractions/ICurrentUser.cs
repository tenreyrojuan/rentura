using Rentura.Domain.Identity;

namespace Rentura.Application.Abstractions;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    Guid UserId { get; }

    Guid OrganizationId { get; }

    UserRole Role { get; }
}
