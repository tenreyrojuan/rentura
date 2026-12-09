using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public sealed class User : AggregateRoot<UserId>, IAuditableEntity
{
    public const int MaxAvatarUrlLength = 2048;
    public const int MaxGoogleSubjectLength = 255;

    private readonly List<Membership> _memberships = [];

    private User()
    {
        Email = null!;
        Name = null!;
    }

    private User(
        UserId id,
        Email email,
        PersonName name,
        string? passwordHash,
        string? avatarUrl,
        string? googleSubject)
        : base(id)
    {
        Email = email;
        Name = name;
        PasswordHash = passwordHash;
        AvatarUrl = avatarUrl;
        GoogleSubject = googleSubject;
    }

    public Email Email { get; private set; }

    public PersonName Name { get; private set; }

    public string? AvatarUrl { get; private set; }

    public string? PasswordHash { get; private set; }

    public string? GoogleSubject { get; private set; }

    public IReadOnlyCollection<Membership> Memberships => _memberships.AsReadOnly();

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool HasPassword => !string.IsNullOrWhiteSpace(PasswordHash);

    public static Result<User> Create(
        Email email,
        PersonName name,
        string? passwordHash = null,
        string? avatarUrl = null,
        string? googleSubject = null)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(name);

        var avatarCheck = NormalizeAvatarUrl(avatarUrl);
        if (avatarCheck.IsFailure)
        {
            return avatarCheck.Error;
        }

        var googleCheck = NormalizeOptionalGoogleSubject(googleSubject);
        if (googleCheck.IsFailure)
        {
            return googleCheck.Error;
        }

        var normalizedPasswordHash = string.IsNullOrWhiteSpace(passwordHash)
            ? null
            : passwordHash;

        return new User(
            UserId.New(),
            email,
            name,
            normalizedPasswordHash,
            avatarCheck.Value,
            googleCheck.Value);
    }

    public Result UpdateProfile(PersonName name, string? avatarUrl = null)
    {
        ArgumentNullException.ThrowIfNull(name);

        var avatarCheck = NormalizeAvatarUrl(avatarUrl);
        if (avatarCheck.IsFailure)
        {
            return avatarCheck.Error;
        }

        Name = name;
        AvatarUrl = avatarCheck.Value;
        return Result.Success();
    }

    public void Rename(PersonName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }

    public Result SetPasswordHash(string? passwordHash)
    {
        var check = Guard.AgainstNullOrWhiteSpace(passwordHash, UserErrors.InvalidPasswordHash);
        if (check.IsFailure)
        {
            return check.Error;
        }

        PasswordHash = passwordHash!;
        return Result.Success();
    }

    public Result LinkGoogleAccount(string? googleSubject)
    {
        var check = Guard.AgainstNullOrWhiteSpace(googleSubject, UserErrors.InvalidGoogleSubject);
        if (check.IsFailure)
        {
            return check.Error;
        }

        var normalized = googleSubject!.Trim();
        if (normalized.Length > MaxGoogleSubjectLength)
        {
            return UserErrors.InvalidGoogleSubject;
        }

        GoogleSubject = normalized;
        return Result.Success();
    }

    public Result<Membership> AddMembership(
        OrganizationId organizationId,
        UserRole role,
        MembershipStatus status = MembershipStatus.Active)
    {
        var validation = Guard.FirstFailureOrSuccess(
            Guard.Against(organizationId == default, UserErrors.InvalidOrganization),
            Guard.Against(!Enum.IsDefined(role), UserErrors.InvalidRole),
            Guard.Against(!Enum.IsDefined(status), UserErrors.InvalidMembershipStatus));

        if (validation.IsFailure)
        {
            return validation.Error;
        }

        var existing = _memberships.FirstOrDefault(m => m.OrganizationId == organizationId);
        if (existing is not null)
        {
            return UserErrors.MembershipAlreadyExists;
        }

        var membership = Membership.Create(organizationId, Id, role, status);
        _memberships.Add(membership);
        return membership;
    }

    public Result<Membership> ActivateTenantMembership(OrganizationId organizationId)
    {
        if (organizationId == default)
        {
            return UserErrors.InvalidOrganization;
        }

        var existing = _memberships.FirstOrDefault(m => m.OrganizationId == organizationId);
        if (existing is not null)
        {
            if (existing.Status == MembershipStatus.Active)
            {
                return UserErrors.MembershipAlreadyExists;
            }

            existing.ActivateAsTenant();
            return existing;
        }

        var membership = Membership.Create(organizationId, Id, UserRole.Tenant, MembershipStatus.Active);
        _memberships.Add(membership);
        return membership;
    }

    public Result SuspendMembership(OrganizationId organizationId) =>
        UpdateMembershipStatus(organizationId, MembershipStatus.Suspended);

    public Result ActivateMembership(OrganizationId organizationId) =>
        UpdateMembershipStatus(organizationId, MembershipStatus.Active);

    public Result UpdateMembershipStatus(OrganizationId organizationId, MembershipStatus status)
    {
        if (status is not (MembershipStatus.Active or MembershipStatus.Suspended))
        {
            return UserErrors.InvalidMembershipStatus;
        }

        var membership = _memberships.FirstOrDefault(m => m.OrganizationId == organizationId);
        if (membership is null)
        {
            return UserErrors.MembershipNotFound;
        }

        if (status == MembershipStatus.Active)
        {
            membership.Activate();
        }
        else
        {
            membership.Suspend();
        }

        return Result.Success();
    }

    public Membership? FindActiveMembership(OrganizationId organizationId, UserRole role) =>
        _memberships.FirstOrDefault(m =>
            m.OrganizationId == organizationId &&
            m.Role == role &&
            m.Status == MembershipStatus.Active);

    public Membership? FindFirstActiveMembership(UserRole role) =>
        _memberships
            .Where(m => m.Role == role && m.Status == MembershipStatus.Active)
            .OrderBy(m => m.CreatedAt)
            .FirstOrDefault();

    private static Result<string?> NormalizeAvatarUrl(string? avatarUrl)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl))
        {
            return Result.Success<string?>(null);
        }

        var normalized = avatarUrl.Trim();
        return normalized.Length > MaxAvatarUrlLength
            ? UserErrors.InvalidAvatarUrl
            : Result.Success<string?>(normalized);
    }

    private static Result<string?> NormalizeOptionalGoogleSubject(string? googleSubject)
    {
        if (string.IsNullOrWhiteSpace(googleSubject))
        {
            return Result.Success<string?>(null);
        }

        var normalized = googleSubject.Trim();
        return normalized.Length > MaxGoogleSubjectLength
            ? UserErrors.InvalidGoogleSubject
            : Result.Success<string?>(normalized);
    }
}
