using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.ListTenantInvitations;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class ListTenantInvitationsQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldFilterByOrganizationOrderByCreatedAtDescAndComputeExpiredState()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var inviterId = UserId.New();

        var expiredPending = TenantInvitation.Create(
            orgA.Id,
            inviterId,
            Email.Create("expirada@rentura.local").Value,
            PersonName.Create("Expirada Uno").Value,
            "hash-expirada",
            now.AddDays(7),
            now).Value;

        var accepted = TenantInvitation.Create(
            orgA.Id,
            inviterId,
            Email.Create("aceptada@rentura.local").Value,
            PersonName.Create("Aceptada Dos").Value,
            "hash-aceptada",
            now.AddDays(10),
            now.AddDays(1)).Value;
        accepted.Accept(now.AddDays(2));

        var activePending = TenantInvitation.Create(
            orgA.Id,
            inviterId,
            Email.Create("vigente@rentura.local").Value,
            PersonName.Create("Vigente Tres").Value,
            "hash-vigente",
            now.AddDays(15),
            now.AddDays(8)).Value;

        var otherOrgInvitation = TenantInvitation.Create(
            orgB.Id,
            inviterId,
            Email.Create("otra@rentura.local").Value,
            PersonName.Create("Otra Org").Value,
            "hash-otra",
            now.AddDays(15),
            now.AddDays(8)).Value;

        dbContext.TenantInvitations.AddRange(
            expiredPending,
            accepted,
            activePending,
            otherOrgInvitation);
        await dbContext.SaveChangesAsync();

        timeProvider.SetUtcNow(now.AddDays(9));

        var handler = new ListTenantInvitationsQueryHandler(
            dbContext,
            new FakeCurrentUser(inviterId, orgA.Id, UserRole.Owner),
            timeProvider);

        var result = await handler.Handle(new ListTenantInvitationsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.Count);

        Assert.Equal(activePending.Id.Value, result.Value[0].Id);
        Assert.Equal(TenantInvitationState.Pending, result.Value[0].Status);

        Assert.Equal(accepted.Id.Value, result.Value[1].Id);
        Assert.Equal(TenantInvitationState.Accepted, result.Value[1].Status);

        Assert.Equal(expiredPending.Id.Value, result.Value[2].Id);
        Assert.Equal(TenantInvitationState.Expired, result.Value[2].Status);
    }

    [Fact]
    public async Task Handle_WhenUnauthenticated_ShouldReturnUnauthorized()
    {
        var timeProvider = new FakeTimeProvider();
        await using var dbContext = TestDbContextFactory.Create(timeProvider);
        var handler = new ListTenantInvitationsQueryHandler(
            dbContext,
            new FakeCurrentUser(),
            timeProvider);

        var result = await handler.Handle(new ListTenantInvitationsQuery(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(TenantErrors.Unauthorized, result.Error);
    }
}
