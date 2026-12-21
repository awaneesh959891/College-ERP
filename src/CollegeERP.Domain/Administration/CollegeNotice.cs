using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class CollegeNotice : AuditableEntity<Guid>, ITenantEntity
{
    private CollegeNotice() { }

    public Guid TenantId { get; private set; }
    public Guid? CampusId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public NoticeCategory Category { get; private set; }
    public NoticePriority Priority { get; private set; }
    public NoticeAudience TargetAudience { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public bool IsPinned { get; private set; }
    public bool IsPublished { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static CollegeNotice Create(
        Guid tenantId,
        Guid? campusId,
        Guid? departmentId,
        string title,
        string content,
        NoticeCategory category,
        NoticePriority priority,
        NoticeAudience targetAudience,
        DateTimeOffset? expiresAtUtc,
        bool isPinned,
        bool isPublished,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CampusId = campusId,
        DepartmentId = departmentId,
        Title = title.Trim(),
        Content = content.Trim(),
        Category = category,
        Priority = priority,
        TargetAudience = targetAudience,
        ExpiresAtUtc = expiresAtUtc,
        IsPinned = isPinned,
        IsPublished = isPublished,
        PublishedAtUtc = isPublished ? now : null
    };

    public void Update(
        Guid? campusId,
        Guid? departmentId,
        string title,
        string content,
        NoticeCategory category,
        NoticePriority priority,
        NoticeAudience targetAudience,
        DateTimeOffset? expiresAtUtc,
        bool isPinned,
        bool isPublished,
        DateTimeOffset now)
    {
        CampusId = campusId;
        DepartmentId = departmentId;
        Title = title.Trim();
        Content = content.Trim();
        Category = category;
        Priority = priority;
        TargetAudience = targetAudience;
        ExpiresAtUtc = expiresAtUtc;
        IsPinned = isPinned;
        if (isPublished && !IsPublished)
        {
            PublishedAtUtc = now;
        }
        else if (!isPublished)
        {
            PublishedAtUtc = null;
        }

        IsPublished = isPublished;
    }
}
