using Rentura.Domain.Identity;

namespace Rentura.Application.Abstractions;

public interface IAccessTokenIssuer
{
    AccessTokenResult Issue(Guid userId, Guid organizationId, UserRole role);
}
