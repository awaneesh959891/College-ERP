using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Students.Abstractions;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Students.Services;

internal sealed class StudentPortalService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    ICurrentTenantService currentTenantService,
    ITenantFileStorageService fileStorage,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IStudentPortalService
{
    public async Task<StudentPortalDashboardDto> GetDashboardAsync(
        Guid? studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalStudentAsync(studentId, collegeId, cancellationToken);
        if (resolved is null)
        {
            return new StudentPortalDashboardDto(
                HasLinkedStudentProfile: false,
                EmptyStateMessage: currentUserService.HasPermission(Permissions.Students.Read)
                    ? "No students are enrolled yet for this college. Enroll an applicant or create a student record to preview the portal."
                    : "Your user account is not yet linked to a student profile. Contact your college registrar to link your account.",
                Overview: null,
                StudentProfile: null,
                UpcomingClasses: [],
                Timetable: [],
                ExamSchedules: [],
                CourseResults: [],
                SemesterRegistrations: [],
                Assignments: [],
                Fees: null,
                Notifications: [],
                Announcements: [],
                Documents: [],
                Certificates: [],
                LibraryLoans: [],
                Hostel: null,
                Transport: null,
                SupportRequests: []);
        }

        var (student, tenantId) = resolved.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var profile = await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "College";

        var timetable = await dbContext.StudentTimetableEntries.AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.CourseId == student.CourseId &&
                        (t.SectionId == null || t.SectionId == student.SectionId) &&
                        (t.BranchId == null || t.BranchId == student.BranchId))
            .OrderBy(t => t.DayOfWeek)
            .ThenBy(t => t.StartTime)
            .Select(t => new StudentTimetableEntryDto(
                t.Id, t.CourseId, t.BranchId, t.SectionId, t.SemesterId, t.SubjectId,
                t.SubjectName, t.FacultyName, t.RoomLabel, t.DayOfWeek, t.StartTime, t.EndTime, t.SessionType))
            .ToListAsync(cancellationToken);

        var today = dateTimeProvider.UtcNow.DayOfWeek;
        var tomorrow = (DayOfWeek)(((int)today + 1) % 7);
        var upcomingClasses = timetable
            .Where(t => t.DayOfWeek == today || t.DayOfWeek == tomorrow)
            .Take(8)
            .ToList();
        if (upcomingClasses.Count == 0)
        {
            upcomingClasses = timetable.Take(6).ToList();
        }

        var todayDate = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var exams = await dbContext.StudentExamSchedules.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.CourseId == student.CourseId)
            .OrderBy(e => e.ExamDate)
            .ThenBy(e => e.StartTime)
            .Select(e => new StudentExamScheduleDto(
                e.Id, e.CourseId, e.SemesterId, e.SubjectId, e.ExamName, e.SubjectName,
                e.ExamType, e.ExamDate, e.StartTime, e.EndTime, e.HallOrRoom, e.SeatNumber, e.MaxMarks))
            .ToListAsync(cancellationToken);

        var courses = await GetCourseResultsInternalAsync(student.Id, tenantId, cancellationToken);
        var semesterRegs = await GetSemesterRegistrationsInternalAsync(student.Id, tenantId, cancellationToken);

        var assignments = await dbContext.StudentAssignments.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.StudentId == student.Id)
            .OrderBy(a => a.DueAtUtc)
            .Select(a => new StudentAssignmentDto(
                a.Id, a.StudentId, a.SubjectId, a.SubjectName, a.Title, a.Description,
                a.DueAtUtc, a.MaxScore, a.Status, a.SubmittedAtUtc, a.SubmissionNotes,
                a.Score, a.Feedback))
            .ToListAsync(cancellationToken);

        var feeSummary = await BuildFeeSummaryAsync(student.Id, tenantId, cancellationToken);

        var notifications = await dbContext.StudentCommunications.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.StudentId == student.Id)
            .OrderByDescending(c => c.SentAtUtc)
            .Select(c => new StudentCommunicationDto(
                c.Id, c.StudentId, c.Channel, c.Subject, c.MessageBody,
                c.RecipientAddress, c.SentBy, c.SentAtUtc, c.IsRead, c.ReadAtUtc))
            .ToListAsync(cancellationToken);

        var notices = await dbContext.CollegeNotices.AsNoTracking()
            .Where(n => n.TenantId == tenantId && n.IsPublished &&
                        (n.ExpiresAtUtc == null || n.ExpiresAtUtc >= dateTimeProvider.UtcNow))
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.PublishedAtUtc ?? n.CreatedAtUtc)
            .Take(12)
            .Select(n => new StudentPortalAnnouncementDto(
                n.Id,
                n.Title,
                n.Content,
                n.Category.ToString(),
                n.Priority.ToString(),
                n.IsPinned,
                n.PublishedAtUtc ?? n.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var certificates = await dbContext.StudentCertificates.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.StudentId == student.Id)
            .OrderByDescending(c => c.IssuedDate)
            .Select(c => new StudentCertificateDto(
                c.Id, c.StudentId, student.StudentIdNumber, student.FullName,
                c.CertificateNumber, c.CertificateType, c.Title, c.Purpose, c.RenderedBody,
                c.VerificationCode, c.Status, c.IssuedDate, c.IssuedBy, c.RevocationReason, c.RevokedAtUtc))
            .ToListAsync(cancellationToken);

        var libraryLoans = await GetLibraryLoansInternalAsync(student.Id, tenantId, cancellationToken);

        var requests = await dbContext.StudentRequests.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StudentId == student.Id)
            .OrderByDescending(r => r.SubmittedAtUtc)
            .Select(r => new StudentRequestDto(
                r.Id, r.StudentId, student.StudentIdNumber, student.FullName,
                r.RequestNumber, r.Category, r.Priority, r.Subject, r.Description,
                r.Status, r.ResolutionNotes, r.AssignedTo, r.SubmittedAtUtc, r.ResolvedAtUtc))
            .ToListAsync(cancellationToken);

        var overview = new StudentPortalOverviewDto(
            student.Id,
            student.StudentIdNumber,
            student.RollNumber,
            student.FullName,
            student.Email,
            student.PhoneNumber,
            collegeName,
            profile.CourseName,
            profile.BranchName,
            profile.AcademicYearName,
            profile.SemesterName,
            profile.SectionName,
            student.CurrentYearOfStudy,
            student.BatchLabel,
            student.Status,
            student.CumulativeGpa,
            student.AttendancePercentage,
            student.TotalCreditsEarned,
            courses.Count(c => c.Status != RegistrationStatus.Dropped),
            assignments.Count(a => a.Status is AssignmentSubmissionStatus.Assigned or AssignmentSubmissionStatus.Missing),
            exams.Count(e => e.ExamDate >= todayDate),
            feeSummary.TotalDue,
            feeSummary.CurrencyCode,
            libraryLoans.Count(l => l.Status is LibraryLoanStatus.Issued or LibraryLoanStatus.Overdue),
            notifications.Count(n => !n.IsRead),
            requests.Count(r => r.Status is StudentRequestStatus.Submitted or StudentRequestStatus.InReview));

        return new StudentPortalDashboardDto(
            HasLinkedStudentProfile: true,
            EmptyStateMessage: null,
            Overview: overview,
            StudentProfile: profile,
            UpcomingClasses: upcomingClasses,
            Timetable: timetable,
            ExamSchedules: exams,
            CourseResults: courses,
            SemesterRegistrations: semesterRegs,
            Assignments: assignments,
            Fees: feeSummary,
            Notifications: notifications,
            Announcements: notices,
            Documents: profile.Documents,
            Certificates: certificates,
            LibraryLoans: libraryLoans,
            Hostel: new StudentHostelDetailsDto(
                student.IsHostelResident, student.HostelBlockName, student.HostelRoomNumber,
                student.HostelBedNumber, student.HostelWardenName, student.HostelWardenPhone,
                student.HostelFeeStatus),
            Transport: new StudentTransportDetailsDto(
                student.UsesTransport, student.TransportRouteName, student.TransportBusNumber,
                student.TransportPickupStop, student.TransportPickupTime, student.TransportDriverName,
                student.TransportDriverPhone, student.TransportPassNumber),
            SupportRequests: requests);
    }

    public async Task<StudentRequestDto> SubmitSelfRequestAsync(
        CreateStudentRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        var (student, tenantId) = await ResolveStrictOwnStudentAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var seq = await dbContext.StudentRequests.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var reqNumber = $"SRQ-{now.Year}-{seq:D5}";

        var req = StudentRequest.Create(
            tenantId, student.Id, reqNumber, command.Category, command.Priority,
            command.Subject, command.Description, now);

        dbContext.StudentRequests.Add(req);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_SELF_REQUEST_SUBMITTED", nameof(StudentRequest), req.Id.ToString(), new { student.Id, reqNumber }, tenantId, cancellationToken: cancellationToken);

        return new StudentRequestDto(
            req.Id, req.StudentId, student.StudentIdNumber, student.FullName,
            req.RequestNumber, req.Category, req.Priority, req.Subject, req.Description,
            req.Status, req.ResolutionNotes, req.AssignedTo, req.SubmittedAtUtc, req.ResolvedAtUtc);
    }

    public async Task<StudentRequestDto> CancelSelfRequestAsync(
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var (student, tenantId) = await ResolveStrictOwnStudentAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var req = await dbContext.StudentRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.StudentId == student.Id && r.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentRequest), requestId);

        if (req.Status is StudentRequestStatus.Completed or StudentRequestStatus.Rejected)
        {
            throw new ConflictException($"Cannot cancel a request in '{req.Status}' state.");
        }

        req.UpdateStatus(StudentRequestStatus.Cancelled, "Cancelled by student", req.AssignedTo, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentRequestDto(
            req.Id, req.StudentId, student.StudentIdNumber, student.FullName,
            req.RequestNumber, req.Category, req.Priority, req.Subject, req.Description,
            req.Status, req.ResolutionNotes, req.AssignedTo, req.SubmittedAtUtc, req.ResolvedAtUtc);
    }

    public async Task<StudentAssignmentDto> SubmitAssignmentAsync(
        Guid assignmentId,
        SubmitAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var (student, tenantId) = await ResolveStrictOwnStudentAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var assignment = await dbContext.StudentAssignments
            .FirstOrDefaultAsync(a => a.Id == assignmentId && a.StudentId == student.Id && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentAssignment), assignmentId);

        try
        {
            assignment.Submit(request.SubmissionNotes, dateTimeProvider.UtcNow);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_ASSIGNMENT_SUBMITTED", nameof(StudentAssignment), assignment.Id.ToString(), new { student.Id, assignment.Status }, tenantId, cancellationToken: cancellationToken);

        return new StudentAssignmentDto(
            assignment.Id, assignment.StudentId, assignment.SubjectId, assignment.SubjectName,
            assignment.Title, assignment.Description, assignment.DueAtUtc, assignment.MaxScore,
            assignment.Status, assignment.SubmittedAtUtc, assignment.SubmissionNotes,
            assignment.Score, assignment.Feedback);
    }

    public async Task MarkCommunicationReadAsync(Guid communicationId, CancellationToken cancellationToken = default)
    {
        var (student, tenantId) = await ResolveStrictOwnStudentAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var comm = await dbContext.StudentCommunications
            .FirstOrDefaultAsync(c => c.Id == communicationId && c.StudentId == student.Id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentCommunication), communicationId);

        comm.MarkRead(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<StudentDetailDto> UpdateSelfProfileAsync(
        UpdateSelfProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var (student, tenantId) = await ResolveStrictOwnStudentAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var tracked = await dbContext.Students
            .FirstAsync(s => s.Id == student.Id && s.TenantId == tenantId, cancellationToken);

        tracked.UpdateSelfServiceProfile(
            request.PhoneNumber, request.AlternatePhone, request.AddressLine1,
            request.AddressLine2, request.City, request.State, request.Country, request.PostalCode);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_SELF_PROFILE_UPDATED", nameof(Student), tracked.Id.ToString(), null, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, tracked.Id, tenantId, cancellationToken);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> DownloadOwnDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var (student, tenantId) = await ResolveStrictOwnStudentAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.StudentDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.StudentId == student.Id && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentDocument), documentId);

        var stored = await fileStorage.OpenReadAsync(tenantId, doc.StorageKey, cancellationToken);
        return (stored.Content, doc.FileName, doc.ContentType);
    }

    public async Task<IReadOnlyList<StudentTimetableEntryDto>> GetTimetableEntriesAsync(
        Guid? collegeId,
        Guid? courseId,
        Guid? sectionId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentTimetableEntries.AsNoTracking().Where(t => t.TenantId == tenantId);
        if (courseId.HasValue)
            query = query.Where(t => t.CourseId == courseId.Value);
        if (sectionId.HasValue)
            query = query.Where(t => t.SectionId == sectionId.Value);

        return await query.OrderBy(t => t.DayOfWeek).ThenBy(t => t.StartTime)
            .Select(t => new StudentTimetableEntryDto(
                t.Id, t.CourseId, t.BranchId, t.SectionId, t.SemesterId, t.SubjectId,
                t.SubjectName, t.FacultyName, t.RoomLabel, t.DayOfWeek, t.StartTime, t.EndTime, t.SessionType))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentTimetableEntryDto> CreateTimetableEntryAsync(
        CreateTimetableEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entry = StudentTimetableEntry.Create(
            tenantId, request.CourseId, request.BranchId, request.SectionId, request.SemesterId,
            request.SubjectId, request.SubjectName, request.FacultyName, request.RoomLabel,
            request.DayOfWeek, request.StartTime, request.EndTime, request.SessionType);

        dbContext.StudentTimetableEntries.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentTimetableEntryDto(
            entry.Id, entry.CourseId, entry.BranchId, entry.SectionId, entry.SemesterId, entry.SubjectId,
            entry.SubjectName, entry.FacultyName, entry.RoomLabel, entry.DayOfWeek,
            entry.StartTime, entry.EndTime, entry.SessionType);
    }

    public async Task DeleteTimetableEntryAsync(Guid entryId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entry = await dbContext.StudentTimetableEntries
            .FirstOrDefaultAsync(t => t.Id == entryId && t.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentTimetableEntry), entryId);

        entry.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentExamScheduleDto>> GetExamSchedulesAsync(
        Guid? collegeId,
        Guid? courseId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentExamSchedules.AsNoTracking().Where(e => e.TenantId == tenantId);
        if (courseId.HasValue)
            query = query.Where(e => e.CourseId == courseId.Value);

        return await query.OrderBy(e => e.ExamDate).ThenBy(e => e.StartTime)
            .Select(e => new StudentExamScheduleDto(
                e.Id, e.CourseId, e.SemesterId, e.SubjectId, e.ExamName, e.SubjectName,
                e.ExamType, e.ExamDate, e.StartTime, e.EndTime, e.HallOrRoom, e.SeatNumber, e.MaxMarks))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentExamScheduleDto> CreateExamScheduleAsync(
        CreateExamScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var exam = StudentExamSchedule.Create(
            tenantId, request.CourseId, request.SemesterId, request.SubjectId,
            request.ExamName, request.SubjectName, request.ExamType, request.ExamDate,
            request.StartTime, request.EndTime, request.HallOrRoom, request.SeatNumber, request.MaxMarks);

        dbContext.StudentExamSchedules.Add(exam);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentExamScheduleDto(
            exam.Id, exam.CourseId, exam.SemesterId, exam.SubjectId, exam.ExamName,
            exam.SubjectName, exam.ExamType, exam.ExamDate, exam.StartTime, exam.EndTime,
            exam.HallOrRoom, exam.SeatNumber, exam.MaxMarks);
    }

    public async Task DeleteExamScheduleAsync(Guid examId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var exam = await dbContext.StudentExamSchedules
            .FirstOrDefaultAsync(e => e.Id == examId && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentExamSchedule), examId);

        exam.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<StudentAssignmentDto> CreateAssignmentAsync(
        Guid studentId,
        CreateAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.Students.AnyAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Student), studentId);

        var assignment = StudentAssignment.Create(
            tenantId, studentId, request.SubjectId, request.SubjectName,
            request.Title, request.Description, request.DueAtUtc, request.MaxScore);

        dbContext.StudentAssignments.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentAssignmentDto(
            assignment.Id, assignment.StudentId, assignment.SubjectId, assignment.SubjectName,
            assignment.Title, assignment.Description, assignment.DueAtUtc, assignment.MaxScore,
            assignment.Status, assignment.SubmittedAtUtc, assignment.SubmissionNotes,
            assignment.Score, assignment.Feedback);
    }

    public async Task<StudentAssignmentDto> GradeAssignmentAsync(
        Guid assignmentId,
        GradeAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var assignment = await dbContext.StudentAssignments
            .FirstOrDefaultAsync(a => a.Id == assignmentId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentAssignment), assignmentId);

        assignment.Grade(request.Score, request.Feedback);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentAssignmentDto(
            assignment.Id, assignment.StudentId, assignment.SubjectId, assignment.SubjectName,
            assignment.Title, assignment.Description, assignment.DueAtUtc, assignment.MaxScore,
            assignment.Status, assignment.SubmittedAtUtc, assignment.SubmissionNotes,
            assignment.Score, assignment.Feedback);
    }

    public async Task<StudentFeeSummaryDto> GetStudentFeesAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await BuildFeeSummaryAsync(studentId, tenantId, cancellationToken);
    }

    public async Task<StudentFeeItemDto> CreateFeeItemAsync(
        Guid studentId,
        CreateFeeItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.Students.AnyAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Student), studentId);

        var code = request.FeeCode.Trim().ToUpperInvariant();
        if (await dbContext.StudentFeeItems.AnyAsync(f => f.TenantId == tenantId && f.StudentId == studentId && f.FeeCode == code, cancellationToken))
            throw new ConflictException($"Fee code '{code}' already exists for this student.");

        var item = StudentFeeItem.Create(
            tenantId, studentId, request.AcademicYearId, request.SemesterId, code,
            request.Title, request.Category, request.Amount, request.CurrencyCode ?? "INR", request.DueDate);

        dbContext.StudentFeeItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentFeeItemDto(
            item.Id, item.StudentId, item.FeeCode, item.Title, item.Category,
            item.Amount, item.PaidAmount, item.BalanceAmount, item.CurrencyCode,
            item.DueDate, item.Status);
    }

    public async Task<StudentFeePaymentDto> RecordFeePaymentAsync(
        Guid studentId,
        RecordFeePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var feeItem = await dbContext.StudentFeeItems
            .FirstOrDefaultAsync(f => f.Id == request.FeeItemId && f.StudentId == studentId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentFeeItem), request.FeeItemId);

        try
        {
            feeItem.RecordPayment(request.Amount);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        var now = dateTimeProvider.UtcNow;
        var seq = await dbContext.StudentFeePayments.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var receiptNumber = $"RCP-{now.Year}-{seq:D6}";

        var payment = StudentFeePayment.Create(
            tenantId, studentId, feeItem.Id, receiptNumber, request.Amount,
            feeItem.CurrencyCode, request.PaymentMethod, request.TransactionReference, now, request.Notes);

        dbContext.StudentFeePayments.Add(payment);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_FEE_PAYMENT_RECORDED", nameof(StudentFeePayment), payment.Id.ToString(), new { studentId, receiptNumber, request.Amount }, tenantId, cancellationToken: cancellationToken);

        return new StudentFeePaymentDto(
            payment.Id, payment.StudentId, payment.FeeItemId, feeItem.Title,
            payment.ReceiptNumber, payment.Amount, payment.CurrencyCode,
            payment.PaymentMethod, payment.TransactionReference, payment.PaidAtUtc, payment.Notes);
    }

    public async Task<IReadOnlyList<StudentLibraryLoanDto>> GetStudentLibraryLoansAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await GetLibraryLoansInternalAsync(studentId, tenantId, cancellationToken);
    }

    public async Task<StudentLibraryLoanDto> CreateLibraryLoanAsync(
        Guid studentId,
        CreateLibraryLoanRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.Students.AnyAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Student), studentId);

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var loan = StudentLibraryLoan.Create(
            tenantId, studentId, request.BookCode, request.BookTitle, request.Author,
            request.Isbn, today, request.DueDate ?? today.AddDays(14));

        dbContext.StudentLibraryLoans.Add(loan);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentLibraryLoanDto(
            loan.Id, loan.StudentId, loan.BookCode, loan.BookTitle, loan.Author,
            loan.Isbn, loan.IssuedDate, loan.DueDate, loan.ReturnedDate, loan.Status, loan.FineAmount);
    }

    public async Task<StudentLibraryLoanDto> ReturnLibraryLoanAsync(
        Guid loanId,
        ReturnLibraryLoanRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var loan = await dbContext.StudentLibraryLoans
            .FirstOrDefaultAsync(l => l.Id == loanId && l.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentLibraryLoan), loanId);

        var returnedDate = request.ReturnedDate ?? DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        loan.MarkReturned(returnedDate, request.FineAmount);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudentLibraryLoanDto(
            loan.Id, loan.StudentId, loan.BookCode, loan.BookTitle, loan.Author,
            loan.Isbn, loan.IssuedDate, loan.DueDate, loan.ReturnedDate, loan.Status, loan.FineAmount);
    }

    private async Task<(Student Student, Guid TenantId)?> TryResolvePortalStudentAsync(
        Guid? requestedStudentId,
        Guid? requestedCollegeId,
        CancellationToken cancellationToken)
    {
        var canReadDirectory = currentUserService.HasPermission(Permissions.Students.Read);

        if (!canReadDirectory)
        {
            if (requestedCollegeId.HasValue && currentTenantService.TenantId.HasValue && requestedCollegeId.Value != currentTenantService.TenantId.Value)
            {
                throw new TenantIsolationException("Students cannot access portal records of another college.");
            }

            var own = await ResolveOwnStudentOrDefaultAsync(cancellationToken);
            if (own is null)
            {
                return null;
            }

            if (requestedStudentId.HasValue && requestedStudentId.Value != own.Value.Student.Id)
            {
                throw new ForbiddenAccessException("You may only access your own student portal record.");
            }

            return own;
        }

        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(requestedCollegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue)
        {
            return null;
        }

        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        Student? student = null;
        if (requestedStudentId.HasValue && requestedStudentId.Value != Guid.Empty)
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == requestedStudentId.Value && s.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(Student), requestedStudentId.Value);
        }
        else if (Guid.TryParse(currentUserService.UserId, out var userId))
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == userId, cancellationToken);
        }

        student ??= await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.Status == StudentStatus.Active)
            .ThenBy(s => s.StudentIdNumber)
            .FirstOrDefaultAsync(cancellationToken);

        return student is null ? null : (student, tenantId);
    }

    private async Task<(Student Student, Guid TenantId)> ResolveStrictOwnStudentAsync(CancellationToken cancellationToken)
    {
        var own = await ResolveOwnStudentOrDefaultAsync(cancellationToken);
        if (own is null)
        {
            throw new NotFoundException("StudentPortalProfile", currentUserService.UserId ?? "current-user");
        }

        return own.Value;
    }

    private async Task<(Student Student, Guid TenantId)?> ResolveOwnStudentOrDefaultAsync(CancellationToken cancellationToken)
    {
        if (!currentUserService.IsAuthenticated)
        {
            throw new AuthenticationFailedException("Authentication is required.");
        }

        var tenantId = currentTenantService.TenantId
            ?? throw new TenantIsolationException("Student portal requires a tenant-scoped account.");

        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        Student? student = null;
        if (Guid.TryParse(currentUserService.UserId, out var userId))
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == userId, cancellationToken);
        }

        if (student is null && !string.IsNullOrWhiteSpace(currentUserService.Email))
        {
            var normalizedEmail = currentUserService.Email.Trim().ToLowerInvariant();
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Email == normalizedEmail, cancellationToken);
        }

        return student is null ? null : (student, tenantId);
    }

    private async Task<List<StudentCourseRegistrationDto>> GetCourseResultsInternalAsync(
        Guid studentId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var items = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(c => c.StudentId == studentId && c.TenantId == tenantId)
            .OrderByDescending(c => c.RegisteredAtUtc)
            .ToListAsync(cancellationToken);

        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => new { s.Code, s.Name }, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return items.Select(c =>
        {
            var subj = subjects.GetValueOrDefault(c.SubjectId);
            return new StudentCourseRegistrationDto(
                c.Id, c.StudentId, c.AcademicYearId, years.GetValueOrDefault(c.AcademicYearId, string.Empty),
                c.SemesterId, sems.GetValueOrDefault(c.SemesterId, string.Empty),
                c.SubjectId, subj?.Code ?? "SUB", subj?.Name ?? "Subject",
                c.SectionId, c.SectionId.HasValue ? sections.GetValueOrDefault(c.SectionId.Value) : null,
                c.Credits, c.Status, c.IsRepeatAttempt, c.AttendancePercentage,
                c.InternalMarks, c.ExternalMarks, c.TotalMarks, c.LetterGrade, c.GradePoints, c.RegisteredAtUtc);
        }).ToList();
    }

    private async Task<List<StudentSemesterRegistrationDto>> GetSemesterRegistrationsInternalAsync(
        Guid studentId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var items = await dbContext.StudentSemesterRegistrations.AsNoTracking()
            .Where(r => r.StudentId == studentId && r.TenantId == tenantId)
            .OrderByDescending(r => r.YearOfStudy)
            .ToListAsync(cancellationToken);

        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return items.Select(r => new StudentSemesterRegistrationDto(
            r.Id, r.StudentId, r.AcademicYearId, years.GetValueOrDefault(r.AcademicYearId, string.Empty),
            r.SemesterId, sems.GetValueOrDefault(r.SemesterId, string.Empty),
            r.SectionId, r.SectionId.HasValue ? sections.GetValueOrDefault(r.SectionId.Value) : null,
            r.YearOfStudy, r.Status, r.TotalCredits, r.SemesterGpa, r.AttendancePercentage,
            r.RegisteredAtUtc, r.Remarks)).ToList();
    }

    private async Task<StudentFeeSummaryDto> BuildFeeSummaryAsync(
        Guid studentId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var items = await dbContext.StudentFeeItems.AsNoTracking()
            .Where(f => f.StudentId == studentId && f.TenantId == tenantId)
            .OrderBy(f => f.DueDate)
            .ToListAsync(cancellationToken);

        var feeTitleMap = items.ToDictionary(f => f.Id, f => f.Title);

        var payments = await dbContext.StudentFeePayments.AsNoTracking()
            .Where(p => p.StudentId == studentId && p.TenantId == tenantId)
            .OrderByDescending(p => p.PaidAtUtc)
            .Select(p => new StudentFeePaymentDto(
                p.Id, p.StudentId, p.FeeItemId, feeTitleMap.GetValueOrDefault(p.FeeItemId, "Fee"),
                p.ReceiptNumber, p.Amount, p.CurrencyCode, p.PaymentMethod,
                p.TransactionReference, p.PaidAtUtc, p.Notes))
            .ToListAsync(cancellationToken);

        var itemDtos = items.Select(i => new StudentFeeItemDto(
            i.Id, i.StudentId, i.FeeCode, i.Title, i.Category,
            i.Amount, i.PaidAmount, i.BalanceAmount, i.CurrencyCode, i.DueDate, i.Status)).ToList();

        var totalBilled = items.Sum(i => i.Amount);
        var totalPaid = items.Sum(i => i.PaidAmount);
        var totalDue = items.Sum(i => i.BalanceAmount);
        var currency = items.FirstOrDefault()?.CurrencyCode ?? "INR";

        return new StudentFeeSummaryDto(totalBilled, totalPaid, totalDue, currency, itemDtos, payments);
    }

    private async Task<List<StudentLibraryLoanDto>> GetLibraryLoansInternalAsync(
        Guid studentId,
        Guid tenantId,
        CancellationToken cancellationToken) =>
        await dbContext.StudentLibraryLoans.AsNoTracking()
            .Where(l => l.StudentId == studentId && l.TenantId == tenantId)
            .OrderBy(l => l.Status)
            .ThenBy(l => l.DueDate)
            .Select(l => new StudentLibraryLoanDto(
                l.Id, l.StudentId, l.BookCode, l.BookTitle, l.Author,
                l.Isbn, l.IssuedDate, l.DueDate, l.ReturnedDate, l.Status, l.FineAmount))
            .ToListAsync(cancellationToken);
}
