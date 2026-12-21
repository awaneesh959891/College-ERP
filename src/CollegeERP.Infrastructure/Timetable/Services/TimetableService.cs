using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Timetable.Abstractions;
using CollegeERP.Application.Timetable.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Timetable;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Timetable.Services;

internal sealed class TimetableService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ITimetableService
{
    public async Task<PagedResponse<TimetableScheduleListItemDto>> GetSchedulesAsync(
        TimetableScheduleFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.TimetableSchedules.AsNoTracking().Where(s => s.TenantId == tenantId);
        if (request.AcademicYearId.HasValue) query = query.Where(s => s.AcademicYearId == request.AcademicYearId.Value);
        if (request.SemesterId.HasValue) query = query.Where(s => s.SemesterId == request.SemesterId.Value);
        if (request.CourseId.HasValue) query = query.Where(s => s.CourseId == request.CourseId.Value);
        if (request.SectionId.HasValue) query = query.Where(s => s.SectionId == request.SectionId.Value);
        if (request.Status.HasValue) query = query.Where(s => s.Status == request.Status.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLowerInvariant();
            query = query.Where(s => s.Title.ToLower().Contains(term) || s.Code.ToLower().Contains(term));
        }

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(s => s.CreatedAtUtc)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        var schedIds = rows.Select(r => r.Id).ToArray();
        var entries = schedIds.Length == 0
            ? []
            : await dbContext.TimetableEntries.AsNoTracking()
                .Where(e => e.TenantId == tenantId && schedIds.Contains(e.TimetableScheduleId))
                .ToListAsync(cancellationToken);

        var items = rows.Select(s =>
        {
            var curEntries = entries.Where(e => e.TimetableScheduleId == s.Id && e.VersionNumber == s.CurrentVersionNumber).ToList();
            return new TimetableScheduleListItemDto(
                s.Id,
                s.TenantId,
                s.Code,
                s.Title,
                s.AcademicYearId,
                years.GetValueOrDefault(s.AcademicYearId, "Academic Year"),
                s.SemesterId,
                sems.GetValueOrDefault(s.SemesterId, "Semester"),
                s.CourseId,
                courses.GetValueOrDefault(s.CourseId, "Course"),
                s.BranchId,
                s.BranchId.HasValue ? branches.GetValueOrDefault(s.BranchId.Value) : null,
                s.SectionId,
                s.SectionId.HasValue ? sections.GetValueOrDefault(s.SectionId.Value) : null,
                s.EffectiveFrom,
                s.EffectiveTo,
                s.CurrentVersionNumber,
                s.Status,
                curEntries.Count,
                curEntries.Where(e => e.SlotKind != TimetableSlotKind.Break).Sum(e => e.DurationHours),
                s.PublishedAtUtc,
                s.PublishedBy);
        }).ToList();

        return new PagedResponse<TimetableScheduleListItemDto>(items, total, page, size);
    }

    public async Task<TimetableScheduleDetailDto> GetScheduleDetailAsync(
        Guid scheduleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await BuildScheduleDetailAsync(scheduleId, tenantId, cancellationToken);
    }

