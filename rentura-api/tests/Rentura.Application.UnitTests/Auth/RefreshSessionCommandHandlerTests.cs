using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Auth.Common;
using Rentura.Application.Features.Auth.RefreshSession;
using Rentura.Application.UnitTests.Auth.Fakes;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;

namespace Rentura.Application.UnitTests.Auth;

public sealed class RefreshSessionCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithValidRefreshToken_ShouldRotateTokenAndReturnNewSession()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var user = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value,
            "hash").Value;
        user.AddMembership(org.Id, UserRole.Owner, MembershipStatus.Active);
        dbContext.Users.Add(user);

        var tokenHasher = new FakeTokenHasher();
        var oldToken = RefreshToken.Create(
            tokenHasher.Hash("old-refresh-token"),
            user.Id,
            org.Id,
            UserRole.Owner,
            now.AddDays(30),
            now).Value;
        dbContext.RefreshTokens.Add(oldToken);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromDays(2));

        var handler = new RefreshSessionCommandHandler(
            dbContext,
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator("new-refresh-token"),
            tokenHasher,
            timeProvider);

        var result = await handler.Handle(
            new RefreshSessionCommand("old-refresh-token"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("new-refresh-token", result.Value.RefreshToken);
        Assert.Equal($"access:{user.Id.Value}:{org.Id.Value}:Owner", result.Value.AccessToken);
        Assert.Equal("Rentura Demo", result.Value.User.OrganizationName);

        var tokens = await dbContext.RefreshTokens.ToListAsync();
        Assert.Equal(2, tokens.Count);

        var persistedOld = tokens.Single(t => t.Id == oldToken.Id);
        Assert.Equal(timeProvider.GetUtcNow(), persistedOld.RevokedAt);

        var persistedNew = tokens.Single(t => t.Id != oldToken.Id);
        Assert.Equal("sha256::new-refresh-token", persistedNew.TokenHash);
        Assert.Equal(timeProvider.GetUtcNow().AddDays(30), persistedNew.ExpiresAt);
        Assert.Null(persistedNew.RevokedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_WhenMissingToken_ShouldReturnValidationError(string? token)
    {
        await using var dbContext = TestDbContextFactory.Create();
        var timeProvider = new FakeTimeProvider();

        var handler = new RefreshSessionCommandHandler(
            dbContext,
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator(),
            new FakeTokenHasher(),
            timeProvider);

        var result = await handler.Handle(new RefreshSessionCommand(token), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthErrors.MissingRefreshToken, result.Error);
    }

    [Fact]
    public async Task Handle_WhenTokenExpiredOrRevokedOrUnknown_ShouldReturnSessionExpired()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var user = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value,
            "hash").Value;
        user.AddMembership(org.Id, UserRole.Owner, MembershipStatus.Active);
        dbContext.Users.Add(user);

        var tokenHasher = new FakeTokenHasher();
        var revokedToken = RefreshToken.Create(
            tokenHasher.Hash("revoked-token"),
            user.Id,
            org.Id,
            UserRole.Owner,
            now.AddDays(30),
            now).Value;
        revokedToken.Revoke(now.AddMinutes(1));

        var expiringToken = RefreshToken.Create(
            tokenHasher.Hash("expiring-token"),
            user.Id,
            org.Id,
            UserRole.Owner,
            now.AddDays(30),
            now).Value;

        dbContext.RefreshTokens.AddRange(revokedToken, expiringToken);
        await dbContext.SaveChangesAsync();

        var handler = new RefreshSessionCommandHandler(
            dbContext,
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator(),
            tokenHasher,
            timeProvider);

        Assert.Equal(
            AuthErrors.SessionExpired,
            (await handler.Handle(new RefreshSessionCommand("unknown-token"), CancellationToken.None)).Error);

        Assert.Equal(
            AuthErrors.SessionExpired,
            (await handler.Handle(new RefreshSessionCommand("revoked-token"), CancellationToken.None)).Error);

        timeProvider.Advance(TimeSpan.FromDays(30));

        Assert.Equal(
            AuthErrors.SessionExpired,
            (await handler.Handle(new RefreshSessionCommand("expiring-token"), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Handle_WhenMembershipIsNoLongerActive_ShouldReturnNoActiveOrganization()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var user = User.Create(
            Email.Create("tenant@rentura.local").Value,
            PersonName.Create("Sam Inquilino").Value,
            "hash").Value;
        user.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Suspended);
        dbContext.Users.Add(user);

        var tokenHasher = new FakeTokenHasher();
        var token = RefreshToken.Create(
            tokenHasher.Hash("valid-token"),
            user.Id,
            org.Id,
            UserRole.Tenant,
            now.AddDays(30),
            now).Value;
        dbContext.RefreshTokens.Add(token);
        await dbContext.SaveChangesAsync();

        var handler = new RefreshSessionCommandHandler(
            dbContext,
            new FakeAccessTokenIssuer(timeProvider),
            new FakeRefreshTokenGenerator(),
            tokenHasher,
            timeProvider);

        var result = await handler.Handle(new RefreshSessionCommand("valid-token"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthErrors.NoActiveOrganization, result.Error);
    }
}
