using CollegeERP.Domain.Administration;

namespace CollegeERP.Application.Administration.Dtos;

public sealed record CollegeNoticeDto(
    Guid Id,
    Guid? CampusId,
    string? CampusName,
    Guid? DepartmentId,
    string? DepartmentName,
    string Title,
    string Content,
    NoticeCategory Category,
    NoticePriority Priority,
    NoticeAudience TargetAudience,
    DateTimeOffset? PublishedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    bool IsPinned,
    bool IsPublished,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertCollegeNoticeRequest(
    Guid? CollegeId,
    Guid? CampusId,
    Guid? DepartmentId,
    string Title,
    string Content,
    NoticeCategory Category,
    NoticePriority Priority,
    NoticeAudience TargetAudience,
    DateTimeOffset? ExpiresAtUtc,
    bool IsPinned,
    bool IsPublished);

public sealed record DocumentTemplateDto(
    Guid Id,
    string Code,
    string Name,
    DocumentTemplateCategory Category,
    string SubjectLine,
    string BodyTemplate,
    string PlaceholdersCsv,
    int Version,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpsertDocumentTemplateRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    DocumentTemplateCategory Category,
    string SubjectLine,
    string BodyTemplate,
    string PlaceholdersCsv,
    bool IsActive = true);

public sealed record ApprovalWorkflowStepDto(
    int StepOrder,
    string StepName,
    string ApproverRole,
    int SlaHours,
    bool IsMandatory);

public sealed record ApprovalWorkflowDto(
    Guid Id,
    string Code,
    string Name,
    WorkflowModule Module,
    string? Description,
    IReadOnlyList<ApprovalWorkflowStepDto> Steps,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpsertApprovalWorkflowRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    WorkflowModule Module,
    string? Description,
    IReadOnlyList<ApprovalWorkflowStepDto> Steps,
    bool IsActive = true);
