using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.InviteTenant;
using Rentura.Application.UnitTests.Auth.Fakes;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Application.UnitTests.Tenants.Fakes;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class InviteTenantCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithValidInputAndSmtp_ShouldPersistHashedTokenSendEmailAndHideInviteUrl()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);
        await dbContext.SaveChangesAsync();

        var ownerId = UserId.New();
        var emailSender = new FakeEmailSender(isSimulated: false);
        var handler = new InviteTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(ownerId, org.Id, UserRole.Owner),
            new FakeRefreshTokenGenerator("invite-token-raw"),
            new FakeTokenHasher(),
            emailSender,
            new FakeClientUrlProvider("http://localhost:5173/"),
            timeProvider);

        var result = await handler.Handle(
            new InviteTenantCommand(
                "  María González  ",
                "  MARIA@Correo.COM "),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.EmailSent);
        Assert.Null(result.Value.InviteUrl);
        Assert.Equal("María González", result.Value.Invitation.Name);
        Assert.Equal("maria@correo.com", result.Value.Invitation.Email);
        Assert.Equal(TenantInvitationState.Pending, result.Value.Invitation.Status);
        Assert.Equal(now.AddDays(7), result.Value.Invitation.ExpiresAt);

        var json = JsonSerializer.Serialize(result.Value);
        Assert.DoesNotContain("InviteUrl", json, StringComparison.OrdinalIgnoreCase);

        var persisted = await dbContext.TenantInvitations.SingleAsync();
        Assert.Equal("sha256::invite-token-raw", persisted.TokenHash);
        Assert.Equal(org.Id, persisted.OrganizationId);
        Assert.Equal(ownerId, persisted.InvitedById);

        var sentMessage = Assert.Single(emailSender.SentMessages);
        Assert.Equal("maria@correo.com", sentMessage.To);
        Assert.Equal("Te invitaron a Rentura", sentMessage.Subject);
        Assert.Contains(
            "http://localhost:5173/aceptar-invitacion?token=invite-token-raw",
            sentMessage.HtmlBody,
            StringComparison.Ordinal);
        Assert.Contains(
            "http://localhost:5173/aceptar-invitacion?token=invite-token-raw",
            sentMessage.TextBody,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_WhenSimulatedDeliveryInDevelopment_ShouldReturnEmailSentFalseAndInviteUrl()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);
        var emailSender = new FakeEmailSender(isSimulated: true);

        var handler = new InviteTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner),
            new FakeRefreshTokenGenerator("dev-token-123"),
            new FakeTokenHasher(),
            emailSender,
            new FakeClientUrlProvider(),
            timeProvider);

        var result = await handler.Handle(
            new InviteTenantCommand(
                "Nuevo Inquilino",
                "nuevo@correo.com"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.EmailSent);
        Assert.Equal(
            "http://localhost:5173/aceptar-invitacion?token=dev-token-123",
            result.Value.InviteUrl);
        Assert.Single(emailSender.SentMessages);
    }

    [Fact]
    public async Task Handle_WhenEmailAlreadyHasActiveTenantOrActiveInvitationInSameOrg_ShouldReturnConflict()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var activeTenant = User.Create(
            Email.Create("activo@correo.com").Value,
            PersonName.Create("Ya Activo").Value).Value;
        activeTenant.AddMembership(orgA.Id, UserRole.Tenant, MembershipStatus.Active);

        var suspendedTenant = User.Create(
            Email.Create("suspendido@correo.com").Value,
            PersonName.Create("Suspendido").Value).Value;
        suspendedTenant.AddMembership(orgA.Id, UserRole.Tenant, MembershipStatus.Suspended);

        var otherOrgTenant = User.Create(
            Email.Create("otraorg@correo.com").Value,
            PersonName.Create("Otra Org").Value).Value;
        otherOrgTenant.AddMembership(orgB.Id, UserRole.Tenant, MembershipStatus.Active);

        dbContext.Users.AddRange(activeTenant, suspendedTenant, otherOrgTenant);

        var ownerId = UserId.New();
        var pendingInvitation = TenantInvitation.Create(
            orgA.Id,
            ownerId,
            Email.Create("pendiente@correo.com").Value,
            PersonName.Create("Pendiente").Value,
            "hash-pendiente",
            now.AddDays(5),
            now).Value;

        var expiredInvitation = TenantInvitation.Create(
            orgA.Id,
            ownerId,
            Email.Create("expirada@correo.com").Value,
            PersonName.Create("Expirada").Value,
            "hash-expirada",
            now.AddDays(-1),
            now.AddDays(-8)).Value;

        dbContext.TenantInvitations.AddRange(pendingInvitation, expiredInvitation);
        await dbContext.SaveChangesAsync();

        var handler = new InviteTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(ownerId, orgA.Id, UserRole.Owner),
            new FakeRefreshTokenGenerator("tok-1", "tok-2", "tok-3"),
            new FakeTokenHasher(),
            new FakeEmailSender(),
            new FakeClientUrlProvider(),
            timeProvider);

        var activeMemberResult = await handler.Handle(
            new InviteTenantCommand("Ya Activo", "activo@correo.com"),
            CancellationToken.None);
        Assert.Equal(TenantErrors.AlreadyActiveTenant, activeMemberResult.Error);

        var activeInviteResult = await handler.Handle(
            new InviteTenantCommand("Pendiente", "pendiente@correo.com"),
            CancellationToken.None);
        Assert.Equal(TenantErrors.ActiveInvitationAlreadyExists, activeInviteResult.Error);

        var otherOrgAllowed = await handler.Handle(
            new InviteTenantCommand("Otra Org", "otraorg@correo.com"),
            CancellationToken.None);
        Assert.True(otherOrgAllowed.IsSuccess);

        var expiredAllowed = await handler.Handle(
            new InviteTenantCommand("Expirada", "expirada@correo.com"),
            CancellationToken.None);
        Assert.True(expiredAllowed.IsSuccess);

        var suspendedAllowed = await handler.Handle(
            new InviteTenantCommand("Suspendido", "suspendido@correo.com"),
            CancellationToken.None);
        Assert.True(suspendedAllowed.IsSuccess);
    }

    [Fact]
    public async Task Handle_WithInvalidNameOrEmail_ShouldReturnValidationError()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new InviteTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner),
            new FakeRefreshTokenGenerator(),
            new FakeTokenHasher(),
            new FakeEmailSender(),
            new FakeClientUrlProvider(),
            new FakeTimeProvider());

        var invalidName = await handler.Handle(
            new InviteTenantCommand("A", "valido@correo.com"),
            CancellationToken.None);
        Assert.Equal(CommonErrors.PersonNameInvalid, invalidName.Error);

        var invalidEmail = await handler.Handle(
            new InviteTenantCommand("Nombre Válido", "correo-invalido"),
            CancellationToken.None);
        Assert.Equal(CommonErrors.EmailInvalid, invalidEmail.Error);
    }
}
