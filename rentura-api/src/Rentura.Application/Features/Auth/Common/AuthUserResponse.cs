using Rentura.Domain.Identity;

namespace Rentura.Application.Features.Auth.Common;

public sealed record AuthUserResponse(
    Guid Id,
    string Email,
    string Name,
    UserRole Role,
    Guid OrganizationId,
    string OrganizationName);
