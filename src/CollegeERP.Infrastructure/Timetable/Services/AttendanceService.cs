using System.Security.Cryptography;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Timetable.Abstractions;
using CollegeERP.Application.Timetable.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Timetable;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Timetable.Services;

internal sealed class AttendanceService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IAttendanceService
{
    public async Task<IReadOnlyList<AttendanceRuleConfigDto>> GetRulesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rules = await dbContext.AttendanceRuleConfigs.AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.IsDefault)
            .ThenBy(r => r.RuleName)
            .ToListAsync(cancellationToken);

        var courses = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        return rules.Select(r => new AttendanceRuleConfigDto(
            r.Id,
            r.CourseId,
            r.CourseId.HasValue ? courses.GetValueOrDefault(r.CourseId.Value) : null,
            r.RuleName,
            r.MinimumAttendancePercentage,
            r.WarningThresholdPercentage,
            r.CriticalThresholdPercentage,
            r.LateGraceMinutes,
            r.LateCountWeight,
            r.LateToAbsentConversionCount,
            r.RequireSessionApproval,
            r.AllowQrCheckIn,
            r.QrTokenExpiryMinutes,
            r.AutoNotifyParentsOnAbsence,
            r.AutoNotifyParentsOnShortage,
            r.CorrectionWindowDays,
            r.IsDefault,
            r.IsActive)).ToList();
    }

    public async Task<AttendanceRuleConfigDto> UpsertRuleAsync(
        UpsertAttendanceRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (request.CourseId.HasValue && !await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId.Value && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Course), request.CourseId.Value);
        }

        if (request.IsDefault)
        {
            var prevDefaults = await dbContext.AttendanceRuleConfigs
                .Where(r => r.TenantId == tenantId && r.IsDefault && (!request.Id.HasValue || r.Id != request.Id.Value))
                .ToListAsync(cancellationToken);
            foreach (var d in prevDefaults)
            {
                d.Update(d.RuleName, d.MinimumAttendancePercentage, d.WarningThresholdPercentage, d.CriticalThresholdPercentage,
                    d.LateGraceMinutes, d.LateCountWeight, d.LateToAbsentConversionCount, d.RequireSessionApproval,
                    d.AllowQrCheckIn, d.QrTokenExpiryMinutes, d.AutoNotifyParentsOnAbsence, d.AutoNotifyParentsOnShortage,
                    d.CorrectionWindowDays, false, d.IsActive);
            }
        }

        AttendanceRuleConfig entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.AttendanceRuleConfigs
                .FirstOrDefaultAsync(r => r.Id == request.Id.Value && r.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(AttendanceRuleConfig), request.Id.Value);

            entity.Update(
                request.RuleName,
                request.MinimumAttendancePercentage,
                request.WarningThresholdPercentage,
                request.CriticalThresholdPercentage,
                request.LateGraceMinutes,
                request.LateCountWeight,
                request.LateToAbsentConversionCount,
                request.RequireSessionApproval,
                request.AllowQrCheckIn,
                request.QrTokenExpiryMinutes,
                request.AutoNotifyParentsOnAbsence,
                request.AutoNotifyParentsOnShortage,
                request.CorrectionWindowDays,
                request.IsDefault,
                request.IsActive);
        }
        else
        {
            entity = AttendanceRuleConfig.Create(
                tenantId,
                request.CourseId,
                request.RuleName,
                request.MinimumAttendancePercentage,
                request.WarningThresholdPercentage,
                request.CriticalThresholdPercentage,
                request.LateGraceMinutes,
                request.LateCountWeight,
                request.LateToAbsentConversionCount,
                request.RequireSessionApproval,
                request.AllowQrCheckIn,
                request.QrTokenExpiryMinutes,
                request.AutoNotifyParentsOnAbsence,
                request.AutoNotifyParentsOnShortage,
                request.CorrectionWindowDays,
                request.IsDefault,
                request.IsActive);

            dbContext.AttendanceRuleConfigs.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ATTENDANCE_RULE_SAVED", nameof(AttendanceRuleConfig), entity.Id.ToString(), new { entity.RuleName, entity.MinimumAttendancePercentage }, tenantId, cancellationToken: cancellationToken);

        var courseName = entity.CourseId.HasValue
            ? await dbContext.Courses.AsNoTracking().Where(c => c.Id == entity.CourseId.Value && c.TenantId == tenantId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new AttendanceRuleConfigDto(
            entity.Id, entity.CourseId, courseName, entity.RuleName,
            entity.MinimumAttendancePercentage, entity.WarningThresholdPercentage, entity.CriticalThresholdPercentage,
            entity.LateGraceMinutes, entity.LateCountWeight, entity.LateToAbsentConversionCount,
            entity.RequireSessionApproval, entity.AllowQrCheckIn, entity.QrTokenExpiryMinutes,
            entity.AutoNotifyParentsOnAbsence, entity.AutoNotifyParentsOnShortage, entity.CorrectionWindowDays,
            entity.IsDefault, entity.IsActive);
    }

    public async Task<PagedResponse<AttendanceSessionListItemDto>> GetSessionsAsync(
        AttendanceSessionFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.AttendanceRegisterSessions.AsNoTracking().Where(s => s.TenantId == tenantId);
        if (request.CourseId.HasValue) query = query.Where(s => s.CourseId == request.CourseId.Value);
        if (request.SemesterId.HasValue) query = query.Where(s => s.SemesterId == request.SemesterId.Value);
        if (request.SubjectId.HasValue) query = query.Where(s => s.SubjectId == request.SubjectId.Value);
        if (request.SectionId.HasValue) query = query.Where(s => s.SectionId == request.SectionId.Value);
        if (request.FacultyMemberId.HasValue) query = query.Where(s => s.FacultyMemberId == request.FacultyMemberId.Value);
        if (request.FromDate.HasValue) query = query.Where(s => s.SessionDate >= request.FromDate.Value);
        if (request.ToDate.HasValue) query = query.Where(s => s.SessionDate <= request.ToDate.Value);
        if (request.CaptureMethod.HasValue) query = query.Where(s => s.CaptureMethod == request.CaptureMethod.Value);
        if (request.ApprovalStatus.HasValue) query = query.Where(s => s.ApprovalStatus == request.ApprovalStatus.Value);

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(s => s.SessionDate)
            .ThenByDescending(s => s.StartTime)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        var items = await AttendanceHelper.MapSessionsAsync(dbContext, tenantId, rows, cancellationToken);
        return new PagedResponse<AttendanceSessionListItemDto>(items, total, page, size);
    }

    public async Task<AttendanceSessionDetailDto> GetSessionDetailAsync(
        Guid sessionId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await AttendanceHelper.BuildSessionDetailAsync(dbContext, tenantId, sessionId, cancellationToken);
    }

    public async Task<AttendanceSessionDetailDto> CreateManualSessionAsync(
        CreateManualAttendanceSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await CreateSessionInternalAsync(
            tenantId,
            request.TimetableEntryId,
            request.AcademicYearId,
            request.SemesterId,
            request.CourseId,
            request.BranchId,
            request.SectionId,
            request.SubjectId,
            request.FacultyMemberId,
            request.ClassroomId,
            request.SessionDate,
            request.StartTime,
            request.EndTime,
            request.TopicCovered,
            AttendanceCaptureMethod.Manual,
            request.Entries,
            cancellationToken);
    }

    public async Task<AttendanceSessionDetailDto> CreateBulkSessionAsync(
        BulkAttendanceSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var regsQuery = dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId &&
                        r.SubjectId == request.SubjectId &&
                        r.SemesterId == request.SemesterId &&
                        r.Status != RegistrationStatus.Dropped);
        if (request.SectionId.HasValue)
        {
            regsQuery = regsQuery.Where(r => r.SectionId == request.SectionId.Value);
        }

        var enrolledStudentIds = await regsQuery.Select(r => r.StudentId).Distinct().ToListAsync(cancellationToken);
        if (enrolledStudentIds.Count == 0 && request.SectionId.HasValue)
        {
            enrolledStudentIds = await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.CourseId == request.CourseId && s.SectionId == request.SectionId.Value && s.Status == StudentStatus.Active)
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);
        }

        if (enrolledStudentIds.Count == 0)
        {
            throw AttendanceHelper.RuleViolation("No enrolled students found for the selected subject, semester, and section.");
        }

        var overrideMap = (request.Overrides ?? []).ToDictionary(o => o.StudentId, o => o);
        var entries = enrolledStudentIds.Select(stId =>
            overrideMap.TryGetValue(stId, out var ov)
                ? ov
                : new AttendanceStudentEntryCommand(stId, request.DefaultStatus, null, null))
            .ToList();

        return await CreateSessionInternalAsync(
            tenantId,
            request.TimetableEntryId,
            request.AcademicYearId,
            request.SemesterId,
            request.CourseId,
            request.BranchId,
            request.SectionId,
            request.SubjectId,
            request.FacultyMemberId,
            request.ClassroomId,
            request.SessionDate,
            request.StartTime,
            request.EndTime,
            request.TopicCovered,
            AttendanceCaptureMethod.Bulk,
            entries,
            cancellationToken);
    }

    public async Task<AttendanceSessionDetailDto> UpdateSessionRecordsAsync(
        Guid sessionId,
        UpdateAttendanceSessionRecordsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var session = await dbContext.AttendanceRegisterSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegisterSession), sessionId);

        if (session.ApprovalStatus == AttendanceSessionApprovalStatus.Locked)
        {
            throw AttendanceHelper.RuleViolation("This attendance session is locked and cannot be edited.");
        }

        var distinctCheck = request.Entries.Select(e => e.StudentId).Distinct().Count();
        if (distinctCheck != request.Entries.Count)
        {
            throw new ConflictException("Duplicate student attendance entries are not allowed within the same session.");
        }

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "System";

        var existingRecords = await dbContext.AttendanceRegisterRecords
            .Where(r => r.TenantId == tenantId && r.SessionId == session.Id)
            .ToListAsync(cancellationToken);

        var regs = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SubjectId == session.SubjectId && r.SemesterId == session.SemesterId)
            .ToDictionaryAsync(r => r.StudentId, r => r.Id, cancellationToken);

        var newlyAbsent = new List<AttendanceRegisterRecord>();
        foreach (var item in request.Entries)
        {
            var rec = existingRecords.FirstOrDefault(r => r.StudentId == item.StudentId);
            if (rec is not null)
            {
                var wasAbsent = rec.Status == StudentSessionAttendanceStatus.Absent;
                rec.UpdateStatus(item.Status, actor, item.LateByMinutes, item.Remarks, now);
                if (!wasAbsent && item.Status == StudentSessionAttendanceStatus.Absent)
                {
                    newlyAbsent.Add(rec);
                }
            }
            else
            {
                rec = AttendanceRegisterRecord.Create(
                    tenantId, session.Id, item.StudentId,
                    regs.TryGetValue(item.StudentId, out var regId) ? regId : null,
                    item.Status, session.CaptureMethod, now, actor,
                    item.LateByMinutes, null, null, item.Remarks);
                dbContext.AttendanceRegisterRecords.Add(rec);
                if (item.Status == StudentSessionAttendanceStatus.Absent)
                {
                    newlyAbsent.Add(rec);
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await AttendanceHelper.RecalculateSessionCountsAsync(dbContext, tenantId, session, cancellationToken);

        var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, session.CourseId, cancellationToken);
        if (rule.AutoNotifyParentsOnAbsence && newlyAbsent.Count > 0)
        {
            await AttendanceHelper.DispatchParentNotificationsForRecordsAsync(dbContext, tenantId, session, newlyAbsent, actor, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var affectedIds = existingRecords.Select(r => r.StudentId).Concat(request.Entries.Select(e => e.StudentId)).Distinct().ToArray();
        await AttendanceHelper.RecalculateStudentsAttendanceAsync(
            dbContext, tenantId, session.CourseId, session.SemesterId, session.SubjectId, affectedIds, cancellationToken);

        return await AttendanceHelper.BuildSessionDetailAsync(dbContext, tenantId, session.Id, cancellationToken);
    }

    public async Task<AttendanceSessionDetailDto> ReviewSessionAsync(
        Guid sessionId,
        ReviewAttendanceSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var session = await dbContext.AttendanceRegisterSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegisterSession), sessionId);

        var actor = currentUserService.Email ?? "Approver";
        var now = dateTimeProvider.UtcNow;

        if (request.Approve)
            session.Approve(actor, request.Notes, now);
        else
            session.Reject(actor, request.Notes, now);

        await dbContext.SaveChangesAsync(cancellationToken);

        var studentIds = await dbContext.AttendanceRegisterRecords.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SessionId == session.Id)
            .Select(r => r.StudentId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        await AttendanceHelper.RecalculateStudentsAttendanceAsync(
            dbContext, tenantId, session.CourseId, session.SemesterId, session.SubjectId, studentIds, cancellationToken);

        await auditLogger.LogAsync("ATTENDANCE_SESSION_REVIEWED", nameof(AttendanceRegisterSession), session.Id.ToString(), new { request.Approve }, tenantId, cancellationToken: cancellationToken);
        return await AttendanceHelper.BuildSessionDetailAsync(dbContext, tenantId, session.Id, cancellationToken);
    }

    public async Task<QrAttendanceSessionDto> GenerateQrCodeAsync(
        Guid sessionId,
        GenerateQrCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var session = await dbContext.AttendanceRegisterSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegisterSession), sessionId);

        var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, session.CourseId, cancellationToken);
        if (!rule.AllowQrCheckIn)
        {
            throw AttendanceHelper.RuleViolation("QR check-in is disabled in the active attendance policy for this course.");
        }

        var expiryMinutes = Math.Clamp(request.ExpiryMinutes ?? rule.QrTokenExpiryMinutes, 1, 180);
        var token = $"QR-{Convert.ToHexString(RandomNumberGenerator.GetBytes(10))}";
        var tokenHash = AttendanceHelper.ComputeSha256(token);
        var expiresAt = dateTimeProvider.UtcNow.AddMinutes(expiryMinutes);

        session.OpenQrWindow(token, tokenHash, expiresAt);
        await dbContext.SaveChangesAsync(cancellationToken);

        var subjectName = await dbContext.Subjects.AsNoTracking()
            .Where(s => s.Id == session.SubjectId && s.TenantId == tenantId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Subject";

        await auditLogger.LogAsync("ATTENDANCE_QR_GENERATED", nameof(AttendanceRegisterSession), session.Id.ToString(), new { expiresAt }, tenantId, cancellationToken: cancellationToken);

        return new QrAttendanceSessionDto(
            session.Id,
            subjectName,
            session.SessionDate,
            session.StartTime,
            session.EndTime,
            token,
            expiresAt,
            true);
    }

    public async Task<AttendanceSessionDetailDto> CloseQrCodeAsync(
        Guid sessionId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var session = await dbContext.AttendanceRegisterSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegisterSession), sessionId);

        session.CloseQrWindow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return await AttendanceHelper.BuildSessionDetailAsync(dbContext, tenantId, session.Id, cancellationToken);
    }

    public async Task<QrCheckInResultDto> CheckInWithQrAsync(
        QrCheckInRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var token = request.QrCodeToken.Trim();
        var tokenHash = AttendanceHelper.ComputeSha256(token);
        var now = dateTimeProvider.UtcNow;

        var session = await dbContext.AttendanceRegisterSessions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.QrCodeToken == token, cancellationToken)
            ?? throw AttendanceHelper.RuleViolation("Invalid QR attendance token.");

        if (!session.IsQrActive || !string.Equals(session.QrTokenHash, tokenHash, StringComparison.Ordinal) ||
            !session.QrExpiresAtUtc.HasValue || session.QrExpiresAtUtc.Value < now)
        {
            throw AttendanceHelper.RuleViolation("This QR attendance window has expired or is no longer active.");
        }

        var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, session.CourseId, cancellationToken);
        if (!rule.AllowQrCheckIn)
        {
            throw AttendanceHelper.RuleViolation("QR check-in is disabled for this course.");
        }

        Student? student = null;
        if (request.StudentId.HasValue && currentUserService.HasPermission(Permissions.Attendance.Mark))
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == request.StudentId.Value && s.TenantId == tenantId, cancellationToken);
        }
        else if (Guid.TryParse(currentUserService.UserId, out var currentUserId))
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == currentUserId, cancellationToken);
        }

        if (student is null)
        {
            throw new NotFoundException("StudentProfile", request.StudentId?.ToString() ?? "current");
        }

        if (await dbContext.AttendanceRegisterRecords.AnyAsync(r => r.TenantId == tenantId && r.SessionId == session.Id && r.StudentId == student.Id, cancellationToken))
        {
            throw new ConflictException("Duplicate attendance prevented: you have already checked in for this session.");
        }

        var regId = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StudentId == student.Id && r.SubjectId == session.SubjectId && r.SemesterId == session.SemesterId)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var status = StudentSessionAttendanceStatus.Present;
        int? lateMinutes = null;
        if (session.SessionDate == DateOnly.FromDateTime(now.UtcDateTime))
        {
            var currentTime = TimeOnly.FromDateTime(now.UtcDateTime);
            var diffMins = (int)Math.Floor((currentTime - session.StartTime).TotalMinutes);
            if (diffMins > rule.LateGraceMinutes)
            {
                status = StudentSessionAttendanceStatus.Late;
                lateMinutes = diffMins;
            }
        }

        var actor = currentUserService.Email ?? student.Email;
        var record = AttendanceRegisterRecord.Create(
            tenantId,
            session.Id,
            student.Id,
            regId,
            status,
            AttendanceCaptureMethod.QrCode,
            now,
            actor,
            lateMinutes,
            null,
            null,
            "Checked in via QR code");

        dbContext.AttendanceRegisterRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);
        await AttendanceHelper.RecalculateSessionCountsAsync(dbContext, tenantId, session, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await AttendanceHelper.RecalculateStudentsAttendanceAsync(
            dbContext, tenantId, session.CourseId, session.SemesterId, session.SubjectId, [student.Id], cancellationToken);

        var subjectName = await dbContext.Subjects.AsNoTracking()
            .Where(s => s.Id == session.SubjectId && s.TenantId == tenantId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Subject";

        await auditLogger.LogAsync("ATTENDANCE_QR_CHECKIN", nameof(AttendanceRegisterRecord), record.Id.ToString(), new { SessionId = session.Id, StudentId = student.Id, status }, tenantId, cancellationToken: cancellationToken);

        return new QrCheckInResultDto(
            session.Id,
            student.Id,
            student.FullName,
            subjectName,
            status,
            lateMinutes,
            now,
            status == StudentSessionAttendanceStatus.Late
                ? $"Checked in as Late ({lateMinutes} min after class start)."
                : "Checked in as Present.");
    }

    public async Task<IReadOnlyList<AttendanceCorrectionDto>> GetCorrectionRequestsAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.AttendanceCorrectionRequests.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (studentId.HasValue)
        {
            query = query.Where(c => c.StudentId == studentId.Value);
        }

        var rows = await query.OrderByDescending(c => c.CreatedAtUtc).Take(200).ToListAsync(cancellationToken);
        return await MapCorrectionsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<AttendanceCorrectionDto> SubmitCorrectionRequestAsync(
        SubmitAttendanceCorrectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var record = await dbContext.AttendanceRegisterRecords.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.AttendanceRecordId && r.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegisterRecord), request.AttendanceRecordId);

        var session = await dbContext.AttendanceRegisterSessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == record.SessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRegisterSession), record.SessionId);

        if (request.RequestedStatus == record.Status)
        {
            throw AttendanceHelper.RuleViolation($"Requested status is already '{record.Status}'.");
        }

        var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, session.CourseId, cancellationToken);
        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        if (today.DayNumber - session.SessionDate.DayNumber > rule.CorrectionWindowDays)
        {
            throw AttendanceHelper.RuleViolation($"Correction window of {rule.CorrectionWindowDays} days has elapsed for this session.");
        }

        if (await dbContext.AttendanceCorrectionRequests.AnyAsync(c => c.TenantId == tenantId && c.AttendanceRecordId == record.Id && c.Status == AttendanceCorrectionStatus.Pending, cancellationToken))
        {
            throw new ConflictException("A pending correction request already exists for this attendance record.");
        }

        var count = await dbContext.AttendanceCorrectionRequests.IgnoreQueryFilters().CountAsync(c => c.TenantId == tenantId, cancellationToken);
        var reqNo = $"ACR-{dateTimeProvider.UtcNow.Year}-{count + 1:00000}";
        var actor = currentUserService.Email ?? "Requester";

        var entity = AttendanceCorrectionRequest.Create(
            tenantId,
            session.Id,
            record.Id,
            record.StudentId,
            reqNo,
            record.Status,
            request.RequestedStatus,
            request.Reason,
            request.SupportingNotes,
            actor);

        dbContext.AttendanceCorrectionRequests.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapCorrectionsAsync(tenantId, [entity], cancellationToken)).First();
    }

    public async Task<AttendanceCorrectionDto> ReviewCorrectionRequestAsync(
        Guid correctionId,
        ReviewAttendanceCorrectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.AttendanceCorrectionRequests
            .FirstOrDefaultAsync(c => c.Id == correctionId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceCorrectionRequest), correctionId);

        var actor = currentUserService.Email ?? "Approver";
        var now = dateTimeProvider.UtcNow;

        if (request.Approve)
        {
            entity.Approve(actor, request.Comments, now);

            var record = await dbContext.AttendanceRegisterRecords
                .FirstOrDefaultAsync(r => r.Id == entity.AttendanceRecordId && r.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(AttendanceRegisterRecord), entity.AttendanceRecordId);

            var session = await dbContext.AttendanceRegisterSessions
                .FirstOrDefaultAsync(s => s.Id == entity.SessionId && s.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(AttendanceRegisterSession), entity.SessionId);

            record.UpdateStatus(entity.RequestedStatus, actor, entity.RequestedStatus == StudentSessionAttendanceStatus.Late ? record.LateByMinutes : null, $"Correction approved ({entity.RequestNumber})", now);
            await dbContext.SaveChangesAsync(cancellationToken);
            await AttendanceHelper.RecalculateSessionCountsAsync(dbContext, tenantId, session, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            await AttendanceHelper.RecalculateStudentsAttendanceAsync(
                dbContext, tenantId, session.CourseId, session.SemesterId, session.SubjectId, [entity.StudentId], cancellationToken);
        }
        else
        {
            entity.Reject(actor, request.Comments, now);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await auditLogger.LogAsync("ATTENDANCE_CORRECTION_REVIEWED", nameof(AttendanceCorrectionRequest), entity.Id.ToString(), new { entity.RequestNumber, request.Approve }, tenantId, cancellationToken: cancellationToken);
        return (await MapCorrectionsAsync(tenantId, [entity], cancellationToken)).First();
    }

    public async Task<IReadOnlyList<AttendanceShortageAlertDto>> EvaluateShortageAlertsAsync(
        EvaluateShortageAlertsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, request.CourseId, cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var sender = currentUserService.Email ?? "Attendance Officer";

        var studentsQuery = dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == StudentStatus.Active);
        if (request.CourseId.HasValue)
        {
            studentsQuery = studentsQuery.Where(s => s.CourseId == request.CourseId.Value);
        }

        var students = await studentsQuery.ToListAsync(cancellationToken);
        var studentIds = students.Select(s => s.Id).ToArray();
        if (studentIds.Length == 0)
        {
            return [];
        }

        var regsQuery = dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && studentIds.Contains(r.StudentId) && r.AttendancePercentage != null && r.Status != RegistrationStatus.Dropped);
        if (request.SemesterId.HasValue)
        {
            regsQuery = regsQuery.Where(r => r.SemesterId == request.SemesterId.Value);
        }

        var regs = await regsQuery.ToListAsync(cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var guardians = await dbContext.StudentGuardians.AsNoTracking()
            .Where(g => g.TenantId == tenantId && studentIds.Contains(g.StudentId))
            .OrderByDescending(g => g.IsPrimaryGuardian)
            .ToListAsync(cancellationToken);

        var existingOpenAlerts = await dbContext.AttendanceShortageAlerts
            .Where(a => a.TenantId == tenantId && !a.IsAcknowledged)
            .ToListAsync(cancellationToken);

        foreach (var reg in regs)
        {
            var pct = reg.AttendancePercentage!.Value;
            if (pct >= rule.WarningThresholdPercentage)
            {
                continue;
            }

            var severity = pct < rule.CriticalThresholdPercentage
                ? ShortageAlertSeverity.DebarmentRisk
                : pct < rule.MinimumAttendancePercentage
                    ? ShortageAlertSeverity.Critical
                    : ShortageAlertSeverity.Warning;

            if (existingOpenAlerts.Any(a => a.StudentId == reg.StudentId && a.SubjectId == reg.SubjectId))
            {
                continue;
            }

            var st = students.First(s => s.Id == reg.StudentId);
            var subjName = subjects.GetValueOrDefault(reg.SubjectId, "Course");
            var msg = $"{st.FullName} attendance in {subjName} is {pct:F1}% (minimum required {rule.MinimumAttendancePercentage:F1}%).";

            var alert = AttendanceShortageAlert.Create(
                tenantId, reg.StudentId, reg.SubjectId, reg.SemesterId,
                pct, rule.MinimumAttendancePercentage, severity, msg, now);

            if (request.NotifyParents && rule.AutoNotifyParentsOnShortage)
            {
                var guardian = guardians.FirstOrDefault(g => g.StudentId == st.Id && g.ReceivesPortalNotifications)
                    ?? guardians.FirstOrDefault(g => g.StudentId == st.Id);
                var recipient = guardian?.Email ?? guardian?.PhoneNumber ?? st.Email;
                dbContext.StudentCommunications.Add(StudentCommunication.Create(
                    tenantId, st.Id, CommunicationChannel.Email,
                    $"Attendance Shortage Alert ({severity}): {subjName}",
                    $"Dear {guardian?.FullName ?? "Parent/Guardian"}, {msg}",
                    recipient, sender, now));
                alert.MarkParentNotified(now);
            }

            dbContext.AttendanceShortageAlerts.Add(alert);
            existingOpenAlerts.Add(alert);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ATTENDANCE_SHORTAGE_EVALUATED", nameof(AttendanceShortageAlert), tenantId.ToString(), new { AlertCount = existingOpenAlerts.Count }, tenantId, cancellationToken: cancellationToken);

        return await MapAlertsAsync(tenantId, existingOpenAlerts.OrderByDescending(a => a.Severity).ThenBy(a => a.CurrentPercentage).ToList(), cancellationToken);
    }

    public async Task<AttendanceShortageAlertDto> AcknowledgeShortageAlertAsync(
        Guid alertId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var alert = await dbContext.AttendanceShortageAlerts
            .FirstOrDefaultAsync(a => a.Id == alertId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceShortageAlert), alertId);

        alert.Acknowledge(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapAlertsAsync(tenantId, [alert], cancellationToken)).First();
    }

    public async Task<int> NotifyParentsForAbsencesAndShortagesAsync(
        Guid? collegeId,
        Guid? sessionId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var sender = currentUserService.Email ?? "Attendance Office";
        var sent = 0;

        if (sessionId.HasValue)
        {
            var session = await dbContext.AttendanceRegisterSessions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sessionId.Value && s.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(AttendanceRegisterSession), sessionId.Value);

            var absents = await dbContext.AttendanceRegisterRecords
                .Where(r => r.TenantId == tenantId && r.SessionId == session.Id && r.Status == StudentSessionAttendanceStatus.Absent && !r.ParentNotified)
                .ToListAsync(cancellationToken);

            sent += await AttendanceHelper.DispatchParentNotificationsForRecordsAsync(dbContext, tenantId, session, absents, sender, now, cancellationToken);
        }
        else
        {
            var unnotifiedAlerts = await dbContext.AttendanceShortageAlerts
                .Where(a => a.TenantId == tenantId && !a.ParentNotified)
                .ToListAsync(cancellationToken);

            var studentIds = unnotifiedAlerts.Select(a => a.StudentId).Distinct().ToArray();
            if (studentIds.Length > 0)
            {
                var students = await dbContext.Students.AsNoTracking()
                    .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
                    .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
                var guardians = await dbContext.StudentGuardians.AsNoTracking()
                    .Where(g => g.TenantId == tenantId && studentIds.Contains(g.StudentId))
                    .OrderByDescending(g => g.IsPrimaryGuardian)
                    .ToListAsync(cancellationToken);

                foreach (var alert in unnotifiedAlerts)
                {
                    if (!students.TryGetValue(alert.StudentId, out var st))
                    {
                        continue;
                    }

                    var guardian = guardians.FirstOrDefault(g => g.StudentId == st.Id && g.ReceivesPortalNotifications)
                        ?? guardians.FirstOrDefault(g => g.StudentId == st.Id);
                    var recipient = guardian?.Email ?? guardian?.PhoneNumber ?? st.Email;

                    dbContext.StudentCommunications.Add(StudentCommunication.Create(
                        tenantId, st.Id, CommunicationChannel.Email,
                        $"Attendance Shortage Notification ({alert.Severity})",
                        $"Dear {guardian?.FullName ?? "Parent/Guardian"}, {alert.Message}",
                        recipient, sender, now));
                    alert.MarkParentNotified(now);
                    sent++;
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return sent;
    }

    public async Task<AttendanceAnalyticsDto> GetAnalyticsAsync(
        Guid? collegeId,
        DateOnly? fromDate,
        DateOnly? toDate,
        Guid? courseId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == tenantId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("College", tenantId);

        var sessionsQuery = dbContext.AttendanceRegisterSessions.AsNoTracking().Where(s => s.TenantId == tenantId);
        if (courseId.HasValue) sessionsQuery = sessionsQuery.Where(s => s.CourseId == courseId.Value);
        if (fromDate.HasValue) sessionsQuery = sessionsQuery.Where(s => s.SessionDate >= fromDate.Value);
        if (toDate.HasValue) sessionsQuery = sessionsQuery.Where(s => s.SessionDate <= toDate.Value);

        var sessions = await sessionsQuery.ToListAsync(cancellationToken);
        var validSessions = sessions.Where(s => s.ApprovalStatus != AttendanceSessionApprovalStatus.Rejected).ToList();

        var totalPresentOrExcused = validSessions.Sum(s => s.PresentCount + s.ExcusedCount);
        var totalLate = validSessions.Sum(s => s.LateCount);
        var totalAbsent = validSessions.Sum(s => s.AbsentCount);
        var totalMarks = totalPresentOrExcused + totalLate + totalAbsent;
        var overallRate = totalMarks > 0 ? Math.Round((decimal)(totalPresentOrExcused + totalLate) / totalMarks * 100m, 1) : 100m;

        var calendarDays = validSessions
            .GroupBy(s => s.SessionDate)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var p = g.Sum(x => x.PresentCount);
                var l = g.Sum(x => x.LateCount);
                var a = g.Sum(x => x.AbsentCount);
                var e = g.Sum(x => x.ExcusedCount);
                var t = p + l + a + e;
                var pct = t > 0 ? Math.Round((decimal)(p + l + e) / t * 100m, 1) : 100m;
                return new AttendanceCalendarDayDto(g.Key, g.Count(), p, l, a, e, pct);
            }).ToList();

        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var bySubject = validSessions
            .GroupBy(s => s.SubjectId)
            .Select(g =>
            {
                subjects.TryGetValue(g.Key, out var subj);
                var p = g.Sum(x => x.PresentCount + x.ExcusedCount);
                var l = g.Sum(x => x.LateCount);
                var a = g.Sum(x => x.AbsentCount);
                var t = p + l + a;
                var pct = t > 0 ? Math.Round((decimal)(p + l) / t * 100m, 1) : 100m;
                return new SubjectAttendanceStatDto(g.Key, subj?.Code ?? "SUB", subj?.Name ?? "Subject", g.Count(), p, l, a, pct);
            })
            .OrderBy(x => x.AttendancePercentage)
            .ToList();

        var pendingCorrections = await dbContext.AttendanceCorrectionRequests.AsNoTracking()
            .CountAsync(c => c.TenantId == tenantId && c.Status == AttendanceCorrectionStatus.Pending, cancellationToken);

        var alerts = await dbContext.AttendanceShortageAlerts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && !a.IsAcknowledged)
            .OrderByDescending(a => a.Severity)
            .ThenBy(a => a.CurrentPercentage)
            .ToListAsync(cancellationToken);

        var parentNotifications = await dbContext.AttendanceRegisterRecords.AsNoTracking()
            .CountAsync(r => r.TenantId == tenantId && r.ParentNotified, cancellationToken)
            + await dbContext.AttendanceShortageAlerts.AsNoTracking().CountAsync(a => a.TenantId == tenantId && a.ParentNotified, cancellationToken);

        return new AttendanceAnalyticsDto(
            college.Id,
            college.Name,
            sessions.Count,
            sessions.Count(s => s.ApprovalStatus is AttendanceSessionApprovalStatus.Approved or AttendanceSessionApprovalStatus.Locked),
            sessions.Count(s => s.ApprovalStatus == AttendanceSessionApprovalStatus.PendingApproval),
            totalMarks,
            overallRate,
            totalAbsent,
            totalLate,
            pendingCorrections,
            alerts.Count,
            parentNotifications,
            calendarDays,
            bySubject,
            await MapAlertsAsync(tenantId, alerts, cancellationToken));
    }

    public async Task<StudentPersonalAttendanceDto> GetMyAttendanceAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        Student? student = null;
        if (studentId.HasValue)
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == studentId.Value && s.TenantId == tenantId, cancellationToken);
        }
        else if (Guid.TryParse(currentUserService.UserId, out var currentUserId))
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == currentUserId, cancellationToken);
        }

        if (student is null)
        {
            return new StudentPersonalAttendanceDto(Guid.Empty, "", "Unlinked Student", 100m, 75m, [], [], [], [], []);
        }

        var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, student.CourseId, cancellationToken);
        var records = await dbContext.AttendanceRegisterRecords.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StudentId == student.Id)
            .OrderByDescending(r => r.MarkedAtUtc)
            .ToListAsync(cancellationToken);

        var sessionIds = records.Select(r => r.SessionId).Distinct().ToArray();
        var sessions = sessionIds.Length == 0
            ? []
            : await dbContext.AttendanceRegisterSessions.AsNoTracking()
                .Where(s => s.TenantId == tenantId && sessionIds.Contains(s.Id) && s.ApprovalStatus != AttendanceSessionApprovalStatus.Rejected)
                .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var validRecords = records.Where(r => sessions.ContainsKey(r.SessionId)).ToList();
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var bySubject = validRecords
            .GroupBy(r => sessions[r.SessionId].SubjectId)
            .Select(g =>
            {
                subjects.TryGetValue(g.Key, out var subj);
                var p = g.Count(r => r.Status == StudentSessionAttendanceStatus.Present);
                var e = g.Count(r => r.Status == StudentSessionAttendanceStatus.Excused);
                var l = g.Count(r => r.Status == StudentSessionAttendanceStatus.Late);
                var a = g.Count(r => r.Status == StudentSessionAttendanceStatus.Absent);
                var pct = rule.CalculateEffectiveAttendancePercentage(p, e, l, a);
                return new SubjectAttendanceStatDto(g.Key, subj?.Code ?? "SUB", subj?.Name ?? "Subject", g.Count(), p + e, l, a, pct);
            }).ToList();

        var calendarDays = validRecords
            .GroupBy(r => sessions[r.SessionId].SessionDate)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var p = g.Count(r => r.Status == StudentSessionAttendanceStatus.Present);
                var l = g.Count(r => r.Status == StudentSessionAttendanceStatus.Late);
                var a = g.Count(r => r.Status == StudentSessionAttendanceStatus.Absent);
                var e = g.Count(r => r.Status == StudentSessionAttendanceStatus.Excused);
                var pct = rule.CalculateEffectiveAttendancePercentage(p, e, l, a);
                return new AttendanceCalendarDayDto(g.Key, g.Count(), p, l, a, e, pct);
            }).ToList();

        var mappedRecords = validRecords.Take(30).Select(r => new AttendanceRecordDto(
            r.Id, r.SessionId, r.StudentId, student.StudentIdNumber, student.FullName, student.RollNumber,
            r.CourseRegistrationId, r.Status, r.CaptureMethod, r.MarkedAtUtc, r.MarkedBy, r.LateByMinutes,
            r.Remarks, r.ParentNotified, r.ParentNotifiedAtUtc)).ToList();

        var corrections = await dbContext.AttendanceCorrectionRequests.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.StudentId == student.Id)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var alerts = await dbContext.AttendanceShortageAlerts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.StudentId == student.Id)
            .OrderByDescending(a => a.GeneratedAtUtc)
            .ToListAsync(cancellationToken);

        return new StudentPersonalAttendanceDto(
            student.Id,
            student.StudentIdNumber,
            student.FullName,
            student.AttendancePercentage,
            rule.MinimumAttendancePercentage,
            bySubject,
            calendarDays,
            mappedRecords,
            await MapCorrectionsAsync(tenantId, corrections, cancellationToken),
            await MapAlertsAsync(tenantId, alerts, cancellationToken));
    }

    public async Task<ExcelExportFileDto> ExportAttendanceReportAsync(
        Guid? collegeId,
        DateOnly? fromDate,
        DateOnly? toDate,
        Guid? courseId,
        CancellationToken cancellationToken = default)
    {
        var analytics = await GetAnalyticsAsync(collegeId, fromDate, toDate, courseId, cancellationToken);
        var headers = new[] { "Subject Code", "Subject Name", "Sessions", "Present / Excused", "Late", "Absent", "Attendance %" };
        var rows = analytics.BySubject.Select(s => (IReadOnlyList<object?>)
        [
            s.SubjectCode, s.SubjectName, s.SessionsCount, s.PresentOrExcusedCount, s.LateCount, s.AbsentCount, s.AttendancePercentage
        ]).ToList();

        return XlsxWorkbookBuilder.Build("attendance-analytics-report.xlsx", "SubjectAttendance", headers, rows);
    }

    private async Task<AttendanceSessionDetailDto> CreateSessionInternalAsync(
        Guid tenantId,
        Guid? timetableEntryId,
        Guid academicYearId,
        Guid semesterId,
        Guid courseId,
        Guid? branchId,
        Guid? sectionId,
        Guid subjectId,
        Guid facultyMemberId,
        Guid? classroomId,
        DateOnly sessionDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string topicCovered,
        AttendanceCaptureMethod captureMethod,
        IReadOnlyList<AttendanceStudentEntryCommand> entries,
        CancellationToken cancellationToken)
    {
        if (entries.Select(e => e.StudentId).Distinct().Count() != entries.Count)
        {
            throw new ConflictException("Duplicate student attendance entries are not allowed within a session.");
        }

        var duplicateSessionExists = await dbContext.AttendanceRegisterSessions.AnyAsync(s =>
            s.TenantId == tenantId &&
            s.SubjectId == subjectId &&
            s.SectionId == sectionId &&
            s.SessionDate == sessionDate &&
            s.StartTime == startTime &&
            s.ApprovalStatus != AttendanceSessionApprovalStatus.Rejected,
            cancellationToken);

        if (duplicateSessionExists)
        {
            throw new ConflictException("Duplicate attendance session prevented: a session for this subject, section, date, and start time already exists.");
        }

        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == academicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), academicYearId);
        if (!await dbContext.Semesters.AnyAsync(s => s.Id == semesterId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Semester), semesterId);
        if (!await dbContext.Courses.AnyAsync(c => c.Id == courseId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Course), courseId);
        if (!await dbContext.Subjects.AnyAsync(s => s.Id == subjectId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Subject), subjectId);
        if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, courseId, cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Faculty";

        var session = AttendanceRegisterSession.Create(
            tenantId,
            timetableEntryId,
            academicYearId,
            semesterId,
            courseId,
            branchId,
            sectionId,
            subjectId,
            facultyMemberId,
            classroomId,
            sessionDate,
            startTime,
            endTime,
            topicCovered,
            captureMethod,
            rule.RequireSessionApproval,
            actor,
            now);

        session.UpdateCounts(
            entries.Count(e => e.Status == StudentSessionAttendanceStatus.Present),
            entries.Count(e => e.Status == StudentSessionAttendanceStatus.Absent),
            entries.Count(e => e.Status == StudentSessionAttendanceStatus.Late),
            entries.Count(e => e.Status == StudentSessionAttendanceStatus.Excused));

        dbContext.AttendanceRegisterSessions.Add(session);

        var studentIds = entries.Select(e => e.StudentId).Distinct().ToArray();
        var regs = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SubjectId == subjectId && r.SemesterId == semesterId && studentIds.Contains(r.StudentId))
            .ToDictionaryAsync(r => r.StudentId, r => r.Id, cancellationToken);

        var absentRecords = new List<AttendanceRegisterRecord>();
        foreach (var item in entries)
        {
            var effectiveStatus = item.Status;
            if (effectiveStatus == StudentSessionAttendanceStatus.Present && item.LateByMinutes.HasValue && item.LateByMinutes.Value > rule.LateGraceMinutes)
            {
                effectiveStatus = StudentSessionAttendanceStatus.Late;
            }

            var rec = AttendanceRegisterRecord.Create(
                tenantId,
                session.Id,
                item.StudentId,
                regs.TryGetValue(item.StudentId, out var regId) ? regId : null,
                effectiveStatus,
                captureMethod,
                now,
                actor,
                item.LateByMinutes,
                null,
                null,
                item.Remarks);

            dbContext.AttendanceRegisterRecords.Add(rec);
            if (effectiveStatus == StudentSessionAttendanceStatus.Absent)
            {
                absentRecords.Add(rec);
            }
        }

        if (absentRecords.Count != session.AbsentCount || entries.Count(e => e.Status == StudentSessionAttendanceStatus.Late) != session.LateCount)
        {
            // Keep session counts synchronized with grace-minutes promotions
            var latePromoted = entries.Count(e => e.Status == StudentSessionAttendanceStatus.Present && e.LateByMinutes.HasValue && e.LateByMinutes.Value > rule.LateGraceMinutes);
            session.UpdateCounts(
                entries.Count(e => e.Status == StudentSessionAttendanceStatus.Present) - latePromoted,
                entries.Count(e => e.Status == StudentSessionAttendanceStatus.Absent),
                entries.Count(e => e.Status == StudentSessionAttendanceStatus.Late) + latePromoted,
                entries.Count(e => e.Status == StudentSessionAttendanceStatus.Excused));
        }

        if (rule.AutoNotifyParentsOnAbsence && absentRecords.Count > 0)
        {
            await AttendanceHelper.DispatchParentNotificationsForRecordsAsync(dbContext, tenantId, session, absentRecords, actor, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await AttendanceHelper.RecalculateStudentsAttendanceAsync(
            dbContext, tenantId, courseId, semesterId, subjectId, studentIds, cancellationToken);

        await auditLogger.LogAsync("ATTENDANCE_SESSION_RECORDED", nameof(AttendanceRegisterSession), session.Id.ToString(), new { subjectId, captureMethod, session.PresentCount, session.AbsentCount, session.LateCount }, tenantId, cancellationToken: cancellationToken);
        return await AttendanceHelper.BuildSessionDetailAsync(dbContext, tenantId, session.Id, cancellationToken);
    }

    private async Task<IReadOnlyList<AttendanceCorrectionDto>> MapCorrectionsAsync(
        Guid tenantId,
        IReadOnlyList<AttendanceCorrectionRequest> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var studentIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var sessionIds = rows.Select(r => r.SessionId).Distinct().ToArray();

        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var sessions = await dbContext.AttendanceRegisterSessions.AsNoTracking().Where(s => s.TenantId == tenantId && sessionIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return rows.Select(c =>
        {
            students.TryGetValue(c.StudentId, out var st);
            sessions.TryGetValue(c.SessionId, out var sess);
            return new AttendanceCorrectionDto(
                c.Id,
                c.SessionId,
                c.AttendanceRecordId,
                c.StudentId,
                st?.StudentIdNumber ?? "STU",
                st?.FullName ?? "Student",
                sess is not null ? subjects.GetValueOrDefault(sess.SubjectId, "Subject") : "Subject",
                sess?.SessionDate ?? DateOnly.FromDateTime(c.CreatedAtUtc.UtcDateTime),
                c.RequestNumber,
                c.CurrentStatus,
                c.RequestedStatus,
                c.Reason,
                c.SupportingNotes,
                c.RequestedBy,
                c.Status,
                c.ReviewedBy,
                c.ReviewedAtUtc,
                c.ReviewerComments,
                c.CreatedAtUtc);
        }).ToList();
    }

    private async Task<IReadOnlyList<AttendanceShortageAlertDto>> MapAlertsAsync(
        Guid tenantId,
        IReadOnlyList<AttendanceShortageAlert> alerts,
        CancellationToken cancellationToken)
    {
        if (alerts.Count == 0)
        {
            return [];
        }

        var studentIds = alerts.Select(a => a.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return alerts.Select(a =>
        {
            students.TryGetValue(a.StudentId, out var st);
            return new AttendanceShortageAlertDto(
                a.Id,
                a.StudentId,
                st?.StudentIdNumber ?? "STU",
                st?.FullName ?? "Student",
                st?.Email ?? "",
                a.SubjectId,
                a.SubjectId.HasValue ? subjects.GetValueOrDefault(a.SubjectId.Value) : null,
                a.SemesterId,
                a.CurrentPercentage,
                a.RequiredPercentage,
                a.Severity,
                a.Message,
                a.IsAcknowledged,
                a.ParentNotified,
                a.ParentNotifiedAtUtc,
                a.GeneratedAtUtc);
        }).ToList();
    }
}
