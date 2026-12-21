using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Faculty.Abstractions;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Faculty.Services;

internal sealed class FacultyOperationsService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IFacultyOperationsService
{
    public async Task<IReadOnlyList<FacultySubjectAllocationDto>> GetSubjectAllocationsAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultySubjectAllocations.AsNoTracking().Where(s => s.TenantId == tenantId);
        if (facultyMemberId.HasValue)
            query = query.Where(s => s.FacultyMemberId == facultyMemberId.Value);

        var rows = await query.OrderByDescending(s => s.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapSubjectAllocationsAsync(rows, tenantId, cancellationToken);
    }

    public async Task<FacultySubjectAllocationDto> CreateSubjectAllocationAsync(
        Guid facultyMemberId,
        CreateFacultySubjectAllocationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), facultyMemberId);
        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);
        if (!await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Course), request.CourseId);
        if (!await dbContext.Subjects.AnyAsync(s => s.Id == request.SubjectId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Subject), request.SubjectId);

        if (await dbContext.FacultySubjectAllocations.AnyAsync(s =>
                s.TenantId == tenantId && s.FacultyMemberId == facultyMemberId &&
                s.AcademicYearId == request.AcademicYearId && s.SubjectId == request.SubjectId && s.SectionId == request.SectionId,
                cancellationToken))
        {
            throw new ConflictException("This subject and section are already allocated to the faculty member.");
        }

        var entity = FacultySubjectAllocation.Create(
            tenantId, facultyMemberId, request.AcademicYearId, request.SemesterId,
            request.CourseId, request.BranchId, request.SubjectId, request.SectionId,
            request.WeeklyHours, request.IsPrimaryInstructor);

        dbContext.FacultySubjectAllocations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_SUBJECT_ALLOCATED", nameof(FacultySubjectAllocation), entity.Id.ToString(), new { facultyMemberId, request.SubjectId }, tenantId, cancellationToken: cancellationToken);

        return (await MapSubjectAllocationsAsync([entity], tenantId, cancellationToken)).First();
    }

    public async Task DeleteSubjectAllocationAsync(Guid allocationId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.FacultySubjectAllocations
            .FirstOrDefaultAsync(s => s.Id == allocationId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultySubjectAllocation), allocationId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FacultyClassAllocationDto>> GetClassAllocationsAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyClassAllocations.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (facultyMemberId.HasValue)
            query = query.Where(c => c.FacultyMemberId == facultyMemberId.Value);

        var rows = await query.OrderByDescending(c => c.CreatedAtUtc).ToListAsync(cancellationToken);
        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var secs = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return rows.Select(c => new FacultyClassAllocationDto(
            c.Id, c.FacultyMemberId, facMap.TryGetValue(c.FacultyMemberId, out var f) ? f.FullName : "Faculty",
            c.AcademicYearId, years.GetValueOrDefault(c.AcademicYearId, string.Empty),
            c.SemesterId, c.SemesterId.HasValue ? sems.GetValueOrDefault(c.SemesterId.Value) : null,
            c.SectionId, secs.GetValueOrDefault(c.SectionId, "Section"),
            c.RoleLabel, c.IsClassAdvisor, c.IsActive)).ToList();
    }

    public async Task<FacultyClassAllocationDto> CreateClassAllocationAsync(
        Guid facultyMemberId,
        CreateFacultyClassAllocationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), facultyMemberId);
        if (!await dbContext.Sections.AnyAsync(s => s.Id == request.SectionId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Section), request.SectionId);

        if (await dbContext.FacultyClassAllocations.AnyAsync(c =>
                c.TenantId == tenantId && c.FacultyMemberId == facultyMemberId &&
                c.AcademicYearId == request.AcademicYearId && c.SectionId == request.SectionId, cancellationToken))
        {
            throw new ConflictException("Faculty member is already allocated to this section for the academic year.");
        }

        var entity = FacultyClassAllocation.Create(
            tenantId, facultyMemberId, request.AcademicYearId, request.SemesterId,
            request.SectionId, request.RoleLabel, request.IsClassAdvisor);

        dbContext.FacultyClassAllocations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await GetClassAllocationsAsync(tenantId, facultyMemberId, cancellationToken)).First(x => x.Id == entity.Id);
    }

    public async Task DeleteClassAllocationAsync(Guid allocationId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.FacultyClassAllocations
            .FirstOrDefaultAsync(c => c.Id == allocationId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyClassAllocation), allocationId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FacultyTimetableSlotDto>> GetTimetableSlotsAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyTimetableSlots.AsNoTracking().Where(t => t.TenantId == tenantId);
        if (facultyMemberId.HasValue)
            query = query.Where(t => t.FacultyMemberId == facultyMemberId.Value);

        var rows = await query.OrderBy(t => t.DayOfWeek).ThenBy(t => t.StartTime).ToListAsync(cancellationToken);
        return await MapTimetableSlotsAsync(rows, tenantId, cancellationToken);
    }

    public async Task<FacultyTimetableSlotDto> CreateTimetableSlotAsync(
        Guid facultyMemberId,
        CreateFacultyTimetableSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        var sameDaySlots = await dbContext.FacultyTimetableSlots.AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.FacultyMemberId == facultyMemberId && t.DayOfWeek == request.DayOfWeek)
            .ToListAsync(cancellationToken);

        var hasOverlap = sameDaySlots.Any(s => request.StartTime < s.EndTime && s.StartTime < request.EndTime);
        if (hasOverlap)
        {
            throw new ConflictException($"Faculty already has an overlapping timetable slot on {request.DayOfWeek}.");
        }

        var slot = FacultyTimetableSlot.Create(
            tenantId, facultyMemberId, request.CourseId, request.BranchId, request.SectionId,
            request.SemesterId, request.SubjectId, request.SubjectName, request.RoomLabel,
            request.DayOfWeek, request.StartTime, request.EndTime, request.SessionType);

        dbContext.FacultyTimetableSlots.Add(slot);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapTimetableSlotsAsync([slot], tenantId, cancellationToken)).First();
    }

    public async Task DeleteTimetableSlotAsync(Guid slotId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var slot = await dbContext.FacultyTimetableSlots
            .FirstOrDefaultAsync(t => t.Id == slotId && t.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyTimetableSlot), slotId);

        slot.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FacultyWorkloadSummaryDto>> GetWorkloadSummaryAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToListAsync(cancellationToken);
        var departments = await dbContext.Departments.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var subjAllocs = await dbContext.FacultySubjectAllocations.AsNoTracking().Where(s => s.TenantId == tenantId && s.IsActive).ToListAsync(cancellationToken);
        var classAllocs = await dbContext.FacultyClassAllocations.AsNoTracking().Where(c => c.TenantId == tenantId && c.IsActive).ToListAsync(cancellationToken);
        var slots = await dbContext.FacultyTimetableSlots.AsNoTracking().Where(t => t.TenantId == tenantId).ToListAsync(cancellationToken);

        return faculty.Select(f =>
        {
            var fSubj = subjAllocs.Where(s => s.FacultyMemberId == f.Id).ToList();
            var fSlots = slots.Where(t => t.FacultyMemberId == f.Id).ToList();
            var subjHrs = fSubj.Sum(s => s.WeeklyHours);
            var slotHrs = fSlots.Sum(t => t.DurationHours);
            var allocated = Math.Max(subjHrs, slotHrs);
            var util = f.MaxWeeklyHours > 0 ? Math.Round(allocated / f.MaxWeeklyHours * 100m, 1) : 0m;
            return new FacultyWorkloadSummaryDto(
                f.Id, f.EmployeeCode, f.FullName,
                f.PrimaryDepartmentId.HasValue ? departments.GetValueOrDefault(f.PrimaryDepartmentId.Value) : null,
                f.Designation, f.MaxWeeklyHours, allocated, slotHrs, fSubj.Count,
                classAllocs.Count(c => c.FacultyMemberId == f.Id),
                util, allocated > f.MaxWeeklyHours);
        }).OrderByDescending(w => w.UtilizationPercentage).ToList();
    }

    public async Task<PagedResponse<FacultyAttendanceRecordDto>> GetAttendanceAsync(
        FacultyAttendanceFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyAttendanceRecords.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (request.FacultyMemberId.HasValue)
            query = query.Where(a => a.FacultyMemberId == request.FacultyMemberId.Value);
        if (request.FromDate.HasValue)
            query = query.Where(a => a.AttendanceDate >= request.FromDate.Value);
        if (request.ToDate.HasValue)
            query = query.Where(a => a.AttendanceDate <= request.ToDate.Value);
        if (request.Status.HasValue)
            query = query.Where(a => a.Status == request.Status.Value);

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(a => a.AttendanceDate)
            .ThenByDescending(a => a.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var items = rows.Select(a =>
        {
            var found = facMap.TryGetValue(a.FacultyMemberId, out var f);
            return new FacultyAttendanceRecordDto(
                a.Id, a.FacultyMemberId, found ? f.EmployeeCode : "-", found ? f.FullName : "Faculty",
                a.AttendanceDate, a.Status, a.CheckInTime, a.CheckOutTime, a.HoursWorked,
                a.Remarks, a.MarkedBy);
        }).ToList();

        return new PagedResponse<FacultyAttendanceRecordDto>(items, pageNumber, pageSize, total);
    }

    public async Task<FacultyAttendanceRecordDto> UpsertAttendanceAsync(
        UpsertFacultyAttendanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == request.FacultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), request.FacultyMemberId);

        var existing = await dbContext.FacultyAttendanceRecords
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.FacultyMemberId == request.FacultyMemberId && a.AttendanceDate == request.AttendanceDate, cancellationToken);

        var markedBy = currentUserService.Email ?? "HR Admin";
        if (existing is null)
        {
            existing = FacultyAttendanceRecord.Create(
                tenantId, request.FacultyMemberId, request.AttendanceDate, request.Status,
                request.CheckInTime, request.CheckOutTime, request.HoursWorked, request.Remarks, markedBy);
            dbContext.FacultyAttendanceRecords.Add(existing);
        }
        else
        {
            existing.Update(request.Status, request.CheckInTime, request.CheckOutTime, request.HoursWorked, request.Remarks, markedBy);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new FacultyAttendanceRecordDto(
            existing.Id, existing.FacultyMemberId, faculty.EmployeeCode, faculty.FullName,
            existing.AttendanceDate, existing.Status, existing.CheckInTime, existing.CheckOutTime,
            existing.HoursWorked, existing.Remarks, existing.MarkedBy);
    }

    public async Task<PagedResponse<FacultyLeaveRequestDto>> GetLeaveRequestsAsync(
        FacultyLeaveFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyLeaveRequests.AsNoTracking().Where(l => l.TenantId == tenantId);
        if (request.FacultyMemberId.HasValue)
            query = query.Where(l => l.FacultyMemberId == request.FacultyMemberId.Value);
        if (request.Status.HasValue)
            query = query.Where(l => l.Status == request.Status.Value);

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var items = rows.Select(l =>
        {
            var found = facMap.TryGetValue(l.FacultyMemberId, out var f);
            return new FacultyLeaveRequestDto(
                l.Id, l.FacultyMemberId, found ? f.EmployeeCode : "-", found ? f.FullName : "Faculty",
                l.RequestNumber, l.LeaveType, l.StartDate, l.EndDate, l.TotalDays,
                l.Reason, l.Status, l.ReviewerComments, l.ReviewedBy, l.ReviewedAtUtc);
        }).ToList();

        return new PagedResponse<FacultyLeaveRequestDto>(items, pageNumber, pageSize, total);
    }

    public async Task<FacultyLeaveRequestDto> CreateLeaveRequestAsync(
        Guid facultyMemberId,
        CreateFacultyLeaveRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        var seq = await dbContext.FacultyLeaveRequests.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var reqNumber = $"FLV-{dateTimeProvider.UtcNow.Year}-{seq:D5}";

        var req = FacultyLeaveRequest.Create(
            tenantId, facultyMemberId, reqNumber, command.LeaveType,
            command.StartDate, command.EndDate, command.Reason);

        dbContext.FacultyLeaveRequests.Add(req);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_LEAVE_SUBMITTED", nameof(FacultyLeaveRequest), req.Id.ToString(), new { facultyMemberId, reqNumber }, tenantId, cancellationToken: cancellationToken);

        return new FacultyLeaveRequestDto(
            req.Id, req.FacultyMemberId, faculty.EmployeeCode, faculty.FullName,
            req.RequestNumber, req.LeaveType, req.StartDate, req.EndDate, req.TotalDays,
            req.Reason, req.Status, req.ReviewerComments, req.ReviewedBy, req.ReviewedAtUtc);
    }

    public async Task<FacultyLeaveRequestDto> ReviewLeaveRequestAsync(
        Guid leaveRequestId,
        ReviewFacultyLeaveRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var req = await dbContext.FacultyLeaveRequests
            .FirstOrDefaultAsync(l => l.Id == leaveRequestId && l.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyLeaveRequest), leaveRequestId);

        var reviewer = currentUserService.Email ?? "Approver";
        var now = dateTimeProvider.UtcNow;

        try
        {
            if (command.Approve)
                req.Approve(command.Comments, reviewer, now);
            else
                req.Reject(command.Comments, reviewer, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync(command.Approve ? "FACULTY_LEAVE_APPROVED" : "FACULTY_LEAVE_REJECTED", nameof(FacultyLeaveRequest), req.Id.ToString(), new { req.RequestNumber, command.Comments }, tenantId, cancellationToken: cancellationToken);

        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var found = facMap.TryGetValue(req.FacultyMemberId, out var f);

        return new FacultyLeaveRequestDto(
            req.Id, req.FacultyMemberId, found ? f.EmployeeCode : "-", found ? f.FullName : "Faculty",
            req.RequestNumber, req.LeaveType, req.StartDate, req.EndDate, req.TotalDays,
            req.Reason, req.Status, req.ReviewerComments, req.ReviewedBy, req.ReviewedAtUtc);
    }

    public async Task<IReadOnlyList<FacultySubstitutionDto>> GetSubstitutionsAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultySubstitutions.AsNoTracking().Where(s => s.TenantId == tenantId);
        if (facultyMemberId.HasValue)
            query = query.Where(s => s.OriginalFacultyId == facultyMemberId.Value || s.SubstituteFacultyId == facultyMemberId.Value);

        var rows = await query.OrderByDescending(s => s.SubstitutionDate).ThenBy(s => s.StartTime).ToListAsync(cancellationToken);
        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var secs = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return rows.Select(s => new FacultySubstitutionDto(
            s.Id,
            s.OriginalFacultyId,
            facMap.TryGetValue(s.OriginalFacultyId, out var orig) ? orig.FullName : "Faculty",
            s.SubstituteFacultyId,
            facMap.TryGetValue(s.SubstituteFacultyId, out var sub) ? sub.FullName : "Faculty",
            s.LeaveRequestId,
            s.SubjectId,
            s.SectionId,
            s.SectionId.HasValue ? secs.GetValueOrDefault(s.SectionId.Value) : null,
            s.SubjectName,
            s.SubstitutionDate,
            s.StartTime,
            s.EndTime,
            s.RoomLabel,
            s.Reason,
            s.Status,
            s.SubstituteNotes)).ToList();
    }

    public async Task<FacultySubstitutionDto> CreateSubstitutionAsync(
        CreateFacultySubstitutionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == request.OriginalFacultyId && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), request.OriginalFacultyId);
        if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == request.SubstituteFacultyId && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), request.SubstituteFacultyId);

        var sub = FacultySubstitution.Create(
            tenantId, request.OriginalFacultyId, request.SubstituteFacultyId, request.LeaveRequestId,
            request.SubjectId, request.SectionId, request.SubjectName, request.SubstitutionDate,
            request.StartTime, request.EndTime, request.RoomLabel, request.Reason);

        dbContext.FacultySubstitutions.Add(sub);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_SUBSTITUTION_ASSIGNED", nameof(FacultySubstitution), sub.Id.ToString(), new { request.OriginalFacultyId, request.SubstituteFacultyId, request.SubstitutionDate }, tenantId, cancellationToken: cancellationToken);

        return (await GetSubstitutionsAsync(tenantId, null, cancellationToken)).First(x => x.Id == sub.Id);
    }

    public async Task<FacultySubstitutionDto> RespondSubstitutionAsync(
        Guid substitutionId,
        RespondSubstitutionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sub = await dbContext.FacultySubstitutions
            .FirstOrDefaultAsync(s => s.Id == substitutionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultySubstitution), substitutionId);

        sub.Respond(request.Status, request.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await GetSubstitutionsAsync(tenantId, null, cancellationToken)).First(x => x.Id == sub.Id);
    }

    public async Task<IReadOnlyList<FacultyExamResponsibilityDto>> GetExamResponsibilitiesAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyExamResponsibilities.AsNoTracking().Where(e => e.TenantId == tenantId);
        if (facultyMemberId.HasValue)
            query = query.Where(e => e.FacultyMemberId == facultyMemberId.Value);

        var rows = await query.OrderBy(e => e.ExamDate).ThenBy(e => e.StartTime).ToListAsync(cancellationToken);
        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);

        return rows.Select(e => new FacultyExamResponsibilityDto(
            e.Id, e.FacultyMemberId, facMap.TryGetValue(e.FacultyMemberId, out var f) ? f.FullName : "Faculty",
            e.CourseId, e.SemesterId, e.SubjectId, e.ExamName, e.SubjectName, e.DutyRole,
            e.ExamDate, e.StartTime, e.EndTime, e.HallOrRoom, e.Notes, e.IsCompleted)).ToList();
    }

    public async Task<FacultyExamResponsibilityDto> CreateExamResponsibilityAsync(
        Guid facultyMemberId,
        CreateFacultyExamResponsibilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        var duty = FacultyExamResponsibility.Create(
            tenantId, facultyMemberId, request.CourseId, request.SemesterId, request.SubjectId,
            request.ExamName, request.SubjectName, request.DutyRole, request.ExamDate,
            request.StartTime, request.EndTime, request.HallOrRoom, request.Notes);

        dbContext.FacultyExamResponsibilities.Add(duty);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new FacultyExamResponsibilityDto(
            duty.Id, duty.FacultyMemberId, faculty.FullName, duty.CourseId, duty.SemesterId,
            duty.SubjectId, duty.ExamName, duty.SubjectName, duty.DutyRole, duty.ExamDate,
            duty.StartTime, duty.EndTime, duty.HallOrRoom, duty.Notes, duty.IsCompleted);
    }

    public async Task DeleteExamResponsibilityAsync(Guid examDutyId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var duty = await dbContext.FacultyExamResponsibilities
            .FirstOrDefaultAsync(e => e.Id == examDutyId && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyExamResponsibility), examDutyId);

        duty.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FacultyAnnouncementDto>> GetAnnouncementsAsync(
        Guid? collegeId,
        Guid? departmentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyAnnouncements.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (departmentId.HasValue)
            query = query.Where(a => a.DepartmentId == null || a.DepartmentId == departmentId.Value);

        var rows = await query.OrderByDescending(a => a.IsPinned).ThenByDescending(a => a.PublishedAtUtc).ToListAsync(cancellationToken);
        var departments = await dbContext.Departments.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);

        return rows.Select(a => new FacultyAnnouncementDto(
            a.Id, a.DepartmentId, a.DepartmentId.HasValue ? departments.GetValueOrDefault(a.DepartmentId.Value) : null,
            a.TargetFacultyMemberId, a.TargetFacultyMemberId.HasValue && facMap.TryGetValue(a.TargetFacultyMemberId.Value, out var tf) ? tf.FullName : null,
            a.Title, a.MessageBody, a.Category, a.Priority, a.PublishedBy, a.PublishedAtUtc, a.IsPinned, a.IsRead)).ToList();
    }

    public async Task<FacultyAnnouncementDto> CreateAnnouncementAsync(
        CreateFacultyAnnouncementRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var ann = FacultyAnnouncement.Create(
            tenantId, request.DepartmentId, request.TargetFacultyMemberId,
            request.Title, request.MessageBody, request.Category, request.Priority,
            currentUserService.Email ?? "Dean Office", request.IsPinned, dateTimeProvider.UtcNow);

        dbContext.FacultyAnnouncements.Add(ann);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await GetAnnouncementsAsync(tenantId, null, cancellationToken)).First(a => a.Id == ann.Id);
    }

    public async Task DeleteAnnouncementAsync(Guid announcementId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var ann = await dbContext.FacultyAnnouncements
            .FirstOrDefaultAsync(a => a.Id == announcementId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyAnnouncement), announcementId);

        ann.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FacultyPerformanceRecordDto>> GetPerformanceRecordsAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyPerformanceRecords.AsNoTracking().Where(p => p.TenantId == tenantId);
        if (facultyMemberId.HasValue)
            query = query.Where(p => p.FacultyMemberId == facultyMemberId.Value);

        var rows = await query.OrderByDescending(p => p.RecordedDate).ToListAsync(cancellationToken);
        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);

        return rows.Select(p => new FacultyPerformanceRecordDto(
            p.Id, p.FacultyMemberId, facMap.TryGetValue(p.FacultyMemberId, out var f) ? f.FullName : "Faculty",
            p.AcademicYearId, p.AcademicYearId.HasValue ? years.GetValueOrDefault(p.AcademicYearId.Value) : null,
            p.RecordType, p.ReviewPeriodLabel, p.Title, p.Summary, p.Score, p.MaxScore,
            p.RatingLabel, p.Status, p.ReviewedBy, p.RecordedDate)).ToList();
    }

    public async Task<FacultyPerformanceRecordDto> CreatePerformanceRecordAsync(
        Guid facultyMemberId,
        CreateFacultyPerformanceRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        var rec = FacultyPerformanceRecord.Create(
            tenantId, facultyMemberId, request.AcademicYearId, request.RecordType,
            request.ReviewPeriodLabel, request.Title, request.Summary, request.Score,
            request.MaxScore, request.RatingLabel, request.Status,
            currentUserService.Email ?? "HOD", request.RecordedDate);

        dbContext.FacultyPerformanceRecords.Add(rec);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_PERFORMANCE_RECORDED", nameof(FacultyPerformanceRecord), rec.Id.ToString(), new { facultyMemberId, request.RecordType }, tenantId, cancellationToken: cancellationToken);

        return (await GetPerformanceRecordsAsync(tenantId, facultyMemberId, cancellationToken)).First(r => r.Id == rec.Id);
    }

    private async Task<List<FacultySubjectAllocationDto>> MapSubjectAllocationsAsync(
        IReadOnlyList<FacultySubjectAllocation> rows,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => new { s.Code, s.Name }, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return rows.Select(a =>
        {
            var subjFound = subjects.TryGetValue(a.SubjectId, out var subj);
            return new FacultySubjectAllocationDto(
                a.Id, a.FacultyMemberId, facMap.TryGetValue(a.FacultyMemberId, out var fac) ? fac.FullName : "Faculty",
                a.AcademicYearId, years.GetValueOrDefault(a.AcademicYearId, string.Empty),
                a.SemesterId, a.SemesterId.HasValue ? sems.GetValueOrDefault(a.SemesterId.Value) : null,
                a.CourseId, courses.GetValueOrDefault(a.CourseId, "Course"),
                a.BranchId, a.BranchId.HasValue ? branches.GetValueOrDefault(a.BranchId.Value) : null,
                a.SubjectId, subjFound ? subj!.Code : "SUB", subjFound ? subj!.Name : "Subject",
                a.SectionId, a.SectionId.HasValue ? sections.GetValueOrDefault(a.SectionId.Value) : null,
                a.WeeklyHours, a.IsPrimaryInstructor, a.IsActive);
        }).ToList();
    }

    private async Task<List<FacultyTimetableSlotDto>> MapTimetableSlotsAsync(
        IReadOnlyList<FacultyTimetableSlot> rows,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var facMap = await GetFacultyMapAsync(tenantId, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var semesters = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return rows.Select(t => new FacultyTimetableSlotDto(
            t.Id, t.FacultyMemberId, facMap.TryGetValue(t.FacultyMemberId, out var fac) ? fac.FullName : "Faculty",
            t.CourseId, courses.GetValueOrDefault(t.CourseId, "Course"),
            t.BranchId, t.BranchId.HasValue ? branches.GetValueOrDefault(t.BranchId.Value) : null,
            t.SectionId, t.SectionId.HasValue ? sections.GetValueOrDefault(t.SectionId.Value) : null,
            t.SemesterId, t.SemesterId.HasValue ? semesters.GetValueOrDefault(t.SemesterId.Value) : null,
            t.SubjectId, t.SubjectName, t.RoomLabel, t.DayOfWeek, t.StartTime, t.EndTime,
            t.DurationHours, t.SessionType)).ToList();
    }

    private async Task<Dictionary<Guid, (string EmployeeCode, string FullName)>> GetFacultyMapAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.TenantId == tenantId)
            .Select(f => new { f.Id, f.EmployeeCode, f.FirstName, f.LastName })
            .ToListAsync(cancellationToken);

        return list.ToDictionary(x => x.Id, x => (x.EmployeeCode, $"{x.FirstName} {x.LastName}".Trim()));
    }
}
