using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Placement.Abstractions;
using CollegeERP.Application.Placement.Dtos;
using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Placement;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Placement.Services;

internal sealed class PlacementService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    ITenantFileStorageService fileStorage) : IPlacementService
{
    public async Task<IReadOnlyList<PlacementCompanyDto>> GetCompaniesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var companies = await dbContext.PlacementCompanies.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var recruiters = await dbContext.PlacementRecruiters.AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderBy(r => r.FullName)
            .ToListAsync(cancellationToken);

        return companies.Select(c => new PlacementCompanyDto(
            c.Id, c.Code, c.Name, c.Industry, c.WebsiteUrl, c.HeadquartersCity, c.Tier, c.Status, c.Description,
            recruiters.Where(r => r.CompanyId == c.Id)
                .Select(r => new PlacementRecruiterDto(r.Id, r.CompanyId, c.Name, r.FullName, r.Designation, r.Email, r.PhoneNumber, r.IsPrimaryContact, r.IsActive))
                .ToList())).ToList();
    }

    public async Task<PlacementCompanyDto> CreateCompanyAsync(
        CreatePlacementCompanyRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.PlacementCompanies.AnyAsync(c => c.TenantId == tenantId && c.Code == code, cancellationToken))
        {
            throw new ConflictException($"Company code '{code}' already exists.");
        }

        var company = PlacementCompany.Create(tenantId, code, request.Name, request.Industry, request.WebsiteUrl, request.HeadquartersCity, request.Tier, request.Description);
        dbContext.PlacementCompanies.Add(company);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("placement.company_created", nameof(PlacementCompany), company.Id.ToString(), new { company.Code, company.Name }, tenantId, cancellationToken: cancellationToken);

        return new PlacementCompanyDto(company.Id, company.Code, company.Name, company.Industry, company.WebsiteUrl, company.HeadquartersCity, company.Tier, company.Status, company.Description, []);
    }

    public async Task<PlacementRecruiterDto> AddRecruiterAsync(
        Guid companyId,
        CreatePlacementRecruiterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var company = await dbContext.PlacementCompanies.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == companyId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementCompany), companyId);

        var rec = PlacementRecruiter.Create(tenantId, company.Id, request.FullName, request.Designation, request.Email, request.PhoneNumber, request.IsPrimaryContact);
        dbContext.PlacementRecruiters.Add(rec);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new PlacementRecruiterDto(rec.Id, rec.CompanyId, company.Name, rec.FullName, rec.Designation, rec.Email, rec.PhoneNumber, rec.IsPrimaryContact, rec.IsActive);
    }

    public async Task<IReadOnlyList<PlacementDriveDto>> GetDrivesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var drives = await dbContext.PlacementDrives.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return await MapDrivesAsync(tenantId, drives, cancellationToken);
    }

    public async Task<PlacementDriveDto> CreateDriveAsync(
        CreatePlacementDriveRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.PlacementCompanies.AnyAsync(c => c.TenantId == tenantId && c.Id == request.CompanyId, cancellationToken))
        {
            throw new NotFoundException(nameof(PlacementCompany), request.CompanyId);
        }

        var driveCode = request.DriveCode.Trim().ToUpperInvariant();
        if (await dbContext.PlacementDrives.AnyAsync(d => d.TenantId == tenantId && d.DriveCode == driveCode, cancellationToken))
        {
            throw new ConflictException($"Drive code '{driveCode}' already exists.");
        }

        var drive = PlacementDrive.Create(
            tenantId, driveCode, request.CompanyId, request.RecruiterId, request.AcademicYearId,
            request.Title, request.JobRole, request.OpportunityType, request.Location,
            request.PackageCtcMin, request.PackageCtcMax, request.CurrencyCode,
            request.ApplicationDeadlineUtc, request.DriveDateUtc, request.SelectionStagesCsv,
            request.MinimumCgpa, request.MaxActiveBacklogs, request.AllowedBranchIdsCsv,
            request.MinimumYearOfStudy, request.AllowAlumni, request.Description);

        dbContext.PlacementDrives.Add(drive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("placement.drive_created", nameof(PlacementDrive), drive.Id.ToString(), new { drive.DriveCode, drive.Title }, tenantId, cancellationToken: cancellationToken);

        return (await MapDrivesAsync(tenantId, [drive], cancellationToken))[0];
    }

    public async Task<DriveEligibilityCheckDto> CheckDriveEligibilityAsync(
        Guid driveId,
        Guid? studentId,
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var drive = await dbContext.PlacementDrives.AsNoTracking().FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == driveId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementDrive), driveId);

        var student = await ResolveStudentAsync(tenantId, studentId, enforceSelf, cancellationToken);
        return await EvaluateEligibilityAsync(tenantId, drive, student, cancellationToken);
    }

    public async Task<IReadOnlyList<StudentResumeDto>> GetResumesAsync(
        Guid? collegeId,
        Guid? studentId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentResumes.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            query = query.Where(r => r.StudentId == selfStudent.Id);
        }
        else if (studentId.HasValue)
        {
            query = query.Where(r => r.StudentId == studentId.Value);
        }

        var rows = await query.OrderByDescending(r => r.IsDefault).ThenByDescending(r => r.CreatedAtUtc).ToListAsync(cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(r =>
        {
            students.TryGetValue(r.StudentId, out var st);
            return new StudentResumeDto(
                r.Id, r.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                r.Title, r.FileName, r.ContentType, r.SizeBytes, r.SkillsCsv, r.PortfolioUrl, r.IsDefault, r.IsVerified, r.VerifiedBy);
        }).ToList();
    }

    public async Task<StudentResumeDto> UploadResumeAsync(
        Guid? collegeId,
        Guid? studentId,
        string title,
        string? skillsCsv,
        string? portfolioUrl,
        bool isDefault,
        string fileName,
        string contentType,
        Stream content,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await ResolveStudentAsync(tenantId, studentId, enforceSelf, cancellationToken);
        var stored = await fileStorage.SaveAsync(tenantId, "placement-resumes", fileName, contentType, content, cancellationToken);

        if (isDefault)
        {
            var prev = await dbContext.StudentResumes.Where(r => r.TenantId == tenantId && r.StudentId == student.Id && r.IsDefault).ToListAsync(cancellationToken);
            foreach (var p in prev) p.SetDefault(false);
        }

        var resume = StudentResume.Create(tenantId, student.Id, title, stored.FileName, stored.ContentType, stored.SizeBytes, stored.StorageKey, skillsCsv, portfolioUrl, isDefault);
        dbContext.StudentResumes.Add(resume);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentResumeDto(
            resume.Id, resume.StudentId, student.StudentIdNumber, student.FullName,
            resume.Title, resume.FileName, resume.ContentType, resume.SizeBytes,
            resume.SkillsCsv, resume.PortfolioUrl, resume.IsDefault, resume.IsVerified, resume.VerifiedBy);
    }

    public async Task<TenantFileStreamResult> DownloadResumeAsync(
        Guid resumeId,
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var resume = await dbContext.StudentResumes.AsNoTracking().FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == resumeId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentResume), resumeId);

        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            if (selfStudent.Id != resume.StudentId)
            {
                throw new ForbiddenAccessException("Students may only download their own resumes.");
            }
        }

        return await fileStorage.OpenReadAsync(tenantId, resume.StorageKey, cancellationToken);
    }

    public async Task<IReadOnlyList<PlacementApplicationDto>> GetApplicationsAsync(
        Guid? collegeId,
        Guid? driveId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.PlacementApplications.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (driveId.HasValue)
        {
            query = query.Where(a => a.PlacementDriveId == driveId.Value);
        }

        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            query = query.Where(a => a.StudentId == selfStudent.Id);
        }

        var rows = await query.OrderByDescending(a => a.AppliedAtUtc).ToListAsync(cancellationToken);
        return await MapApplicationsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<PlacementApplicationDto> SubmitApplicationAsync(
        SubmitPlacementApplicationRequest request,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var drive = await dbContext.PlacementDrives.AsNoTracking().FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == request.PlacementDriveId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementDrive), request.PlacementDriveId);

        if (drive.Status is PlacementDriveStatus.Closed or PlacementDriveStatus.Completed)
        {
            throw new ConflictException($"Drive '{drive.Title}' is no longer accepting applications.");
        }

        var student = await ResolveStudentAsync(tenantId, request.StudentId, enforceSelf, cancellationToken);
        if (await dbContext.PlacementApplications.AnyAsync(a => a.TenantId == tenantId && a.PlacementDriveId == drive.Id && a.StudentId == student.Id, cancellationToken))
        {
            throw new ConflictException($"Student '{student.FullName}' has already applied to drive '{drive.Title}'.");
        }

        var check = await EvaluateEligibilityAsync(tenantId, drive, student, cancellationToken);
        if (!check.IsEligible)
        {
            throw new ConflictException($"Student does not meet drive eligibility criteria: {string.Join("; ", check.FailureReasons)}");
        }

        Guid? resumeId = request.StudentResumeId;
        if (!resumeId.HasValue)
        {
            resumeId = await dbContext.StudentResumes.AsNoTracking()
                .Where(r => r.TenantId == tenantId && r.StudentId == student.Id)
                .OrderByDescending(r => r.IsDefault).ThenByDescending(r => r.CreatedAtUtc)
                .Select(r => (Guid?)r.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var appNumber = $"PA-{dateTimeProvider.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var app = PlacementApplication.Create(
            tenantId, appNumber, drive.Id, student.Id, resumeId, check.StudentCgpa, check.StudentActiveBacklogs, dateTimeProvider.UtcNow);

        dbContext.PlacementApplications.Add(app);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("placement.application_submitted", nameof(PlacementApplication), app.Id.ToString(), new { app.ApplicationNumber, drive.DriveCode }, tenantId, cancellationToken: cancellationToken);

        return (await MapApplicationsAsync(tenantId, [app], cancellationToken))[0];
    }

    public async Task<PlacementApplicationDto> AdvanceApplicationStageAsync(
        Guid applicationId,
        AdvancePlacementApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.PlacementApplications.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == applicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementApplication), applicationId);

        app.AdvanceStage(request.StageName, request.Status, request.StageNotes);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapApplicationsAsync(tenantId, [app], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<PlacementInterviewScheduleDto>> GetInterviewsAsync(
        Guid? collegeId,
        Guid? driveId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.PlacementInterviewSchedules.AsNoTracking().Where(i => i.TenantId == tenantId);
        if (driveId.HasValue)
        {
            query = query.Where(i => i.PlacementDriveId == driveId.Value);
        }

        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            var myAppIds = await dbContext.PlacementApplications.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.StudentId == selfStudent.Id)
                .Select(a => a.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(i => myAppIds.Contains(i.PlacementApplicationId));
        }

        var rows = await query.OrderBy(i => i.ScheduledStartUtc).ToListAsync(cancellationToken);
        return await MapInterviewsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<PlacementInterviewScheduleDto> ScheduleInterviewAsync(
        ScheduleInterviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.PlacementApplications.FirstOrDefaultAsync(
            a => a.TenantId == tenantId && a.Id == request.PlacementApplicationId && a.PlacementDriveId == request.PlacementDriveId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementApplication), request.PlacementApplicationId);

        var interview = PlacementInterviewSchedule.Create(
            tenantId, request.PlacementDriveId, app.Id, request.RoundName, request.RoundNumber,
            request.ScheduledStartUtc, request.ScheduledEndUtc, request.Mode, request.LocationOrMeetingLink, request.PanelMembers);

        app.AdvanceStage(request.RoundName, PlacementApplicationStatus.Interviewing, "Interview scheduled");
        dbContext.PlacementInterviewSchedules.Add(interview);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapInterviewsAsync(tenantId, [interview], cancellationToken))[0];
    }

    public async Task<PlacementInterviewScheduleDto> RecordInterviewOutcomeAsync(
        Guid interviewId,
        RecordInterviewOutcomeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var interview = await dbContext.PlacementInterviewSchedules.FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == interviewId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementInterviewSchedule), interviewId);

        interview.RecordOutcome(request.Outcome, request.FeedbackScore, request.FeedbackNotes);
        if (request.Outcome == InterviewOutcome.Failed)
        {
            var app = await dbContext.PlacementApplications.FirstOrDefaultAsync(a => a.Id == interview.PlacementApplicationId, cancellationToken);
            app?.AdvanceStage(interview.RoundName, PlacementApplicationStatus.Rejected, request.FeedbackNotes ?? "Did not clear round");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapInterviewsAsync(tenantId, [interview], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<PlacementOfferLetterDto>> GetOfferLettersAsync(
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.PlacementOfferLetters.AsNoTracking().Where(o => o.TenantId == tenantId);
        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            query = query.Where(o => o.StudentId == selfStudent.Id);
        }

        var rows = await query.OrderByDescending(o => o.OfferIssuedAtUtc).ToListAsync(cancellationToken);
        return await MapOfferLettersAsync(tenantId, rows, cancellationToken);
    }

    public async Task<PlacementOfferLetterDto> IssueOfferLetterAsync(
        IssueOfferLetterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.PlacementApplications.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == request.PlacementApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementApplication), request.PlacementApplicationId);

        var drive = await dbContext.PlacementDrives.AsNoTracking().FirstAsync(d => d.Id == app.PlacementDriveId, cancellationToken);

        var offerNum = $"OFR-{dateTimeProvider.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var offer = PlacementOfferLetter.Create(
            tenantId, offerNum, drive.Id, app.Id, drive.CompanyId, app.StudentId,
            request.JobTitle, request.AnnualPackageCtc, request.CurrencyCode, request.JoiningDate,
            dateTimeProvider.UtcNow, request.AcceptanceDeadlineDate, request.Remarks);

        app.AdvanceStage("Offer Issued", PlacementApplicationStatus.Selected, $"Offer {offerNum} issued");
        dbContext.PlacementOfferLetters.Add(offer);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("placement.offer_issued", nameof(PlacementOfferLetter), offer.Id.ToString(), new { offer.OfferNumber, offer.AnnualPackageCtc }, tenantId, cancellationToken: cancellationToken);

        return (await MapOfferLettersAsync(tenantId, [offer], cancellationToken))[0];
    }

    public async Task<PlacementOfferLetterDto> UploadOfferLetterDocumentAsync(
        Guid offerId,
        Guid? collegeId,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var offer = await dbContext.PlacementOfferLetters.FirstOrDefaultAsync(o => o.TenantId == tenantId && o.Id == offerId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementOfferLetter), offerId);

        var stored = await fileStorage.SaveAsync(tenantId, "placement-offers", fileName, contentType, content, cancellationToken);
        offer.AttachDocument(stored.StorageKey, stored.FileName, stored.ContentType);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapOfferLettersAsync(tenantId, [offer], cancellationToken))[0];
    }

    public async Task<TenantFileStreamResult> DownloadOfferLetterDocumentAsync(
        Guid offerId,
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var offer = await dbContext.PlacementOfferLetters.AsNoTracking().FirstOrDefaultAsync(o => o.TenantId == tenantId && o.Id == offerId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementOfferLetter), offerId);

        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            if (selfStudent.Id != offer.StudentId)
            {
                throw new ForbiddenAccessException("Students may only download their own offer letters.");
            }
        }

        if (string.IsNullOrWhiteSpace(offer.OfferDocumentStorageKey))
        {
            throw new NotFoundException("OfferLetterDocument", offerId);
        }

        return await fileStorage.OpenReadAsync(tenantId, offer.OfferDocumentStorageKey, cancellationToken);
    }

    public async Task<PlacementOfferLetterDto> RespondOfferLetterAsync(
        Guid offerId,
        RespondOfferLetterRequest request,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var offer = await dbContext.PlacementOfferLetters.FirstOrDefaultAsync(o => o.TenantId == tenantId && o.Id == offerId, cancellationToken)
            ?? throw new NotFoundException(nameof(PlacementOfferLetter), offerId);

        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            if (selfStudent.Id != offer.StudentId)
            {
                throw new ForbiddenAccessException("Students may only respond to their own offer letters.");
            }
        }

        offer.Respond(request.Accept, dateTimeProvider.UtcNow, request.Remarks);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("placement.offer_responded", nameof(PlacementOfferLetter), offer.Id.ToString(), new { offer.Status }, tenantId, cancellationToken: cancellationToken);

        return (await MapOfferLettersAsync(tenantId, [offer], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<StudentInternshipDto>> GetInternshipsAsync(
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentInternships.AsNoTracking().Where(i => i.TenantId == tenantId);
        if (enforceSelf)
        {
            var selfStudent = await ResolveStudentAsync(tenantId, null, true, cancellationToken);
            query = query.Where(i => i.StudentId == selfStudent.Id);
        }

        var rows = await query.OrderByDescending(i => i.StartDate).ToListAsync(cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(i =>
        {
            students.TryGetValue(i.StudentId, out var st);
            return new StudentInternshipDto(
                i.Id, i.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                i.CompanyId, i.CompanyName, i.RoleTitle, i.StartDate, i.EndDate,
                i.MonthlyStipend, i.CurrencyCode, i.FacultyMentorName, i.IndustrySupervisorName, i.Status, i.EvaluationRemarks);
        }).ToList();
    }

    public async Task<StudentInternshipDto> CreateInternshipAsync(
        CreateStudentInternshipRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.AsNoTracking().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        var internship = StudentInternship.Create(
            tenantId, student.Id, request.CompanyId, request.CompanyName, request.RoleTitle,
            request.StartDate, request.EndDate, request.MonthlyStipend, request.CurrencyCode,
            request.FacultyMentorName, request.IndustrySupervisorName);

        dbContext.StudentInternships.Add(internship);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentInternshipDto(
            internship.Id, internship.StudentId, student.StudentIdNumber, student.FullName,
            internship.CompanyId, internship.CompanyName, internship.RoleTitle, internship.StartDate, internship.EndDate,
            internship.MonthlyStipend, internship.CurrencyCode, internship.FacultyMentorName, internship.IndustrySupervisorName,
            internship.Status, internship.EvaluationRemarks);
    }

    public async Task<StudentInternshipDto> UpdateInternshipStatusAsync(
        Guid internshipId,
        UpdateInternshipStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var internship = await dbContext.StudentInternships.FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == internshipId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentInternship), internshipId);

        internship.UpdateStatus(request.Status, request.EndDate, request.EvaluationRemarks);
        await dbContext.SaveChangesAsync(cancellationToken);

        var student = await dbContext.Students.AsNoTracking().FirstAsync(s => s.Id == internship.StudentId, cancellationToken);
        return new StudentInternshipDto(
            internship.Id, internship.StudentId, student.StudentIdNumber, student.FullName,
            internship.CompanyId, internship.CompanyName, internship.RoleTitle, internship.StartDate, internship.EndDate,
            internship.MonthlyStipend, internship.CurrencyCode, internship.FacultyMentorName, internship.IndustrySupervisorName,
            internship.Status, internship.EvaluationRemarks);
    }

    public async Task<IReadOnlyList<AlumniPlacementRecordDto>> GetAlumniPlacementsAsync(
        Guid? collegeId,
        int? graduationYear,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.AlumniPlacementRecords.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (graduationYear.HasValue)
        {
            query = query.Where(a => a.GraduationYear == graduationYear.Value);
        }

        var rows = await query.OrderByDescending(a => a.GraduationYear).ThenBy(a => a.CompanyName).ToListAsync(cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(a =>
        {
            students.TryGetValue(a.StudentId, out var st);
            return new AlumniPlacementRecordDto(
                a.Id, a.StudentId, st?.StudentIdNumber ?? "ALU", st?.FullName ?? "Alumni",
                a.GraduationYear, a.CompanyName, a.JobTitle, a.Location, a.AnnualPackage, a.CurrencyCode,
                a.EmploymentStartDate, a.IsCurrentRole, a.IsHigherStudies, a.InstitutionName, a.LinkedInUrl, a.VerifiedBy);
        }).ToList();
    }

    public async Task<AlumniPlacementRecordDto> CreateAlumniPlacementAsync(
        CreateAlumniPlacementRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        var actor = currentUserService.Email ?? "Placement Officer";
        var record = AlumniPlacementRecord.Create(
            tenantId, student.Id, request.GraduationYear, request.CompanyName, request.JobTitle,
            request.Location, request.AnnualPackage, request.CurrencyCode, request.EmploymentStartDate,
            request.IsCurrentRole, request.IsHigherStudies, request.InstitutionName, request.LinkedInUrl, actor);

        if (request.IsCurrentRole && student.Status is not (StudentStatus.Withdrawn or StudentStatus.TransferredOut))
        {
            student.ConvertToAlumni(
                new DateOnly(request.GraduationYear, 5, 31),
                student.AlumniEmail ?? student.Email,
                request.IsHigherStudies ? request.InstitutionName : request.CompanyName,
                $"Placement Alumni Record: {request.JobTitle}",
                dateTimeProvider.UtcNow);
        }

        dbContext.AlumniPlacementRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AlumniPlacementRecordDto(
            record.Id, record.StudentId, student.StudentIdNumber, student.FullName,
            record.GraduationYear, record.CompanyName, record.JobTitle, record.Location,
            record.AnnualPackage, record.CurrencyCode, record.EmploymentStartDate,
            record.IsCurrentRole, record.IsHigherStudies, record.InstitutionName, record.LinkedInUrl, record.VerifiedBy);
    }

    public async Task<PlacementStatisticsDto> GetStatisticsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var companies = await dbContext.PlacementCompanies.AsNoTracking().Where(c => c.TenantId == tenantId).ToListAsync(cancellationToken);
        var openDrives = await dbContext.PlacementDrives.AsNoTracking().CountAsync(d => d.TenantId == tenantId && (d.Status == PlacementDriveStatus.Open || d.Status == PlacementDriveStatus.InProgress), cancellationToken);
        var apps = await dbContext.PlacementApplications.AsNoTracking().Where(a => a.TenantId == tenantId && a.Status != PlacementApplicationStatus.Withdrawn).ToListAsync(cancellationToken);
        var offers = await dbContext.PlacementOfferLetters.AsNoTracking().Where(o => o.TenantId == tenantId).ToListAsync(cancellationToken);
        var activeInternships = await dbContext.StudentInternships.AsNoTracking().CountAsync(i => i.TenantId == tenantId && i.Status == InternshipStatus.Active, cancellationToken);
        var alumniCount = await dbContext.AlumniPlacementRecords.AsNoTracking().CountAsync(a => a.TenantId == tenantId, cancellationToken);
        var drives = await dbContext.PlacementDrives.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.CompanyId, cancellationToken);

        var acceptedOffers = offers.Where(o => o.Status == OfferLetterStatus.Accepted).ToList();
        var eligiblePoolCount = Math.Max(1, await dbContext.Students.AsNoTracking().CountAsync(s => s.TenantId == tenantId && s.Status == StudentStatus.Active, cancellationToken));
        var distinctPlacedStudents = acceptedOffers.Select(o => o.StudentId).Distinct().Count();
        var placementRate = Math.Round((decimal)distinctPlacedStudents / eligiblePoolCount * 100m, 1, MidpointRounding.AwayFromZero);

        var packageSource = acceptedOffers.Count > 0 ? acceptedOffers : offers;
        var avgCtc = packageSource.Count > 0 ? Math.Round(packageSource.Average(o => o.AnnualPackageCtc), 2, MidpointRounding.AwayFromZero) : 0m;
        var maxCtc = packageSource.Count > 0 ? packageSource.Max(o => o.AnnualPackageCtc) : 0m;

        var byCompany = companies.Select(c =>
        {
            var cAppCount = apps.Count(a => drives.TryGetValue(a.PlacementDriveId, out var cid) && cid == c.Id);
            var cOfferCount = offers.Count(o => o.CompanyId == c.Id);
            return new CompanyPlacementCountDto(c.Name, cAppCount, cOfferCount);
        }).OrderByDescending(x => x.OffersCount).ThenByDescending(x => x.ApplicationsCount).Take(12).ToList();

        return new PlacementStatisticsDto(
            college?.Name ?? "CollegeERP Placement Cell",
            companies.Count,
            openDrives,
            apps.Count,
            offers.Count,
            acceptedOffers.Count,
            Math.Min(100m, placementRate),
            avgCtc,
            maxCtc,
            activeInternships,
            alumniCount,
            byCompany);
    }

    public async Task<ExcelExportFileDto> ExportStatisticsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var stats = await GetStatisticsAsync(collegeId, cancellationToken);
        var headers = new[] { "Company", "Applications", "Offers Issued" };
        var rows = stats.ByCompany.Select(c => (IReadOnlyList<object?>)[c.CompanyName, c.ApplicationsCount, c.OffersCount]).ToList();
        return XlsxWorkbookBuilder.Build("placement-statistics-report.xlsx", "PlacementStats", headers, rows);
    }

    private async Task<Student> ResolveStudentAsync(Guid tenantId, Guid? explicitStudentId, bool enforceSelf, CancellationToken cancellationToken)
    {
        if (enforceSelf || !explicitStudentId.HasValue)
        {
            var hasUserId = Guid.TryParse(currentUserService.UserId, out var parsedUserId);
            var email = currentUserService.Email?.Trim().ToLowerInvariant();
            var selfStudent = await dbContext.Students.FirstOrDefaultAsync(
                s => s.TenantId == tenantId && ((hasUserId && s.UserId == parsedUserId) || (email != null && s.Email == email)),
                cancellationToken);

            return selfStudent ?? throw new ForbiddenAccessException("No student profile is linked to your account.");
        }

        return await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == explicitStudentId.Value, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), explicitStudentId.Value);
    }

    private async Task<DriveEligibilityCheckDto> EvaluateEligibilityAsync(
        Guid tenantId,
        PlacementDrive drive,
        Student student,
        CancellationToken cancellationToken)
    {
        var activeBacklogs = await dbContext.StudentBacklogs.AsNoTracking()
            .CountAsync(b => b.TenantId == tenantId && b.StudentId == student.Id && b.Status != BacklogStatus.Cleared, cancellationToken);

        var reasons = new List<string>();
        if (student.Status == StudentStatus.Alumni && !drive.AllowAlumni)
        {
            reasons.Add("Alumni are not eligible for this placement drive.");
        }
        else if (student.Status is StudentStatus.Suspended or StudentStatus.Withdrawn or StudentStatus.TransferredOut)
        {
            reasons.Add($"Student status '{student.Status}' is not eligible.");
        }

        if (student.CumulativeGpa < drive.MinimumCgpa)
        {
            reasons.Add($"CGPA {student.CumulativeGpa:F2} is below required minimum {drive.MinimumCgpa:F2}.");
        }

        if (activeBacklogs > drive.MaxActiveBacklogs)
        {
            reasons.Add($"Active backlogs ({activeBacklogs}) exceed allowed maximum ({drive.MaxActiveBacklogs}).");
        }

        if (drive.MinimumYearOfStudy.HasValue && student.CurrentYearOfStudy < drive.MinimumYearOfStudy.Value)
        {
            reasons.Add($"Year of study ({student.CurrentYearOfStudy}) is below required year ({drive.MinimumYearOfStudy.Value}).");
        }

        if (!string.IsNullOrWhiteSpace(drive.AllowedBranchIdsCsv))
        {
            var allowed = drive.AllowedBranchIdsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (!student.BranchId.HasValue || !allowed.Contains(student.BranchId.Value.ToString(), StringComparer.OrdinalIgnoreCase))
            {
                reasons.Add("Student academic branch is outside the drive eligibility filter.");
            }
        }

        return new DriveEligibilityCheckDto(drive.Id, student.Id, student.FullName, reasons.Count == 0, student.CumulativeGpa, activeBacklogs, reasons);
    }

    private async Task<IReadOnlyList<PlacementDriveDto>> MapDrivesAsync(
        Guid tenantId,
        IReadOnlyList<PlacementDrive> drives,
        CancellationToken cancellationToken)
    {
        if (drives.Count == 0) return [];
        var companies = await dbContext.PlacementCompanies.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var recruiters = await dbContext.PlacementRecruiters.AsNoTracking().Where(r => r.TenantId == tenantId).ToDictionaryAsync(r => r.Id, r => r.FullName, cancellationToken);
        var apps = await dbContext.PlacementApplications.AsNoTracking().Where(a => a.TenantId == tenantId && a.Status != PlacementApplicationStatus.Withdrawn).Select(a => a.PlacementDriveId).ToListAsync(cancellationToken);
        var offers = await dbContext.PlacementOfferLetters.AsNoTracking().Where(o => o.TenantId == tenantId).Select(o => o.PlacementDriveId).ToListAsync(cancellationToken);

        return drives.Select(d => new PlacementDriveDto(
            d.Id, d.DriveCode, d.CompanyId, companies.TryGetValue(d.CompanyId, out var cn) ? cn : "Company",
            d.RecruiterId, d.RecruiterId.HasValue && recruiters.TryGetValue(d.RecruiterId.Value, out var rn) ? rn : null,
            d.Title, d.JobRole, d.OpportunityType, d.Location, d.PackageCtcMin, d.PackageCtcMax, d.CurrencyCode,
            d.ApplicationDeadlineUtc, d.DriveDateUtc, d.Status, d.SelectionStagesCsv, d.MinimumCgpa, d.MaxActiveBacklogs,
            d.AllowedBranchIdsCsv, d.MinimumYearOfStudy, d.AllowAlumni,
            apps.Count(id => id == d.Id), offers.Count(id => id == d.Id))).ToList();
    }

    private async Task<IReadOnlyList<PlacementApplicationDto>> MapApplicationsAsync(
        Guid tenantId,
        IReadOnlyList<PlacementApplication> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var drives = await dbContext.PlacementDrives.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d, cancellationToken);
        var companies = await dbContext.PlacementCompanies.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(a =>
        {
            drives.TryGetValue(a.PlacementDriveId, out var d);
            students.TryGetValue(a.StudentId, out var st);
            var companyName = d is not null && companies.TryGetValue(d.CompanyId, out var cn) ? cn : "Company";
            return new PlacementApplicationDto(
                a.Id, a.ApplicationNumber, a.PlacementDriveId, d?.Title ?? "Drive", companyName,
                a.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                a.StudentResumeId, a.CurrentStage, a.Status, a.StudentCgpaSnapshot, a.ActiveBacklogsSnapshot,
                a.StageNotes, a.AppliedAtUtc);
        }).ToList();
    }

    private async Task<IReadOnlyList<PlacementInterviewScheduleDto>> MapInterviewsAsync(
        Guid tenantId,
        IReadOnlyList<PlacementInterviewSchedule> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var drives = await dbContext.PlacementDrives.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Title, cancellationToken);
        var apps = await dbContext.PlacementApplications.AsNoTracking().Where(a => a.TenantId == tenantId).ToDictionaryAsync(a => a.Id, a => a.StudentId, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.FullName, cancellationToken);

        return rows.Select(i =>
        {
            drives.TryGetValue(i.PlacementDriveId, out var dt);
            var stName = apps.TryGetValue(i.PlacementApplicationId, out var sid) && students.TryGetValue(sid, out var sn) ? sn : "Candidate";
            return new PlacementInterviewScheduleDto(
                i.Id, i.PlacementDriveId, dt ?? "Drive", i.PlacementApplicationId, stName,
                i.RoundName, i.RoundNumber, i.ScheduledStartUtc, i.ScheduledEndUtc, i.Mode,
                i.LocationOrMeetingLink, i.PanelMembers, i.Status, i.Outcome, i.FeedbackScore, i.FeedbackNotes);
        }).ToList();
    }

    private async Task<IReadOnlyList<PlacementOfferLetterDto>> MapOfferLettersAsync(
        Guid tenantId,
        IReadOnlyList<PlacementOfferLetter> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var drives = await dbContext.PlacementDrives.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Title, cancellationToken);
        var companies = await dbContext.PlacementCompanies.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(o =>
        {
            drives.TryGetValue(o.PlacementDriveId, out var dt);
            companies.TryGetValue(o.CompanyId, out var cn);
            students.TryGetValue(o.StudentId, out var st);
            return new PlacementOfferLetterDto(
                o.Id, o.OfferNumber, o.PlacementDriveId, dt ?? "Drive", o.PlacementApplicationId,
                o.CompanyId, cn ?? "Company", o.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                o.JobTitle, o.AnnualPackageCtc, o.CurrencyCode, o.JoiningDate, o.OfferIssuedAtUtc,
                o.AcceptanceDeadlineDate, o.Status, o.StudentResponseAtUtc, o.OfferDocumentFileName, o.Remarks);
        }).ToList();
    }
}
