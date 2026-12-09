using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.ResendTenantInvitation;
using Rentura.Application.UnitTests.Auth.Fakes;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Application.UnitTests.Tenants.Fakes;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class ResendTenantInvitationCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithExpiredPendingInvitation_ShouldRevokeOldCreateReplacementAndSendEmail()
    {
        var createdAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(createdAt);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var original = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("nuevo@correo.com").Value,
            PersonName.Create("Nuevo Inquilino").Value,
            "sha256::old-token",
            createdAt.AddDays(7),
            createdAt).Value;
        dbContext.TenantInvitations.Add(original);
        await dbContext.SaveChangesAsync();

        var resendTime = createdAt.AddDays(10);
        timeProvider.SetUtcNow(resendTime);

        var emailSender = new FakeEmailSender(isSimulated: true);
        var handler = new ResendTenantInvitationCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), org.Id, UserRole.Owner),
            new FakeRefreshTokenGenerator("new-raw-token"),
            new FakeTokenHasher(),
            emailSender,
            new FakeClientUrlProvider("https://app.rentura.local"),
            timeProvider);

        var result = await handler.Handle(
            new ResendTenantInvitationCommand(original.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.EmailSent);
        Assert.Equal(
            "https://app.rentura.local/aceptar-invitacion?token=new-raw-token",
            result.Value.InviteUrl);
        Assert.NotEqual(original.Id.Value, result.Value.Invitation.Id);
        Assert.Equal(TenantInvitationState.Pending, result.Value.Invitation.Status);
        Assert.Equal(resendTime.AddDays(7), result.Value.Invitation.ExpiresAt);

        dbContext.ChangeTracker.Clear();
        var allInvitations = await dbContext.TenantInvitations
            .OrderBy(i => i.CreatedAt)
            .ToListAsync();
        Assert.Equal(2, allInvitations.Count);
        Assert.Equal(InvitationStatus.Revoked, allInvitations[0].Status);
        Assert.Equal(resendTime, allInvitations[0].RevokedAt);
        Assert.Equal(InvitationStatus.Pending, allInvitations[1].Status);
        Assert.Equal("sha256::new-raw-token", allInvitations[1].TokenHash);

        Assert.Single(emailSender.SentMessages);
    }

    [Fact]
    public async Task Handle_WhenInvitationIsNotPendingOrBelongsToOtherOrg_ShouldReturnNotPending()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var accepted = TenantInvitation.Create(
            orgA.Id,
            UserId.New(),
            Email.Create("a@correo.com").Value,
            PersonName.Create("Aceptado").Value,
            "hash-accepted",
            now.AddDays(7),
            now).Value;
        accepted.Accept(now.AddHours(1));

        var otherOrg = TenantInvitation.Create(
            orgB.Id,
            UserId.New(),
            Email.Create("b@correo.com").Value,
            PersonName.Create("Otro").Value,
            "hash-other",
            now.AddDays(7),
            now).Value;

        dbContext.TenantInvitations.AddRange(accepted, otherOrg);
        await dbContext.SaveChangesAsync();

        var handler = new ResendTenantInvitationCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), orgA.Id, UserRole.Owner),
            new FakeRefreshTokenGenerator(),
            new FakeTokenHasher(),
            new FakeEmailSender(),
            new FakeClientUrlProvider(),
            timeProvider);

        Assert.Equal(
            TenantInvitationErrors.NotPending,
            (await handler.Handle(new ResendTenantInvitationCommand(accepted.Id), CancellationToken.None)).Error);
        Assert.Equal(
            TenantInvitationErrors.NotPending,
            (await handler.Handle(new ResendTenantInvitationCommand(otherOrg.Id), CancellationToken.None)).Error);
        Assert.Equal(
            TenantInvitationErrors.NotPending,
            (await handler.Handle(new ResendTenantInvitationCommand(Guid.NewGuid()), CancellationToken.None)).Error);
    }
}