    public async Task<TimetableScheduleDetailDto> CreateScheduleAsync(
        CreateTimetableScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);
        if (!await dbContext.Semesters.AnyAsync(s => s.Id == request.SemesterId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Semester), request.SemesterId);
        if (!await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Course), request.CourseId);
        if (request.BranchId.HasValue && !await dbContext.Branches.AnyAsync(b => b.Id == request.BranchId.Value && b.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Branch), request.BranchId.Value);
        if (request.SectionId.HasValue && !await dbContext.Sections.AnyAsync(s => s.Id == request.SectionId.Value && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Section), request.SectionId.Value);

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? await GenerateScheduleCodeAsync(tenantId, cancellationToken)
            : request.Code.Trim().ToUpperInvariant();

        if (await dbContext.TimetableSchedules.AnyAsync(s => s.TenantId == tenantId && s.Code == code, cancellationToken))
        {
            throw new ConflictException($"Timetable code '{code}' already exists in this college.");
        }

        var entity = TimetableSchedule.Create(
            tenantId,
            code,
            request.Title,
            request.AcademicYearId,
            request.SemesterId,
            request.CourseId,
            request.BranchId,
            request.SectionId,
            request.EffectiveFrom,
            request.EffectiveTo,
            request.Notes);

        dbContext.TimetableSchedules.Add(entity);

        var actor = currentUserService.Email ?? "System";
        dbContext.TimetableChangeLogs.Add(TimetableChangeLog.Create(
            tenantId, entity.Id, null, 1, TimetableChangeType.VersionCreated,
            $"Created timetable draft '{entity.Title}' ({entity.Code}).", null, entity.Title, actor, dateTimeProvider.UtcNow));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("TIMETABLE_CREATED", nameof(TimetableSchedule), entity.Id.ToString(), new { entity.Code, entity.Title }, tenantId, cancellationToken: cancellationToken);

        return await BuildScheduleDetailAsync(entity.Id, tenantId, cancellationToken);
    }

    public async Task<TimetableScheduleDetailDto> UpdateScheduleAsync(
        Guid scheduleId,
        UpdateTimetableScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.TimetableSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), scheduleId);

        entity.UpdateMetadata(request.Title, request.EffectiveFrom, request.EffectiveTo, request.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await BuildScheduleDetailAsync(entity.Id, tenantId, cancellationToken);
    }

    public async Task<IReadOnlyList<TimetableConflictDto>> CheckConflictsAsync(
        CheckTimetableConflictsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var schedule = await dbContext.TimetableSchedules.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.TimetableScheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), request.TimetableScheduleId);

        return await EvaluateConflictsAsync(
            tenantId,
            schedule,
            request.ExcludeEntryId,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.SlotKind,
            request.FacultyMemberId,
            request.ClassroomId,
            request.IsLabSession,
            null,
            cancellationToken);
    }

    public async Task<TimetableEntryDto> AddEntryAsync(
        Guid scheduleId,
        UpsertTimetableEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var schedule = await dbContext.TimetableSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), scheduleId);

        if (schedule.Status == TimetableStatus.Archived)
        {
            throw AttendanceHelper.RuleViolation("Cannot modify an archived timetable.");
        }

        await ValidateEntryRefsAsync(tenantId, request.SubjectId, request.FacultyMemberId, request.ClassroomId, cancellationToken);

        var conflicts = await EvaluateConflictsAsync(
            tenantId,
            schedule,
            null,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.SlotKind,
            request.FacultyMemberId,
            request.ClassroomId,
            request.IsLabSession,
            request.LabBatchLabel,
            cancellationToken);

        var hardErrors = conflicts.Where(c => c.Severity == "Error").ToList();
        if (hardErrors.Count > 0)
        {
            throw new ConflictException(string.Join(" ", hardErrors.Select(e => e.Message)));
        }

        var roomLabel = await ResolveRoomLabelAsync(tenantId, request.ClassroomId, request.RoomLabel, cancellationToken);
        var entry = TimetableEntry.Create(
            tenantId,
            schedule.Id,
            schedule.CurrentVersionNumber,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.SlotKind,
            request.SubjectId,
            request.SubjectName,
            request.FacultyMemberId,
            request.ClassroomId,
            roomLabel,
            request.IsLabSession,
            request.LabBatchLabel,
            request.Notes);

        dbContext.TimetableEntries.Add(entry);

        var actor = currentUserService.Email ?? "System";
        dbContext.TimetableChangeLogs.Add(TimetableChangeLog.Create(
            tenantId, schedule.Id, entry.Id, schedule.CurrentVersionNumber, TimetableChangeType.SlotAdded,
            $"Added {entry.SlotKind} '{entry.SubjectName}' on {entry.DayOfWeek} {entry.StartTime:HH:mm}-{entry.EndTime:HH:mm}.",
            null, $"{entry.SubjectName} ({roomLabel ?? "TBD"})", actor, dateTimeProvider.UtcNow));

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapEntriesAsync(tenantId, [entry], cancellationToken)).First();
    }

    public async Task<TimetableEntryDto> UpdateEntryAsync(
        Guid entryId,
        UpsertTimetableEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entry = await dbContext.TimetableEntries
            .FirstOrDefaultAsync(e => e.Id == entryId && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableEntry), entryId);

        var schedule = await dbContext.TimetableSchedules
            .FirstOrDefaultAsync(s => s.Id == entry.TimetableScheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), entry.TimetableScheduleId);

        if (schedule.Status == TimetableStatus.Archived)
        {
            throw AttendanceHelper.RuleViolation("Cannot modify an archived timetable.");
        }

        await ValidateEntryRefsAsync(tenantId, request.SubjectId, request.FacultyMemberId, request.ClassroomId, cancellationToken);

        var conflicts = await EvaluateConflictsAsync(
            tenantId,
            schedule,
            entry.Id,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.SlotKind,
            request.FacultyMemberId,
            request.ClassroomId,
            request.IsLabSession,
            request.LabBatchLabel,
            cancellationToken);

        var hardErrors = conflicts.Where(c => c.Severity == "Error").ToList();
        if (hardErrors.Count > 0)
        {
            throw new ConflictException(string.Join(" ", hardErrors.Select(e => e.Message)));
        }

        var prevDesc = $"{entry.DayOfWeek} {entry.StartTime:HH:mm}-{entry.EndTime:HH:mm} | {entry.SubjectName} ({entry.RoomLabel ?? "TBD"})";
        var roomChanged = entry.ClassroomId != request.ClassroomId || !string.Equals(entry.RoomLabel, request.RoomLabel, StringComparison.OrdinalIgnoreCase);

        var roomLabel = await ResolveRoomLabelAsync(tenantId, request.ClassroomId, request.RoomLabel, cancellationToken);
        entry.Update(
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.SlotKind,
            request.SubjectId,
            request.SubjectName,
            request.FacultyMemberId,
            request.ClassroomId,
            roomLabel,
            request.IsLabSession,
            request.LabBatchLabel,
            request.Notes);

        var newDesc = $"{entry.DayOfWeek} {entry.StartTime:HH:mm}-{entry.EndTime:HH:mm} | {entry.SubjectName} ({roomLabel ?? "TBD"})";
        var actor = currentUserService.Email ?? "System";
        dbContext.TimetableChangeLogs.Add(TimetableChangeLog.Create(
            tenantId, schedule.Id, entry.Id, schedule.CurrentVersionNumber,
            roomChanged ? TimetableChangeType.RoomChanged : TimetableChangeType.SlotUpdated,
            $"Updated '{entry.SubjectName}' slot.",
            prevDesc, newDesc, actor, dateTimeProvider.UtcNow));

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapEntriesAsync(tenantId, [entry], cancellationToken)).First();
    }

    public async Task DeleteEntryAsync(Guid entryId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entry = await dbContext.TimetableEntries
            .FirstOrDefaultAsync(e => e.Id == entryId && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableEntry), entryId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "System";
        entry.SoftDelete(now, actor);

        dbContext.TimetableChangeLogs.Add(TimetableChangeLog.Create(
            tenantId, entry.TimetableScheduleId, entry.Id, entry.VersionNumber,
            TimetableChangeType.SlotRemoved,
            $"Removed '{entry.SubjectName}' on {entry.DayOfWeek} {entry.StartTime:HH:mm}-{entry.EndTime:HH:mm}.",
            entry.SubjectName, null, actor, now));

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TimetableScheduleDetailDto> PublishScheduleAsync(
        Guid scheduleId,
        PublishTimetableRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var schedule = await dbContext.TimetableSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), scheduleId);

        var entries = await dbContext.TimetableEntries
            .Where(e => e.TenantId == tenantId && e.TimetableScheduleId == schedule.Id && e.VersionNumber == schedule.CurrentVersionNumber)
            .OrderBy(e => e.DayOfWeek)
            .ThenBy(e => e.StartTime)
            .ToListAsync(cancellationToken);

        if (entries.Count == 0)
        {
            throw AttendanceHelper.RuleViolation("Add at least one timetable slot before publishing.");
        }

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "System";

        schedule.Publish(actor, now);

        var mappedEntries = await MapEntriesAsync(tenantId, entries, cancellationToken);
        var snapshotJson = JsonSerializer.Serialize(mappedEntries);
        dbContext.TimetableVersionSnapshots.Add(TimetableVersionSnapshot.Create(
            tenantId,
            schedule.Id,
            schedule.CurrentVersionNumber,
            TimetableStatus.Published,
            string.IsNullOrWhiteSpace(request.SummaryNotes) ? $"Published version v{schedule.CurrentVersionNumber}" : request.SummaryNotes.Trim(),
            snapshotJson,
            entries.Count,
            actor,
            now));

        dbContext.TimetableChangeLogs.Add(TimetableChangeLog.Create(
            tenantId, schedule.Id, null, schedule.CurrentVersionNumber,
            TimetableChangeType.Published,
            $"Published version v{schedule.CurrentVersionNumber} with {entries.Count} slots.",
            null, $"v{schedule.CurrentVersionNumber}", actor, now));

        if (request.SyncToPortals)
        {
            await SyncScheduleToPortalsAsync(tenantId, schedule, mappedEntries, actor, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("TIMETABLE_PUBLISHED", nameof(TimetableSchedule), schedule.Id.ToString(), new { schedule.Code, schedule.CurrentVersionNumber, Slots = entries.Count }, tenantId, cancellationToken: cancellationToken);

        return await BuildScheduleDetailAsync(schedule.Id, tenantId, cancellationToken);
    }

    public async Task<TimetableScheduleDetailDto> CreateNewDraftVersionAsync(
        Guid scheduleId,
        CreateNewTimetableVersionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var schedule = await dbContext.TimetableSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), scheduleId);

        var previousVersion = schedule.CurrentVersionNumber;
        var currentEntries = await dbContext.TimetableEntries.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.TimetableScheduleId == schedule.Id && e.VersionNumber == previousVersion)
            .ToListAsync(cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "System";

        var mappedPrev = await MapEntriesAsync(tenantId, currentEntries, cancellationToken);
        if (!await dbContext.TimetableVersionSnapshots.AnyAsync(v => v.TenantId == tenantId && v.TimetableScheduleId == schedule.Id && v.VersionNumber == previousVersion, cancellationToken))
        {
            dbContext.TimetableVersionSnapshots.Add(TimetableVersionSnapshot.Create(
                tenantId, schedule.Id, previousVersion, schedule.Status,
                $"Archived snapshot before branching v{previousVersion + 1}",
                JsonSerializer.Serialize(mappedPrev), currentEntries.Count, actor, now));
        }

        var nextVersion = schedule.CreateNewDraftVersion();
        foreach (var src in currentEntries)
        {
            dbContext.TimetableEntries.Add(TimetableEntry.Create(
                tenantId, schedule.Id, nextVersion, src.DayOfWeek, src.StartTime, src.EndTime,
                src.SlotKind, src.SubjectId, src.SubjectName, src.FacultyMemberId,
                src.ClassroomId, src.RoomLabel, src.IsLabSession, src.LabBatchLabel, src.Notes));
        }

        dbContext.TimetableChangeLogs.Add(TimetableChangeLog.Create(
            tenantId, schedule.Id, null, nextVersion,
            TimetableChangeType.VersionCreated,
            string.IsNullOrWhiteSpace(request.SummaryNotes)
                ? $"Branched draft version v{nextVersion} from v{previousVersion}."
                : request.SummaryNotes.Trim(),
            $"v{previousVersion}", $"v{nextVersion}", actor, now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("TIMETABLE_VERSION_CREATED", nameof(TimetableSchedule), schedule.Id.ToString(), new { previousVersion, nextVersion }, tenantId, cancellationToken: cancellationToken);

        return await BuildScheduleDetailAsync(schedule.Id, tenantId, cancellationToken);
    }

    public async Task<TimetableScheduleDetailDto> ArchiveScheduleAsync(
        Guid scheduleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var schedule = await dbContext.TimetableSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), scheduleId);

        schedule.Archive();
        await dbContext.SaveChangesAsync(cancellationToken);
        return await BuildScheduleDetailAsync(schedule.Id, tenantId, cancellationToken);
    }

    public async Task<IReadOnlyList<FacultyAvailabilitySlotDto>> GetFacultyAvailabilityAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyAvailabilitySlots.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (facultyMemberId.HasValue)
            query = query.Where(a => a.FacultyMemberId == facultyMemberId.Value);

        var rows = await query.OrderBy(a => a.DayOfWeek).ThenBy(a => a.StartTime).ToListAsync(cancellationToken);
        var facultyNames = await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.TenantId == tenantId)
            .ToDictionaryAsync(f => f.Id, f => f.FullName, cancellationToken);

        return rows.Select(a => new FacultyAvailabilitySlotDto(
            a.Id,
            a.FacultyMemberId,
            facultyNames.GetValueOrDefault(a.FacultyMemberId, "Faculty"),
            a.DayOfWeek,
            a.StartTime,
            a.EndTime,
            a.IsAvailable,
            a.PreferenceNote)).ToList();
    }

    public async Task<FacultyAvailabilitySlotDto> UpsertFacultyAvailabilityAsync(
        UpsertFacultyAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == request.FacultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), request.FacultyMemberId);

        var entity = FacultyAvailabilitySlot.Create(
            tenantId,
            request.FacultyMemberId,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.IsAvailable,
            request.PreferenceNote);

        dbContext.FacultyAvailabilitySlots.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new FacultyAvailabilitySlotDto(
            entity.Id,
            entity.FacultyMemberId,
            faculty.FullName,
            entity.DayOfWeek,
            entity.StartTime,
            entity.EndTime,
            entity.IsAvailable,
            entity.PreferenceNote);
    }

    public async Task DeleteFacultyAvailabilityAsync(
        Guid availabilityId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.FacultyAvailabilitySlots
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyAvailabilitySlot), availabilityId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TimetableSubstitutionDto> CreateSubstitutionAsync(
        CreateTimetableSubstitutionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var schedule = await dbContext.TimetableSchedules.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.TimetableScheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), request.TimetableScheduleId);

        var entry = await dbContext.TimetableEntries.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.TimetableEntryId && e.TimetableScheduleId == schedule.Id && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableEntry), request.TimetableEntryId);

        if (!entry.FacultyMemberId.HasValue)
        {
            throw AttendanceHelper.RuleViolation("Selected timetable slot does not have an assigned primary faculty member to substitute.");
        }

        if (entry.FacultyMemberId.Value == request.SubstituteFacultyId)
        {
            throw new ConflictException("Substitute faculty must be different from the assigned faculty member.");
        }

        var substitute = await dbContext.FacultyMembers.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == request.SubstituteFacultyId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), request.SubstituteFacultyId);

        var subConflicts = await EvaluateConflictsAsync(
            tenantId,
            schedule,
            entry.Id,
            entry.DayOfWeek,
            entry.StartTime,
            entry.EndTime,
            entry.SlotKind,
            request.SubstituteFacultyId,
            request.OverrideClassroomId,
            entry.IsLabSession,
            entry.LabBatchLabel,
            cancellationToken);

        var hardErrors = subConflicts.Where(c => c.Severity == "Error").ToList();
        if (hardErrors.Count > 0)
        {
            throw new ConflictException(string.Join(" ", hardErrors.Select(e => e.Message)));
        }

        var linkedSub = FacultySubstitution.Create(
            tenantId,
            entry.FacultyMemberId.Value,
            request.SubstituteFacultyId,
            null,
            entry.SubjectId,
            schedule.SectionId,
            entry.SubjectName,
            request.SubstitutionDate,
            entry.StartTime,
            entry.EndTime,
            request.OverrideRoomLabel ?? entry.RoomLabel,
            request.Reason);
        dbContext.FacultySubstitutions.Add(linkedSub);

        var roomLabel = await ResolveRoomLabelAsync(tenantId, request.OverrideClassroomId, request.OverrideRoomLabel, cancellationToken);
        var entity = TimetableSubstitution.Create(
            tenantId,
            schedule.Id,
            entry.Id,
            request.SubstitutionDate,
            entry.FacultyMemberId.Value,
            request.SubstituteFacultyId,
            request.OverrideClassroomId,
            roomLabel,
            request.Reason,
            linkedSub.Id);

        dbContext.TimetableSubstitutions.Add(entity);

        var actor = currentUserService.Email ?? "System";
        dbContext.TimetableChangeLogs.Add(TimetableChangeLog.Create(
            tenantId, schedule.Id, entry.Id, schedule.CurrentVersionNumber,
            TimetableChangeType.SubstituteAssigned,
            $"Assigned substitute {substitute.FullName} for {entry.SubjectName} on {request.SubstitutionDate:yyyy-MM-dd}.",
            null, substitute.FullName, actor, dateTimeProvider.UtcNow));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("TIMETABLE_SUBSTITUTION_ASSIGNED", nameof(TimetableSubstitution), entity.Id.ToString(), new { entry.SubjectName, request.SubstitutionDate, substitute.FullName }, tenantId, cancellationToken: cancellationToken);

        var originalFacultyName = await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.Id == entity.OriginalFacultyId && f.TenantId == tenantId)
            .Select(f => f.FullName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Faculty";

        return new TimetableSubstitutionDto(
            entity.Id,
            schedule.Id,
            schedule.Title,
            entry.Id,
            entry.DayOfWeek,
            entry.StartTime,
            entry.EndTime,
            entry.SubjectName,
            entity.SubstitutionDate,
            entity.OriginalFacultyId,
            originalFacultyName,
            entity.SubstituteFacultyId,
            substitute.FullName,
            entity.OverrideClassroomId,
            entity.OverrideRoomLabel ?? entry.RoomLabel,
            entity.Reason,
            entity.Status);
    }

    public async Task<IReadOnlyList<RoomAvailabilityDto>> GetRoomAvailabilityAsync(
        Guid? collegeId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var buildings = await dbContext.Buildings.AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var classrooms = await dbContext.Classrooms.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.IsActive)
            .OrderBy(c => c.RoomNumber)
            .ToListAsync(cancellationToken);

        var activeSchedules = await dbContext.TimetableSchedules.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status != TimetableStatus.Archived)
            .Select(s => new { s.Id, s.CurrentVersionNumber, s.Title })
            .ToListAsync(cancellationToken);

        var scheduleLookup = activeSchedules.ToDictionary(s => s.Id, s => s);
        var schedIds = scheduleLookup.Keys.ToArray();

        var dayEntries = schedIds.Length == 0
            ? []
            : await dbContext.TimetableEntries.AsNoTracking()
                .Where(e => e.TenantId == tenantId && schedIds.Contains(e.TimetableScheduleId) && e.DayOfWeek == dayOfWeek && e.ClassroomId != null)
                .ToListAsync(cancellationToken);

        return classrooms.Select(c =>
        {
            var conflict = dayEntries.FirstOrDefault(e =>
                e.ClassroomId == c.Id &&
                scheduleLookup.TryGetValue(e.TimetableScheduleId, out var sc) &&
                e.VersionNumber == sc.CurrentVersionNumber &&
                Overlaps(e.StartTime, e.EndTime, startTime, endTime));

            var isLab = c.RoomType is ClassroomType.Laboratory or ClassroomType.ComputerLab or ClassroomType.Studio;
            return new RoomAvailabilityDto(
                c.Id,
                buildings.GetValueOrDefault(c.BuildingId, "Building"),
                c.RoomNumber,
                c.Name,
                c.RoomType.ToString(),
                c.SeatingCapacity,
                isLab,
                conflict is null,
                conflict is null ? null : $"{conflict.SubjectName} ({conflict.StartTime:HH:mm}-{conflict.EndTime:HH:mm})");
        }).ToList();
    }

    public async Task<ResolvedTimetableViewDto> GetStudentTimetableViewAsync(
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
        else if (Guid.TryParse(currentUserService.UserId, out var studentUserId))
        {
            student = await dbContext.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == studentUserId, cancellationToken);
        }

        if (student is null)
        {
            return new ResolvedTimetableViewDto("Student", Guid.Empty, "No Linked Student", [], []);
        }

        var schedules = await dbContext.TimetableSchedules.AsNoTracking()
            .Where(s => s.TenantId == tenantId &&
                        s.Status == TimetableStatus.Published &&
                        s.CourseId == student.CourseId &&
                        (s.BranchId == null || s.BranchId == student.BranchId) &&
                        (s.SectionId == null || s.SectionId == student.SectionId))
            .ToListAsync(cancellationToken);

        var schedMap = schedules.ToDictionary(s => s.Id, s => s);
        var schedIds = schedMap.Keys.ToArray();
        var entries = schedIds.Length == 0
            ? []
            : (await dbContext.TimetableEntries.AsNoTracking()
                .Where(e => e.TenantId == tenantId && schedIds.Contains(e.TimetableScheduleId))
                .ToListAsync(cancellationToken))
            .Where(e => schedMap[e.TimetableScheduleId].CurrentVersionNumber == e.VersionNumber)
            .OrderBy(e => e.DayOfWeek)
            .ThenBy(e => e.StartTime)
            .ToList();

        var mapped = await MapEntriesAsync(tenantId, entries, cancellationToken);
        var subs = await MapSubstitutionsAsync(tenantId, schedIds, cancellationToken);
        return new ResolvedTimetableViewDto("Student", student.Id, student.FullName, mapped, subs);
    }

    public async Task<ResolvedTimetableViewDto> GetFacultyTimetableViewAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        FacultyMember? faculty = null;
        if (facultyMemberId.HasValue)
        {
            faculty = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == facultyMemberId.Value && f.TenantId == tenantId, cancellationToken);
        }
        else if (Guid.TryParse(currentUserService.UserId, out var facultyUserId))
        {
            faculty = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.UserId == facultyUserId, cancellationToken);
        }

        if (faculty is null)
        {
            return new ResolvedTimetableViewDto("Faculty", Guid.Empty, "No Linked Faculty", [], []);
        }

        var schedules = await dbContext.TimetableSchedules.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status != TimetableStatus.Archived)
            .ToListAsync(cancellationToken);
        var schedMap = schedules.ToDictionary(s => s.Id, s => s);
        var schedIds = schedMap.Keys.ToArray();

        var entries = schedIds.Length == 0
            ? []
            : (await dbContext.TimetableEntries.AsNoTracking()
                .Where(e => e.TenantId == tenantId && schedIds.Contains(e.TimetableScheduleId) && e.FacultyMemberId == faculty.Id)
                .ToListAsync(cancellationToken))
            .Where(e => schedMap[e.TimetableScheduleId].CurrentVersionNumber == e.VersionNumber)
            .OrderBy(e => e.DayOfWeek)
            .ThenBy(e => e.StartTime)
            .ToList();

        var mapped = await MapEntriesAsync(tenantId, entries, cancellationToken);
        var subs = (await MapSubstitutionsAsync(tenantId, schedIds, cancellationToken))
            .Where(s => s.OriginalFacultyId == faculty.Id || s.SubstituteFacultyId == faculty.Id)
            .ToList();

        return new ResolvedTimetableViewDto("Faculty", faculty.Id, faculty.FullName, mapped, subs);
    }

    private async Task<IReadOnlyList<TimetableConflictDto>> EvaluateConflictsAsync(
        Guid tenantId,
        TimetableSchedule targetSchedule,
        Guid? excludeEntryId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        TimetableSlotKind slotKind,
        Guid? facultyMemberId,
        Guid? classroomId,
        bool isLabSession,
        string? labBatchLabel,
        CancellationToken cancellationToken)
    {
        var conflicts = new List<TimetableConflictDto>();

        var activeSchedules = await dbContext.TimetableSchedules.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status != TimetableStatus.Archived)
            .ToListAsync(cancellationToken);
        var scheduleMap = activeSchedules.ToDictionary(s => s.Id, s => s);
        var activeIds = scheduleMap.Keys.ToArray();

        var candidateEntries = activeIds.Length == 0
            ? []
            : await dbContext.TimetableEntries.AsNoTracking()
                .Where(e => e.TenantId == tenantId && activeIds.Contains(e.TimetableScheduleId) && e.DayOfWeek == dayOfWeek)
                .ToListAsync(cancellationToken);

        var sameTimeEntries = candidateEntries
            .Where(e =>
                (!excludeEntryId.HasValue || e.Id != excludeEntryId.Value) &&
                scheduleMap.TryGetValue(e.TimetableScheduleId, out var sc) &&
                e.VersionNumber == sc.CurrentVersionNumber &&
                Overlaps(e.StartTime, e.EndTime, startTime, endTime))
            .ToList();

        // 1. Section overlap (within target schedule)
        var effectiveLab = isLabSession || slotKind is TimetableSlotKind.Lab or TimetableSlotKind.Practical;
        var sectionConflict = sameTimeEntries.FirstOrDefault(e =>
            e.TimetableScheduleId == targetSchedule.Id &&
            !(effectiveLab && e.IsLabSession &&
              !string.IsNullOrWhiteSpace(labBatchLabel) &&
              !string.IsNullOrWhiteSpace(e.LabBatchLabel) &&
              !string.Equals(labBatchLabel.Trim(), e.LabBatchLabel.Trim(), StringComparison.OrdinalIgnoreCase)));

        if (sectionConflict is not null)
        {
            conflicts.Add(new TimetableConflictDto(
                "Error",
                "SectionOverlap",
                $"Section already has '{sectionConflict.SubjectName}' scheduled on {dayOfWeek} {sectionConflict.StartTime:HH:mm}-{sectionConflict.EndTime:HH:mm}.",
                sectionConflict.SubjectName));
        }

        // 2. Faculty overlap across all college timetables + Faculty unavailability
        if (facultyMemberId.HasValue)
        {
            var faculty = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == facultyMemberId.Value && f.TenantId == tenantId, cancellationToken);
            var facultyName = faculty?.FullName ?? "Faculty";

            var facultyConflict = sameTimeEntries.FirstOrDefault(e => e.FacultyMemberId == facultyMemberId.Value);
            if (facultyConflict is not null)
            {
                var otherTitle = scheduleMap[facultyConflict.TimetableScheduleId].Title;
                conflicts.Add(new TimetableConflictDto(
                    "Error",
                    "FacultyOverlap",
                    $"{facultyName} is already teaching '{facultyConflict.SubjectName}' ({otherTitle}) on {dayOfWeek} {facultyConflict.StartTime:HH:mm}-{facultyConflict.EndTime:HH:mm}.",
                    facultyName));
            }

            var availSlots = await dbContext.FacultyAvailabilitySlots.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.FacultyMemberId == facultyMemberId.Value && a.DayOfWeek == dayOfWeek && !a.IsAvailable)
                .ToListAsync(cancellationToken);

            var blocked = availSlots.FirstOrDefault(a => Overlaps(a.StartTime, a.EndTime, startTime, endTime));
            if (blocked is not null)
            {
                conflicts.Add(new TimetableConflictDto(
                    "Error",
                    "FacultyUnavailable",
                    $"{facultyName} is marked unavailable on {dayOfWeek} {blocked.StartTime:HH:mm}-{blocked.EndTime:HH:mm}" +
                    (string.IsNullOrWhiteSpace(blocked.PreferenceNote) ? "." : $" ({blocked.PreferenceNote})."),
                    facultyName));
            }
        }

        // 3. Classroom / Lab overlap + Lab room capability + Capacity check
        if (classroomId.HasValue)
        {
            var room = await dbContext.Classrooms.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == classroomId.Value && c.TenantId == tenantId, cancellationToken);
            var roomName = room is null ? "Room" : $"{room.RoomNumber} - {room.Name}";

            var roomConflict = sameTimeEntries.FirstOrDefault(e => e.ClassroomId == classroomId.Value);
            if (roomConflict is not null)
            {
                var otherTitle = scheduleMap[roomConflict.TimetableScheduleId].Title;
                conflicts.Add(new TimetableConflictDto(
                    "Error",
                    "RoomOverlap",
                    $"Room '{roomName}' is already occupied by '{roomConflict.SubjectName}' ({otherTitle}) on {dayOfWeek} {roomConflict.StartTime:HH:mm}-{roomConflict.EndTime:HH:mm}.",
                    roomName));
            }

            if (room is not null)
            {
                if (effectiveLab && room.RoomType is not (ClassroomType.Laboratory or ClassroomType.ComputerLab or ClassroomType.Studio))
                {
                    conflicts.Add(new TimetableConflictDto(
                        "Warning",
                        "LabRoomMismatch",
                        $"Lab/Practical session is assigned to '{roomName}' ({room.RoomType}), which is not designated as a laboratory.",
                        roomName));
                }

                if (targetSchedule.SectionId.HasValue)
                {
                    var enrolledCount = await dbContext.Students.AsNoTracking()
                        .CountAsync(s => s.TenantId == tenantId && s.SectionId == targetSchedule.SectionId.Value && s.Status == StudentStatus.Active, cancellationToken);
                    if (enrolledCount > room.SeatingCapacity)
                    {
                        conflicts.Add(new TimetableConflictDto(
                            "Warning",
                            "CapacityExceeded",
                            $"Room '{roomName}' capacity ({room.SeatingCapacity}) is smaller than active section strength ({enrolledCount}).",
                            roomName));
                    }
                }
            }
        }

        return conflicts;
    }

    private async Task SyncScheduleToPortalsAsync(
        Guid tenantId,
        TimetableSchedule schedule,
        IReadOnlyList<TimetableEntryDto> entries,
        string actor,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var schedEntries = entries.Where(e => e.SlotKind != TimetableSlotKind.Break).ToList();

        // Sync Student Portal Timetable Entries for Course / Branch / Section / Semester
        var existingStudentEntries = await dbContext.StudentTimetableEntries
            .Where(t => t.TenantId == tenantId &&
                        t.CourseId == schedule.CourseId &&
                        t.SemesterId == schedule.SemesterId &&
                        t.BranchId == schedule.BranchId &&
                        t.SectionId == schedule.SectionId)
            .ToListAsync(cancellationToken);

        foreach (var old in existingStudentEntries)
        {
            old.SoftDelete(now, actor);
        }

        foreach (var entry in schedEntries)
        {
            dbContext.StudentTimetableEntries.Add(StudentTimetableEntry.Create(
                tenantId,
                schedule.CourseId,
                schedule.BranchId,
                schedule.SectionId,
                schedule.SemesterId,
                entry.SubjectId,
                entry.SubjectName,
                entry.FacultyName ?? "Faculty",
                entry.RoomLabel ?? entry.ClassroomName,
                entry.DayOfWeek,
                entry.StartTime,
                entry.EndTime,
                entry.SlotKind.ToString()));
        }

        // Sync Faculty Portal Timetable Slots per FacultyMember
        var facultyIds = schedEntries.Where(e => e.FacultyMemberId.HasValue).Select(e => e.FacultyMemberId!.Value).Distinct().ToArray();
        if (facultyIds.Length > 0)
        {
            var existingFacultySlots = await dbContext.FacultyTimetableSlots
                .Where(f => f.TenantId == tenantId &&
                            facultyIds.Contains(f.FacultyMemberId) &&
                            f.CourseId == schedule.CourseId &&
                            f.SemesterId == schedule.SemesterId &&
                            f.BranchId == schedule.BranchId &&
                            f.SectionId == schedule.SectionId)
                .ToListAsync(cancellationToken);

            foreach (var old in existingFacultySlots)
            {
                old.SoftDelete(now, actor);
            }

            foreach (var entry in schedEntries.Where(e => e.FacultyMemberId.HasValue))
            {
                dbContext.FacultyTimetableSlots.Add(FacultyTimetableSlot.Create(
                    tenantId,
                    entry.FacultyMemberId!.Value,
                    schedule.CourseId,
                    schedule.BranchId,
                    schedule.SectionId,
                    schedule.SemesterId,
                    entry.SubjectId,
                    entry.SubjectName,
                    entry.RoomLabel ?? entry.ClassroomName,
                    entry.DayOfWeek,
                    entry.StartTime,
                    entry.EndTime,
                    entry.SlotKind.ToString()));
            }
        }
    }

    private async Task ValidateEntryRefsAsync(
        Guid tenantId,
        Guid? subjectId,
        Guid? facultyMemberId,
        Guid? classroomId,
        CancellationToken cancellationToken)
    {
        if (subjectId.HasValue && !await dbContext.Subjects.AnyAsync(s => s.Id == subjectId.Value && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Subject), subjectId.Value);
        if (facultyMemberId.HasValue && !await dbContext.FacultyMembers.AnyAsync(f => f.Id == facultyMemberId.Value && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), facultyMemberId.Value);
        if (classroomId.HasValue && !await dbContext.Classrooms.AnyAsync(c => c.Id == classroomId.Value && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Classroom), classroomId.Value);
    }

    private async Task<string?> ResolveRoomLabelAsync(
        Guid tenantId,
        Guid? classroomId,
        string? explicitRoomLabel,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(explicitRoomLabel))
        {
            return explicitRoomLabel.Trim();
        }

        if (!classroomId.HasValue)
        {
            return null;
        }

        var room = await dbContext.Classrooms.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == classroomId.Value && c.TenantId == tenantId, cancellationToken);
        return room is null ? null : $"{room.RoomNumber} · {room.Name}";
    }

    private async Task<TimetableScheduleDetailDto> BuildScheduleDetailAsync(
        Guid scheduleId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var schedule = await dbContext.TimetableSchedules.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TimetableSchedule), scheduleId);

        var yearName = await dbContext.AcademicYears.AsNoTracking().Where(y => y.Id == schedule.AcademicYearId && y.TenantId == tenantId).Select(y => y.Name).FirstOrDefaultAsync(cancellationToken) ?? "";
        var semName = await dbContext.Semesters.AsNoTracking().Where(s => s.Id == schedule.SemesterId && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken) ?? "";
        var courseName = await dbContext.Courses.AsNoTracking().Where(c => c.Id == schedule.CourseId && c.TenantId == tenantId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "";
        var branchName = schedule.BranchId.HasValue ? await dbContext.Branches.AsNoTracking().Where(b => b.Id == schedule.BranchId.Value && b.TenantId == tenantId).Select(b => b.Name).FirstOrDefaultAsync(cancellationToken) : null;
        var sectionName = schedule.SectionId.HasValue ? await dbContext.Sections.AsNoTracking().Where(s => s.Id == schedule.SectionId.Value && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken) : null;

        var entries = await dbContext.TimetableEntries.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.TimetableScheduleId == schedule.Id && e.VersionNumber == schedule.CurrentVersionNumber)
            .OrderBy(e => e.DayOfWeek)
            .ThenBy(e => e.StartTime)
            .ToListAsync(cancellationToken);

        var mappedEntries = await MapEntriesAsync(tenantId, entries, cancellationToken);

        var versions = await dbContext.TimetableVersionSnapshots.AsNoTracking()
            .Where(v => v.TenantId == tenantId && v.TimetableScheduleId == schedule.Id)
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new TimetableVersionSnapshotDto(v.Id, v.VersionNumber, v.StatusAtSnapshot, v.SummaryNotes, v.SlotCount, v.CapturedBy, v.CapturedAtUtc))
            .ToListAsync(cancellationToken);

        var changeLogs = await dbContext.TimetableChangeLogs.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.TimetableScheduleId == schedule.Id)
            .OrderByDescending(c => c.ChangedAtUtc)
            .Take(50)
            .Select(c => new TimetableChangeLogDto(c.Id, c.TimetableScheduleId, c.TimetableEntryId, c.VersionNumber, c.ChangeType, c.Summary, c.PreviousDetails, c.NewDetails, c.ChangedBy, c.ChangedAtUtc))
            .ToListAsync(cancellationToken);

        var subs = await MapSubstitutionsAsync(tenantId, [schedule.Id], cancellationToken);

        return new TimetableScheduleDetailDto(
            schedule.Id,
            schedule.TenantId,
            schedule.Code,
            schedule.Title,
            schedule.AcademicYearId,
            yearName,
            schedule.SemesterId,
            semName,
            schedule.CourseId,
            courseName,
            schedule.BranchId,
            branchName,
            schedule.SectionId,
            sectionName,
            schedule.EffectiveFrom,
            schedule.EffectiveTo,
            schedule.CurrentVersionNumber,
            schedule.Status,
            schedule.PublishedAtUtc,
            schedule.PublishedBy,
            schedule.Notes,
            mappedEntries,
            versions,
            changeLogs,
            subs);
    }

    private async Task<IReadOnlyList<TimetableEntryDto>> MapEntriesAsync(
        Guid tenantId,
        IReadOnlyList<TimetableEntry> entries,
        CancellationToken cancellationToken)
    {
        if (entries.Count == 0)
        {
            return [];
        }

        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Code, cancellationToken);
        var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToDictionaryAsync(f => f.Id, f => f.FullName, cancellationToken);
        var rooms = await dbContext.Classrooms.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => $"{c.RoomNumber} · {c.Name}", cancellationToken);

        return entries.Select(e => new TimetableEntryDto(
            e.Id,
            e.TimetableScheduleId,
            e.VersionNumber,
            e.DayOfWeek,
            e.StartTime,
            e.EndTime,
            e.DurationHours,
            e.SlotKind,
            e.SubjectId,
            e.SubjectId.HasValue ? subjects.GetValueOrDefault(e.SubjectId.Value) : null,
            e.SubjectName,
            e.FacultyMemberId,
            e.FacultyMemberId.HasValue ? faculty.GetValueOrDefault(e.FacultyMemberId.Value) : null,
            e.ClassroomId,
            e.ClassroomId.HasValue ? rooms.GetValueOrDefault(e.ClassroomId.Value) : null,
            e.RoomLabel,
            e.IsLabSession,
            e.LabBatchLabel,
            e.Notes)).ToList();
    }

    private async Task<IReadOnlyList<TimetableSubstitutionDto>> MapSubstitutionsAsync(
        Guid tenantId,
        Guid[] scheduleIds,
        CancellationToken cancellationToken)
    {
        if (scheduleIds.Length == 0)
        {
            return [];
        }

        var subs = await dbContext.TimetableSubstitutions.AsNoTracking()
            .Where(s => s.TenantId == tenantId && scheduleIds.Contains(s.TimetableScheduleId))
            .OrderByDescending(s => s.SubstitutionDate)
            .ToListAsync(cancellationToken);

        if (subs.Count == 0)
        {
            return [];
        }

        var schedules = await dbContext.TimetableSchedules.AsNoTracking()
            .Where(s => s.TenantId == tenantId && scheduleIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Title, cancellationToken);
        var entryIds = subs.Select(s => s.TimetableEntryId).Distinct().ToArray();
        var entries = await dbContext.TimetableEntries.AsNoTracking()
            .Where(e => e.TenantId == tenantId && entryIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e, cancellationToken);
        var faculty = await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.TenantId == tenantId)
            .ToDictionaryAsync(f => f.Id, f => f.FullName, cancellationToken);

        return subs.Select(s =>
        {
            entries.TryGetValue(s.TimetableEntryId, out var entry);
            return new TimetableSubstitutionDto(
                s.Id,
                s.TimetableScheduleId,
                schedules.GetValueOrDefault(s.TimetableScheduleId, "Schedule"),
                s.TimetableEntryId,
                entry?.DayOfWeek ?? DayOfWeek.Monday,
                entry?.StartTime ?? new TimeOnly(9, 0),
                entry?.EndTime ?? new TimeOnly(10, 0),
                entry?.SubjectName ?? "Subject",
                s.SubstitutionDate,
                s.OriginalFacultyId,
                faculty.GetValueOrDefault(s.OriginalFacultyId, "Faculty"),
                s.SubstituteFacultyId,
                faculty.GetValueOrDefault(s.SubstituteFacultyId, "Substitute"),
                s.OverrideClassroomId,
                s.OverrideRoomLabel ?? entry?.RoomLabel,
                s.Reason,
                s.Status);
        }).ToList();
    }

    private async Task<string> GenerateScheduleCodeAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var count = await dbContext.TimetableSchedules.IgnoreQueryFilters().CountAsync(s => s.TenantId == tenantId, cancellationToken);
        return $"TT-{DateTime.UtcNow.Year}-{count + 1:0000}";
    }

    private static bool Overlaps(TimeOnly startA, TimeOnly endA, TimeOnly startB, TimeOnly endB) =>
        startA < endB && startB < endA;
}
