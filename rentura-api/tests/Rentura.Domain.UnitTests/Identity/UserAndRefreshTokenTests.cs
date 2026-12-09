using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;

namespace Rentura.Domain.UnitTests.Identity;

public sealed class UserAndRefreshTokenTests
{
    [Fact]
    public void User_AddAndManageMemberships_ShouldEnforceAggregateInvariants()
    {
        var user = User.Create(
            Email.Create("sam@rentura.local").Value,
            PersonName.Create("Sam Inquilino").Value).Value;
        var orgId = OrganizationId.New();

        var addResult = user.AddMembership(orgId, UserRole.Tenant, MembershipStatus.Invited);
        Assert.True(addResult.IsSuccess);
        Assert.Single(user.Memberships);
        Assert.Null(user.FindActiveMembership(orgId, UserRole.Tenant));

        var duplicateResult = user.AddMembership(orgId, UserRole.Owner);
        Assert.True(duplicateResult.IsFailure);
        Assert.Equal(UserErrors.MembershipAlreadyExists, duplicateResult.Error);

        var activateResult = user.ActivateTenantMembership(orgId);
        Assert.True(activateResult.IsSuccess);
        Assert.Equal(MembershipStatus.Active, activateResult.Value.Status);
        Assert.NotNull(user.FindActiveMembership(orgId, UserRole.Tenant));

        var alreadyActive = user.ActivateTenantMembership(orgId);
        Assert.True(alreadyActive.IsFailure);
        Assert.Equal(UserErrors.MembershipAlreadyExists, alreadyActive.Error);

        var suspendResult = user.SuspendMembership(orgId);
        Assert.True(suspendResult.IsSuccess);
        Assert.Equal(MembershipStatus.Suspended, user.Memberships.Single().Status);

        var invalidStatus = user.UpdateMembershipStatus(orgId, MembershipStatus.Invited);
        Assert.True(invalidStatus.IsFailure);
    }

    [Fact]
    public void User_SetPasswordHashAndLinkGoogle_ShouldUpdateState()
    {
        var user = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value).Value;

        Assert.False(user.HasPassword);
        Assert.True(user.SetPasswordHash("   ").IsFailure);
        Assert.True(user.SetPasswordHash("hashed-password").IsSuccess);
        Assert.True(user.HasPassword);

        Assert.True(user.LinkGoogleAccount("").IsFailure);
        Assert.True(user.LinkGoogleAccount("google-sub-123").IsSuccess);
        Assert.Equal("google-sub-123", user.GoogleSubject);
    }

    [Fact]
    public void RefreshToken_Lifecycle_ShouldCheckExpirationAndPreventDoubleRevocation()
    {
        var createdAt = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);
        var expiresAt = createdAt.AddDays(30);

        var tokenResult = RefreshToken.Create(
            "abc123hash",
            UserId.New(),
            OrganizationId.New(),
            UserRole.Owner,
            expiresAt,
            createdAt);

        Assert.True(tokenResult.IsSuccess);
        var token = tokenResult.Value;

        Assert.True(token.IsActiveAt(createdAt.AddDays(10)));
        Assert.False(token.IsExpiredAt(createdAt.AddDays(10)));
        Assert.False(token.IsActiveAt(expiresAt));
        Assert.True(token.IsExpiredAt(expiresAt));

        var revokeResult = token.Revoke(createdAt.AddDays(1));
        Assert.True(revokeResult.IsSuccess);
        Assert.False(token.IsActiveAt(createdAt.AddDays(2)));

        var secondRevoke = token.Revoke(createdAt.AddDays(2));
        Assert.True(secondRevoke.IsFailure);
        Assert.Equal(RefreshTokenErrors.AlreadyRevoked, secondRevoke.Error);
    }
}
