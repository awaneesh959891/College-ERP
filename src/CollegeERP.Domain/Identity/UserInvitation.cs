using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Identity;

public sealed class UserInvitation : Entity<Guid>
{
    private UserInvitation()
    {
    }

    private UserInvitation(
        Guid id,
        Guid? tenantId,
        string email,
        string firstName,
        string lastName,
        Guid roleId,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        Guid invitedByUserId,
        DateTimeOffset createdAtUtc) : base(id)
    {
        TenantId = tenantId;
        Email = email;
        FirstName = firstName;
        LastName = lastName;
        RoleId = roleId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        InvitedByUserId = invitedByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid? TenantId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public Guid RoleId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? AcceptedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public Guid InvitedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static UserInvitation Create(
        Guid? tenantId,
        string email,
        string firstName,
        string lastName,
        Guid roleId,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        Guid invitedByUserId,
        DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        return new UserInvitation(
            Guid.NewGuid(),
            tenantId,
            email.Trim().ToLowerInvariant(),
            firstName.Trim(),
            lastName.Trim(),
            roleId,
            tokenHash,
            expiresAtUtc,
            invitedByUserId,
            createdAtUtc);
    }

    public bool IsPending(DateTimeOffset now) =>
        AcceptedAtUtc is null && RevokedAtUtc is null && ExpiresAtUtc > now;

    public void MarkAccepted(DateTimeOffset acceptedAtUtc)
    {
        AcceptedAtUtc = acceptedAtUtc;
    }

    public void Revoke(DateTimeOffset revokedAtUtc)
    {
        RevokedAtUtc = revokedAtUtc;
    }
}
