using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.RevokeTenantInvitation;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class RevokeTenantInvitationCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithPendingInvitationInCurrentOrg_ShouldRevokeAndReturnSuccessTrue()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var invitation = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("nuevo@correo.com").Value,
            PersonName.Create("Nuevo Inquilino").Value,
            "hash-1",
            now.AddDays(7),
            now).Value;
        dbContext.TenantInvitations.Add(invitation);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromHours(3));
        var handler = new RevokeTenantInvitationCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), org.Id, UserRole.Owner),
            timeProvider);

        var result = await handler.Handle(
            new RevokeTenantInvitationCommand(invitation.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Success);

        dbContext.ChangeTracker.Clear();
        var persisted = await dbContext.TenantInvitations.SingleAsync(i => i.Id == invitation.Id);
        Assert.Equal(InvitationStatus.Revoked, persisted.Status);
        Assert.Equal(now.AddHours(3), persisted.RevokedAt);

        var secondAttempt = await handler.Handle(
            new RevokeTenantInvitationCommand(invitation.Id),
            CancellationToken.None);
        Assert.True(secondAttempt.IsFailure);
        Assert.Equal(TenantInvitationErrors.NotPending, secondAttempt.Error);
    }

    [Fact]
    public async Task Handle_WhenInvitationBelongsToOtherOrgOrDoesNotExist_ShouldReturnNotPending()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var invitationB = TenantInvitation.Create(
            orgB.Id,
            UserId.New(),
            Email.Create("otro@correo.com").Value,
            PersonName.Create("Otro").Value,
            "hash-b",
            now.AddDays(7),
            now).Value;
        dbContext.TenantInvitations.Add(invitationB);
        await dbContext.SaveChangesAsync();

        var handler = new RevokeTenantInvitationCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), orgA.Id, UserRole.Owner),
            timeProvider);

        Assert.Equal(
            TenantInvitationErrors.NotPending,
            (await handler.Handle(new RevokeTenantInvitationCommand(invitationB.Id), CancellationToken.None)).Error);
        Assert.Equal(
            TenantInvitationErrors.NotPending,
            (await handler.Handle(new RevokeTenantInvitationCommand(Guid.NewGuid()), CancellationToken.None)).Error);
    }
}
