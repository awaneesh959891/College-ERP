using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.Tenancy.Dtos;

namespace CollegeERP.Application.Tenancy.Abstractions;

public interface ICollegeManagementService
{
    Task<CollegeDetailDto> RegisterCollegeAsync(RegisterCollegeRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> CreateCollegeAsync(CreateCollegeRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<CollegeListItemDto>> GetCollegesAsync(CollegeFilterRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> GetCollegeByIdAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> GetCurrentCollegeAsync(CancellationToken cancellationToken = default);

    Task<CollegeDetailDto> ApproveCollegeAsync(Guid collegeId, ApproveCollegeRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> RejectCollegeAsync(Guid collegeId, RejectCollegeRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> ActivateCollegeAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> DeactivateCollegeAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> SuspendCollegeAsync(Guid collegeId, SuspendCollegeRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> ResumeCollegeAsync(Guid collegeId, CancellationToken cancellationToken = default);

    Task<CollegeDetailDto> UpdateProfileAsync(Guid collegeId, UpdateCollegeProfileRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> UpdateContactAsync(Guid collegeId, UpdateCollegeContactRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> UpdateBrandingAsync(Guid collegeId, UpdateCollegeBrandingRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> UploadLogoAsync(Guid collegeId, string fileName, string contentType, Stream content, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> GetLogoAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> UpdateAcademicConfigAsync(Guid collegeId, UpdateAcademicConfigRequest request, CancellationToken cancellationToken = default);
    Task<CollegeDetailDto> UpdateOnboardingStepAsync(Guid collegeId, UpdateOnboardingStepRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CampusDto>> GetCampusesAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<CampusDto> CreateCampusAsync(Guid collegeId, CreateCampusRequest request, CancellationToken cancellationToken = default);
    Task<CampusDto> UpdateCampusAsync(Guid collegeId, Guid campusId, UpdateCampusRequest request, CancellationToken cancellationToken = default);
    Task DeleteCampusAsync(Guid collegeId, Guid campusId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CollegeSettingDto>> GetSettingsAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<CollegeSettingDto> UpsertSettingAsync(Guid collegeId, UpsertCollegeSettingRequest request, CancellationToken cancellationToken = default);
    Task DeleteSettingAsync(Guid collegeId, Guid settingId, CancellationToken cancellationToken = default);

    Task<CollegeDetailDto> AssignCollegeAdminAsync(Guid collegeId, AssignCollegeAdminRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<AuditLogDto>> GetTenantAuditLogsAsync(Guid collegeId, PagedRequest request, CancellationToken cancellationToken = default);
}

public interface ISubscriptionManagementService
{
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(bool publicOnly = false, CancellationToken cancellationToken = default);
    Task<SubscriptionPlanDto> CreatePlanAsync(CreateSubscriptionPlanRequest request, CancellationToken cancellationToken = default);
    Task<SubscriptionPlanDto> UpdatePlanAsync(Guid planId, UpdateSubscriptionPlanRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SaasFeatureDefinitionDto>> GetFeatureCatalogAsync(CancellationToken cancellationToken = default);

    Task<CollegeSubscriptionDto> GetCollegeSubscriptionAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<CollegeSubscriptionDto> AssignOrChangePlanAsync(Guid collegeId, AssignSubscriptionRequest request, CancellationToken cancellationToken = default);
    Task<CollegeSubscriptionDto> TransitionLifecycleAsync(Guid collegeId, SubscriptionLifecycleRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CollegeFeatureOverrideDto>> GetFeatureOverridesAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CollegeFeatureOverrideDto>> SetFeatureOverridesAsync(Guid collegeId, SetFeatureOverridesRequest request, CancellationToken cancellationToken = default);
    Task<TenantEntitlementsDto> GetEffectiveEntitlementsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}

public interface ISaasDashboardService
{
    Task<SaasDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public interface ITenantDataExportService
{
    Task<IReadOnlyList<TenantDataExportDto>> GetExportsAsync(Guid collegeId, CancellationToken cancellationToken = default);
    Task<TenantDataExportDto> RequestExportAsync(Guid collegeId, CreateTenantDataExportRequest request, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadExportAsync(Guid collegeId, Guid exportId, CancellationToken cancellationToken = default);
}
