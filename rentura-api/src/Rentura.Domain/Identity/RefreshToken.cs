using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public sealed class RefreshToken : AggregateRoot<RefreshTokenId>, ICreatedEntity
{
    public const int MaxTokenHashLength = 128;

    private RefreshToken()
    {
        TokenHash = string.Empty;
    }

    private RefreshToken(
        RefreshTokenId id,
        string tokenHash,
        UserId userId,
        OrganizationId organizationId,
        UserRole role,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
        : base(id)
    {
        TokenHash = tokenHash;
        UserId = userId;
        OrganizationId = organizationId;
        Role = role;
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
    }

    public string TokenHash { get; private set; }

    public UserId UserId { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public UserRole Role { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<RefreshToken> Create(
        string? tokenHash,
        UserId userId,
        OrganizationId organizationId,
        UserRole role,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(tokenHash, RefreshTokenErrors.InvalidTokenHash);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalizedHash = tokenHash!.Trim();
        var validation = Guard.FirstFailureOrSuccess(
            Guard.Against(normalizedHash.Length > MaxTokenHashLength, RefreshTokenErrors.InvalidTokenHash),
            Guard.Against(userId == default, RefreshTokenErrors.InvalidUser),
            Guard.Against(organizationId == default, RefreshTokenErrors.InvalidOrganization),
            Guard.Against(!Enum.IsDefined(role), RefreshTokenErrors.InvalidRole),
            Guard.Against(expiresAt <= createdAt, RefreshTokenErrors.InvalidExpiration));

        return validation.IsFailure
            ? validation.Error
            : new RefreshToken(
                RefreshTokenId.New(),
                normalizedHash,
                userId,
                organizationId,
                role,
                expiresAt,
                createdAt);
    }

    public bool IsActiveAt(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    public bool IsExpiredAt(DateTimeOffset now) => ExpiresAt <= now;

    public Result Revoke(DateTimeOffset revokedAt)
    {
        if (RevokedAt is not null)
        {
            return RefreshTokenErrors.AlreadyRevoked;
        }

        RevokedAt = revokedAt;
        return Result.Success();
    }
}
