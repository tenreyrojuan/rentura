using System.Security.Claims;
using Rentura.Application.Abstractions;
using Rentura.Domain.Identity;

namespace Rentura.Api.Infrastructure;

internal sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        ArgumentNullException.ThrowIfNull(httpContextAccessor);
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated
    {
        get
        {
            var principal = _httpContextAccessor.HttpContext?.User;
            return principal?.Identity?.IsAuthenticated == true &&
                   TryGetGuidClaim(principal, "sub", out _) &&
                   TryGetGuidClaim(principal, "organization_id", out _) &&
                   TryGetRole(principal, out _);
        }
    }

    public Guid UserId =>
        TryGetGuidClaim(_httpContextAccessor.HttpContext?.User, "sub", out var userId)
            ? userId
            : Guid.Empty;

    public Guid OrganizationId =>
        TryGetGuidClaim(_httpContextAccessor.HttpContext?.User, "organization_id", out var organizationId)
            ? organizationId
            : Guid.Empty;

    public UserRole Role =>
        TryGetRole(_httpContextAccessor.HttpContext?.User, out var role)
            ? role
            : default;

    private static bool TryGetGuidClaim(ClaimsPrincipal? principal, string claimType, out Guid value)
    {
        value = Guid.Empty;
        var raw = principal?.FindFirstValue(claimType);
        return Guid.TryParse(raw, out value) && value != Guid.Empty;
    }

    private static bool TryGetRole(ClaimsPrincipal? principal, out UserRole role)
    {
        role = default;
        var raw = principal?.FindFirstValue("role");

        if (string.Equals(raw, "OWNER", StringComparison.Ordinal))
        {
            role = UserRole.Owner;
            return true;
        }

        if (string.Equals(raw, "TENANT", StringComparison.Ordinal))
        {
            role = UserRole.Tenant;
            return true;
        }

        return false;
    }
}
