using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Admissions.Abstractions;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Admissions.Services;

internal sealed class PublicAdmissionService(
    CollegeErpDbContext dbContext,
    ITenantExecutionScope tenantExecutionScope,
    ITenantFileStorageService fileStorage,
    IDateTimeProvider dateTimeProvider) : IPublicAdmissionService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".webp"
    };

    private static readonly char[] TrackingAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

    public async Task<IReadOnlyList<PublicCollegeAnnouncementDto>> GetCollegeAnnouncementsAsync(CancellationToken cancellationToken = default)
    {
        var activeColleges = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.Status == CollegeStatus.Active)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var openCycles = await dbContext.AdmissionCycles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(cy => !cy.IsDeleted && cy.IsPublished && cy.IsActive)
            .ToListAsync(cancellationToken);

        var cyclesByCollege = openCycles.GroupBy(c => c.TenantId).ToDictionary(g => g.Key, g => g.ToList());

        return activeColleges
            .Where(c => cyclesByCollege.ContainsKey(c.Id))
            .Select(c =>
            {
                var list = cyclesByCollege[c.Id];
                return new PublicCollegeAnnouncementDto(
                    c.Id,
                    c.Slug,
                    c.Name,
                    c.ShortName,
                    c.City,
                    c.Country,
                    c.PrimaryColor,
                    list.Count,
                    list.Select(x => x.Title).ToArray());
            })
            .ToArray();
    }

    public async Task<PublicCollegePortalDto> GetCollegePortalAsync(string collegeSlug, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = collegeSlug.Trim().ToLowerInvariant();
        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Status == CollegeStatus.Active && c.Slug == normalizedSlug, cancellationToken)
            ?? throw new NotFoundException("College", collegeSlug);

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id, college.Slug);

        var cycles = await dbContext.AdmissionCycles
            .AsNoTracking()
            .Where(cy => cy.TenantId == college.Id && cy.IsPublished && cy.IsActive)
            .OrderByDescending(cy => cy.StartDate)
            .ToListAsync(cancellationToken);

        var cycleIds = cycles.Select(c => c.Id).ToList();

        var formConfigs = await dbContext.AdmissionFormConfigs
            .AsNoTracking()
            .Where(f => f.TenantId == college.Id && f.IsActive && cycleIds.Contains(f.AdmissionCycleId))
            .ToListAsync(cancellationToken);

        var quotaRules = await dbContext.AdmissionQuotaRules
            .AsNoTracking()
            .Where(q => q.TenantId == college.Id && q.IsActive && cycleIds.Contains(q.AdmissionCycleId))
            .ToListAsync(cancellationToken);

        var exams = await dbContext.EntranceExams
            .AsNoTracking()
            .Where(e => e.TenantId == college.Id && cycleIds.Contains(e.AdmissionCycleId))
            .ToListAsync(cancellationToken);

        var sessions = await dbContext.CounselingSessions
            .AsNoTracking()
            .Where(s => s.TenantId == college.Id && cycleIds.Contains(s.AdmissionCycleId) && s.Status != CounselingSessionStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var programs = await dbContext.AcademicPrograms.AsNoTracking()
            .Where(p => p.TenantId == college.Id && p.IsActive)
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var coursesList = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == college.Id && c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var branchesList = await dbContext.Branches.AsNoTracking()
            .Where(b => b.TenantId == college.Id && b.IsActive)
            .OrderBy(b => b.Name)
            .ToListAsync(cancellationToken);

        var courseNameMap = coursesList.ToDictionary(c => c.Id, c => c.Name);
        var branchNameMap = branchesList.ToDictionary(b => b.Id, b => b.Name);
        var branchesByCourse = branchesList.GroupBy(b => b.CourseId).ToDictionary(g => g.Key, g => g.ToList());

        var cycleDtos = cycles.Select(cy =>
        {
            var fc = formConfigs.FirstOrDefault(f => f.AdmissionCycleId == cy.Id);
            var fcDto = fc is null
                ? null
                : new AdmissionFormConfigDto(
                    fc.Id,
                    fc.AdmissionCycleId,
                    cy.Title,
                    fc.Name,
                    AdmissionMappingHelpers.ParseFormFields(fc.FieldsJson),
                    AdmissionMappingHelpers.ParseRequiredDocuments(fc.RequiredDocumentsJson),
                    fc.Instructions,
                    fc.Version,
                    fc.IsActive,
                    fc.CreatedAtUtc);

            var cyQuotas = quotaRules
                .Where(q => q.AdmissionCycleId == cy.Id)
                .Select(q => AdmissionMappingHelpers.ToQuotaDto(
                    q,
                    cy.Title,
                    courseNameMap.GetValueOrDefault(q.CourseId, string.Empty),
                    q.BranchId.HasValue ? branchNameMap.GetValueOrDefault(q.BranchId.Value) : null,
                    0))
                .ToArray();

            var cyExams = exams
                .Where(e => e.AdmissionCycleId == cy.Id)
                .Select(e => new EntranceExamDto(
                    e.Id, e.AdmissionCycleId, cy.Title, e.CourseId,
                    e.CourseId.HasValue ? courseNameMap.GetValueOrDefault(e.CourseId.Value) : null,
                    e.Code, e.Title, e.ExamDate, e.StartTime, e.DurationMinutes,
                    e.Venue, e.MaxMarks, e.PassingMarks, e.WeightagePercentage, e.Status, e.Instructions, 0))
                .ToArray();

            var cySessions = sessions
                .Where(s => s.AdmissionCycleId == cy.Id)
                .Select(s => new CounselingSessionDto(
                    s.Id, s.AdmissionCycleId, cy.Title, s.Title, s.SessionDate,
                    s.StartTime, s.EndTime, s.VenueOrMeetingLink, s.CounselorName,
                    s.MaxSlots, s.BookedSlots, s.Status, s.Notes))
                .ToArray();

            return new PublicAdmissionCycleDto(
                cy.Id,
                cy.Code,
                cy.Title,
                cy.AnnouncementSummary,
                cy.StartDate,
                cy.EndDate,
                cy.ApplicationFeeAmount,
                cy.AdmissionFeeAmount,
                cy.CurrencyCode,
                cy.DefaultMinimumPercentage,
                cy.RequiresEntranceExam,
                cy.RequiresCounseling,
                AdmissionMappingHelpers.ParseWorkflowStages(cy.WorkflowStagesJson, cy.RequiresEntranceExam, cy.RequiresCounseling),
                fcDto,
                cyQuotas,
                cyExams,
                cySessions);
        }).ToArray();

        var courseDtos = coursesList.Select(c => new PublicCourseOptionDto(
            c.Id,
            c.Code,
            c.Name,
            programs.GetValueOrDefault(c.ProgramId, string.Empty),
            c.IntakeCapacity,
            branchesByCourse.GetValueOrDefault(c.Id, [])
                .Select(b => new PublicBranchOptionDto(b.Id, b.Code, b.Name))
                .ToArray())).ToArray();

        return new PublicCollegePortalDto(
            college.Id,
            college.Slug,
            college.Name,
            college.ShortName,
            college.PrimaryColor,
            college.SecondaryColor,
            college.City,
            college.Country,
            college.WebsiteUrl,
            college.PrimaryEmail,
            cycleDtos,
            courseDtos);
    }

    public async Task<SubmitPublicApplicationResponse> SubmitApplicationAsync(
        string collegeSlug,
        SubmitPublicApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedSlug = collegeSlug.Trim().ToLowerInvariant();
        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Status == CollegeStatus.Active && c.Slug == normalizedSlug, cancellationToken)
            ?? throw new NotFoundException("College", collegeSlug);

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id, college.Slug);

        var cycle = await dbContext.AdmissionCycles
            .FirstOrDefaultAsync(cy => cy.Id == request.AdmissionCycleId && cy.TenantId == college.Id && cy.IsPublished && cy.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionCycle), request.AdmissionCycleId);

        if (!await dbContext.Courses.AnyAsync(c => c.Id == request.PreferredCourseId && c.TenantId == college.Id && c.IsActive, cancellationToken))
        {
            throw new NotFoundException("Course", request.PreferredCourseId);
        }

        if (request.PreferredBranchId.HasValue && !await dbContext.Branches.AnyAsync(b => b.Id == request.PreferredBranchId.Value && b.CourseId == request.PreferredCourseId && b.TenantId == college.Id, cancellationToken))
        {
            throw new NotFoundException("Branch", request.PreferredBranchId.Value);
        }

        if (request.SecondCourseId.HasValue && !await dbContext.Courses.AnyAsync(c => c.Id == request.SecondCourseId.Value && c.TenantId == college.Id, cancellationToken))
        {
            throw new NotFoundException("SecondCourse", request.SecondCourseId.Value);
        }

        var now = dateTimeProvider.UtcNow;
        var countForCycle = await dbContext.AdmissionApplications
            .IgnoreQueryFilters()
            .CountAsync(a => a.TenantId == college.Id && a.AdmissionCycleId == cycle.Id, cancellationToken);

        var appNumber = $"APP-{college.Code}-{cycle.StartDate.Year}-{(countForCycle + 1):D4}-{GenerateRandomCode(3)}";
        var rawTrackingCode = GenerateRandomCode(8);
        var trackingHash = IdentityHelpers.HashToken(rawTrackingCode);

        var application = AdmissionApplication.Create(
            college.Id,
            cycle.Id,
            appNumber,
            trackingHash,
            request.FirstName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.DateOfBirth,
            request.Gender,
            request.Address,
            request.City,
            request.State,
            request.Country,
            request.GuardianName,
            request.GuardianPhone,
            request.Category,
            request.PreviousQualification,
            request.PreviousInstitution,
            request.PreviousBoard,
            request.PreviousPercentage,
            request.PassingYear,
            request.PreferredCourseId,
            request.PreferredBranchId,
            request.SecondCourseId,
            request.SecondBranchId,
            AdmissionMappingHelpers.SerializeJson(request.CustomFormValues ?? new Dictionary<string, string>()),
            request.SubmitImmediately,
            now);

        dbContext.AdmissionApplications.Add(application);
        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            college.Id,
            application.Id,
            AdmissionStage.Draft,
            application.CurrentStage,
            request.SubmitImmediately ? "Application Submitted" : "Application Saved as Draft",
            $"Submitted via public admission portal for {cycle.Title}.",
            $"{application.FirstName} {application.LastName}",
            now));

        await dbContext.SaveChangesAsync(cancellationToken);

        var detail = await AdmissionMappingHelpers.BuildApplicationDetailAsync(dbContext, application.Id, college.Id, cancellationToken);
        return new SubmitPublicApplicationResponse(
            application.Id,
            application.ApplicationNumber,
            rawTrackingCode,
            cycle.ApplicationFeeAmount,
            cycle.CurrencyCode,
            detail);
    }

    public async Task<AdmissionDocumentDto> UploadDocumentAsync(
        Guid applicationId,
        string trackingAccessCode,
        string documentTypeCode,
        string documentName,
        string fileName,
        string contentType,
        long sizeBytes,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Only PDF, PNG, JPG, JPEG, and WEBP files are permitted."]
            });
        }

        if (sizeBytes <= 0 || sizeBytes > 5_242_880)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Uploaded document must be between 1 byte and 5 MB."]
            });
        }

        var hash = IdentityHelpers.HashToken(trackingAccessCode.Trim().ToUpperInvariant());
        var app = await dbContext.AdmissionApplications
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == applicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        if (!string.Equals(app.TrackingCodeHash, hash, StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException("Invalid tracking access code for document upload.");
        }

        using var _ = tenantExecutionScope.BeginTenantScope(app.TenantId);

        var stored = await fileStorage.SaveAsync(app.TenantId, "admissions", fileName, contentType, content, cancellationToken);
        var doc = AdmissionDocument.Create(
            app.TenantId,
            app.Id,
            documentTypeCode,
            documentName,
            stored.FileName,
            stored.ContentType,
            stored.SizeBytes,
            stored.StorageKey);

        dbContext.AdmissionDocuments.Add(doc);

        var now = dateTimeProvider.UtcNow;
        var prev = app.CurrentStage;
        if (prev == AdmissionStage.Submitted)
        {
            app.SetStage(AdmissionStage.Verification);
        }

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            app.TenantId,
            app.Id,
            prev,
            app.CurrentStage,
            "Document Uploaded",
            $"Uploaded {doc.DocumentName} ({doc.FileName})",
            $"{app.FirstName} {app.LastName}",
            now));

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AdmissionDocumentDto(
            doc.Id,
            doc.DocumentTypeCode,
            doc.DocumentName,
            doc.FileName,
            doc.ContentType,
            doc.SizeBytes,
            doc.Status,
            doc.VerificationRemarks,
            doc.VerifiedBy,
            doc.VerifiedAtUtc,
            doc.CreatedAtUtc);
    }

    public async Task<TenantFileStreamResult> DownloadDocumentAsync(
        Guid applicationId,
        Guid documentId,
        string trackingAccessCode,
        CancellationToken cancellationToken = default)
    {
        var hash = IdentityHelpers.HashToken(trackingAccessCode.Trim().ToUpperInvariant());
        var app = await dbContext.AdmissionApplications
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => !a.IsDeleted && a.Id == applicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        if (!string.Equals(app.TrackingCodeHash, hash, StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException("Invalid tracking access code for document access.");
        }

        using var _ = tenantExecutionScope.BeginTenantScope(app.TenantId);
        var doc = await dbContext.AdmissionDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.ApplicationId == app.Id && d.TenantId == app.TenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionDocument), documentId);

        return await fileStorage.OpenReadAsync(app.TenantId, doc.StorageKey, cancellationToken);
    }

    public async Task<AdmissionPaymentDto> RecordPaymentAsync(PublicAdmissionPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var app = await FindAndVerifyApplicationAsync(request.ApplicationNumber, request.TrackingAccessCode, cancellationToken);
        using var _ = tenantExecutionScope.BeginTenantScope(app.TenantId);

        var cycle = await dbContext.AdmissionCycles
            .AsNoTracking()
            .FirstAsync(c => c.Id == app.AdmissionCycleId && c.TenantId == app.TenantId, cancellationToken);

        var amount = request.Purpose == PaymentPurpose.ApplicationFee
            ? cycle.ApplicationFeeAmount
            : cycle.AdmissionFeeAmount;

        var now = dateTimeProvider.UtcNow;
        var receipt = $"RCP-{now:yyyyMMdd}-{GenerateRandomCode(6)}";

        var payment = AdmissionPayment.Create(
            app.TenantId,
            app.Id,
            request.Purpose,
            amount,
            cycle.CurrencyCode,
            request.PaymentMethod,
            request.TransactionReference,
            receipt,
            now,
            request.Notes);

        var prevStage = app.CurrentStage;
        app.MarkPayment(request.Purpose);

        dbContext.AdmissionPayments.Add(payment);
        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            app.TenantId,
            app.Id,
            prevStage,
            app.CurrentStage,
            $"{request.Purpose} Paid",
            $"Receipt {receipt} · {cycle.CurrencyCode} {amount:F2} via {request.PaymentMethod}",
            $"{app.FirstName} {app.LastName}",
            now));

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AdmissionPaymentDto(
            payment.Id,
            payment.Purpose,
            payment.Amount,
            payment.CurrencyCode,
            payment.PaymentMethod,
            payment.TransactionReference,
            payment.ReceiptNumber,
            payment.Status,
            payment.PaidAtUtc,
            payment.Notes);
    }

    public async Task<AdmissionApplicationDetailDto> TrackApplicationAsync(TrackPublicApplicationRequest request, CancellationToken cancellationToken = default)
    {
        var app = await FindAndVerifyApplicationAsync(request.ApplicationNumber, request.TrackingAccessCode, cancellationToken);
        using var _ = tenantExecutionScope.BeginTenantScope(app.TenantId);
        return await AdmissionMappingHelpers.BuildApplicationDetailAsync(dbContext, app.Id, app.TenantId, cancellationToken);
    }

    public async Task<AdmissionOfferLetterDto> RespondToOfferAsync(PublicOfferResponseRequest request, CancellationToken cancellationToken = default)
    {
        var app = await FindAndVerifyApplicationAsync(request.ApplicationNumber, request.TrackingAccessCode, cancellationToken);
        using var _ = tenantExecutionScope.BeginTenantScope(app.TenantId);

        var offer = await dbContext.AdmissionOfferLetters
            .Where(o => o.ApplicationId == app.Id && o.TenantId == app.TenantId && o.Status == OfferLetterStatus.Issued)
            .OrderByDescending(o => o.IssuedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Active OfferLetter", app.Id);

        var now = dateTimeProvider.UtcNow;
        offer.Respond(request.Accept, now);

        var seat = await dbContext.SeatAllocations
            .FirstOrDefaultAsync(s => s.Id == offer.SeatAllocationId && s.TenantId == app.TenantId, cancellationToken);

        if (request.Accept)
        {
            seat?.Confirm();
        }
        else
        {
            seat?.Revoke("Applicant declined offer letter.");
            app.SetStage(AdmissionStage.Withdrawn, "Applicant declined offer letter.");
        }

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            app.TenantId,
            app.Id,
            app.CurrentStage,
            app.CurrentStage,
            request.Accept ? "Offer Accepted" : "Offer Declined",
            $"Offer {offer.OfferNumber} responded by applicant.",
            $"{app.FirstName} {app.LastName}",
            now));

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AdmissionOfferLetterDto(
            offer.Id,
            offer.ApplicationId,
            offer.SeatAllocationId,
            offer.OfferNumber,
            offer.TemplateCode,
            offer.SubjectLine,
            offer.RenderedBody,
            offer.TuitionFeeSummary,
            offer.ValidUntilUtc,
            offer.Status,
            offer.IssuedAtUtc,
            offer.RespondedAtUtc);
    }

    private async Task<AdmissionApplication> FindAndVerifyApplicationAsync(
        string applicationNumber,
        string trackingAccessCode,
        CancellationToken cancellationToken)
    {
        var normalizedNumber = applicationNumber.Trim().ToUpperInvariant();
        var hash = IdentityHelpers.HashToken(trackingAccessCode.Trim().ToUpperInvariant());

        var app = await dbContext.AdmissionApplications
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => !a.IsDeleted && a.ApplicationNumber == normalizedNumber, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), normalizedNumber);

        if (!string.Equals(app.TrackingCodeHash, hash, StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException("Invalid tracking access code.");
        }

        return app;
    }

    private static string GenerateRandomCode(int length)
    {
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = TrackingAlphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(TrackingAlphabet.Length)];
        }

        return new string(chars);
    }
}
