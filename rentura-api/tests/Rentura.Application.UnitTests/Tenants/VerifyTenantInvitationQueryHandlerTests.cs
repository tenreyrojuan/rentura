using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.VerifyTenantInvitation;
using Rentura.Application.UnitTests.Auth.Fakes;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class VerifyTenantInvitationQueryHandlerTests
{
    [Fact]
    public async Task Handle_WithValidPendingToken_ShouldReturnDetailsAndAccountExistsFlag()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var newUserInvite = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("nuevo@correo.com").Value,
            PersonName.Create("Nuevo Inquilino").Value,
            "sha256::token-nuevo",
            now.AddDays(7),
            now).Value;

        var existingUser = User.Create(
            Email.Create("existente@correo.com").Value,
            PersonName.Create("Usuario Existente").Value,
            "hashed").Value;

        var existingUserInvite = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            existingUser.Email,
            PersonName.Create("Usuario Existente").Value,
            "sha256::token-existente",
            now.AddDays(7),
            now).Value;

        dbContext.Users.Add(existingUser);
        dbContext.TenantInvitations.AddRange(newUserInvite, existingUserInvite);
        await dbContext.SaveChangesAsync();

        var handler = new VerifyTenantInvitationQueryHandler(
            dbContext,
            new FakeTokenHasher(),
            timeProvider);

        var newResult = await handler.Handle(
            new VerifyTenantInvitationQuery("token-nuevo"),
            CancellationToken.None);
        Assert.True(newResult.IsSuccess);
        Assert.Equal(newUserInvite.Id.Value, newResult.Value.Id);
        Assert.Equal("nuevo@correo.com", newResult.Value.Email);
        Assert.Equal("Nuevo Inquilino", newResult.Value.Name);
        Assert.False(newResult.Value.AccountExists);
        Assert.Equal(now.AddDays(7), newResult.Value.ExpiresAt);

        var existingResult = await handler.Handle(
            new VerifyTenantInvitationQuery("token-existente"),
            CancellationToken.None);
        Assert.True(existingResult.IsSuccess);
        Assert.True(existingResult.Value.AccountExists);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_WithMissingToken_ShouldReturnInvalidInvitationToken(string? token)
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new VerifyTenantInvitationQueryHandler(
            dbContext,
            new FakeTokenHasher(),
            new FakeTimeProvider());

        var result = await handler.Handle(new VerifyTenantInvitationQuery(token), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(TenantErrors.InvalidInvitationToken, result.Error);
    }

    [Fact]
    public async Task Handle_WithTooLongExpiredRevokedAcceptedOrUnknownToken_ShouldReturnExpectedError()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var expired = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("exp@correo.com").Value,
            PersonName.Create("Expirada").Value,
            "sha256::token-exp",
            now.AddDays(7),
            now).Value;

        var revoked = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("rev@correo.com").Value,
            PersonName.Create("Revocada").Value,
            "sha256::token-rev",
            now.AddDays(7),
            now).Value;
        revoked.Revoke(now.AddHours(1));

        var accepted = TenantInvitation.Create(
            org.Id,
            UserId.New(),
            Email.Create("acc@correo.com").Value,
            PersonName.Create("Aceptada").Value,
            "sha256::token-acc",
            now.AddDays(7),
            now).Value;
        accepted.Accept(now.AddHours(1));

        dbContext.TenantInvitations.AddRange(expired, revoked, accepted);
        await dbContext.SaveChangesAsync();

        timeProvider.SetUtcNow(now.AddDays(7));
        var handler = new VerifyTenantInvitationQueryHandler(
            dbContext,
            new FakeTokenHasher(),
            timeProvider);

        Assert.Equal(
            TenantErrors.InvalidInvitationToken,
            (await handler.Handle(new VerifyTenantInvitationQuery(new string('x', 201)), CancellationToken.None)).Error);
        Assert.Equal(
            TenantErrors.InvitationNotFoundOrExpired,
            (await handler.Handle(new VerifyTenantInvitationQuery("token-exp"), CancellationToken.None)).Error);
        Assert.Equal(
            TenantErrors.InvitationNotFoundOrExpired,
            (await handler.Handle(new VerifyTenantInvitationQuery("token-rev"), CancellationToken.None)).Error);
        Assert.Equal(
            TenantErrors.InvitationNotFoundOrExpired,
            (await handler.Handle(new VerifyTenantInvitationQuery("token-acc"), CancellationToken.None)).Error);
        Assert.Equal(
            TenantErrors.InvitationNotFoundOrExpired,
            (await handler.Handle(new VerifyTenantInvitationQuery("token-desconocido"), CancellationToken.None)).Error);
    }
}
