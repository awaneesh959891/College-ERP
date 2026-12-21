using System.Security.Cryptography;
using System.Text;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Timetable.Dtos;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Timetable;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Students.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Timetable.Services;

internal static class AttendanceHelper
{
    public static ValidationException RuleViolation(string message) =>
        new(new Dictionary<string, string[]> { ["rule"] = [message] });

    public static string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }

    public static async Task<AttendanceRuleConfig> ResolveRuleForCourseAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        Guid? courseId,
        CancellationToken cancellationToken)
    {
        var rules = await dbContext.AttendanceRuleConfigs.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.IsActive)
            .ToListAsync(cancellationToken);

        var matched = (courseId.HasValue ? rules.FirstOrDefault(r => r.CourseId == courseId.Value) : null)
            ?? rules.FirstOrDefault(r => r.CourseId == null && r.IsDefault)
            ?? rules.FirstOrDefault(r => r.CourseId == null);

        return matched ?? AttendanceRuleConfig.Create(
            tenantId,
            null,
            "Standard Institutional Attendance Policy",
            75m, 80m, 65m,
            10, 1.0m, 0,
            false, true, 10,
            true, true, 7,
            true, true);
    }

    public static async Task RecalculateSessionCountsAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        AttendanceRegisterSession session,
        CancellationToken cancellationToken)
    {
        var records = await dbContext.AttendanceRegisterRecords.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SessionId == session.Id)
            .ToListAsync(cancellationToken);

        session.UpdateCounts(
            records.Count(r => r.Status == StudentSessionAttendanceStatus.Present),
            records.Count(r => r.Status == StudentSessionAttendanceStatus.Absent),
            records.Count(r => r.Status == StudentSessionAttendanceStatus.Late),
            records.Count(r => r.Status == StudentSessionAttendanceStatus.Excused));
    }

    public static async Task RecalculateStudentsAttendanceAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        Guid courseId,
        Guid semesterId,
        Guid subjectId,
        IReadOnlyCollection<Guid> studentIds,
        CancellationToken cancellationToken)
    {
        if (studentIds.Count == 0)
        {
            return;
        }

        var rule = await ResolveRuleForCourseAsync(dbContext, tenantId, courseId, cancellationToken);

        var activeSessionIds = await dbContext.AttendanceRegisterSessions.AsNoTracking()
            .Where(s => s.TenantId == tenantId &&
                        s.SubjectId == subjectId &&
                        s.SemesterId == semesterId &&
                        s.ApprovalStatus != AttendanceSessionApprovalStatus.Rejected)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var allRecords = activeSessionIds.Count == 0
            ? []
            : await dbContext.AttendanceRegisterRecords.AsNoTracking()
                .Where(r => r.TenantId == tenantId && activeSessionIds.Contains(r.SessionId) && studentIds.Contains(r.StudentId))
                .ToListAsync(cancellationToken);

        var regs = await dbContext.StudentCourseRegistrations
            .Where(r => r.TenantId == tenantId && r.SubjectId == subjectId && r.SemesterId == semesterId && studentIds.Contains(r.StudentId))
            .ToListAsync(cancellationToken);

        var students = await dbContext.Students
            .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
            .ToListAsync(cancellationToken);

        foreach (var student in students)
        {
            var stRecords = allRecords.Where(r => r.StudentId == student.Id).ToList();
            if (stRecords.Count > 0)
            {
                var pct = rule.CalculateEffectiveAttendancePercentage(
                    stRecords.Count(r => r.Status == StudentSessionAttendanceStatus.Present),
                    stRecords.Count(r => r.Status == StudentSessionAttendanceStatus.Excused),
                    stRecords.Count(r => r.Status == StudentSessionAttendanceStatus.Late),
                    stRecords.Count(r => r.Status == StudentSessionAttendanceStatus.Absent));

                var reg = regs.FirstOrDefault(r => r.StudentId == student.Id);
                if (reg is not null)
                {
                    reg.UpdateAcademics(reg.Status, pct, reg.InternalMarks, reg.ExternalMarks, reg.LetterGrade, reg.GradePoints);
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var student in students)
        {
            await StudentMappingHelpers.RecalculateStudentStandingAsync(dbContext, student, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public static async Task<int> DispatchParentNotificationsForRecordsAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        AttendanceRegisterSession session,
        IReadOnlyList<AttendanceRegisterRecord> absentRecords,
        string senderName,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (absentRecords.Count == 0)
        {
            return 0;
        }

        var subjectName = await dbContext.Subjects.AsNoTracking()
            .Where(s => s.Id == session.SubjectId && s.TenantId == tenantId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Scheduled Class";

        var studentIds = absentRecords.Select(r => r.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var guardians = await dbContext.StudentGuardians.AsNoTracking()
            .Where(g => g.TenantId == tenantId && studentIds.Contains(g.StudentId))
            .OrderByDescending(g => g.IsPrimaryGuardian)
            .ToListAsync(cancellationToken);

        var dispatched = 0;
        foreach (var rec in absentRecords.Where(r => !r.ParentNotified))
        {
            if (!students.TryGetValue(rec.StudentId, out var student))
            {
                continue;
            }

            var guardian = guardians.FirstOrDefault(g => g.StudentId == student.Id && g.ReceivesPortalNotifications)
                ?? guardians.FirstOrDefault(g => g.StudentId == student.Id);

            var recipient = guardian?.Email ?? guardian?.PhoneNumber ?? student.Email;
            var recipientLabel = guardian?.FullName ?? "Parent/Guardian";

            dbContext.StudentCommunications.Add(StudentCommunication.Create(
                tenantId,
                student.Id,
                CommunicationChannel.Email,
                $"Absence Alert: {student.FullName} ({subjectName})",
                $"Dear {recipientLabel}, {student.FullName} ({student.StudentIdNumber}) was marked Absent for {subjectName} on {session.SessionDate:yyyy-MM-dd} ({session.StartTime:HH:mm}-{session.EndTime:HH:mm}).",
                recipient,
                senderName,
                now));

            rec.MarkParentNotified(now);
            dispatched++;
        }

        return dispatched;
    }

    public static async Task<AttendanceSessionDetailDto> BuildSessionDetailAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.AttendanceRegisterSessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegisterSession), sessionId);

        var listItem = (await MapSessionsAsync(dbContext, tenantId, [session], cancellationToken)).First();

        var records = await dbContext.AttendanceRegisterRecords.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SessionId == session.Id)
            .ToListAsync(cancellationToken);

        var studentIds = records.Select(r => r.StudentId).Distinct().ToArray();
        var students = studentIds.Length == 0
            ? []
            : await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var mappedRecords = records
            .OrderBy(r => students.TryGetValue(r.StudentId, out var st) ? st.StudentIdNumber : r.StudentId.ToString())
            .Select(r =>
            {
                students.TryGetValue(r.StudentId, out var st);
                return new AttendanceRecordDto(
                    r.Id,
                    r.SessionId,
                    r.StudentId,
                    st?.StudentIdNumber ?? "STU",
                    st?.FullName ?? "Student",
                    st?.RollNumber,
                    r.CourseRegistrationId,
                    r.Status,
                    r.CaptureMethod,
                    r.MarkedAtUtc,
                    r.MarkedBy,
                    r.LateByMinutes,
                    r.Remarks,
                    r.ParentNotified,
                    r.ParentNotifiedAtUtc);
            }).ToList();

        return new AttendanceSessionDetailDto(
            listItem,
            session.IsQrActive ? session.QrCodeToken : null,
            session.ApprovedBy,
            session.ApprovedAtUtc,
            session.ApprovalNotes,
            mappedRecords);
    }

    public static async Task<IReadOnlyList<AttendanceSessionListItemDto>> MapSessionsAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        IReadOnlyList<AttendanceRegisterSession> sessions,
        CancellationToken cancellationToken)
    {
        if (sessions.Count == 0)
        {
            return [];
        }

        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToDictionaryAsync(f => f.Id, f => f.FullName, cancellationToken);
        var rooms = await dbContext.Classrooms.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => $"{c.RoomNumber} · {c.Name}", cancellationToken);

        return sessions.Select(s =>
        {
            subjects.TryGetValue(s.SubjectId, out var subj);
            var total = s.PresentCount + s.AbsentCount + s.LateCount + s.ExcusedCount;
            var attended = s.PresentCount + s.LateCount + s.ExcusedCount;
            var rate = total > 0 ? Math.Round((decimal)attended / total * 100m, 1) : 100m;

            return new AttendanceSessionListItemDto(
                s.Id,
                s.TimetableEntryId,
                s.AcademicYearId,
                s.SemesterId,
                sems.GetValueOrDefault(s.SemesterId, "Semester"),
                s.CourseId,
                courses.GetValueOrDefault(s.CourseId, "Course"),
                s.SectionId,
                s.SectionId.HasValue ? sections.GetValueOrDefault(s.SectionId.Value) : null,
                s.SubjectId,
                subj?.Code ?? "SUB",
                subj?.Name ?? "Subject",
                s.FacultyMemberId,
                faculty.GetValueOrDefault(s.FacultyMemberId, "Faculty"),
                s.ClassroomId,
                s.ClassroomId.HasValue ? rooms.GetValueOrDefault(s.ClassroomId.Value) : null,
                s.SessionDate,
                s.StartTime,
                s.EndTime,
                s.TopicCovered,
                s.CaptureMethod,
                s.ApprovalStatus,
                s.IsQrActive,
                s.QrExpiresAtUtc,
                s.PresentCount,
                s.AbsentCount,
                s.LateCount,
                s.ExcusedCount,
                rate);
        }).ToList();
    }
}
