using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Identity;

public sealed class PasswordHistoryEntry : Entity<Guid>
{
    private PasswordHistoryEntry()
    {
    }

    private PasswordHistoryEntry(Guid id, Guid userId, string passwordHash, DateTimeOffset createdAtUtc)
        : base(id)
    {
        UserId = userId;
        PasswordHash = passwordHash;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid UserId { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static PasswordHistoryEntry Create(Guid userId, string passwordHash, DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        return new PasswordHistoryEntry(Guid.NewGuid(), userId, passwordHash, createdAtUtc);
    }
}
