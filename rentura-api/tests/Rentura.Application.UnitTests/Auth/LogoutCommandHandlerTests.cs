using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Auth.Logout;
using Rentura.Application.UnitTests.Auth.Fakes;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;

namespace Rentura.Application.UnitTests.Auth;

public sealed class LogoutCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithActiveRefreshToken_ShouldRevokeAndReturnSuccess()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var tokenHasher = new FakeTokenHasher();
        var token = RefreshToken.Create(
            tokenHasher.Hash("active-token"),
            UserId.New(),
            OrganizationId.New(),
            UserRole.Owner,
            now.AddDays(30),
            now).Value;
        dbContext.RefreshTokens.Add(token);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromHours(2));

        var handler = new LogoutCommandHandler(dbContext, tokenHasher, timeProvider);
        var result = await handler.Handle(new LogoutCommand("active-token"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Success);

        var persisted = await dbContext.RefreshTokens.SingleAsync(t => t.Id == token.Id);
        Assert.Equal(timeProvider.GetUtcNow(), persisted.RevokedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("non-existent-token")]
    public async Task Handle_WithEmptyOrUnknownToken_ShouldSucceedIdempotently(string? refreshToken)
    {
        var timeProvider = new FakeTimeProvider();
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var handler = new LogoutCommandHandler(dbContext, new FakeTokenHasher(), timeProvider);
        var result = await handler.Handle(new LogoutCommand(refreshToken), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Success);
    }
}
