using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Exams.Abstractions;
using CollegeERP.Application.Exams.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Students.Services;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Exams.Services;

internal sealed class ExamResultsService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IExamResultsService
{
    public async Task<IReadOnlyList<MarksGridRowDto>> GetMarksGridAsync(
        Guid examScheduleSlotId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var slot = await dbContext.ExamScheduleSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == examScheduleSlotId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamScheduleSlot), examScheduleSlotId);
        var cycle = await dbContext.ExamCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == slot.ExamCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), slot.ExamCycleId);

        var marks = await dbContext.StudentExamMarks.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.ExamScheduleSlotId == slot.Id)
            .ToListAsync(cancellationToken);
        var markMap = marks.ToDictionary(m => m.StudentId, m => m);

        var regStudents = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SubjectId == slot.SubjectId && r.SemesterId == cycle.SemesterId && r.Status != RegistrationStatus.Dropped)
            .ToListAsync(cancellationToken);

        var backlogStudents = await dbContext.StudentBacklogs.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.SupplementaryExamCycleId == cycle.Id && b.SubjectId == slot.SubjectId)
            .Select(b => b.StudentId)
            .ToListAsync(cancellationToken);

        var studentIds = regStudents.Select(r => r.StudentId)
            .Concat(backlogStudents)
            .Concat(marks.Select(m => m.StudentId))
            .Distinct()
            .ToArray();

        if (studentIds.Length == 0)
        {
            studentIds = await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.CourseId == cycle.CourseId && s.Status == StudentStatus.Active)
                .Select(s => s.Id)
                .ToArrayAsync(cancellationToken);
        }

        var students = studentIds.Length == 0
            ? []
            : await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id)).OrderBy(s => s.StudentIdNumber).ToListAsync(cancellationToken);

        var regMap = regStudents.GroupBy(r => r.StudentId).ToDictionary(g => g.Key, g => g.First().Id);

        return students.Select(st =>
        {
            markMap.TryGetValue(st.Id, out var mk);
            regMap.TryGetValue(st.Id, out var regId);
            return new MarksGridRowDto(
                mk?.Id,
                st.Id,
                st.StudentIdNumber,
                st.FullName,
                st.RollNumber,
                mk?.CourseRegistrationId ?? (regId != Guid.Empty ? regId : null),
                mk?.InternalMarks ?? 0m,
                mk?.PracticalMarks ?? 0m,
                mk?.ExternalMarks ?? 0m,
                mk?.GraceMarks ?? 0m,
                mk?.TotalMarks ?? 0m,
                mk?.MaxMarks ?? slot.TotalMaxMarks,
                mk?.Percentage ?? 0m,
                mk?.LetterGrade ?? "-",
                mk?.GradePoints ?? 0m,
                mk?.IsAbsent ?? false,
                mk?.Outcome ?? ResultOutcome.Pending,
                mk?.Status ?? MarksEntryStatus.Draft,
                mk?.IsLocked ?? false,
                mk?.ResultVersionNumber ?? 1,
                mk?.EnteredBy,
                mk?.VerifiedBy,
                mk?.ApprovedBy,
                mk?.Remarks);
        }).ToList();
    }

    public async Task<IReadOnlyList<MarksGridRowDto>> BatchEnterMarksAsync(
        BatchEnterExamMarksRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var slot = await dbContext.ExamScheduleSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.ExamScheduleSlotId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamScheduleSlot), request.ExamScheduleSlotId);
        var cycle = await dbContext.ExamCycles.FirstOrDefaultAsync(c => c.Id == slot.ExamCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), slot.ExamCycleId);

        var bands = await dbContext.GradingBands.AsNoTracking().Where(b => b.TenantId == tenantId && b.GradingSystemId == cycle.GradingSystemId).ToListAsync(cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Examiner";

        var studentIds = request.Entries.Select(e => e.StudentId).ToArray();
        var existingMarks = await dbContext.StudentExamMarks
            .Where(m => m.TenantId == tenantId && m.ExamScheduleSlotId == slot.Id && studentIds.Contains(m.StudentId))
            .ToListAsync(cancellationToken);

        // Enforce immutability: block silent edits to any locked or published mark and write an audit entry
        var lockedTarget = existingMarks.FirstOrDefault(m => m.IsLocked || m.Status == MarksEntryStatus.Published);
        if (lockedTarget is not null)
        {
            dbContext.ExamResultAuditLogs.Add(ExamResultAuditLog.Create(
                tenantId, cycle.Id, lockedTarget.Id, lockedTarget.StudentId, "SILENT_EDIT_BLOCKED",
                lockedTarget.ResultVersionNumber,
                JsonSerializer.Serialize(new { lockedTarget.TotalMarks, lockedTarget.Status }),
                null,
                "Blocked direct modification of published/locked examination marks. Use approved revaluation workflow.",
                actor, now));
            await dbContext.SaveChangesAsync(cancellationToken);

            throw new ConflictException("Published or locked examination marks cannot be altered directly. Submit an authorized revaluation request instead.");
        }

        var regs = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SubjectId == slot.SubjectId && r.SemesterId == cycle.SemesterId && studentIds.Contains(r.StudentId))
            .ToListAsync(cancellationToken);
        var regMap = regs.GroupBy(r => r.StudentId).ToDictionary(g => g.Key, g => g.First().Id);

        foreach (var entry in request.Entries)
        {
            if (entry.InternalMarks + entry.PracticalMarks + entry.ExternalMarks + entry.GraceMarks > slot.TotalMaxMarks && !entry.IsAbsent)
            {
                throw AttendanceHelper.RuleViolation($"Entered marks exceed slot maximum marks ({slot.TotalMaxMarks}).");
            }

            var mark = existingMarks.FirstOrDefault(m => m.StudentId == entry.StudentId);
            if (mark is null)
            {
                mark = StudentExamMark.Create(
                    tenantId, cycle.Id, slot.Id, entry.StudentId, slot.SubjectId,
                    regMap.TryGetValue(entry.StudentId, out var rId) ? rId : null,
                    entry.InternalMarks, entry.PracticalMarks, entry.ExternalMarks, entry.GraceMarks,
                    slot.TotalMaxMarks, entry.IsAbsent, actor, entry.Remarks, now);
                if (request.SubmitForVerification) mark.Submit(actor, now);
                mark.ComputeGradeAndOutcome(bands, slot.PassingMarks);
                dbContext.StudentExamMarks.Add(mark);
            }
            else
            {
                var prevJson = JsonSerializer.Serialize(new { mark.InternalMarks, mark.PracticalMarks, mark.ExternalMarks, mark.TotalMarks });
                mark.UpdateMarks(entry.InternalMarks, entry.PracticalMarks, entry.ExternalMarks, entry.GraceMarks, entry.IsAbsent, request.SubmitForVerification, actor, entry.Remarks, now);
                mark.ComputeGradeAndOutcome(bands, slot.PassingMarks);

                dbContext.ExamResultAuditLogs.Add(ExamResultAuditLog.Create(
                    tenantId, cycle.Id, mark.Id, mark.StudentId, "MARKS_UPDATED", mark.ResultVersionNumber,
                    prevJson, JsonSerializer.Serialize(new { mark.InternalMarks, mark.PracticalMarks, mark.ExternalMarks, mark.TotalMarks }),
                    "Marks updated prior to publication.", actor, now));
            }
        }

        if (cycle.Status is ExamCycleStatus.Draft or ExamCycleStatus.Scheduled or ExamCycleStatus.InProgress)
        {
            cycle.SetStatus(ExamCycleStatus.MarksEntry);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetMarksGridAsync(slot.Id, tenantId, cancellationToken);
    }

    public async Task<IReadOnlyList<MarksGridRowDto>> VerifyMarksAsync(
        VerifyOrApproveMarksRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var slot = await dbContext.ExamScheduleSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.ExamScheduleSlotId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamScheduleSlot), request.ExamScheduleSlotId);

        var query = dbContext.StudentExamMarks.Where(m => m.TenantId == tenantId && m.ExamScheduleSlotId == slot.Id);
        if (request.StudentIds is { Count: > 0 }) query = query.Where(m => request.StudentIds.Contains(m.StudentId));

        var marks = await query.ToListAsync(cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Verifier";

        foreach (var mk in marks.Where(m => !m.IsLocked && m.Status != MarksEntryStatus.Published))
        {
            mk.Verify(actor, now);
        }

        dbContext.ExamResultAuditLogs.Add(ExamResultAuditLog.Create(
            tenantId, slot.ExamCycleId, null, null, "MARKS_VERIFIED", 1, null,
            JsonSerializer.Serialize(new { slot.SubjectCode, VerifiedCount = marks.Count }),
            "Verification pass completed.", actor, now));

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetMarksGridAsync(slot.Id, tenantId, cancellationToken);
    }

    public async Task<IReadOnlyList<MarksGridRowDto>> ApproveMarksAsync(
        VerifyOrApproveMarksRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var slot = await dbContext.ExamScheduleSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.ExamScheduleSlotId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamScheduleSlot), request.ExamScheduleSlotId);
        var cycle = await dbContext.ExamCycles.FirstOrDefaultAsync(c => c.Id == slot.ExamCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), slot.ExamCycleId);

        var query = dbContext.StudentExamMarks.Where(m => m.TenantId == tenantId && m.ExamScheduleSlotId == slot.Id);
        if (request.StudentIds is { Count: > 0 }) query = query.Where(m => request.StudentIds.Contains(m.StudentId));

        var marks = await query.ToListAsync(cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Approver";

        foreach (var mk in marks.Where(m => !m.IsLocked && m.Status != MarksEntryStatus.Published))
        {
            mk.Approve(actor, now);
        }

        if (cycle.Status == ExamCycleStatus.MarksEntry)
        {
            cycle.SetStatus(ExamCycleStatus.Verified);
        }

        dbContext.ExamResultAuditLogs.Add(ExamResultAuditLog.Create(
            tenantId, cycle.Id, null, null, "MARKS_APPROVED", Math.Max(1, cycle.CurrentResultVersion), null,
            JsonSerializer.Serialize(new { slot.SubjectCode, ApprovedCount = marks.Count }),
            "Marks approved for publication.", actor, now));

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetMarksGridAsync(slot.Id, tenantId, cancellationToken);
    }

    public async Task<ExamResultVersionDto> PublishCycleResultsAsync(
        Guid examCycleId,
        PublishExamResultsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.ExamCycles.FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);
        var examType = await dbContext.ExamTypeConfigs.AsNoTracking().FirstOrDefaultAsync(t => t.Id == cycle.ExamTypeConfigId && t.TenantId == tenantId, cancellationToken);
        var slots = await dbContext.ExamScheduleSlots.AsNoTracking().Where(s => s.TenantId == tenantId && s.ExamCycleId == cycle.Id).ToListAsync(cancellationToken);
        var bands = await dbContext.GradingBands.AsNoTracking().Where(b => b.TenantId == tenantId && b.GradingSystemId == cycle.GradingSystemId).ToListAsync(cancellationToken);
        var marks = await dbContext.StudentExamMarks.Where(m => m.TenantId == tenantId && m.ExamCycleId == cycle.Id).ToListAsync(cancellationToken);

        if (marks.Count == 0)
        {
            throw AttendanceHelper.RuleViolation("No marks have been entered for this examination cycle.");
        }

        var unapproved = marks.Where(m => m.Status != MarksEntryStatus.Approved && m.Status != MarksEntryStatus.Published).ToList();
        if (unapproved.Count > 0)
        {
            throw AttendanceHelper.RuleViolation($"All marks must be verified and approved before publishing ({unapproved.Count} mark entries are still in Draft/Submitted/Verified status).");
        }

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Controller of Examinations";
        var newVersion = cycle.MarkPublished(actor, now);
        var slotMap = slots.ToDictionary(s => s.Id, s => s);

        foreach (var mk in marks)
        {
            var passingMarks = slotMap.TryGetValue(mk.ExamScheduleSlotId, out var sl) ? sl.PassingMarks : 40m;
            mk.Publish(bands, passingMarks, newVersion, now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var triggerReason = string.IsNullOrWhiteSpace(request.TriggerReason) ? "Official Result Publication" : request.TriggerReason.Trim();
        var version = await BuildAndPersistResultVersionAsync(
            tenantId, cycle, examType?.Category == ExamCategory.Supplementary, marks, newVersion, triggerReason, actor, now, cancellationToken);

        await auditLogger.LogAsync("EXAM_RESULTS_PUBLISHED", nameof(ExamCycle), cycle.Id.ToString(), new { cycle.Code, newVersion, version.StudentsPublishedCount }, tenantId, cancellationToken: cancellationToken);
        return version;
    }

    public async Task<IReadOnlyList<StudentSemesterResultDto>> GetCycleResultsAsync(
        Guid examCycleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var results = await dbContext.StudentSemesterResults.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.ExamCycleId == examCycleId && r.IsLatestVersion)
            .OrderByDescending(r => r.SemesterGpa)
            .ToListAsync(cancellationToken);

        return await MapSemesterResultsAsync(tenantId, results, cancellationToken);
    }

    public async Task<IReadOnlyList<ExamResultVersionDto>> GetResultVersionsAsync(
        Guid examCycleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.ExamResultVersions.AsNoTracking()
            .Where(v => v.TenantId == tenantId && v.ExamCycleId == examCycleId)
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new ExamResultVersionDto(
                v.Id, v.ExamCycleId, v.VersionNumber, v.TriggerReason, v.StudentsPublishedCount,
                v.PassCount, v.FailCount, v.AverageSgpa, v.PublishedBy, v.PublishedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExamResultAuditLogDto>> GetResultAuditLogsAsync(
        Guid examCycleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var logs = await dbContext.ExamResultAuditLogs.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.ExamCycleId == examCycleId)
            .OrderByDescending(l => l.PerformedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        var stuIds = logs.Where(l => l.StudentId.HasValue).Select(l => l.StudentId!.Value).Distinct().ToArray();
        var students = stuIds.Length == 0 ? [] : await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.FullName, cancellationToken);

        return logs.Select(l => new ExamResultAuditLogDto(
            l.Id, l.ExamCycleId, l.StudentExamMarkId, l.StudentId,
            l.StudentId.HasValue ? students.GetValueOrDefault(l.StudentId.Value) : null,
            l.ActionType, l.ResultVersionNumber, l.PreviousValueJson, l.NewValueJson,
            l.Reason, l.PerformedBy, l.PerformedAtUtc)).ToList();
    }

    public async Task<IReadOnlyList<RevaluationRequestDto>> GetRevaluationRequestsAsync(
        Guid? collegeId,
        Guid? examCycleId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.RevaluationRequests.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (examCycleId.HasValue) query = query.Where(r => r.ExamCycleId == examCycleId.Value);

        var rows = await query.OrderByDescending(r => r.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapRevaluationsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<RevaluationRequestDto> SubmitRevaluationAsync(
        SubmitRevaluationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var mark = await dbContext.StudentExamMarks.AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.StudentExamMarkId && m.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentExamMark), request.StudentExamMarkId);

        if (mark.Status != MarksEntryStatus.Published)
        {
            throw AttendanceHelper.RuleViolation("Revaluation requests can only be submitted against published results.");
        }

        if (await dbContext.RevaluationRequests.AnyAsync(r => r.TenantId == tenantId && r.StudentExamMarkId == mark.Id && (r.Status == RevaluationStatus.Submitted || r.Status == RevaluationStatus.UnderReview), cancellationToken))
        {
            throw new ConflictException("An active revaluation request already exists for this subject mark.");
        }

        var count = await dbContext.RevaluationRequests.IgnoreQueryFilters().CountAsync(r => r.TenantId == tenantId, cancellationToken);
        var reqNo = $"REV-{dateTimeProvider.UtcNow.Year}-{count + 1:00000}";
        var actor = currentUserService.Email ?? "Student";

        var entity = RevaluationRequest.Create(tenantId, mark.ExamCycleId, mark.Id, mark.StudentId, reqNo, mark.TotalMarks, request.Reason, actor);
        dbContext.RevaluationRequests.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapRevaluationsAsync(tenantId, [entity], cancellationToken)).First();
    }

    public async Task<RevaluationRequestDto> ReviewRevaluationAsync(
        Guid revaluationId,
        ReviewRevaluationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var req = await dbContext.RevaluationRequests.FirstOrDefaultAsync(r => r.Id == revaluationId && r.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(RevaluationRequest), revaluationId);

        var mark = await dbContext.StudentExamMarks.FirstOrDefaultAsync(m => m.Id == req.StudentExamMarkId && m.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentExamMark), req.StudentExamMarkId);

        var cycle = await dbContext.ExamCycles.FirstOrDefaultAsync(c => c.Id == req.ExamCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), req.ExamCycleId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Examination Controller";

        if (request.OutcomeStatus == RevaluationStatus.MarksRevised)
        {
            var prevJson = JsonSerializer.Serialize(new { mark.InternalMarks, mark.PracticalMarks, mark.ExternalMarks, mark.TotalMarks, mark.LetterGrade });
            var bands = await dbContext.GradingBands.AsNoTracking().Where(b => b.TenantId == tenantId && b.GradingSystemId == cycle.GradingSystemId).ToListAsync(cancellationToken);
            var slot = await dbContext.ExamScheduleSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == mark.ExamScheduleSlotId && s.TenantId == tenantId, cancellationToken);
            var passingMarks = slot?.PassingMarks ?? 40m;
            var nextVersion = cycle.IncrementResultVersion(actor, now);

            mark.ApplyAuthorizedRevaluationRevision(
                request.RevisedInternalMarks ?? mark.InternalMarks,
                request.RevisedPracticalMarks ?? mark.PracticalMarks,
                request.RevisedExternalMarks ?? mark.ExternalMarks,
                request.RevisedGraceMarks ?? mark.GraceMarks,
                bands,
                passingMarks,
                nextVersion,
                actor,
                request.ReviewerNotes ?? "Revaluation score revised",
                now);

            req.Resolve(RevaluationStatus.MarksRevised, mark.TotalMarks, request.ReviewerNotes, actor, now);

            dbContext.ExamResultAuditLogs.Add(ExamResultAuditLog.Create(
                tenantId, cycle.Id, mark.Id, mark.StudentId, "REVALUATION_MARKS_REVISED", nextVersion,
                prevJson,
                JsonSerializer.Serialize(new { mark.InternalMarks, mark.PracticalMarks, mark.ExternalMarks, mark.TotalMarks, mark.LetterGrade }),
                $"Approved revaluation {req.RequestNumber}: {request.ReviewerNotes ?? "Marks updated"}",
                actor, now));

            await dbContext.SaveChangesAsync(cancellationToken);

            var allCycleMarks = await dbContext.StudentExamMarks.Where(m => m.TenantId == tenantId && m.ExamCycleId == cycle.Id).ToListAsync(cancellationToken);
            var examType = await dbContext.ExamTypeConfigs.AsNoTracking().FirstOrDefaultAsync(t => t.Id == cycle.ExamTypeConfigId && t.TenantId == tenantId, cancellationToken);
            await BuildAndPersistResultVersionAsync(
                tenantId, cycle, examType?.Category == ExamCategory.Supplementary, allCycleMarks, nextVersion,
                $"Revaluation revision ({req.RequestNumber})", actor, now, cancellationToken);
        }
        else
        {
            req.Resolve(request.OutcomeStatus, mark.TotalMarks, request.ReviewerNotes, actor, now);
            dbContext.ExamResultAuditLogs.Add(ExamResultAuditLog.Create(
                tenantId, cycle.Id, mark.Id, mark.StudentId, $"REVALUATION_{request.OutcomeStatus.ToString().ToUpperInvariant()}",
                cycle.CurrentResultVersion, null, null, request.ReviewerNotes ?? "Reviewed with no marks change", actor, now));
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return (await MapRevaluationsAsync(tenantId, [req], cancellationToken)).First();
    }

    public async Task<IReadOnlyList<StudentBacklogDto>> GetBacklogsAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentBacklogs.AsNoTracking().Where(b => b.TenantId == tenantId);
        if (studentId.HasValue) query = query.Where(b => b.StudentId == studentId.Value);

        var rows = await query.OrderBy(b => b.Status).ThenByDescending(b => b.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapBacklogsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<StudentBacklogDto> RegisterSupplementaryAsync(
        Guid backlogId,
        RegisterSupplementaryExamRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var backlog = await dbContext.StudentBacklogs.FirstOrDefaultAsync(b => b.Id == backlogId && b.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentBacklog), backlogId);
        var cycle = await dbContext.ExamCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.SupplementaryExamCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), request.SupplementaryExamCycleId);

        backlog.RegisterSupplementary(cycle.Id);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapBacklogsAsync(tenantId, [backlog], cancellationToken)).First();
    }

    public async Task<StudentTranscriptDto> GetStudentTranscriptAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        Student? student = null;
        if (studentId.HasValue)
        {
            student = await dbContext.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == studentId.Value && s.TenantId == tenantId, cancellationToken);
        }
        else if (Guid.TryParse(currentUserService.UserId, out var uid))
        {
            student = await dbContext.Students.AsNoTracking().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == uid, cancellationToken);
        }

        if (student is null)
        {
            return new StudentTranscriptDto(Guid.Empty, "", "No Linked Student", "College", "", null, 0m, 0m, 0m, 0, [], []);
        }

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking().Where(c => c.Id == tenantId && !c.IsDeleted).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "College";
        var courseName = await dbContext.Courses.AsNoTracking().Where(c => c.Id == student.CourseId && c.TenantId == tenantId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "Course";
        var branchName = student.BranchId.HasValue ? await dbContext.Branches.AsNoTracking().Where(b => b.Id == student.BranchId.Value && b.TenantId == tenantId).Select(b => b.Name).FirstOrDefaultAsync(cancellationToken) : null;

        var results = await dbContext.StudentSemesterResults.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StudentId == student.Id && r.IsLatestVersion)
            .OrderByDescending(r => r.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        var mappedHeaders = await MapSemesterResultsAsync(tenantId, results, cancellationToken);
        var marks = await dbContext.StudentExamMarks.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.StudentId == student.Id && m.Status == MarksEntryStatus.Published)
            .ToListAsync(cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var cards = mappedHeaders.Select(h =>
        {
            var cardMarks = marks.Where(m => m.ExamCycleId == h.ExamCycleId).Select(m =>
            {
                subjects.TryGetValue(m.SubjectId, out var subj);
                return new GradeCardSubjectLineDto(
                    m.Id, subj?.Code ?? "SUB", subj?.Name ?? "Subject", subj?.Credits ?? 3m,
                    m.InternalMarks, m.PracticalMarks, m.ExternalMarks, m.TotalMarks, m.MaxMarks,
                    m.Percentage, m.LetterGrade, m.GradePoints, m.Outcome);
            }).ToList();

            return new PrintableGradeCardDto(h, collegeName, cardMarks);
        }).ToList();

        var backlogs = await GetBacklogsAsync(tenantId, student.Id, cancellationToken);

        return new StudentTranscriptDto(
            student.Id,
            student.StudentIdNumber,
            student.FullName,
            collegeName,
            courseName,
            branchName,
            student.CumulativeGpa,
            mappedHeaders.Sum(h => h.TotalCreditsAttempted),
            student.TotalCreditsEarned,
            backlogs.Count(b => b.Status != BacklogStatus.Cleared),
            cards,
            backlogs);
    }

    public async Task<ExamAnalyticsDto> GetAnalyticsAsync(
        Guid? collegeId,
        Guid? examCycleId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking().Where(c => c.Id == tenantId && !c.IsDeleted).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "College";
        var cycles = await dbContext.ExamCycles.AsNoTracking().Where(c => c.TenantId == tenantId).ToListAsync(cancellationToken);
        var slotsCount = await dbContext.ExamScheduleSlots.AsNoTracking().CountAsync(s => s.TenantId == tenantId && (!examCycleId.HasValue || s.ExamCycleId == examCycleId.Value), cancellationToken);
        var qbCount = await dbContext.QuestionBankItems.AsNoTracking().CountAsync(q => q.TenantId == tenantId, cancellationToken);
        var ticketCount = await dbContext.ExamHallTickets.AsNoTracking().CountAsync(t => t.TenantId == tenantId && (!examCycleId.HasValue || t.ExamCycleId == examCycleId.Value), cancellationToken);
        var pendingRevals = await dbContext.RevaluationRequests.AsNoTracking().CountAsync(r => r.TenantId == tenantId && (r.Status == RevaluationStatus.Submitted || r.Status == RevaluationStatus.UnderReview), cancellationToken);
        var openBacklogs = await dbContext.StudentBacklogs.AsNoTracking().CountAsync(b => b.TenantId == tenantId && b.Status != BacklogStatus.Cleared, cancellationToken);

        var marksQuery = dbContext.StudentExamMarks.AsNoTracking().Where(m => m.TenantId == tenantId && m.Status == MarksEntryStatus.Published);
        if (examCycleId.HasValue) marksQuery = marksQuery.Where(m => m.ExamCycleId == examCycleId.Value);
        var publishedMarks = await marksQuery.ToListAsync(cancellationToken);

        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var gradeDist = publishedMarks
            .GroupBy(m => m.LetterGrade)
            .Select(g => new GradeDistributionSliceDto(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .ToList();

        var bySubject = publishedMarks
            .GroupBy(m => m.SubjectId)
            .Select(g =>
            {
                subjects.TryGetValue(g.Key, out var subj);
                var total = g.Count();
                var pass = g.Count(m => m.Outcome == ResultOutcome.Pass);
                var fail = g.Count(m => m.Outcome == ResultOutcome.Fail);
                var abs = g.Count(m => m.Outcome == ResultOutcome.Absent);
                return new SubjectExamPerformanceDto(
                    g.Key, subj?.Code ?? "SUB", subj?.Name ?? "Subject", total, pass, fail, abs,
                    total > 0 ? Math.Round((decimal)pass / total * 100m, 1) : 0m,
                    total > 0 ? Math.Round(g.Average(m => m.Percentage), 1) : 0m);
            }).ToList();

        var semResults = await dbContext.StudentSemesterResults.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.IsLatestVersion && (!examCycleId.HasValue || r.ExamCycleId == examCycleId.Value))
            .ToListAsync(cancellationToken);

        var totalMarksCount = publishedMarks.Count;
        var passRate = totalMarksCount > 0 ? Math.Round((decimal)publishedMarks.Count(m => m.Outcome == ResultOutcome.Pass) / totalMarksCount * 100m, 1) : 100m;
        var avgCgpa = semResults.Count > 0 ? Math.Round(semResults.Average(r => r.CumulativeGpa), 2) : 0m;

        return new ExamAnalyticsDto(
            tenantId,
            collegeName,
            cycles.Count,
            cycles.Count(c => c.Status == ExamCycleStatus.Published),
            slotsCount,
            qbCount,
            ticketCount,
            pendingRevals,
            openBacklogs,
            passRate,
            avgCgpa,
            gradeDist,
            bySubject);
    }

    public async Task<ExcelExportFileDto> ExportAnalyticsAsync(
        Guid? collegeId,
        Guid? examCycleId,
        CancellationToken cancellationToken = default)
    {
        var analytics = await GetAnalyticsAsync(collegeId, examCycleId, cancellationToken);
        var headers = new[] { "Subject Code", "Subject Name", "Appeared", "Passed", "Failed", "Absent", "Pass %", "Average %" };
        var rows = analytics.BySubject.Select(s => (IReadOnlyList<object?>)
        [
            s.SubjectCode, s.SubjectName, s.TotalAppeared, s.PassedCount, s.FailedCount, s.AbsentCount, s.PassPercentage, s.AveragePercentage
        ]).ToList();

        return XlsxWorkbookBuilder.Build("exam-results-analytics.xlsx", "ExamPerformance", headers, rows);
    }

    private async Task<ExamResultVersionDto> BuildAndPersistResultVersionAsync(
        Guid tenantId,
        ExamCycle cycle,
        bool isSupplementaryCycle,
        IReadOnlyList<StudentExamMark> cycleMarks,
        int versionNumber,
        string triggerReason,
        string actor,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var studentIds = cycleMarks.Select(m => m.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id)).ToListAsync(cancellationToken);

        // Update SIS Course Registrations & Backlogs
        var regs = await dbContext.StudentCourseRegistrations
            .Where(r => r.TenantId == tenantId && r.SemesterId == cycle.SemesterId && studentIds.Contains(r.StudentId))
            .ToListAsync(cancellationToken);

        var openBacklogs = await dbContext.StudentBacklogs
            .Where(b => b.TenantId == tenantId && studentIds.Contains(b.StudentId))
            .ToListAsync(cancellationToken);

        foreach (var mk in cycleMarks)
        {
            var reg = regs.FirstOrDefault(r => r.StudentId == mk.StudentId && r.SubjectId == mk.SubjectId);
            if (reg is not null)
            {
                reg.UpdateAcademics(
                    mk.Outcome == ResultOutcome.Pass ? RegistrationStatus.Completed : RegistrationStatus.Registered,
                    reg.AttendancePercentage,
                    mk.InternalMarks,
                    mk.ExternalMarks + mk.PracticalMarks,
                    mk.LetterGrade,
                    mk.GradePoints);
            }

            if (mk.Outcome == ResultOutcome.Pass)
            {
                foreach (var bl in openBacklogs.Where(b => b.StudentId == mk.StudentId && b.SubjectId == mk.SubjectId && b.Status != BacklogStatus.Cleared))
                {
                    bl.MarkCleared(now);
                }
            }
            else if (!isSupplementaryCycle && (mk.Outcome == ResultOutcome.Fail || mk.Outcome == ResultOutcome.Absent))
            {
                if (!openBacklogs.Any(b => b.StudentId == mk.StudentId && b.SubjectId == mk.SubjectId && b.Status != BacklogStatus.Cleared))
                {
                    var newBl = StudentBacklog.Create(tenantId, mk.StudentId, mk.SubjectId, cycle.Id);
                    dbContext.StudentBacklogs.Add(newBl);
                    openBacklogs.Add(newBl);
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var st in students)
        {
            await StudentMappingHelpers.RecalculateStudentStandingAsync(dbContext, st, cancellationToken);
        }

        // Supersede previous latest StudentSemesterResult rows for this cycle
        var prevSemResults = await dbContext.StudentSemesterResults
            .Where(r => r.TenantId == tenantId && r.ExamCycleId == cycle.Id && r.IsLatestVersion)
            .ToListAsync(cancellationToken);
        foreach (var prev in prevSemResults)
        {
            prev.Supersede();
        }

        var semResultsCreated = new List<StudentSemesterResult>();
        var seq = await dbContext.StudentSemesterResults.IgnoreQueryFilters().CountAsync(r => r.TenantId == tenantId, cancellationToken);

        foreach (var st in students)
        {
            var stMarks = cycleMarks.Where(m => m.StudentId == st.Id).ToList();
            if (stMarks.Count == 0) continue;

            decimal totalAttempted = 0m;
            decimal totalEarned = 0m;
            decimal weightedPoints = 0m;

            foreach (var mk in stMarks)
            {
                var cr = subjects.TryGetValue(mk.SubjectId, out var subj) && subj.Credits > 0 ? subj.Credits : 3m;
                totalAttempted += cr;
                weightedPoints += mk.GradePoints * cr;
                if (mk.Outcome == ResultOutcome.Pass)
                {
                    totalEarned += cr;
                }
            }

            var sgpa = totalAttempted > 0m ? Math.Round(weightedPoints / totalAttempted, 2) : 0m;
            var cgpa = st.CumulativeGpa > 0m ? st.CumulativeGpa : sgpa;
            var overallPct = Math.Round(stMarks.Average(m => m.Percentage), 2);
            var failCount = stMarks.Count(m => m.Outcome != ResultOutcome.Pass);
            var outcome = failCount == 0 ? ResultOutcome.Pass : ResultOutcome.Fail;

            seq++;
            var cardNo = $"GC-{cycle.Code}-V{versionNumber}-{seq:0000}";
            var sr = StudentSemesterResult.Create(
                tenantId, cycle.Id, st.Id, cycle.AcademicYearId, cycle.SemesterId,
                cardNo, versionNumber, totalAttempted, totalEarned, sgpa, cgpa, overallPct, outcome, failCount, actor, now);
            dbContext.StudentSemesterResults.Add(sr);
            semResultsCreated.Add(sr);

            var semReg = await dbContext.StudentSemesterRegistrations
                .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StudentId == st.Id && r.SemesterId == cycle.SemesterId, cancellationToken);
            semReg?.UpdateStatus(RegistrationStatus.Completed, sgpa, st.AttendancePercentage, $"Result published ({cycle.Code} v{versionNumber})");
        }

        var passStudents = semResultsCreated.Count(r => r.OverallOutcome == ResultOutcome.Pass);
        var failStudents = semResultsCreated.Count(r => r.OverallOutcome != ResultOutcome.Pass);
        var avgSgpa = semResultsCreated.Count > 0 ? Math.Round(semResultsCreated.Average(r => r.SemesterGpa), 2) : 0m;

        var snapshotData = semResultsCreated.Select(r => new { r.StudentId, r.GradeCardNumber, r.SemesterGpa, r.CumulativeGpa, r.OverallOutcome }).ToList();
        var resultVersion = ExamResultVersion.Create(
            tenantId, cycle.Id, versionNumber, triggerReason, semResultsCreated.Count, passStudents, failStudents,
            avgSgpa, JsonSerializer.Serialize(snapshotData), actor, now);

        dbContext.ExamResultVersions.Add(resultVersion);
        dbContext.ExamResultAuditLogs.Add(ExamResultAuditLog.Create(
            tenantId, cycle.Id, null, null, "RESULTS_PUBLISHED", versionNumber, null,
            JsonSerializer.Serialize(new { versionNumber, semResultsCreated.Count, passStudents, failStudents, avgSgpa }),
            triggerReason, actor, now));

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ExamResultVersionDto(
            resultVersion.Id, resultVersion.ExamCycleId, resultVersion.VersionNumber, resultVersion.TriggerReason,
            resultVersion.StudentsPublishedCount, resultVersion.PassCount, resultVersion.FailCount,
            resultVersion.AverageSgpa, resultVersion.PublishedBy, resultVersion.PublishedAtUtc);
    }

    private async Task<IReadOnlyList<StudentSemesterResultDto>> MapSemesterResultsAsync(
        Guid tenantId,
        IReadOnlyList<StudentSemesterResult> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];

        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var cycles = await dbContext.ExamCycles.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);

        return rows.Select(r =>
        {
            students.TryGetValue(r.StudentId, out var st);
            return new StudentSemesterResultDto(
                r.Id, r.ExamCycleId, cycles.GetValueOrDefault(r.ExamCycleId, "Exam"),
                r.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                st is not null ? courses.GetValueOrDefault(st.CourseId, "Course") : "Course",
                sems.GetValueOrDefault(r.SemesterId, "Semester"),
                years.GetValueOrDefault(r.AcademicYearId, "AY"),
                r.GradeCardNumber, r.ResultVersionNumber, r.IsLatestVersion,
                r.TotalCreditsAttempted, r.TotalCreditsEarned, r.SemesterGpa, r.CumulativeGpa,
                r.OverallPercentage, r.OverallOutcome, r.BacklogSubjectsCount, r.PublishedAtUtc, r.PublishedBy);
        }).ToList();
    }

    private async Task<IReadOnlyList<RevaluationRequestDto>> MapRevaluationsAsync(
        Guid tenantId,
        IReadOnlyList<RevaluationRequest> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];

        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var markIds = rows.Select(r => r.StudentExamMarkId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var marks = await dbContext.StudentExamMarks.AsNoTracking().Where(m => m.TenantId == tenantId && markIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var cycles = await dbContext.ExamCycles.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        return rows.Select(r =>
        {
            students.TryGetValue(r.StudentId, out var st);
            marks.TryGetValue(r.StudentExamMarkId, out var mk);
            var subj = mk is not null && subjects.TryGetValue(mk.SubjectId, out var s) ? s : null;
            return new RevaluationRequestDto(
                r.Id, r.ExamCycleId, cycles.GetValueOrDefault(r.ExamCycleId, "Exam"),
                r.StudentExamMarkId, r.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                subj?.Code ?? "SUB", subj?.Name ?? "Subject", r.RequestNumber, r.OriginalTotalMarks,
                r.RevisedTotalMarks, r.Reason, r.Status, r.RequestedBy, r.ReviewedBy, r.ReviewedAtUtc, r.ReviewerNotes, r.CreatedAtUtc);
        }).ToList();
    }

    private async Task<IReadOnlyList<StudentBacklogDto>> MapBacklogsAsync(
        Guid tenantId,
        IReadOnlyList<StudentBacklog> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];

        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var cycles = await dbContext.ExamCycles.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        return rows.Select(b =>
        {
            students.TryGetValue(b.StudentId, out var st);
            subjects.TryGetValue(b.SubjectId, out var subj);
            return new StudentBacklogDto(
                b.Id, b.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                b.SubjectId, subj?.Code ?? "SUB", subj?.Name ?? "Subject",
                b.OriginalExamCycleId, cycles.GetValueOrDefault(b.OriginalExamCycleId, "Exam"),
                b.SupplementaryExamCycleId, b.SupplementaryExamCycleId.HasValue ? cycles.GetValueOrDefault(b.SupplementaryExamCycleId.Value) : null,
                b.AttemptCount, b.Status, b.ClearedAtUtc);
        }).ToList();
    }
}
