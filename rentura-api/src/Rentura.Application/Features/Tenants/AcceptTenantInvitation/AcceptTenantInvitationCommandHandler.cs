using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Tenants;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.AcceptTenantInvitation;

internal sealed class AcceptTenantInvitationCommandHandler
    : ICommandHandler<AcceptTenantInvitationCommand, AcceptTenantInvitationResponse>
{
    private const int MaxTokenLength = 200;
    private const int MinPasswordLength = 8;
    private const int MaxPasswordLength = 128;

    private readonly RenturaDbContext _dbContext;
    private readonly ITokenHasher _tokenHasher;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _timeProvider;

    public AcceptTenantInvitationCommandHandler(
        RenturaDbContext dbContext,
        ITokenHasher tokenHasher,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(tokenHasher);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _tokenHasher = tokenHasher;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
    }

    public async Task<Result<AcceptTenantInvitationResponse>> Handle(
        AcceptTenantInvitationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Token) || command.Token.Length > MaxTokenLength)
        {
            return TenantErrors.InvalidInvitationToken;
        }

        var hasPasswordInput = !string.IsNullOrEmpty(command.Password);
        if (hasPasswordInput &&
            (string.IsNullOrWhiteSpace(command.Password) ||
             command.Password!.Length < MinPasswordLength ||
             command.Password.Length > MaxPasswordLength))
        {
            return TenantErrors.InvalidPassword;
        }

        var tokenHash = _tokenHasher.Hash(command.Token);
        var utcNow = _timeProvider.GetUtcNow();
        var isRelational = _dbContext.Database.IsRelational();

        var invitation = isRelational
            ? await _dbContext.TenantInvitations
                .AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken)
            : await _dbContext.TenantInvitations
                .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);

        if (invitation is null ||
            invitation.Status != InvitationStatus.Pending ||
            invitation.ExpiresAt <= utcNow)
        {
            return TenantErrors.InvitationNotFoundOrExpired;
        }

        var existingUser = await _dbContext.Users
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(candidate => candidate.Email == invitation.Email, cancellationToken);

        if (existingUser is null && !hasPasswordInput)
        {
            return TenantErrors.PasswordRequiredForNewAccount;
        }

        string? passwordHash = null;
        if (hasPasswordInput && (existingUser is null || !existingUser.HasPassword))
        {
            passwordHash = _passwordHasher.Hash(command.Password!);
        }

        if (isRelational)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var acceptResult = invitation.Accept(utcNow);
            if (acceptResult.IsFailure)
            {
                return acceptResult.Error;
            }

            var claimedRows = await _dbContext.TenantInvitations
                .Where(candidate =>
                    candidate.Id == invitation.Id &&
                    candidate.Status == InvitationStatus.Pending &&
                    candidate.ExpiresAt > utcNow)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(candidate => candidate.Status, InvitationStatus.Accepted)
                        .SetProperty(candidate => candidate.AcceptedAt, utcNow),
                    cancellationToken);

            if (claimedRows != 1)
            {
                return TenantInvitationErrors.InvalidOrExpired;
            }

            var membershipResult = ApplyUserAndMembership(invitation, existingUser, passwordHash);
            if (membershipResult.IsFailure)
            {
                return membershipResult.Error;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new AcceptTenantInvitationResponse(invitation.Email.Value);
        }

        var inMemoryMembershipResult = ApplyUserAndMembership(invitation, existingUser, passwordHash);
        if (inMemoryMembershipResult.IsFailure)
        {
            return inMemoryMembershipResult.Error;
        }

        var inMemoryAcceptResult = invitation.Accept(utcNow);
        if (inMemoryAcceptResult.IsFailure)
        {
            return inMemoryAcceptResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new AcceptTenantInvitationResponse(invitation.Email.Value);
    }

    private Result ApplyUserAndMembership(
        TenantInvitation invitation,
        User? existingUser,
        string? passwordHash)
    {
        if (existingUser is null)
        {
            var userResult = User.Create(invitation.Email, invitation.Name, passwordHash);
            if (userResult.IsFailure)
            {
                return userResult.Error;
            }

            var user = userResult.Value;
            var membershipResult = user.ActivateTenantMembership(invitation.OrganizationId);
            if (membershipResult.IsFailure)
            {
                return membershipResult.Error;
            }

            _dbContext.Users.Add(user);
            return Result.Success();
        }

        if (!existingUser.HasPassword && passwordHash is not null)
        {
            var passwordResult = existingUser.SetPasswordHash(passwordHash);
            if (passwordResult.IsFailure)
            {
                return passwordResult.Error;
            }
        }

        var activationResult = existingUser.ActivateTenantMembership(invitation.OrganizationId);
        return activationResult.IsFailure
            ? activationResult.Error
            : Result.Success();
    }
}
