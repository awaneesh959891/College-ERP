using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Admissions;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Admissions.Services;

internal static class AdmissionMappingHelpers
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static IReadOnlyList<AdmissionWorkflowStageConfigDto> DefaultWorkflowStages(
        bool requiresEntranceExam,
        bool requiresCounseling)
    {
        var stages = new List<AdmissionWorkflowStageConfigDto>
        {
            new(1, AdmissionStage.Submitted, "Application Submitted", true, "Applicant"),
            new(2, AdmissionStage.Verification, "Document Verification", true, "CollegeAdmin"),
            new(3, AdmissionStage.EligibilityReview, "Eligibility Review", true, "Principal"),
            new(4, AdmissionStage.MeritSelection, "Merit & Selection", true, "HOD")
        };

        var order = 5;
        if (requiresCounseling)
        {
            stages.Add(new(order++, AdmissionStage.CounselingScheduled, "Counseling Session", false, "HOD"));
        }

        stages.Add(new(order++, AdmissionStage.SeatAllocated, "Seat Allocation", true, "CollegeAdmin"));
        stages.Add(new(order++, AdmissionStage.Approved, "Admission Approval", true, "Principal"));
        stages.Add(new(order++, AdmissionStage.OfferIssued, "Offer Letter Issued", true, "CollegeAdmin"));
        stages.Add(new(order++, AdmissionStage.FeePaid, "Admission Fee Payment", true, "Accountant"));
        stages.Add(new(order, AdmissionStage.Enrolled, "Enrollment Confirmed", true, "CollegeAdmin"));

        _ = requiresEntranceExam;
        return stages;
    }

    public static IReadOnlyList<AdmissionWorkflowStageConfigDto> ParseWorkflowStages(
        string json,
        bool requiresEntranceExam,
        bool requiresCounseling)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]")
        {
            return DefaultWorkflowStages(requiresEntranceExam, requiresCounseling);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<List<AdmissionWorkflowStageConfigDto>>(json, JsonOptions);
            return parsed is { Count: > 0 }
                ? parsed.OrderBy(x => x.Order).ToArray()
                : DefaultWorkflowStages(requiresEntranceExam, requiresCounseling);
        }
        catch
        {
            return DefaultWorkflowStages(requiresEntranceExam, requiresCounseling);
        }
    }

    public static IReadOnlyList<AdmissionFormFieldSpecDto> ParseFormFields(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]")
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<AdmissionFormFieldSpecDto>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static IReadOnlyList<AdmissionRequiredDocumentSpecDto> ParseRequiredDocuments(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]")
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<AdmissionRequiredDocumentSpecDto>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static IReadOnlyDictionary<string, string> ParseCustomValues(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}")
        {
            return new Dictionary<string, string>();
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonOptions)
                ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    public static string SerializeJson<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

    public static AdmissionQuotaRuleDto ToQuotaDto(
        AdmissionQuotaRule rule,
        string cycleTitle,
        string courseName,
        string? branchName,
        int occupiedSeats) => new(
            rule.Id,
            rule.AdmissionCycleId,
            cycleTitle,
            rule.CourseId,
            courseName,
            rule.BranchId,
            branchName,
            rule.Category,
            rule.TotalSeats,
            occupiedSeats,
            rule.ReservedPercentage,
            rule.MinimumQualificationPercentage,
            rule.MinimumEntranceScore,
            rule.MaxAgeYears,
            rule.IsActive);

    public static async Task<AdmissionApplicationDetailDto> BuildApplicationDetailAsync(
        CollegeErpDbContext dbContext,
        Guid applicationId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var app = await dbContext.AdmissionApplications
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == tenantId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("College", tenantId);

        var cycle = await dbContext.AdmissionCycles
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == app.AdmissionCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionCycle), app.AdmissionCycleId);

        var courses = await dbContext.Courses
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var branches = await dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var documents = await dbContext.AdmissionDocuments
            .AsNoTracking()
            .Where(d => d.ApplicationId == app.Id && d.TenantId == tenantId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => new AdmissionDocumentDto(
                d.Id,
                d.DocumentTypeCode,
                d.DocumentName,
                d.FileName,
                d.ContentType,
                d.SizeBytes,
                d.Status,
                d.VerificationRemarks,
                d.VerifiedBy,
                d.VerifiedAtUtc,
                d.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var payments = await dbContext.AdmissionPayments
            .AsNoTracking()
            .Where(p => p.ApplicationId == app.Id && p.TenantId == tenantId)
            .OrderByDescending(p => p.PaidAtUtc)
            .Select(p => new AdmissionPaymentDto(
                p.Id,
                p.Purpose,
                p.Amount,
                p.CurrencyCode,
                p.PaymentMethod,
                p.TransactionReference,
                p.ReceiptNumber,
                p.Status,
                p.PaidAtUtc,
                p.Notes))
            .ToListAsync(cancellationToken);

        var timeline = await dbContext.AdmissionApplicationHistories
            .AsNoTracking()
            .Where(h => h.ApplicationId == app.Id && h.TenantId == tenantId)
            .OrderBy(h => h.OccurredAtUtc)
            .Select(h => new AdmissionApplicationHistoryDto(
                h.Id,
                h.FromStage,
                h.ToStage,
                h.Action,
                h.Remarks,
                h.ActorName,
                h.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        var seatEntity = await dbContext.SeatAllocations
            .AsNoTracking()
            .Where(s => s.ApplicationId == app.Id && s.TenantId == tenantId && s.Status != SeatAllocationStatus.Revoked)
            .OrderByDescending(s => s.AllocatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        SeatAllocationDto? seatDto = seatEntity is null
            ? null
            : new SeatAllocationDto(
                seatEntity.Id,
                seatEntity.AdmissionCycleId,
                seatEntity.ApplicationId,
                app.ApplicationNumber,
                $"{app.FirstName} {app.LastName}",
                seatEntity.CourseId,
                courses.GetValueOrDefault(seatEntity.CourseId, string.Empty),
                seatEntity.BranchId,
                seatEntity.BranchId.HasValue ? branches.GetValueOrDefault(seatEntity.BranchId.Value) : null,
                seatEntity.AllocatedCategory,
                seatEntity.MeritRankSnapshot,
                seatEntity.WaitlistPosition,
                seatEntity.Status,
                seatEntity.AllocatedAtUtc,
                seatEntity.ExpiresAtUtc,
                seatEntity.Remarks);

        var offerEntity = await dbContext.AdmissionOfferLetters
            .AsNoTracking()
            .Where(o => o.ApplicationId == app.Id && o.TenantId == tenantId && o.Status != OfferLetterStatus.Revoked)
            .OrderByDescending(o => o.IssuedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        AdmissionOfferLetterDto? offerDto = offerEntity is null
            ? null
            : new AdmissionOfferLetterDto(
                offerEntity.Id,
                offerEntity.ApplicationId,
                offerEntity.SeatAllocationId,
                offerEntity.OfferNumber,
                offerEntity.TemplateCode,
                offerEntity.SubjectLine,
                offerEntity.RenderedBody,
                offerEntity.TuitionFeeSummary,
                offerEntity.ValidUntilUtc,
                offerEntity.Status,
                offerEntity.IssuedAtUtc,
                offerEntity.RespondedAtUtc);

        var enrolledEntity = await dbContext.EnrolledStudentRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ApplicationId == app.Id && e.TenantId == tenantId, cancellationToken);

        EnrolledStudentRecordDto? enrolledDto = null;
        if (enrolledEntity is not null)
        {
            var ayName = await dbContext.AcademicYears
                .Where(y => y.Id == enrolledEntity.AcademicYearId)
                .Select(y => y.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

            var secName = enrolledEntity.SectionId.HasValue
                ? await dbContext.Sections
                    .Where(s => s.Id == enrolledEntity.SectionId.Value)
                    .Select(s => s.Name)
                    .FirstOrDefaultAsync(cancellationToken)
                : null;

            enrolledDto = new EnrolledStudentRecordDto(
                enrolledEntity.Id,
                enrolledEntity.ApplicationId,
                enrolledEntity.StudentIdNumber,
                $"{enrolledEntity.FirstName} {enrolledEntity.LastName}",
                enrolledEntity.Email,
                enrolledEntity.PhoneNumber,
                ayName,
                courses.GetValueOrDefault(enrolledEntity.CourseId, string.Empty),
                enrolledEntity.BranchId.HasValue ? branches.GetValueOrDefault(enrolledEntity.BranchId.Value) : null,
                secName,
                enrolledEntity.Category,
                enrolledEntity.AdmissionDate,
                enrolledEntity.EnrolledAtUtc);
        }

        return new AdmissionApplicationDetailDto(
            app.Id,
            college.Id,
            college.Name,
            app.AdmissionCycleId,
            cycle.Title,
            app.ApplicationNumber,
            app.FirstName,
            app.LastName,
            app.Email,
            app.PhoneNumber,
            app.DateOfBirth,
            app.Gender,
            app.Address,
            app.City,
            app.State,
            app.Country,
            app.GuardianName,
            app.GuardianPhone,
            app.Category,
            app.PreviousQualification,
            app.PreviousInstitution,
            app.PreviousBoard,
            app.PreviousPercentage,
            app.PassingYear,
            app.PreferredCourseId,
            courses.GetValueOrDefault(app.PreferredCourseId, string.Empty),
            app.PreferredBranchId,
            app.PreferredBranchId.HasValue ? branches.GetValueOrDefault(app.PreferredBranchId.Value) : null,
            app.SecondCourseId,
            app.SecondCourseId.HasValue ? courses.GetValueOrDefault(app.SecondCourseId.Value) : null,
            app.SecondBranchId,
            app.SecondBranchId.HasValue ? branches.GetValueOrDefault(app.SecondBranchId.Value) : null,
            ParseCustomValues(app.CustomFormValuesJson),
            app.EntranceExamScore,
            app.MeritScore,
            app.MeritRank,
            app.CurrentStage,
            app.IsEligible,
            app.EligibilityNotes,
            app.ReviewNotes,
            app.RejectionReason,
            app.ApplicationFeePaid,
            app.AdmissionFeePaid,
            cycle.ApplicationFeeAmount,
            cycle.AdmissionFeeAmount,
            cycle.CurrencyCode,
            app.GeneratedStudentId,
            app.AssignedSectionId,
            app.SubmittedAtUtc,
            app.ApprovedAtUtc,
            app.EnrolledAtUtc,
            ParseWorkflowStages(cycle.WorkflowStagesJson, cycle.RequiresEntranceExam, cycle.RequiresCounseling),
            documents,
            payments,
            seatDto,
            offerDto,
            enrolledDto,
            timeline);
    }
}
