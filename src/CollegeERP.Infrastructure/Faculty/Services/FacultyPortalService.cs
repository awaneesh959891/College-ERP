using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Faculty.Abstractions;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Students.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Faculty.Services;

internal sealed class FacultyPortalService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    IFacultyOperationsService operationsService,
    ICurrentUserService currentUserService,
    ICurrentTenantService currentTenantService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IFacultyPortalService
{
    public async Task<FacultyPortalDashboardDto> GetDashboardAsync(
        Guid? facultyMemberId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(facultyMemberId, collegeId, cancellationToken);
        if (resolved is null)
        {
            return new FacultyPortalDashboardDto(
                HasLinkedFacultyProfile: false,
                EmptyStateMessage: currentUserService.HasPermission(Permissions.Faculty.Read)
                    ? "No faculty members are onboarded yet for this college. Onboard a faculty profile to preview the faculty portal."
                    : "Your user account is not yet linked to a faculty profile. Contact HR or your college administrator.",
                Overview: null,
                Profile: null,
                TodaysClasses: [],
                WeeklyTimetable: [],
                AssignedSubjects: [],
                AssignedClasses: [],
                ExamResponsibilities: [],
                LeaveRequests: [],
                Substitutions: [],
                Notifications: [],
                AcademicCalendar: []);
        }

        var (faculty, tenantId) = resolved.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var profile = await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, faculty.Id, tenantId, cancellationToken);
        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "College";

        var timetable = await operationsService.GetTimetableSlotsAsync(tenantId, faculty.Id, cancellationToken);
        var todayDow = dateTimeProvider.UtcNow.DayOfWeek;
        var todaysClasses = timetable.Where(t => t.DayOfWeek == todayDow).OrderBy(t => t.StartTime).ToList();

        var assignedSubjects = await operationsService.GetSubjectAllocationsAsync(tenantId, faculty.Id, cancellationToken);
        var assignedClasses = await operationsService.GetClassAllocationsAsync(tenantId, faculty.Id, cancellationToken);
        var examDuties = await operationsService.GetExamResponsibilitiesAsync(tenantId, faculty.Id, cancellationToken);
        var leaves = (await operationsService.GetLeaveRequestsAsync(
            new FacultyLeaveFilterRequest(tenantId, faculty.Id, null, 1, 50), cancellationToken)).Items.ToList();
        var substitutions = await operationsService.GetSubstitutionsAsync(tenantId, faculty.Id, cancellationToken);

        var announcements = await dbContext.FacultyAnnouncements.AsNoTracking()
            .Where(a => a.TenantId == tenantId &&
                        (a.TargetFacultyMemberId == null || a.TargetFacultyMemberId == faculty.Id) &&
                        (a.DepartmentId == null || a.DepartmentId == faculty.PrimaryDepartmentId))
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        var collegeNotices = await dbContext.CollegeNotices.AsNoTracking()
            .Where(n => n.TenantId == tenantId && n.IsPublished &&
                        (n.TargetAudience == NoticeAudience.All || n.TargetAudience == NoticeAudience.Faculty || n.TargetAudience == NoticeAudience.Staff) &&
                        (n.ExpiresAtUtc == null || n.ExpiresAtUtc >= dateTimeProvider.UtcNow))
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.PublishedAtUtc ?? n.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);

        var facAnnDtos = announcements.Select(a => new FacultyAnnouncementDto(
            a.Id, a.DepartmentId, null, a.TargetFacultyMemberId, null,
            a.Title, a.MessageBody, a.Category, a.Priority, a.PublishedBy, a.PublishedAtUtc, a.IsPinned, a.IsRead)).ToList();

        facAnnDtos.AddRange(collegeNotices.Select(n => new FacultyAnnouncementDto(
            n.Id, n.DepartmentId, null, null, null,
            n.Title, n.Content, n.Category.ToString(), n.Priority.ToString(), "College Admin",
            n.PublishedAtUtc ?? n.CreatedAtUtc, n.IsPinned, true)));

        var events = await dbContext.AcademicCalendarEvents.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.IsPublished)
            .OrderBy(e => e.StartDate)
            .Select(e => new FacultyCalendarItemDto(e.Id, e.Title, e.EventType.ToString(), e.StartDate, e.EndDate, e.Description, false))
            .ToListAsync(cancellationToken);

        var holidays = await dbContext.Holidays.AsNoTracking()
            .Where(h => h.TenantId == tenantId)
            .OrderBy(h => h.Date)
            .Select(h => new FacultyCalendarItemDto(h.Id, h.Name, $"Holiday ({h.HolidayType})", h.Date, h.Date, h.Description, true))
            .ToListAsync(cancellationToken);

        var calendar = events.Concat(holidays).OrderBy(c => c.StartDate).ToList();

        var subjectIds = assignedSubjects.Select(s => s.SubjectId).Distinct().ToArray();
        var totalStudents = subjectIds.Length == 0
            ? 0
            : await dbContext.StudentCourseRegistrations.AsNoTracking()
                .Where(r => r.TenantId == tenantId && subjectIds.Contains(r.SubjectId) && r.Status != RegistrationStatus.Dropped)
                .Select(r => r.StudentId)
                .Distinct()
                .CountAsync(cancellationToken);

        var todayDate = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);

        var overview = new FacultyPortalOverviewDto(
            faculty.Id,
            faculty.EmployeeCode,
            faculty.FullName,
            faculty.Email,
            faculty.PhoneNumber,
            collegeName,
            profile.PrimaryDepartmentName,
            faculty.Designation,
            faculty.EmploymentType,
            faculty.OfficeLocation,
            faculty.Status,
            todaysClasses.Count,
            assignedSubjects.Count,
            assignedClasses.Count,
            totalStudents,
            profile.AllocatedWeeklyHours,
            faculty.MaxWeeklyHours,
            examDuties.Count(e => e.ExamDate >= todayDate && !e.IsCompleted),
            leaves.Count(l => l.Status == LeaveRequestStatus.Pending),
            substitutions.Count(s => s.Status is SubstitutionStatus.Assigned or SubstitutionStatus.Accepted),
            announcements.Count(a => !a.IsRead));

        return new FacultyPortalDashboardDto(
            HasLinkedFacultyProfile: true,
            EmptyStateMessage: null,
            Overview: overview,
            Profile: profile,
            TodaysClasses: todaysClasses,
            WeeklyTimetable: timetable,
            AssignedSubjects: assignedSubjects,
            AssignedClasses: assignedClasses,
            ExamResponsibilities: examDuties,
            LeaveRequests: leaves,
            Substitutions: substitutions,
            Notifications: facAnnDtos,
            AcademicCalendar: calendar);
    }

    public async Task<IReadOnlyList<FacultyStudentListItemDto>> GetSubjectStudentsAsync(
        Guid subjectId,
        Guid? semesterId,
        Guid? sectionId,
        Guid? facultyMemberId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(facultyMemberId, collegeId, cancellationToken)
            ?? throw new NotFoundException("FacultyProfile", facultyMemberId?.ToString() ?? "current");

        var (_, tenantId) = resolved;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var regQuery = dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SubjectId == subjectId && r.Status != RegistrationStatus.Dropped);

        if (semesterId.HasValue)
            regQuery = regQuery.Where(r => r.SemesterId == semesterId.Value);
        if (sectionId.HasValue)
            regQuery = regQuery.Where(r => r.SectionId == sectionId.Value);

        var regs = await regQuery.ToListAsync(cancellationToken);
        var studentIds = regs.Select(r => r.StudentId).Distinct().ToArray();
        if (studentIds.Length == 0)
            return [];

        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return regs
            .Where(r => students.ContainsKey(r.StudentId))
            .Select(r =>
            {
                var st = students[r.StudentId];
                var effectiveSectionId = r.SectionId ?? st.SectionId;
                return new FacultyStudentListItemDto(
                    st.Id,
                    r.Id,
                    st.StudentIdNumber,
                    st.RollNumber,
                    st.FullName,
                    st.Email,
                    courses.GetValueOrDefault(st.CourseId, "Course"),
                    effectiveSectionId.HasValue ? sections.GetValueOrDefault(effectiveSectionId.Value) : null,
                    r.AttendancePercentage ?? st.AttendancePercentage,
                    r.InternalMarks,
                    r.ExternalMarks,
                    r.TotalMarks,
                    r.LetterGrade,
                    r.GradePoints,
                    r.Status);
            })
            .OrderBy(x => x.StudentIdNumber)
            .ToList();
    }

    public async Task<IReadOnlyList<ClassAttendanceSessionDto>> GetAttendanceSessionsAsync(
        Guid? facultyMemberId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(facultyMemberId, collegeId, cancellationToken);
        if (resolved is null)
            return [];

        var (faculty, tenantId) = resolved.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sessions = await dbContext.ClassAttendanceSessions.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.FacultyMemberId == faculty.Id)
            .OrderByDescending(s => s.SessionDate)
            .ThenByDescending(s => s.StartTime)
            .ToListAsync(cancellationToken);

        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var secs = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return sessions.Select(s => new ClassAttendanceSessionDto(
            s.Id, s.FacultyMemberId, s.SubjectId, subjects.GetValueOrDefault(s.SubjectId, "Subject"),
            s.SemesterId, sems.GetValueOrDefault(s.SemesterId, "Semester"),
            s.SectionId, s.SectionId.HasValue ? secs.GetValueOrDefault(s.SectionId.Value) : null,
            s.SessionDate, s.StartTime, s.EndTime, s.TopicCovered,
            s.PresentCount, s.AbsentCount, s.LateCount)).ToList();
    }

    public async Task<ClassAttendanceSessionDto> SubmitClassAttendanceAsync(
        SubmitClassAttendanceRequest request,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(facultyMemberId, request.CollegeId, cancellationToken)
            ?? throw new NotFoundException("FacultyProfile", facultyMemberId?.ToString() ?? "current");

        var (faculty, tenantId) = resolved;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var subject = await dbContext.Subjects.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SubjectId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), request.SubjectId);
        var semester = await dbContext.Semesters.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SemesterId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Semester), request.SemesterId);

        var presentCount = request.Entries.Count(e => e.Status is StudentSessionAttendanceStatus.Present or StudentSessionAttendanceStatus.Excused);
        var lateCount = request.Entries.Count(e => e.Status == StudentSessionAttendanceStatus.Late);
        var absentCount = request.Entries.Count(e => e.Status == StudentSessionAttendanceStatus.Absent);

        var session = ClassAttendanceSession.Create(
            tenantId, faculty.Id, request.AcademicYearId, request.SemesterId, request.SubjectId,
            request.SectionId, request.SessionDate, request.StartTime, request.EndTime,
            request.TopicCovered, presentCount, absentCount, lateCount);

        dbContext.ClassAttendanceSessions.Add(session);

        var studentIds = request.Entries.Select(e => e.StudentId).Distinct().ToArray();
        var registrations = await dbContext.StudentCourseRegistrations
            .Where(r => r.TenantId == tenantId && r.SubjectId == request.SubjectId && r.SemesterId == request.SemesterId && studentIds.Contains(r.StudentId))
            .ToListAsync(cancellationToken);

        foreach (var entry in request.Entries)
        {
            var reg = registrations.FirstOrDefault(r => r.StudentId == entry.StudentId);
            dbContext.ClassAttendanceEntries.Add(ClassAttendanceEntry.Create(
                tenantId, session.Id, entry.StudentId, reg?.Id, entry.Status, entry.Remarks));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Recalculate real course & overall student attendance percentage in SIS
        var allSubjectSessionIds = await dbContext.ClassAttendanceSessions.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.SubjectId == request.SubjectId && s.SemesterId == request.SemesterId)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var allEntries = await dbContext.ClassAttendanceEntries.AsNoTracking()
            .Where(e => e.TenantId == tenantId && allSubjectSessionIds.Contains(e.SessionId) && studentIds.Contains(e.StudentId))
            .ToListAsync(cancellationToken);

        var trackedStudents = await dbContext.Students
            .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
            .ToListAsync(cancellationToken);

        foreach (var st in trackedStudents)
        {
            var stEntries = allEntries.Where(e => e.StudentId == st.Id).ToList();
            if (stEntries.Count > 0)
            {
                var attended = stEntries.Count(e => e.Status != StudentSessionAttendanceStatus.Absent);
                var pct = Math.Round((decimal)attended / stEntries.Count * 100m, 2);
                var reg = registrations.FirstOrDefault(r => r.StudentId == st.Id);
                if (reg is not null)
                {
                    reg.UpdateAcademics(reg.Status, pct, reg.InternalMarks, reg.ExternalMarks, reg.LetterGrade, reg.GradePoints);
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var st in trackedStudents)
        {
            await StudentMappingHelpers.RecalculateStudentStandingAsync(dbContext, st, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("CLASS_ATTENDANCE_RECORDED", nameof(ClassAttendanceSession), session.Id.ToString(), new { faculty.Id, request.SubjectId, presentCount, absentCount }, tenantId, cancellationToken: cancellationToken);

        var sectionName = session.SectionId.HasValue
            ? await dbContext.Sections.AsNoTracking().Where(s => s.Id == session.SectionId.Value && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new ClassAttendanceSessionDto(
            session.Id, session.FacultyMemberId, session.SubjectId, subject.Name,
            session.SemesterId, semester.Name, session.SectionId, sectionName,
            session.SessionDate, session.StartTime, session.EndTime, session.TopicCovered,
            session.PresentCount, session.AbsentCount, session.LateCount);
    }

    public async Task<IReadOnlyList<FacultyStudentAssignmentDto>> GetClassAssignmentsAsync(
        Guid? subjectId,
        Guid? facultyMemberId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(facultyMemberId, collegeId, cancellationToken);
        if (resolved is null)
            return [];

        var (faculty, tenantId) = resolved.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var mySubjectIds = await dbContext.FacultySubjectAllocations.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.FacultyMemberId == faculty.Id && s.IsActive)
            .Select(s => s.SubjectId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (subjectId.HasValue)
        {
            mySubjectIds = [subjectId.Value];
        }

        if (mySubjectIds.Count == 0)
            return [];

        var assignments = await dbContext.StudentAssignments.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.SubjectId.HasValue && mySubjectIds.Contains(a.SubjectId.Value))
            .OrderByDescending(a => a.DueAtUtc)
            .ToListAsync(cancellationToken);

        var studentIds = assignments.Select(a => a.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
            .Select(s => new { s.Id, s.StudentIdNumber, s.FirstName, s.LastName })
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        return assignments.Select(a =>
        {
            var found = students.TryGetValue(a.StudentId, out var st);
            return new FacultyStudentAssignmentDto(
                a.Id, a.StudentId, found ? st!.StudentIdNumber : "-",
                found ? $"{st!.FirstName} {st.LastName}".Trim() : "Student",
                a.SubjectName, a.Title, a.DueAtUtc, a.MaxScore, a.Status,
                a.SubmittedAtUtc, a.SubmissionNotes, a.Score, a.Feedback);
        }).ToList();
    }

    public async Task<IReadOnlyList<FacultyStudentAssignmentDto>> CreateClassAssignmentAsync(
        CreateClassAssignmentRequest request,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(facultyMemberId, request.CollegeId, cancellationToken)
            ?? throw new NotFoundException("FacultyProfile", facultyMemberId?.ToString() ?? "current");

        var (_, tenantId) = resolved;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var regsQuery = dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SubjectId == request.SubjectId && r.SemesterId == request.SemesterId && r.Status != RegistrationStatus.Dropped);
        if (request.SectionId.HasValue)
            regsQuery = regsQuery.Where(r => r.SectionId == request.SectionId.Value);

        var studentIds = await regsQuery.Select(r => r.StudentId).Distinct().ToListAsync(cancellationToken);
        if (studentIds.Count == 0)
            throw new ConflictException("No enrolled students found for the selected subject and semester.");

        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
            .Select(s => new { s.Id, s.StudentIdNumber, s.FirstName, s.LastName })
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        var createdList = new List<StudentAssignment>();
        foreach (var sid in studentIds)
        {
            var item = StudentAssignment.Create(
                tenantId, sid, request.SubjectId, request.SubjectName,
                request.Title, request.Description, request.DueAtUtc, request.MaxScore);
            dbContext.StudentAssignments.Add(item);
            createdList.Add(item);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("CLASS_ASSIGNMENT_PUBLISHED", nameof(StudentAssignment), request.SubjectId.ToString(), new { request.Title, count = createdList.Count }, tenantId, cancellationToken: cancellationToken);

        return createdList.Select(a =>
        {
            var found = students.TryGetValue(a.StudentId, out var st);
            return new FacultyStudentAssignmentDto(
                a.Id, a.StudentId, found ? st!.StudentIdNumber : "-",
                found ? $"{st!.FirstName} {st.LastName}".Trim() : "Student",
                a.SubjectName, a.Title, a.DueAtUtc, a.MaxScore, a.Status,
                a.SubmittedAtUtc, a.SubmissionNotes, a.Score, a.Feedback);
        }).ToList();
    }

    public async Task<FacultyStudentAssignmentDto> GradeStudentAssignmentAsync(
        Guid assignmentId,
        decimal score,
        string? feedback,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(null, collegeId, cancellationToken)
            ?? throw new NotFoundException("FacultyProfile", "current");

        var (_, tenantId) = resolved;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var a = await dbContext.StudentAssignments
            .FirstOrDefaultAsync(x => x.Id == assignmentId && x.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentAssignment), assignmentId);

        a.Grade(score, feedback);
        await dbContext.SaveChangesAsync(cancellationToken);

        var st = await dbContext.Students.AsNoTracking()
            .Where(s => s.Id == a.StudentId && s.TenantId == tenantId)
            .Select(s => new { s.StudentIdNumber, s.FirstName, s.LastName })
            .FirstOrDefaultAsync(cancellationToken);

        return new FacultyStudentAssignmentDto(
            a.Id, a.StudentId, st?.StudentIdNumber ?? "-",
            st is null ? "Student" : $"{st.FirstName} {st.LastName}".Trim(),
            a.SubjectName, a.Title, a.DueAtUtc, a.MaxScore, a.Status,
            a.SubmittedAtUtc, a.SubmissionNotes, a.Score, a.Feedback);
    }

    public async Task<IReadOnlyList<FacultyStudentListItemDto>> BatchEnterMarksAsync(
        BatchMarksEntryRequest request,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await TryResolvePortalFacultyAsync(facultyMemberId, request.CollegeId, cancellationToken)
            ?? throw new NotFoundException("FacultyProfile", facultyMemberId?.ToString() ?? "current");

        var (_, tenantId) = resolved;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var regIds = request.Items.Select(i => i.CourseRegistrationId).Distinct().ToArray();
        var regs = await dbContext.StudentCourseRegistrations
            .Where(r => r.TenantId == tenantId && regIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        foreach (var item in request.Items)
        {
            var reg = regs.FirstOrDefault(r => r.Id == item.CourseRegistrationId)
                ?? throw new NotFoundException(nameof(StudentCourseRegistration), item.CourseRegistrationId);

            reg.UpdateAcademics(
                item.Status,
                reg.AttendancePercentage,
                item.InternalMarks,
                item.ExternalMarks,
                item.LetterGrade,
                item.GradePoints);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var affectedStudentIds = regs.Select(r => r.StudentId).Distinct().ToArray();
        var trackedStudents = await dbContext.Students
            .Where(s => s.TenantId == tenantId && affectedStudentIds.Contains(s.Id))
            .ToListAsync(cancellationToken);

        foreach (var st in trackedStudents)
        {
            await StudentMappingHelpers.RecalculateStudentStandingAsync(dbContext, st, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_MARKS_BATCH_SAVED", nameof(StudentCourseRegistration), tenantId.ToString(), new { count = regs.Count }, tenantId, cancellationToken: cancellationToken);

        var firstSubjectId = regs.First().SubjectId;
        var firstSemId = regs.First().SemesterId;
        return await GetSubjectStudentsAsync(firstSubjectId, firstSemId, null, facultyMemberId, tenantId, cancellationToken);
    }

    public async Task<FacultyLeaveRequestDto> SubmitSelfLeaveRequestAsync(
        CreateFacultyLeaveRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        var (faculty, tenantId) = await ResolveStrictOwnFacultyAsync(cancellationToken);
        return await operationsService.CreateLeaveRequestAsync(faculty.Id, command with { CollegeId = tenantId }, cancellationToken);
    }

    public async Task<FacultyLeaveRequestDto> CancelSelfLeaveRequestAsync(Guid leaveRequestId, CancellationToken cancellationToken = default)
    {
        var (faculty, tenantId) = await ResolveStrictOwnFacultyAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var leave = await dbContext.FacultyLeaveRequests
            .FirstOrDefaultAsync(l => l.Id == leaveRequestId && l.FacultyMemberId == faculty.Id && l.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyLeaveRequest), leaveRequestId);

        try
        {
            leave.Cancel(dateTimeProvider.UtcNow);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new FacultyLeaveRequestDto(
            leave.Id, leave.FacultyMemberId, faculty.EmployeeCode, faculty.FullName,
            leave.RequestNumber, leave.LeaveType, leave.StartDate, leave.EndDate,
            leave.TotalDays, leave.Reason, leave.Status, leave.ReviewerComments,
            leave.ReviewedBy, leave.ReviewedAtUtc);
    }

    public async Task<FacultySubstitutionDto> RespondSelfSubstitutionAsync(
        Guid substitutionId,
        RespondSubstitutionRequest request,
        CancellationToken cancellationToken = default)
    {
        var (faculty, tenantId) = await ResolveStrictOwnFacultyAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sub = await dbContext.FacultySubstitutions
            .FirstOrDefaultAsync(s => s.Id == substitutionId && s.SubstituteFacultyId == faculty.Id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultySubstitution), substitutionId);

        sub.Respond(request.Status, request.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await operationsService.GetSubstitutionsAsync(tenantId, faculty.Id, cancellationToken)).First(x => x.Id == sub.Id);
    }

    public async Task MarkAnnouncementReadAsync(Guid announcementId, CancellationToken cancellationToken = default)
    {
        var (faculty, tenantId) = await ResolveStrictOwnFacultyAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var ann = await dbContext.FacultyAnnouncements
            .FirstOrDefaultAsync(a => a.Id == announcementId && a.TenantId == tenantId &&
                                      (a.TargetFacultyMemberId == null || a.TargetFacultyMemberId == faculty.Id), cancellationToken);
        if (ann is not null)
        {
            ann.MarkRead();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<FacultyDetailDto> UpdateSelfProfileAsync(
        FacultySelfProfileUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var (faculty, tenantId) = await ResolveStrictOwnFacultyAsync(cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var tracked = await dbContext.FacultyMembers
            .FirstAsync(f => f.Id == faculty.Id && f.TenantId == tenantId, cancellationToken);

        tracked.UpdateSelfServiceProfile(
            request.PhoneNumber, request.AlternatePhone, request.AddressLine1,
            request.City, request.State, request.Country, request.PostalCode,
            request.OfficeLocation, request.Specialization);

        await dbContext.SaveChangesAsync(cancellationToken);
        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, tracked.Id, tenantId, cancellationToken);
    }

    private async Task<(FacultyMember Faculty, Guid TenantId)?> TryResolvePortalFacultyAsync(
        Guid? requestedFacultyId,
        Guid? requestedCollegeId,
        CancellationToken cancellationToken)
    {
        var canReadDirectory = currentUserService.HasPermission(Permissions.Faculty.Read);

        if (!canReadDirectory)
        {
            if (requestedCollegeId.HasValue && currentTenantService.TenantId.HasValue && requestedCollegeId.Value != currentTenantService.TenantId.Value)
            {
                throw new TenantIsolationException("Faculty cannot access portal records of another college.");
            }

            var own = await ResolveOwnFacultyOrDefaultAsync(cancellationToken);
            if (own is null)
                return null;

            if (requestedFacultyId.HasValue && requestedFacultyId.Value != own.Value.Faculty.Id)
            {
                throw new ForbiddenAccessException("You may only access your own faculty portal profile.");
            }

            return own;
        }

        var tenantId = await resolver.ResolveTargetTenantIdAsync(requestedCollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        FacultyMember? faculty = null;
        if (requestedFacultyId.HasValue && requestedFacultyId.Value != Guid.Empty)
        {
            faculty = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == requestedFacultyId.Value && f.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(FacultyMember), requestedFacultyId.Value);
        }
        else if (Guid.TryParse(currentUserService.UserId, out var userId))
        {
            faculty = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.UserId == userId, cancellationToken);
        }

        faculty ??= await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.TenantId == tenantId)
            .OrderByDescending(f => f.Status == FacultyStatus.Active)
            .ThenBy(f => f.EmployeeCode)
            .FirstOrDefaultAsync(cancellationToken);

        return faculty is null ? null : (faculty, tenantId);
    }

    private async Task<(FacultyMember Faculty, Guid TenantId)> ResolveStrictOwnFacultyAsync(CancellationToken cancellationToken)
    {
        var own = await ResolveOwnFacultyOrDefaultAsync(cancellationToken);
        if (own is null)
        {
            throw new NotFoundException("FacultyPortalProfile", currentUserService.UserId ?? "current-user");
        }

        return own.Value;
    }

    private async Task<(FacultyMember Faculty, Guid TenantId)?> ResolveOwnFacultyOrDefaultAsync(CancellationToken cancellationToken)
    {
        if (!currentUserService.IsAuthenticated)
            throw new AuthenticationFailedException("Authentication is required.");

        var tenantId = currentTenantService.TenantId
            ?? throw new TenantIsolationException("Faculty portal requires a tenant-scoped account.");

        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        FacultyMember? faculty = null;
        if (Guid.TryParse(currentUserService.UserId, out var userId))
        {
            faculty = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.UserId == userId, cancellationToken);
        }

        if (faculty is null && !string.IsNullOrWhiteSpace(currentUserService.Email))
        {
            var normEmail = currentUserService.Email.Trim().ToLowerInvariant();
            faculty = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.Email == normEmail, cancellationToken);
        }

        return faculty is null ? null : (faculty, tenantId);
    }
}
