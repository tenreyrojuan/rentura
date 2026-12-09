using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Auth.Common;
using Rentura.Application.Features.Auth.Login;
using Rentura.Application.UnitTests.Auth.Fakes;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;

namespace Rentura.Application.UnitTests.Auth;

public sealed class LoginCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithValidOwnerCredentials_ShouldIssueSessionAndPersistRefreshToken()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var firstOrg = Organization.Create("Alquileres Norte", Slug.Create("alquileres-norte").Value).Value;
        var secondOrg = Organization.Create("Alquileres Sur", Slug.Create("alquileres-sur").Value).Value;
        dbContext.Organizations.AddRange(firstOrg, secondOrg);

        var passwordHasher = new FakePasswordHasher();
        var user = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value,
            passwordHasher.Hash("Rentura-Owner-2026!")).Value;
        user.AddMembership(firstOrg.Id, UserRole.Owner, MembershipStatus.Active);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromMinutes(5));
        user.AddMembership(secondOrg.Id, UserRole.Owner, MembershipStatus.Active);
        await dbContext.SaveChangesAsync();

        var handler = new LoginCommandHandler(
            dbContext,
            passwordHasher,
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator("plain-refresh-1"),
            new FakeTokenHasher(),
            timeProvider);

        var result = await handler.Handle(
            new LoginCommand("  OWNER@Rentura.LOCAL ", "Rentura-Owner-2026!", "OWNER"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal($"access:{user.Id.Value}:{firstOrg.Id.Value}:Owner", result.Value.AccessToken);
        Assert.Equal("plain-refresh-1", result.Value.RefreshToken);
        Assert.Equal(user.Id.Value, result.Value.User.Id);
        Assert.Equal("owner@rentura.local", result.Value.User.Email);
        Assert.Equal("Alex Propietario", result.Value.User.Name);
        Assert.Equal(UserRole.Owner, result.Value.User.Role);
        Assert.Equal(firstOrg.Id.Value, result.Value.User.OrganizationId);
        Assert.Equal("Alquileres Norte", result.Value.User.OrganizationName);

        var storedToken = await dbContext.RefreshTokens.SingleAsync();
        Assert.Equal("sha256::plain-refresh-1", storedToken.TokenHash);
        Assert.Equal(user.Id, storedToken.UserId);
        Assert.Equal(firstOrg.Id, storedToken.OrganizationId);
        Assert.Equal(UserRole.Owner, storedToken.Role);
        Assert.Equal(timeProvider.GetUtcNow().AddDays(30), storedToken.ExpiresAt);
        Assert.Null(storedToken.RevokedAt);
    }

    [Theory]
    [InlineData(null, "pass", "OWNER")]
    [InlineData("owner@rentura.local", "", "OWNER")]
    [InlineData("owner@rentura.local", "pass", null)]
    [InlineData("owner@rentura.local", "pass", "ADMIN")]
    [InlineData("owner@rentura.local", "pass", "Owner")]
    public async Task Handle_WithMissingOrInvalidFields_ShouldReturnMissingLoginCredentials(
        string? email,
        string? password,
        string? role)
    {
        await using var dbContext = TestDbContextFactory.Create();
        var timeProvider = new FakeTimeProvider();

        var handler = new LoginCommandHandler(
            dbContext,
            new FakePasswordHasher(),
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator(),
            new FakeTokenHasher(),
            timeProvider);

        var result = await handler.Handle(new LoginCommand(email, password, role), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthErrors.MissingLoginCredentials, result.Error);
    }

    [Fact]
    public async Task Handle_WithWrongPasswordOrUnknownUser_ShouldReturnInvalidCredentials()
    {
        var timeProvider = new FakeTimeProvider();
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var passwordHasher = new FakePasswordHasher();
        var user = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value,
            passwordHasher.Hash("correct-pass")).Value;
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var handler = new LoginCommandHandler(
            dbContext,
            passwordHasher,
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator(),
            new FakeTokenHasher(),
            timeProvider);

        var wrongPassword = await handler.Handle(
            new LoginCommand("owner@rentura.local", "wrong-pass", "OWNER"),
            CancellationToken.None);
        Assert.Equal(AuthErrors.InvalidCredentials, wrongPassword.Error);

        var unknownUser = await handler.Handle(
            new LoginCommand("nobody@rentura.local", "correct-pass", "OWNER"),
            CancellationToken.None);
        Assert.Equal(AuthErrors.InvalidCredentials, unknownUser.Error);

        var malformedEmail = await handler.Handle(
            new LoginCommand("not-an-email", "correct-pass", "OWNER"),
            CancellationToken.None);
        Assert.Equal(AuthErrors.InvalidCredentials, malformedEmail.Error);
    }

    [Fact]
    public async Task Handle_WhenMembershipIsSuspendedOrDifferentRole_ShouldReturnRoleNotAllowed()
    {
        var timeProvider = new FakeTimeProvider();
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var passwordHasher = new FakePasswordHasher();
        var user = User.Create(
            Email.Create("sam@rentura.local").Value,
            PersonName.Create("Sam Inquilino").Value,
            passwordHasher.Hash("Rentura-Tenant-2026!")).Value;
        user.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Suspended);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var handler = new LoginCommandHandler(
            dbContext,
            passwordHasher,
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator(),
            new FakeTokenHasher(),
            timeProvider);

        var suspendedResult = await handler.Handle(
            new LoginCommand("sam@rentura.local", "Rentura-Tenant-2026!", "TENANT"),
            CancellationToken.None);
        Assert.Equal(AuthErrors.RoleNotAllowed, suspendedResult.Error);

        user.ActivateMembership(org.Id);
        await dbContext.SaveChangesAsync();

        var wrongRoleResult = await handler.Handle(
            new LoginCommand("sam@rentura.local", "Rentura-Tenant-2026!", "OWNER"),
            CancellationToken.None);
        Assert.Equal(AuthErrors.RoleNotAllowed, wrongRoleResult.Error);
    }
}
