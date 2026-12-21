using CollegeERP.Domain.Tenancy;

namespace CollegeERP.Application.Tenancy.Dtos;

public sealed record RegisterCollegeRequest(
    string Code,
    string Slug,
    string Name,
    string? ShortName,
    string PrimaryContactName,
    string PrimaryEmail,
    string? PhoneNumber,
    string? City,
    string? State,
    string? Country,
    Guid? SubscriptionPlanId,
    BillingCycle BillingCycle = BillingCycle.Monthly);

public sealed record CreateCollegeRequest(
    string Code,
    string Slug,
    string Name,
    string? ShortName,
    string PrimaryContactName,
    string PrimaryEmail,
    string? PhoneNumber,
    string? City,
    string? State,
    string? Country,
    Guid SubscriptionPlanId,
    BillingCycle BillingCycle = BillingCycle.Monthly,
    bool StartTrial = true,
    bool ActivateImmediately = false,
    string? AssignOwnerFirstName = null,
    string? AssignOwnerLastName = null,
    string? AssignOwnerEmail = null);

public sealed class CollegeFilterRequest
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public CollegeStatus? Status { get; init; }
    public Guid? SubscriptionPlanId { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }
}

public sealed record CollegeListItemDto(
    Guid Id,
    string Code,
    string Slug,
    string Name,
    string? ShortName,
    string PrimaryContactName,
    string PrimaryEmail,
    string? City,
    string? Country,
    CollegeStatus Status,
    int OnboardingStep,
    string PrimaryColor,
    bool HasLogo,
    string? SubscriptionPlanName,
    SubscriptionStatus? SubscriptionStatus,
    int CampusCount,
    int ActiveUserCount,
    DateTimeOffset CreatedAtUtc);

public sealed record CollegeDetailDto(
    Guid Id,
    string Code,
    string Slug,
    string Name,
    string? ShortName,
    string? AffiliationNumber,
    string? AccreditationGrade,
    int? EstablishedYear,
    string? WebsiteUrl,
    string PrimaryContactName,
    string PrimaryEmail,
    string? SupportEmail,
    string? PhoneNumber,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? State,
    string? Country,
    string? PostalCode,
    string PrimaryColor,
    string SecondaryColor,
    string AccentColor,
    string ThemeMode,
    string? CustomDomain,
    string? CustomCssNotes,
    bool HasLogo,
    string? LogoFileName,
    string AcademicYearStartMonth,
    string CurrentAcademicYear,
    AcademicSystemType AcademicSystem,
    GradingScaleType GradingScale,
    decimal MinimumAttendancePercentage,
    string TimeZone,
    string CurrencyCode,
    string Locale,
    CollegeStatus Status,
    int OnboardingStep,
    DateTimeOffset? ApprovedAtUtc,
    string? ApprovedBy,
    DateTimeOffset? RejectedAtUtc,
    string? RejectionReason,
    DateTimeOffset? SuspendedAtUtc,
    string? SuspensionReason,
    CollegeSubscriptionDto? Subscription,
    CollegeUsageDto Usage,
    IReadOnlyList<CampusDto> Campuses,
    IReadOnlyDictionary<string, bool> EffectiveFeatures,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpdateCollegeProfileRequest(
    string Name,
    string? ShortName,
    string? AffiliationNumber,
    string? AccreditationGrade,
    int? EstablishedYear,
    string? WebsiteUrl);

public sealed record UpdateCollegeContactRequest(
    string PrimaryContactName,
    string PrimaryEmail,
    string? SupportEmail,
    string? PhoneNumber,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? State,
    string? Country,
    string? PostalCode);

public sealed record UpdateCollegeBrandingRequest(
    string PrimaryColor,
    string SecondaryColor,
    string AccentColor,
    string ThemeMode,
    string? CustomDomain,
    string? CustomCssNotes);

public sealed record UpdateAcademicConfigRequest(
    string AcademicYearStartMonth,
    string CurrentAcademicYear,
    AcademicSystemType AcademicSystem,
    GradingScaleType GradingScale,
    decimal MinimumAttendancePercentage,
    string TimeZone,
    string CurrencyCode,
    string Locale);

public sealed record UpdateOnboardingStepRequest(
    int Step,
    bool MarkActive = false);

public sealed record ApproveCollegeRequest(
    bool ActivateImmediately = true);

public sealed record RejectCollegeRequest(
    string Reason);

public sealed record SuspendCollegeRequest(
    string Reason);

public sealed record AssignCollegeAdminRequest(
    string Email,
    string FirstName,
    string LastName,
    bool AssignAsOwner = true);

public sealed record CampusDto(
    Guid Id,
    Guid CollegeId,
    string Code,
    string Name,
    string? AddressLine1,
    string? City,
    string? State,
    string? Country,
    string? PostalCode,
    string? PhoneNumber,
    string? Email,
    int? StudentCapacity,
    bool IsMainCampus,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateCampusRequest(
    string Code,
    string Name,
    string? AddressLine1,
    string? City,
    string? State,
    string? Country,
    string? PostalCode,
    string? PhoneNumber,
    string? Email,
    int? StudentCapacity,
    bool IsMainCampus);

public sealed record UpdateCampusRequest(
    string Name,
    string? AddressLine1,
    string? City,
    string? State,
    string? Country,
    string? PostalCode,
    string? PhoneNumber,
    string? Email,
    int? StudentCapacity,
    bool IsMainCampus,
    bool IsActive);

public sealed record CollegeSettingDto(
    Guid Id,
    string Category,
    string Key,
    string Value,
    string ValueType,
    string? Description,
    bool IsSecret,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpsertCollegeSettingRequest(
    string Category,
    string Key,
    string Value,
    string ValueType = "string",
    string? Description = null,
    bool IsSecret = false);

public sealed record CollegeUsageDto(
    Guid CollegeId,
    int CampusesUsed,
    int MaxCampuses,
    int UsersUsed,
    int MaxUsers,
    int MaxStudents,
    int MaxFaculty,
    decimal StorageUsedMb,
    int MaxStorageMb);

public sealed record TenantDataExportDto(
    Guid Id,
    Guid TenantId,
    string RequestedByEmail,
    DataExportStatus Status,
    string Format,
    string IncludeSectionsCsv,
    string? FileName,
    long? FileSizeBytes,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    string? FailureReason);

public sealed record CreateTenantDataExportRequest(
    string? IncludeSectionsCsv = "all");
