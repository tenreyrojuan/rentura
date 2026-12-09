using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Tenants;

public sealed class TenantInvitation : AggregateRoot<TenantInvitationId>, ICreatedEntity
{
    public const int MaxTokenHashLength = 128;

    private TenantInvitation()
    {
        Email = null!;
        Name = null!;
        TokenHash = string.Empty;
    }

    private TenantInvitation(
        TenantInvitationId id,
        OrganizationId organizationId,
        UserId invitedById,
        Email email,
        PersonName name,
        string tokenHash,
        InvitationStatus status,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
        : base(id)
    {
        OrganizationId = organizationId;
        InvitedById = invitedById;
        Email = email;
        Name = name;
        TokenHash = tokenHash;
        Status = status;
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
    }

    public OrganizationId OrganizationId { get; private set; }

    public UserId InvitedById { get; private set; }

    public Email Email { get; private set; }

    public PersonName Name { get; private set; }

    public string TokenHash { get; private set; }

    public InvitationStatus Status { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? AcceptedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<TenantInvitation> Create(
        OrganizationId organizationId,
        UserId invitedById,
        Email email,
        PersonName name,
        string? tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(name);

        var hashCheck = Guard.AgainstNullOrWhiteSpace(tokenHash, TenantInvitationErrors.InvalidTokenHash);
        if (hashCheck.IsFailure)
        {
            return hashCheck.Error;
        }

        var normalizedHash = tokenHash!.Trim();
        var validation = Guard.FirstFailureOrSuccess(
            Guard.Against(organizationId == default, TenantInvitationErrors.InvalidOrganization),
            Guard.Against(invitedById == default, TenantInvitationErrors.InvalidInviter),
            Guard.Against(normalizedHash.Length > MaxTokenHashLength, TenantInvitationErrors.InvalidTokenHash),
            Guard.Against(expiresAt <= createdAt, TenantInvitationErrors.InvalidExpiration));

        return validation.IsFailure
            ? validation.Error
            : new TenantInvitation(
                TenantInvitationId.New(),
                organizationId,
                invitedById,
                email,
                name,
                normalizedHash,
                InvitationStatus.Pending,
                expiresAt,
                createdAt);
    }

    public bool IsExpiredAt(DateTimeOffset now) =>
        Status == InvitationStatus.Pending && ExpiresAt <= now;

    public TenantInvitationState ComputeStateAt(DateTimeOffset now) =>
        Status switch
        {
            InvitationStatus.Pending when ExpiresAt <= now => TenantInvitationState.Expired,
            InvitationStatus.Pending => TenantInvitationState.Pending,
            InvitationStatus.Accepted => TenantInvitationState.Accepted,
            InvitationStatus.Revoked => TenantInvitationState.Revoked,
            _ => throw new InvalidOperationException($"Estado de invitación inesperado: {Status}."),
        };

    public Result Accept(DateTimeOffset now)
    {
        if (Status != InvitationStatus.Pending || ExpiresAt <= now)
        {
            return TenantInvitationErrors.InvalidOrExpired;
        }

        Status = InvitationStatus.Accepted;
        AcceptedAt = now;
        return Result.Success();
    }

    public Result Revoke(DateTimeOffset now)
    {
        if (Status != InvitationStatus.Pending)
        {
            return TenantInvitationErrors.NotPending;
        }

        Status = InvitationStatus.Revoked;
        RevokedAt = now;
        return Result.Success();
    }

    public Result<TenantInvitation> Resend(
        string? newTokenHash,
        DateTimeOffset newExpiresAt,
        DateTimeOffset now)
    {
        if (Status != InvitationStatus.Pending)
        {
            return TenantInvitationErrors.NotPending;
        }

        var replacementResult = Create(
            OrganizationId,
            InvitedById,
            Email,
            Name,
            newTokenHash,
            newExpiresAt,
            now);

        if (replacementResult.IsFailure)
        {
            return replacementResult.Error;
        }

        Status = InvitationStatus.Revoked;
        RevokedAt = now;

        return replacementResult.Value;
    }
}
