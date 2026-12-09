using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;

namespace Rentura.Domain.UnitTests.Tenants;

public sealed class TenantInvitationTests
{
    [Fact]
    public void TenantInvitation_AcceptRevokeResendAndComputeState_ShouldFollowRules()
    {
        var now = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var expiresAt = now.AddDays(7);

        var invitation = TenantInvitation.Create(
            OrganizationId.New(),
            UserId.New(),
            Email.Create("nuevo@rentura.local").Value,
            PersonName.Create("Nuevo Inquilino").Value,
            "hash-1",
            expiresAt,
            now).Value;

        Assert.False(invitation.IsExpiredAt(now.AddDays(3)));
        Assert.Equal(TenantInvitationState.Pending, invitation.ComputeStateAt(now.AddDays(3)));
        Assert.True(invitation.IsExpiredAt(expiresAt));
        Assert.Equal(TenantInvitationState.Expired, invitation.ComputeStateAt(expiresAt));

        Assert.Equal(
            TenantInvitationErrors.InvalidOrExpired,
            invitation.Accept(expiresAt).Error);

        var resendResult = invitation.Resend("hash-2", expiresAt.AddDays(7), expiresAt);
        Assert.True(resendResult.IsSuccess);
        Assert.Equal(InvitationStatus.Revoked, invitation.Status);
        Assert.Equal(TenantInvitationState.Revoked, invitation.ComputeStateAt(expiresAt));

        var reissued = resendResult.Value;
        Assert.Equal(InvitationStatus.Pending, reissued.Status);
        Assert.True(reissued.Accept(expiresAt.AddDays(1)).IsSuccess);
        Assert.Equal(InvitationStatus.Accepted, reissued.Status);
        Assert.Equal(TenantInvitationState.Accepted, reissued.ComputeStateAt(expiresAt.AddDays(10)));
        Assert.Equal(TenantInvitationErrors.NotPending, reissued.Revoke(expiresAt.AddDays(2)).Error);
    }

    [Fact]
    public void Create_WithInvalidArguments_ShouldReturnValidationErrors()
    {
        var now = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var email = Email.Create("nuevo@rentura.local").Value;
        var name = PersonName.Create("Nuevo Inquilino").Value;

        Assert.Equal(
            TenantInvitationErrors.InvalidOrganization,
            TenantInvitation.Create(default, UserId.New(), email, name, "hash", now.AddDays(7), now).Error);

        Assert.Equal(
            TenantInvitationErrors.InvalidInviter,
            TenantInvitation.Create(OrganizationId.New(), default, email, name, "hash", now.AddDays(7), now).Error);

        Assert.Equal(
            TenantInvitationErrors.InvalidTokenHash,
            TenantInvitation.Create(OrganizationId.New(), UserId.New(), email, name, "   ", now.AddDays(7), now).Error);

        Assert.Equal(
            TenantInvitationErrors.InvalidTokenHash,
            TenantInvitation.Create(
                OrganizationId.New(),
                UserId.New(),
                email,
                name,
                new string('a', TenantInvitation.MaxTokenHashLength + 1),
                now.AddDays(7),
                now).Error);

        Assert.Equal(
            TenantInvitationErrors.InvalidExpiration,
            TenantInvitation.Create(OrganizationId.New(), UserId.New(), email, name, "hash", now, now).Error);
    }

    [Fact]
    public void RevokeAndResend_ShouldRejectNonPendingInvitationsAndPreserveStateOnInvalidResend()
    {
        var now = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var expiresAt = now.AddDays(7);

        var invitation = TenantInvitation.Create(
            OrganizationId.New(),
            UserId.New(),
            Email.Create("nuevo@rentura.local").Value,
            PersonName.Create("Nuevo Inquilino").Value,
            "hash-1",
            expiresAt,
            now).Value;

        var invalidResend = invitation.Resend("   ", expiresAt.AddDays(7), now);
        Assert.True(invalidResend.IsFailure);
        Assert.Equal(TenantInvitationErrors.InvalidTokenHash, invalidResend.Error);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        Assert.Null(invitation.RevokedAt);

        var revokeResult = invitation.Revoke(expiresAt.AddDays(1));
        Assert.True(revokeResult.IsSuccess);
        Assert.Equal(InvitationStatus.Revoked, invitation.Status);
        Assert.Equal(expiresAt.AddDays(1), invitation.RevokedAt);

        Assert.Equal(TenantInvitationErrors.NotPending, invitation.Revoke(expiresAt.AddDays(2)).Error);
        Assert.Equal(
            TenantInvitationErrors.NotPending,
            invitation.Resend("hash-2", expiresAt.AddDays(9), expiresAt.AddDays(2)).Error);
        Assert.Equal(
            TenantInvitationErrors.InvalidOrExpired,
            invitation.Accept(now.AddDays(1)).Error);
    }
}
