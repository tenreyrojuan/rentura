using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.AcceptTenantInvitation;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.UnitTests.Auth.Fakes;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class AcceptTenantInvitationCommandHandlerTests
{
    [Fact]
    public async Task Handle_ForNewUser_ShouldCreateUserWithPasswordActivateMembershipAndAcceptInvitation()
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
            "sha256::raw-accept-token",
            now.AddDays(7),
            now).Value;
        dbContext.TenantInvitations.Add(invitation);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromHours(5));
        var passwordHasher = new FakePasswordHasher();
        var handler = new AcceptTenantInvitationCommandHandler(
            dbContext,
            new FakeTokenHasher(),
            passwordHasher,
            timeProvider);

        var result = await handler.Handle(
            new AcceptTenantInvitationCommand("raw-accept-token", "Rentura-Tenant-2026!"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("nuevo@correo.com", result.Value.Email);

        dbContext.ChangeTracker.Clear();

        var persistedUser = await dbContext.Users
            .Include(user => user.Memberships)
            .SingleAsync(user => user.Email == invitation.Email);
        Assert.Equal("Nuevo Inquilino", persistedUser.Name.Value);
        Assert.Equal(passwordHasher.Hash("Rentura-Tenant-2026!"), persistedUser.PasswordHash);

        var membership = Assert.Single(persistedUser.Memberships);
        Assert.Equal(org.Id, membership.OrganizationId);
        Assert.Equal(UserRole.Tenant, membership.Role);
        Assert.Equal(MembershipStatus.Active, membership.Status);

        var persistedInvitation = await dbContext.TenantInvitations.SingleAsync(i => i.Id == invitation.Id);
        Assert.Equal(InvitationStatus.Accepted, persistedInvitation.Status);
        Assert.Equal(now.AddHours(5), persistedInvitation.AcceptedAt);
    }

    [Fact]
    public async Task Handle_ForExistingUserWithEmptyPasswordInput_ShouldAddOrReactivateMembershipAndPreserveExistingPassword()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var existingUser = User.Create(
            Email.Create("existente@correo.com").Value,
            PersonName.Create("Usuario Existente").Value,
            "hash::original-password").Value;
        existingUser.AddMembership(orgA.Id, UserRole.Tenant, MembershipStatus.Active);
        existingUser.AddMembership(orgB.Id, UserRole.Tenant, MembershipStatus.Suspended);
        dbContext.Users.Add(existingUser);

        var invitationForOrgB = TenantInvitation.Create(
            orgB.Id,
            UserId.New(),
            existingUser.Email,
            PersonName.Create("Usuario Existente").Value,
            "sha256::reactivate-token",
            now.AddDays(7),
            now).Value;
        dbContext.TenantInvitations.Add(invitationForOrgB);
        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var handler = new AcceptTenantInvitationCommandHandler(
            dbContext,
            new FakeTokenHasher(),
            new FakePasswordHasher(),
            timeProvider);

        var result = await handler.Handle(
            new AcceptTenantInvitationCommand("reactivate-token", string.Empty),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("existente@correo.com", result.Value.Email);

        dbContext.ChangeTracker.Clear();
        var reloadedUser = await dbContext.Users
            .Include(user => user.Memberships)
            .SingleAsync(user => user.Id == existingUser.Id);
        Assert.Equal("hash::original-password", reloadedUser.PasswordHash);
        var membershipInOrgB = Assert.Single(reloadedUser.Memberships, m => m.OrganizationId == orgB.Id);
        Assert.Equal(UserRole.Tenant, membershipInOrgB.Role);
        Assert.Equal(MembershipStatus.Active, membershipInOrgB.Status);
    }

    [Fact]
    public async Task Handle_ForExistingUserWithoutPasswordAndNewOrg_ShouldSetPasswordWhenProvidedAndCreateMembership()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var googleUser = User.Create(
            Email.Create("google@correo.com").Value,
            PersonName.Create("Usuario Google").Value,
            passwordHash: null,
            googleSubject: "google-sub-1").Value;
        dbContext.Users.Add(googleUser);

        var invitation = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            googleUser.Email,
            googleUser.Name,
            "sha256::google-token",
            now.AddDays(7),
            now).Value;
        dbContext.TenantInvitations.Add(invitation);
        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var passwordHasher = new FakePasswordHasher();
        var handler = new AcceptTenantInvitationCommandHandler(
            dbContext,
            new FakeTokenHasher(),
            passwordHasher,
            timeProvider);

        var result = await handler.Handle(
            new AcceptTenantInvitationCommand("google-token", "NuevaClave-2026!"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);

        dbContext.ChangeTracker.Clear();
        var reloadedUser = await dbContext.Users
            .Include(user => user.Memberships)
            .SingleAsync(user => user.Id == googleUser.Id);
        Assert.Equal(passwordHasher.Hash("NuevaClave-2026!"), reloadedUser.PasswordHash);
        var membership = Assert.Single(reloadedUser.Memberships);
        Assert.Equal(org.Id, membership.OrganizationId);
        Assert.Equal(UserRole.Tenant, membership.Role);
        Assert.Equal(MembershipStatus.Active, membership.Status);
    }

    [Fact]
    public async Task Handle_WhenExistingUserAlreadyHasActiveMembershipInSameOrg_ShouldReturnConflictAndLeaveInvitationPending()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var existingUser = User.Create(
            Email.Create("activo@correo.com").Value,
            PersonName.Create("Ya Activo").Value,
            "hash::pass").Value;
        existingUser.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.Add(existingUser);

        var invitation = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            existingUser.Email,
            existingUser.Name,
            "sha256::dup-token",
            now.AddDays(7),
            now).Value;
        dbContext.TenantInvitations.Add(invitation);
        await dbContext.SaveChangesAsync();

        var handler = new AcceptTenantInvitationCommandHandler(
            dbContext,
            new FakeTokenHasher(),
            new FakePasswordHasher(),
            timeProvider);

        var result = await handler.Handle(
            new AcceptTenantInvitationCommand("dup-token", null),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.MembershipAlreadyExists, result.Error);

        dbContext.ChangeTracker.Clear();
        var persistedInvitation = await dbContext.TenantInvitations.SingleAsync(i => i.Id == invitation.Id);
        Assert.Equal(InvitationStatus.Pending, persistedInvitation.Status);
    }

    [Fact]
    public async Task Handle_WithValidationOrExpirationFailures_ShouldReturnExpectedErrors()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var validInvitation = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("nuevo@correo.com").Value,
            PersonName.Create("Nuevo Inquilino").Value,
            "sha256::valid-token",
            now.AddDays(7),
            now).Value;

        var expiredInvitation = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("exp@correo.com").Value,
            PersonName.Create("Expirada").Value,
            "sha256::expired-token",
            now.AddDays(1),
            now).Value;

        dbContext.TenantInvitations.AddRange(validInvitation, expiredInvitation);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromDays(2));
        var handler = new AcceptTenantInvitationCommandHandler(
            dbContext,
            new FakeTokenHasher(),
            new FakePasswordHasher(),
            timeProvider);

        Assert.Equal(
            TenantErrors.InvalidInvitationToken,
            (await handler.Handle(new AcceptTenantInvitationCommand(" ", "Password123"), CancellationToken.None)).Error);

        Assert.Equal(
            TenantErrors.InvalidPassword,
            (await handler.Handle(new AcceptTenantInvitationCommand("valid-token", "short"), CancellationToken.None)).Error);

        Assert.Equal(
            TenantErrors.InvalidPassword,
            (await handler.Handle(new AcceptTenantInvitationCommand("valid-token", "        "), CancellationToken.None)).Error);

        Assert.Equal(
            TenantErrors.InvalidPassword,
            (await handler.Handle(new AcceptTenantInvitationCommand("valid-token", new string('p', 129)), CancellationToken.None)).Error);

        Assert.Equal(
            TenantErrors.PasswordRequiredForNewAccount,
            (await handler.Handle(new AcceptTenantInvitationCommand("valid-token", ""), CancellationToken.None)).Error);

        Assert.Equal(
            TenantErrors.InvitationNotFoundOrExpired,
            (await handler.Handle(new AcceptTenantInvitationCommand("expired-token", "Password123"), CancellationToken.None)).Error);
    }
}
