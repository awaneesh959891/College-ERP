using System.Globalization;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Exams.Abstractions;
using CollegeERP.Application.Exams.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Exams.Services;

internal sealed class ExamSetupService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ITenantExecutionScope tenantExecutionScope,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IExamSetupService
{
    public async Task<IReadOnlyList<GradingSystemDto>> GetGradingSystemsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var systems = await dbContext.GradingSystems.AsNoTracking()
            .Where(g => g.TenantId == tenantId)
            .OrderByDescending(g => g.IsDefault)
            .ThenBy(g => g.Name)
            .ToListAsync(cancellationToken);

        var bands = await dbContext.GradingBands.AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync(cancellationToken);

        return systems.Select(s => new GradingSystemDto(
            s.Id, s.Code, s.Name, s.ScaleMaxPoints, s.PassingPercentage, s.PassingGradePoints,
            s.IsDefault, s.IsActive, s.Description,
            bands.Where(b => b.GradingSystemId == s.Id)
                .Select(b => new GradingBandDto(b.Id, b.LetterGrade, b.MinPercentage, b.MaxPercentage, b.GradePoints, b.IsPassingGrade, b.PerformanceLabel, b.DisplayOrder))
                .ToList())).ToList();
    }

    public async Task<GradingSystemDto> UpsertGradingSystemAsync(
        UpsertGradingSystemRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (request.IsDefault)
        {
            var prev = await dbContext.GradingSystems.Where(g => g.TenantId == tenantId && g.IsDefault && (!request.Id.HasValue || g.Id != request.Id.Value)).ToListAsync(cancellationToken);
            foreach (var p in prev) p.Update(p.Name, p.ScaleMaxPoints, p.PassingPercentage, p.PassingGradePoints, false, p.Description, p.IsActive);
        }

        GradingSystem entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.GradingSystems.FirstOrDefaultAsync(g => g.Id == request.Id.Value && g.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(GradingSystem), request.Id.Value);
            entity.Update(request.Name, request.ScaleMaxPoints, request.PassingPercentage, request.PassingGradePoints, request.IsDefault, request.Description, request.IsActive);

            var oldBands = await dbContext.GradingBands.Where(b => b.TenantId == tenantId && b.GradingSystemId == entity.Id).ToListAsync(cancellationToken);
            foreach (var ob in oldBands) ob.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        }
        else
        {
            if (await dbContext.GradingSystems.AnyAsync(g => g.TenantId == tenantId && g.Code == code, cancellationToken))
                throw new ConflictException($"Grading system code '{code}' already exists.");

            entity = GradingSystem.Create(tenantId, code, request.Name, request.ScaleMaxPoints, request.PassingPercentage, request.PassingGradePoints, request.IsDefault, request.Description, request.IsActive);
            dbContext.GradingSystems.Add(entity);
        }

        var createdBands = new List<GradingBand>();
        foreach (var b in request.Bands)
        {
            var band = GradingBand.Create(tenantId, entity.Id, b.LetterGrade, b.MinPercentage, b.MaxPercentage, b.GradePoints, b.IsPassingGrade, b.PerformanceLabel, b.DisplayOrder);
            dbContext.GradingBands.Add(band);
            createdBands.Add(band);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new GradingSystemDto(
            entity.Id, entity.Code, entity.Name, entity.ScaleMaxPoints, entity.PassingPercentage, entity.PassingGradePoints,
            entity.IsDefault, entity.IsActive, entity.Description,
            createdBands.OrderBy(b => b.DisplayOrder)
                .Select(b => new GradingBandDto(b.Id, b.LetterGrade, b.MinPercentage, b.MaxPercentage, b.GradePoints, b.IsPassingGrade, b.PerformanceLabel, b.DisplayOrder))
                .ToList());
    }

    public async Task<IReadOnlyList<ExamTypeConfigDto>> GetExamTypesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await dbContext.ExamTypeConfigs.AsNoTracking()
            .Where(t => t.TenantId == tenantId)
            .OrderBy(t => t.Category)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(t => new ExamTypeConfigDto(
            t.Id, t.Code, t.Name, t.Category, t.DefaultWeightagePercentage,
            t.DefaultInternalMaxMarks, t.DefaultExternalMaxMarks, t.DefaultPracticalMaxMarks,
            t.PassingPercentage, t.RequiresHallTicket, t.AllowsRevaluation, t.IsActive)).ToList();
    }

    public async Task<ExamTypeConfigDto> CreateExamTypeAsync(
        UpsertExamTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.ExamTypeConfigs.AnyAsync(t => t.TenantId == tenantId && t.Code == code, cancellationToken))
            throw new ConflictException($"Exam type code '{code}' already exists.");

        var entity = ExamTypeConfig.Create(
            tenantId, code, request.Name, request.Category, request.DefaultWeightagePercentage,
            request.DefaultInternalMaxMarks, request.DefaultExternalMaxMarks, request.DefaultPracticalMaxMarks,
            request.PassingPercentage, request.RequiresHallTicket, request.AllowsRevaluation, request.IsActive);

        dbContext.ExamTypeConfigs.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ExamTypeConfigDto(
            entity.Id, entity.Code, entity.Name, entity.Category, entity.DefaultWeightagePercentage,
            entity.DefaultInternalMaxMarks, entity.DefaultExternalMaxMarks, entity.DefaultPracticalMaxMarks,
            entity.PassingPercentage, entity.RequiresHallTicket, entity.AllowsRevaluation, entity.IsActive);
    }

    public async Task<PagedResponse<ExamCycleListItemDto>> GetExamCyclesAsync(
        ExamCycleFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.ExamCycles.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (request.AcademicYearId.HasValue) query = query.Where(c => c.AcademicYearId == request.AcademicYearId.Value);
        if (request.SemesterId.HasValue) query = query.Where(c => c.SemesterId == request.SemesterId.Value);
        if (request.CourseId.HasValue) query = query.Where(c => c.CourseId == request.CourseId.Value);
        if (request.Status.HasValue) query = query.Where(c => c.Status == request.Status.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLowerInvariant();
            query = query.Where(c => c.Name.ToLower().Contains(term) || c.Code.ToLower().Contains(term));
        }

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(c => c.CreatedAtUtc).Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        var items = await MapCyclesAsync(tenantId, rows, cancellationToken);
        return new PagedResponse<ExamCycleListItemDto>(items, total, page, size);
    }

    public async Task<ExamCycleDetailDto> GetExamCycleDetailAsync(
        Guid examCycleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await BuildCycleDetailAsync(tenantId, examCycleId, cancellationToken);
    }

    public async Task<ExamCycleDetailDto> CreateExamCycleAsync(
        CreateExamCycleRequest request,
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
        if (!await dbContext.ExamTypeConfigs.AnyAsync(t => t.Id == request.ExamTypeConfigId && t.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(ExamTypeConfig), request.ExamTypeConfigId);
        if (!await dbContext.GradingSystems.AnyAsync(g => g.Id == request.GradingSystemId && g.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(GradingSystem), request.GradingSystemId);

        var count = await dbContext.ExamCycles.IgnoreQueryFilters().CountAsync(c => c.TenantId == tenantId, cancellationToken);
        var code = string.IsNullOrWhiteSpace(request.Code) ? $"EXM-{dateTimeProvider.UtcNow.Year}-{count + 1:0000}" : request.Code.Trim().ToUpperInvariant();
        if (await dbContext.ExamCycles.AnyAsync(c => c.TenantId == tenantId && c.Code == code, cancellationToken))
            throw new ConflictException($"Exam cycle code '{code}' already exists.");

        var cycle = ExamCycle.Create(
            tenantId, code, request.Name, request.AcademicYearId, request.SemesterId, request.CourseId, request.BranchId,
            request.ExamTypeConfigId, request.GradingSystemId, request.StartDate, request.EndDate,
            request.MinimumAttendanceForHallTicket, request.RevaluationDeadline, request.Notes);

        dbContext.ExamCycles.Add(cycle);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("EXAM_CYCLE_CREATED", nameof(ExamCycle), cycle.Id.ToString(), new { cycle.Code, cycle.Name }, tenantId, cancellationToken: cancellationToken);

        return await BuildCycleDetailAsync(tenantId, cycle.Id, cancellationToken);
    }

    public async Task<ExamScheduleSlotDto> CreateScheduleSlotAsync(
        Guid examCycleId,
        CreateExamSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.ExamCycles.FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);
        var subject = await dbContext.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.SubjectId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), request.SubjectId);

        if (request.QuestionPaperId.HasValue && !await dbContext.QuestionPapers.AnyAsync(q => q.Id == request.QuestionPaperId.Value && q.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(QuestionPaper), request.QuestionPaperId.Value);

        var slot = ExamScheduleSlot.Create(
            tenantId, cycle.Id, subject.Id, subject.Code, subject.Name, request.IsPracticalExam,
            request.ExamDate, request.StartTime, request.EndTime,
            request.InternalMaxMarks, request.ExternalMaxMarks, request.PracticalMaxMarks,
            request.PassingMarks, request.QuestionPaperId, request.Instructions);

        dbContext.ExamScheduleSlots.Add(slot);

        if (request.SyncToStudentPortal)
        {
            var examType = await dbContext.ExamTypeConfigs.AsNoTracking()
                .Where(t => t.Id == cycle.ExamTypeConfigId && t.TenantId == tenantId)
                .Select(t => t.Category.ToString())
                .FirstOrDefaultAsync(cancellationToken) ?? "Examination";

            dbContext.StudentExamSchedules.Add(StudentExamSchedule.Create(
                tenantId, cycle.CourseId, cycle.SemesterId, subject.Id, cycle.Name, subject.Name,
                examType, slot.ExamDate, slot.StartTime, slot.EndTime, "See Hall Ticket", null, slot.TotalMaxMarks));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var qpCode = slot.QuestionPaperId.HasValue
            ? await dbContext.QuestionPapers.AsNoTracking().Where(q => q.Id == slot.QuestionPaperId.Value && q.TenantId == tenantId).Select(q => q.PaperCode).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new ExamScheduleSlotDto(
            slot.Id, slot.ExamCycleId, slot.SubjectId, slot.SubjectCode, slot.SubjectName, slot.IsPracticalExam,
            slot.ExamDate, slot.StartTime, slot.EndTime, slot.InternalMaxMarks, slot.ExternalMaxMarks,
            slot.PracticalMaxMarks, slot.TotalMaxMarks, slot.PassingMarks, slot.QuestionPaperId, qpCode, slot.Instructions);
    }

    public async Task<ExamHallAllocationDto> AllocateHallAndInvigilatorsAsync(
        Guid examCycleId,
        AllocateExamHallRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.ExamCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);
        var slot = await dbContext.ExamScheduleSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.ExamScheduleSlotId && s.ExamCycleId == cycle.Id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamScheduleSlot), request.ExamScheduleSlotId);
        var classroom = await dbContext.Classrooms.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ClassroomId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Classroom), request.ClassroomId);

        // Check room & invigilator conflicts across same exam date in memory for SQLite & SQL Server compatibility
        var sameDaySlots = await dbContext.ExamScheduleSlots.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.ExamDate == slot.ExamDate)
            .ToListAsync(cancellationToken);
        var overlappingSlotIds = sameDaySlots
            .Where(s => s.StartTime < slot.EndTime && slot.StartTime < s.EndTime)
            .Select(s => s.Id)
            .ToArray();

        var existingAllocs = overlappingSlotIds.Length == 0
            ? []
            : await dbContext.ExamHallAllocations.AsNoTracking()
                .Where(a => a.TenantId == tenantId && overlappingSlotIds.Contains(a.ExamScheduleSlotId))
                .ToListAsync(cancellationToken);

        if (existingAllocs.Any(a => a.ClassroomId == classroom.Id))
        {
            throw new ConflictException($"Hall '{classroom.RoomNumber} · {classroom.Name}' is already allocated to an overlapping exam on {slot.ExamDate:yyyy-MM-dd}.");
        }

        if (request.ChiefInvigilatorFacultyId.HasValue && request.AssistantInvigilatorFacultyId == request.ChiefInvigilatorFacultyId)
        {
            throw new ConflictException("Chief invigilator and assistant invigilator must be two different faculty members.");
        }

        foreach (var invId in new[] { request.ChiefInvigilatorFacultyId, request.AssistantInvigilatorFacultyId }.Where(x => x.HasValue).Select(x => x!.Value))
        {
            if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == invId && f.TenantId == tenantId, cancellationToken))
                throw new NotFoundException(nameof(FacultyMember), invId);

            if (existingAllocs.Any(a => a.ChiefInvigilatorFacultyId == invId || a.AssistantInvigilatorFacultyId == invId))
            {
                throw new ConflictException("Selected invigilator is already assigned to an overlapping examination duty on this date/time.");
            }
        }

        var roomLabel = $"{classroom.RoomNumber} · {classroom.Name}";
        var alloc = ExamHallAllocation.Create(
            tenantId, cycle.Id, slot.Id, classroom.Id, roomLabel,
            request.AllocatedCapacity ?? classroom.SeatingCapacity,
            request.ChiefInvigilatorFacultyId, request.AssistantInvigilatorFacultyId, request.Notes);

        dbContext.ExamHallAllocations.Add(alloc);

        if (request.ChiefInvigilatorFacultyId.HasValue)
        {
            dbContext.FacultyExamResponsibilities.Add(FacultyExamResponsibility.Create(
                tenantId, request.ChiefInvigilatorFacultyId.Value, cycle.CourseId, cycle.SemesterId,
                slot.SubjectId, cycle.Name, slot.SubjectName, ExamDutyRole.ChiefSuperintendent,
                slot.ExamDate, slot.StartTime, slot.EndTime, roomLabel, "Chief Invigilator"));
        }

        if (request.AssistantInvigilatorFacultyId.HasValue)
        {
            dbContext.FacultyExamResponsibilities.Add(FacultyExamResponsibility.Create(
                tenantId, request.AssistantInvigilatorFacultyId.Value, cycle.CourseId, cycle.SemesterId,
                slot.SubjectId, cycle.Name, slot.SubjectName, ExamDutyRole.Invigilator,
                slot.ExamDate, slot.StartTime, slot.EndTime, roomLabel, "Invigilator"));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("EXAM_HALL_ALLOCATED", nameof(ExamHallAllocation), alloc.Id.ToString(), new { slot.SubjectName, roomLabel }, tenantId, cancellationToken: cancellationToken);

        var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToDictionaryAsync(f => f.Id, f => f.FullName, cancellationToken);
        return new ExamHallAllocationDto(
            alloc.Id, alloc.ExamCycleId, alloc.ExamScheduleSlotId, slot.SubjectName, slot.ExamDate, slot.StartTime, slot.EndTime,
            alloc.ClassroomId, alloc.RoomLabel, alloc.AllocatedCapacity, 0,
            alloc.ChiefInvigilatorFacultyId, alloc.ChiefInvigilatorFacultyId.HasValue ? faculty.GetValueOrDefault(alloc.ChiefInvigilatorFacultyId.Value) : null,
            alloc.AssistantInvigilatorFacultyId, alloc.AssistantInvigilatorFacultyId.HasValue ? faculty.GetValueOrDefault(alloc.AssistantInvigilatorFacultyId.Value) : null,
            alloc.Notes);
    }

    public async Task<IReadOnlyList<ExamSeatAssignmentDto>> AutoGenerateSeatingAsync(
        Guid examCycleId,
        AutoGenerateSeatingRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.ExamCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);
        var slot = await dbContext.ExamScheduleSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.ExamScheduleSlotId && s.ExamCycleId == cycle.Id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamScheduleSlot), request.ExamScheduleSlotId);

        var halls = await dbContext.ExamHallAllocations.AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.ExamScheduleSlotId == slot.Id)
            .OrderBy(h => h.RoomLabel)
            .ToListAsync(cancellationToken);

        if (halls.Count == 0)
        {
            throw AttendanceHelper.RuleViolation("Allocate at least one exam hall to this slot before generating seating arrangements.");
        }

        var regStudentIds = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SubjectId == slot.SubjectId && r.SemesterId == cycle.SemesterId && r.Status != RegistrationStatus.Dropped)
            .Select(r => r.StudentId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var students = regStudentIds.Count > 0
            ? await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && regStudentIds.Contains(s.Id) && s.Status == StudentStatus.Active).OrderBy(s => s.StudentIdNumber).ToListAsync(cancellationToken)
            : await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && s.CourseId == cycle.CourseId && s.Status == StudentStatus.Active).OrderBy(s => s.StudentIdNumber).ToListAsync(cancellationToken);

        if (students.Count == 0)
        {
            throw AttendanceHelper.RuleViolation("No eligible active students found for this exam slot.");
        }

        var existingSeats = await dbContext.ExamSeatAssignments
            .Where(s => s.TenantId == tenantId && s.ExamScheduleSlotId == slot.Id)
            .ToListAsync(cancellationToken);
        var alreadySeated = existingSeats.Select(s => s.StudentId).ToHashSet();

        var totalCap = halls.Sum(h => h.AllocatedCapacity);
        if (students.Count > totalCap)
        {
            throw AttendanceHelper.RuleViolation($"Total hall capacity ({totalCap}) is smaller than students count ({students.Count}). Allocate an additional hall.");
        }

        var seatsPerRow = Math.Max(1, request.SeatsPerRow);
        var hallIdx = 0;
        var currentHallUsed = existingSeats.Count(s => s.HallAllocationId == halls[0].Id);
        var newSeats = new List<ExamSeatAssignment>();

        foreach (var student in students)
        {
            if (alreadySeated.Contains(student.Id)) continue;

            while (hallIdx < halls.Count && currentHallUsed >= halls[hallIdx].AllocatedCapacity)
            {
                hallIdx++;
                currentHallUsed = hallIdx < halls.Count ? existingSeats.Count(s => s.HallAllocationId == halls[hallIdx].Id) : 0;
            }

            if (hallIdx >= halls.Count) break;

            var hall = halls[hallIdx];
            currentHallUsed++;
            var row = (currentHallUsed - 1) / seatsPerRow + 1;
            var col = (currentHallUsed - 1) % seatsPerRow + 1;
            var roomCode = hall.RoomLabel.Split('·')[0].Trim();
            var seatNo = $"{roomCode}-R{row}C{col}";

            var seat = ExamSeatAssignment.Create(tenantId, cycle.Id, slot.Id, hall.Id, student.Id, seatNo, row, col);
            dbContext.ExamSeatAssignments.Add(seat);
            newSeats.Add(seat);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var allSeats = existingSeats.Concat(newSeats).OrderBy(s => s.SeatNumber).ToList();
        var hallLookup = halls.ToDictionary(h => h.Id, h => h.RoomLabel);
        var stuLookup = students.ToDictionary(s => s.Id, s => s);

        return allSeats.Select(s =>
        {
            stuLookup.TryGetValue(s.StudentId, out var st);
            return new ExamSeatAssignmentDto(
                s.Id, s.ExamScheduleSlotId, slot.SubjectName, s.HallAllocationId,
                hallLookup.GetValueOrDefault(s.HallAllocationId, "Hall"),
                s.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student", st?.RollNumber,
                s.SeatNumber, s.RowNumber, s.ColumnNumber);
        }).ToList();
    }

    public async Task<IReadOnlyList<ExamHallTicketDto>> GenerateHallTicketsAsync(
        Guid examCycleId,
        GenerateHallTicketsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.ExamCycles.FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);

        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.CourseId == cycle.CourseId && s.Status == StudentStatus.Active &&
                        (!cycle.BranchId.HasValue || s.BranchId == cycle.BranchId.Value))
            .OrderBy(s => s.StudentIdNumber)
            .ToListAsync(cancellationToken);

        var existingTickets = await dbContext.ExamHallTickets
            .Where(t => t.TenantId == tenantId && t.ExamCycleId == cycle.Id)
            .ToListAsync(cancellationToken);
        var existingStudentIds = existingTickets.Select(t => t.StudentId).ToHashSet();

        var now = dateTimeProvider.UtcNow;
        var issuer = currentUserService.Email ?? "Controller of Examinations";
        var seq = existingTickets.Count;

        foreach (var st in students)
        {
            if (existingStudentIds.Contains(st.Id)) continue;
            seq++;
            var eligible = !request.EnforceAttendanceThreshold || st.AttendancePercentage >= cycle.MinimumAttendanceForHallTicket;
            var reason = eligible ? null : $"Attendance {st.AttendancePercentage:F1}% is below required {cycle.MinimumAttendanceForHallTicket:F1}%.";
            var ticketNo = $"HT-{cycle.Code}-{seq:0000}";
            var hash = AttendanceHelper.ComputeSha256($"{tenantId}|{cycle.Id}|{st.Id}|{ticketNo}");

            dbContext.ExamHallTickets.Add(ExamHallTicket.Create(
                tenantId, cycle.Id, st.Id, ticketNo, st.AttendancePercentage, eligible, reason, hash, issuer, now));
        }

        if (cycle.Status is ExamCycleStatus.Draft or ExamCycleStatus.Scheduled)
        {
            cycle.SetStatus(ExamCycleStatus.InProgress);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("EXAM_HALL_TICKETS_GENERATED", nameof(ExamCycle), cycle.Id.ToString(), new { cycle.Code }, tenantId, cancellationToken: cancellationToken);

        return await MapHallTicketsAsync(tenantId, cycle, null, cancellationToken);
    }

    public async Task<ExamHallTicketDto> RevokeHallTicketAsync(
        Guid examCycleId,
        Guid ticketId,
        RevokeHallTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.ExamCycles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);

        var ticket = await dbContext.ExamHallTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId && t.ExamCycleId == examCycleId && t.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamHallTicket), ticketId);

        ticket.Revoke(request.Reason ?? "Revoked by Examination Controller.");
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "EXAM_HALL_TICKET_REVOKED",
            nameof(ExamHallTicket),
            ticket.Id.ToString(),
            new { ticket.TicketNumber, request.Reason },
            tenantId,
            cancellationToken: cancellationToken);

        return (await MapHallTicketsAsync(tenantId, cycle, ticket.StudentId, cancellationToken)).First();
    }

    public async Task<ExamHallTicketDto> ReissueHallTicketAsync(
        Guid examCycleId,
        Guid ticketId,
        ReissueHallTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.ExamCycles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);

        var ticket = await dbContext.ExamHallTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId && t.ExamCycleId == examCycleId && t.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamHallTicket), ticketId);

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == ticket.StudentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), ticket.StudentId);

        var now = dateTimeProvider.UtcNow;
        var issuer = currentUserService.Email ?? "Controller of Examinations";
        var eligible = !request.EnforceAttendanceThreshold || student.AttendancePercentage >= cycle.MinimumAttendanceForHallTicket;
        var reason = eligible ? null : $"Attendance {student.AttendancePercentage:F1}% is below required {cycle.MinimumAttendanceForHallTicket:F1}%.";
        var hash = AttendanceHelper.ComputeSha256($"{tenantId}|{cycle.Id}|{student.Id}|{ticket.TicketNumber}|{now.ToUnixTimeSeconds()}");

        ticket.Reissue(student.AttendancePercentage, eligible, reason, hash, issuer, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "EXAM_HALL_TICKET_REISSUED",
            nameof(ExamHallTicket),
            ticket.Id.ToString(),
            new { ticket.TicketNumber, request.Reason, eligible },
            tenantId,
            cancellationToken: cancellationToken);

        return (await MapHallTicketsAsync(tenantId, cycle, ticket.StudentId, cancellationToken)).First();
    }

    public async Task<IReadOnlyList<ExamHallTicketDto>> GetMyHallTicketsAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        Guid? targetStudentId = studentId;
        if (!targetStudentId.HasValue && Guid.TryParse(currentUserService.UserId, out var uid))
        {
            targetStudentId = await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.UserId == uid)
                .Select(s => (Guid?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (!targetStudentId.HasValue && !string.IsNullOrWhiteSpace(currentUserService.Email))
        {
            var normalizedEmail = currentUserService.Email.Trim().ToLowerInvariant();
            targetStudentId = await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Email == normalizedEmail)
                .Select(s => (Guid?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (!targetStudentId.HasValue)
        {
            return [];
        }

        var tickets = await dbContext.ExamHallTickets.AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.StudentId == targetStudentId.Value)
            .OrderByDescending(t => t.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        if (tickets.Count == 0) return [];

        var results = new List<ExamHallTicketDto>();
        foreach (var grp in tickets.GroupBy(t => t.ExamCycleId))
        {
            var cycle = await dbContext.ExamCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == grp.Key && c.TenantId == tenantId, cancellationToken);
            if (cycle is not null)
            {
                results.AddRange(await MapHallTicketsAsync(tenantId, cycle, targetStudentId.Value, cancellationToken));
            }
        }
        return results;
    }

    public async Task<PublicHallTicketVerificationDto> VerifyHallTicketPublicAsync(
        string ticketNumber,
        CancellationToken cancellationToken = default)
    {
        var normalizedTicket = (ticketNumber ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedTicket))
        {
            return new PublicHallTicketVerificationDto(
                Found: false,
                IsValid: false,
                StatusLabel: "NOT FOUND",
                VerificationMessage: "Hall ticket number is required for verification.",
                TicketNumber: normalizedTicket,
                VerificationReference: null,
                StudentName: null,
                StudentIdNumber: null,
                RollNumber: null,
                CourseName: null,
                SemesterName: null,
                ExamCycleName: null,
                ExamSessionLabel: null,
                InstitutionName: null,
                IsEligible: false,
                IsRevoked: false,
                DocumentVersion: 0,
                IssuedAtUtc: null,
                ScheduledPapersCount: 0);
        }

        using var _ = tenantExecutionScope.BeginPlatformScope();

        var ticket = await dbContext.ExamHallTickets.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(t => !t.IsDeleted && t.TicketNumber == normalizedTicket, cancellationToken);

        if (ticket is null)
        {
            return new PublicHallTicketVerificationDto(
                Found: false,
                IsValid: false,
                StatusLabel: "NOT FOUND",
                VerificationMessage: $"No examination hall ticket matching '{normalizedTicket}' was found in institutional records.",
                TicketNumber: normalizedTicket,
                VerificationReference: null,
                StudentName: null,
                StudentIdNumber: null,
                RollNumber: null,
                CourseName: null,
                SemesterName: null,
                ExamCycleName: null,
                ExamSessionLabel: null,
                InstitutionName: null,
                IsEligible: false,
                IsRevoked: false,
                DocumentVersion: 0,
                IssuedAtUtc: null,
                ScheduledPapersCount: 0);
        }

        var cycle = await dbContext.ExamCycles.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == ticket.ExamCycleId && c.TenantId == ticket.TenantId, cancellationToken);
        var student = await dbContext.Students.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(s => !s.IsDeleted && s.Id == ticket.StudentId && s.TenantId == ticket.TenantId, cancellationToken);
        var courseName = cycle is null
            ? null
            : await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
                .Where(c => !c.IsDeleted && c.Id == cycle.CourseId && c.TenantId == ticket.TenantId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);
        var semesterName = cycle is null
            ? null
            : await dbContext.Semesters.IgnoreQueryFilters().AsNoTracking()
                .Where(s => !s.IsDeleted && s.Id == cycle.SemesterId && s.TenantId == ticket.TenantId)
                .Select(s => s.Name)
                .FirstOrDefaultAsync(cancellationToken);
        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && (c.TenantId == ticket.TenantId || c.Id == ticket.TenantId))
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var reissueCount = await dbContext.AuditLogs.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(l => l.TenantId == ticket.TenantId && l.Action == "EXAM_HALL_TICKET_REISSUED" && l.EntityId == ticket.Id.ToString(), cancellationToken);
        var scheduledCount = cycle is null
            ? 0
            : await dbContext.ExamScheduleSlots.IgnoreQueryFilters().AsNoTracking()
                .CountAsync(s => !s.IsDeleted && s.TenantId == ticket.TenantId && s.ExamCycleId == cycle.Id, cancellationToken);

        var verRef = FormatVerificationRef(ticket.VerificationHash);
        var sessionLabel = cycle is null ? string.Empty : cycle.StartDate.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        var isValid = !ticket.IsRevoked && ticket.IsEligible;
        var statusLabel = ticket.IsRevoked
            ? "REVOKED"
            : ticket.IsEligible
                ? "VERIFIED & ELIGIBLE"
                : "WITHHELD";
        var message = ticket.IsRevoked
            ? $"This hall ticket ({ticket.TicketNumber}) has been revoked and is no longer valid for examination entry."
            : ticket.IsEligible
                ? $"Authentic examination hall ticket issued by {collegeName ?? "the institution"} (Verification Ref: {verRef})."
                : $"Hall ticket is currently withheld: {ticket.IneligibilityReason ?? "Eligibility criteria not met."}";

        return new PublicHallTicketVerificationDto(
            Found: true,
            IsValid: isValid,
            StatusLabel: statusLabel,
            VerificationMessage: message,
            TicketNumber: ticket.TicketNumber,
            VerificationReference: verRef,
            StudentName: student?.FullName,
            StudentIdNumber: student?.StudentIdNumber,
            RollNumber: student?.RollNumber,
            CourseName: courseName,
            SemesterName: semesterName,
            ExamCycleName: cycle?.Name,
            ExamSessionLabel: sessionLabel,
            InstitutionName: collegeName,
            IsEligible: ticket.IsEligible,
            IsRevoked: ticket.IsRevoked,
            DocumentVersion: 1 + reissueCount,
            IssuedAtUtc: ticket.IssuedAtUtc,
            ScheduledPapersCount: scheduledCount);
    }

    public async Task<IReadOnlyList<QuestionBankItemDto>> GetQuestionBankAsync(
        Guid? collegeId,
        Guid? subjectId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.QuestionBankItems.AsNoTracking().Where(q => q.TenantId == tenantId);
        if (subjectId.HasValue) query = query.Where(q => q.SubjectId == subjectId.Value);

        var items = await query.OrderByDescending(q => q.CreatedAtUtc).ToListAsync(cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToDictionaryAsync(f => f.Id, f => f.FullName, cancellationToken);

        return items.Select(q =>
        {
            subjects.TryGetValue(q.SubjectId, out var subj);
            return new QuestionBankItemDto(
                q.Id, q.SubjectId, subj?.Code ?? "SUB", subj?.Name ?? "Subject",
                q.UnitOrTopic, q.QuestionText, q.QuestionType, q.Difficulty, q.Marks,
                q.BloomsLevel, q.ModelAnswer, q.AuthoredByFacultyId,
                q.AuthoredByFacultyId.HasValue ? faculty.GetValueOrDefault(q.AuthoredByFacultyId.Value) : null,
                q.IsActive);
        }).ToList();
    }

    public async Task<QuestionBankItemDto> CreateQuestionBankItemAsync(
        CreateQuestionBankItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var subject = await dbContext.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.SubjectId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), request.SubjectId);

        var entity = QuestionBankItem.Create(
            tenantId, subject.Id, request.UnitOrTopic, request.QuestionText, request.QuestionType,
            request.Difficulty, request.Marks, request.BloomsLevel, request.ModelAnswer, request.AuthoredByFacultyId);

        dbContext.QuestionBankItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new QuestionBankItemDto(
            entity.Id, entity.SubjectId, subject.Code, subject.Name, entity.UnitOrTopic, entity.QuestionText,
            entity.QuestionType, entity.Difficulty, entity.Marks, entity.BloomsLevel, entity.ModelAnswer,
            entity.AuthoredByFacultyId, null, entity.IsActive);
    }

    public async Task<IReadOnlyList<QuestionPaperDto>> GetQuestionPapersAsync(
        Guid? collegeId,
        Guid? subjectId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.QuestionPapers.AsNoTracking().Where(p => p.TenantId == tenantId);
        if (subjectId.HasValue) query = query.Where(p => p.SubjectId == subjectId.Value);

        var papers = await query.OrderByDescending(p => p.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapQuestionPapersAsync(tenantId, papers, cancellationToken);
    }

    public async Task<QuestionPaperDto> CreateQuestionPaperAsync(
        CreateQuestionPaperRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.Subjects.AnyAsync(s => s.Id == request.SubjectId && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Subject), request.SubjectId);

        var paper = QuestionPaper.Create(
            tenantId, request.ExamCycleId, request.SubjectId, request.PaperCode, request.Title,
            request.SetLabel, request.TotalMarks, request.DurationMinutes, request.Instructions);

        dbContext.QuestionPapers.Add(paper);

        var order = 0;
        foreach (var item in request.Items)
        {
            order++;
            dbContext.QuestionPaperQuestions.Add(QuestionPaperQuestion.Create(
                tenantId, paper.Id, item.QuestionBankItemId, order, item.SectionLabel, item.AllocatedMarks, item.IsCompulsory));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapQuestionPapersAsync(tenantId, [paper], cancellationToken)).First();
    }

    public async Task<QuestionPaperDto> AdvanceQuestionPaperStatusAsync(
        Guid paperId,
        Guid? collegeId,
        string action,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var paper = await dbContext.QuestionPapers.FirstOrDefaultAsync(p => p.Id == paperId && p.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(QuestionPaper), paperId);

        var actor = currentUserService.Email ?? "Examination Officer";
        var now = dateTimeProvider.UtcNow;

        switch (action.Trim().ToLowerInvariant())
        {
            case "moderate":
                paper.Moderate(actor, now);
                break;
            case "approve":
                paper.Approve(actor, now);
                break;
            case "lock":
                paper.Lock();
                break;
            default:
                throw AttendanceHelper.RuleViolation($"Unsupported question paper action '{action}'. Use moderate, approve, or lock.");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapQuestionPapersAsync(tenantId, [paper], cancellationToken)).First();
    }

    private async Task<ExamCycleDetailDto> BuildCycleDetailAsync(Guid tenantId, Guid examCycleId, CancellationToken cancellationToken)
    {
        var cycle = await dbContext.ExamCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == examCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamCycle), examCycleId);

        var cycleDto = (await MapCyclesAsync(tenantId, [cycle], cancellationToken)).First();

        var slots = await dbContext.ExamScheduleSlots.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.ExamCycleId == cycle.Id)
            .OrderBy(s => s.ExamDate).ThenBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

        var qpIds = slots.Where(s => s.QuestionPaperId.HasValue).Select(s => s.QuestionPaperId!.Value).Distinct().ToArray();
        var qps = qpIds.Length == 0 ? [] : await dbContext.QuestionPapers.AsNoTracking().Where(q => q.TenantId == tenantId && qpIds.Contains(q.Id)).ToDictionaryAsync(q => q.Id, q => q.PaperCode, cancellationToken);

        var slotDtos = slots.Select(s => new ExamScheduleSlotDto(
            s.Id, s.ExamCycleId, s.SubjectId, s.SubjectCode, s.SubjectName, s.IsPracticalExam,
            s.ExamDate, s.StartTime, s.EndTime, s.InternalMaxMarks, s.ExternalMaxMarks, s.PracticalMaxMarks,
            s.TotalMaxMarks, s.PassingMarks, s.QuestionPaperId,
            s.QuestionPaperId.HasValue ? qps.GetValueOrDefault(s.QuestionPaperId.Value) : null,
            s.Instructions)).ToList();

        var halls = await dbContext.ExamHallAllocations.AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.ExamCycleId == cycle.Id)
            .ToListAsync(cancellationToken);
        var seats = await dbContext.ExamSeatAssignments.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.ExamCycleId == cycle.Id)
            .OrderBy(s => s.SeatNumber)
            .ToListAsync(cancellationToken);
        var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToDictionaryAsync(f => f.Id, f => f.FullName, cancellationToken);
        var slotMap = slotDtos.ToDictionary(s => s.Id, s => s);

        var hallDtos = halls.Select(h =>
        {
            slotMap.TryGetValue(h.ExamScheduleSlotId, out var sl);
            return new ExamHallAllocationDto(
                h.Id, h.ExamCycleId, h.ExamScheduleSlotId, sl?.SubjectName ?? "Subject",
                sl?.ExamDate ?? cycle.StartDate, sl?.StartTime ?? new TimeOnly(9, 0), sl?.EndTime ?? new TimeOnly(12, 0),
                h.ClassroomId, h.RoomLabel, h.AllocatedCapacity, seats.Count(s => s.HallAllocationId == h.Id),
                h.ChiefInvigilatorFacultyId, h.ChiefInvigilatorFacultyId.HasValue ? faculty.GetValueOrDefault(h.ChiefInvigilatorFacultyId.Value) : null,
                h.AssistantInvigilatorFacultyId, h.AssistantInvigilatorFacultyId.HasValue ? faculty.GetValueOrDefault(h.AssistantInvigilatorFacultyId.Value) : null,
                h.Notes);
        }).ToList();

        var hallMap = halls.ToDictionary(h => h.Id, h => h.RoomLabel);
        var seatStuIds = seats.Select(s => s.StudentId).Distinct().ToArray();
        var seatStudents = seatStuIds.Length == 0 ? [] : await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && seatStuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var seatDtos = seats.Select(s =>
        {
            seatStudents.TryGetValue(s.StudentId, out var st);
            slotMap.TryGetValue(s.ExamScheduleSlotId, out var sl);
            return new ExamSeatAssignmentDto(
                s.Id, s.ExamScheduleSlotId, sl?.SubjectName ?? "Subject", s.HallAllocationId,
                hallMap.GetValueOrDefault(s.HallAllocationId, "Hall"),
                s.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student", st?.RollNumber,
                s.SeatNumber, s.RowNumber, s.ColumnNumber);
        }).ToList();

        var tickets = await MapHallTicketsAsync(tenantId, cycle, null, cancellationToken);
        return new ExamCycleDetailDto(cycleDto, slotDtos, hallDtos, seatDtos, tickets);
    }

    private async Task<IReadOnlyList<ExamCycleListItemDto>> MapCyclesAsync(Guid tenantId, IReadOnlyList<ExamCycle> cycles, CancellationToken cancellationToken)
    {
        if (cycles.Count == 0) return [];

        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var types = await dbContext.ExamTypeConfigs.AsNoTracking().Where(t => t.TenantId == tenantId).ToDictionaryAsync(t => t.Id, t => t, cancellationToken);
        var gradings = await dbContext.GradingSystems.AsNoTracking().Where(g => g.TenantId == tenantId).ToDictionaryAsync(g => g.Id, g => g.Name, cancellationToken);

        var ids = cycles.Select(c => c.Id).ToArray();
        var slots = await dbContext.ExamScheduleSlots.AsNoTracking().Where(s => s.TenantId == tenantId && ids.Contains(s.ExamCycleId)).Select(s => s.ExamCycleId).ToListAsync(cancellationToken);
        var tickets = await dbContext.ExamHallTickets.AsNoTracking().Where(t => t.TenantId == tenantId && ids.Contains(t.ExamCycleId)).Select(t => t.ExamCycleId).ToListAsync(cancellationToken);

        return cycles.Select(c =>
        {
            types.TryGetValue(c.ExamTypeConfigId, out var tp);
            return new ExamCycleListItemDto(
                c.Id, c.TenantId, c.Code, c.Name,
                c.AcademicYearId, years.GetValueOrDefault(c.AcademicYearId, "AY"),
                c.SemesterId, sems.GetValueOrDefault(c.SemesterId, "Semester"),
                c.CourseId, courses.GetValueOrDefault(c.CourseId, "Course"),
                c.BranchId, c.BranchId.HasValue ? branches.GetValueOrDefault(c.BranchId.Value) : null,
                c.ExamTypeConfigId, tp?.Name ?? "Exam", tp?.Category ?? ExamCategory.EndSemester,
                c.GradingSystemId, gradings.GetValueOrDefault(c.GradingSystemId, "Grading"),
                c.StartDate, c.EndDate, c.MinimumAttendanceForHallTicket, c.RevaluationDeadline,
                c.Status, c.CurrentResultVersion,
                slots.Count(id => id == c.Id), tickets.Count(id => id == c.Id),
                c.ResultsPublishedAtUtc, c.ResultsPublishedBy);
        }).ToList();
    }

    private async Task<IReadOnlyList<ExamHallTicketDto>> MapHallTicketsAsync(
        Guid tenantId,
        ExamCycle cycle,
        Guid? studentFilter,
        CancellationToken cancellationToken)
    {
        var tQuery = dbContext.ExamHallTickets.AsNoTracking().Where(t => t.TenantId == tenantId && t.ExamCycleId == cycle.Id);
        if (studentFilter.HasValue) tQuery = tQuery.Where(t => t.StudentId == studentFilter.Value);

        var tickets = await tQuery.OrderBy(t => t.TicketNumber).ToListAsync(cancellationToken);
        if (tickets.Count == 0) return [];

        var stuIds = tickets.Select(t => t.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var course = await dbContext.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cycle.CourseId && c.TenantId == tenantId, cancellationToken);
        var program = course is null
            ? null
            : await dbContext.AcademicPrograms.AsNoTracking().FirstOrDefaultAsync(p => p.Id == course.ProgramId && p.TenantId == tenantId, cancellationToken);
        var academicYearName = await dbContext.AcademicYears.AsNoTracking().Where(y => y.Id == cycle.AcademicYearId && y.TenantId == tenantId).Select(y => y.Name).FirstOrDefaultAsync(cancellationToken) ?? "Academic Year";
        var semName = await dbContext.Semesters.AsNoTracking().Where(s => s.Id == cycle.SemesterId && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken) ?? "Semester";
        var examType = await dbContext.ExamTypeConfigs.AsNoTracking().FirstOrDefaultAsync(et => et.Id == cycle.ExamTypeConfigId && et.TenantId == tenantId, cancellationToken);

        var departments = await dbContext.Departments.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && (c.TenantId == tenantId || c.Id == tenantId), cancellationToken);
        var institutionAddress = college is null
            ? null
            : string.Join(", ", new[] { college.AddressLine1, college.AddressLine2, college.City, college.State, college.Country, college.PostalCode }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x!.Trim()));

        var slots = await dbContext.ExamScheduleSlots.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.ExamCycleId == cycle.Id)
            .OrderBy(s => s.ExamDate).ThenBy(s => s.StartTime)
            .ToListAsync(cancellationToken);
        var slotDtos = slots.Select(s => new ExamScheduleSlotDto(
            s.Id, s.ExamCycleId, s.SubjectId, s.SubjectCode, s.SubjectName, s.IsPracticalExam,
            s.ExamDate, s.StartTime, s.EndTime, s.InternalMaxMarks, s.ExternalMaxMarks, s.PracticalMaxMarks,
            s.TotalMaxMarks, s.PassingMarks, s.QuestionPaperId, null, s.Instructions)).ToList();

        var hallEntities = await dbContext.ExamHallAllocations.AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.ExamCycleId == cycle.Id)
            .ToListAsync(cancellationToken);
        var halls = hallEntities.ToDictionary(h => h.Id, h => h.RoomLabel);
        var seats = await dbContext.ExamSeatAssignments.AsNoTracking().Where(s => s.TenantId == tenantId && s.ExamCycleId == cycle.Id && stuIds.Contains(s.StudentId)).ToListAsync(cancellationToken);
        var slotMap = slotDtos.ToDictionary(s => s.Id, s => s);

        var classroomIds = hallEntities.Select(h => h.ClassroomId).Distinct().ToArray();
        var classrooms = classroomIds.Length == 0
            ? []
            : await dbContext.Classrooms.AsNoTracking().Where(c => c.TenantId == tenantId && classroomIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c, cancellationToken);
        var buildingIds = classrooms.Values.Select(c => c.BuildingId).Distinct().ToArray();
        var buildings = buildingIds.Length == 0
            ? []
            : await dbContext.Buildings.AsNoTracking().Where(b => b.TenantId == tenantId && buildingIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b, cancellationToken);
        var campuses = await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == tenantId)
            .OrderByDescending(c => c.IsMainCampus)
            .ToListAsync(cancellationToken);
        var campusMap = campuses.ToDictionary(c => c.Id, c => c);

        var primaryBuilding = buildings.Values.FirstOrDefault();
        var primaryCampus = primaryBuilding is not null && campusMap.TryGetValue(primaryBuilding.CampusId, out var pc)
            ? pc
            : campuses.FirstOrDefault();

        var centreCode = primaryBuilding?.Code ?? primaryCampus?.Code;
        var centreAddressParts = new[]
        {
            primaryBuilding?.Name,
            primaryBuilding?.LocationNotes,
            primaryCampus?.Name,
            primaryCampus?.City,
            primaryCampus?.State
        }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()).Distinct().ToArray();
        var centreAddress = centreAddressParts.Length > 0 ? string.Join(", ", centreAddressParts) : null;

        var ticketIdStrs = tickets.Select(t => t.Id.ToString()).ToArray();
        var reissueCounts = await dbContext.AuditLogs.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.Action == "EXAM_HALL_TICKET_REISSUED" && l.EntityId != null && ticketIdStrs.Contains(l.EntityId))
            .GroupBy(l => l.EntityId!)
            .Select(g => new { EntityId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.EntityId, x => x.Count, cancellationToken);

        var sessionLabel = cycle.StartDate.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        DateOnly? earliestExamDate = slotDtos.Count > 0 ? slotDtos.Min(s => s.ExamDate) : null;

        return tickets.Select(t =>
        {
            students.TryGetValue(t.StudentId, out var st);
            var stSeats = seats.Where(s => s.StudentId == t.StudentId).Select(s =>
            {
                slotMap.TryGetValue(s.ExamScheduleSlotId, out var sl);
                return new ExamSeatAssignmentDto(
                    s.Id, s.ExamScheduleSlotId, sl?.SubjectName ?? "Subject", s.HallAllocationId,
                    halls.GetValueOrDefault(s.HallAllocationId, "Hall"),
                    t.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student", st?.RollNumber,
                    s.SeatNumber, s.RowNumber, s.ColumnNumber);
            }).ToList();

            var deptId = st?.DepartmentId ?? program?.DepartmentId;
            var deptName = deptId.HasValue ? departments.GetValueOrDefault(deptId.Value) : null;
            var branchId = st?.BranchId ?? cycle.BranchId;
            var branchName = branchId.HasValue ? branches.GetValueOrDefault(branchId.Value) : null;
            var reissueCount = reissueCounts.GetValueOrDefault(t.Id.ToString(), 0);
            var originalIssued = reissueCount > 0 && t.CreatedAtUtc < t.IssuedAtUtc ? t.CreatedAtUtc : t.IssuedAtUtc;
            var isPostExamIssue = earliestExamDate.HasValue && DateOnly.FromDateTime(t.IssuedAtUtc.UtcDateTime) > earliestExamDate.Value;

            return new ExamHallTicketDto(
                t.Id,
                cycle.Id,
                cycle.Name,
                t.StudentId,
                st?.StudentIdNumber ?? "STU",
                st?.FullName ?? "Student",
                course?.Name ?? "Course",
                semName,
                t.TicketNumber,
                t.AttendancePercentageAtIssue,
                t.IsEligible,
                t.IneligibilityReason,
                t.VerificationHash,
                t.IssuedAtUtc,
                slotDtos,
                stSeats,
                RollNumber: st?.RollNumber,
                StudentPhotoUrl: st?.PhotoUrl,
                ProgramName: program?.Name,
                DepartmentName: deptName,
                BranchName: branchName,
                AcademicYearName: academicYearName,
                ExamTypeName: examType?.Name ?? "End-Semester Examination",
                ExamCategory: examType?.Category ?? ExamCategory.EndSemester,
                ExamSessionLabel: sessionLabel,
                ExamCentreCode: centreCode,
                ExamCentreAddress: centreAddress,
                InstitutionName: college?.Name ?? "Institution",
                InstitutionAddress: string.IsNullOrWhiteSpace(institutionAddress) ? null : institutionAddress,
                UniversityAffiliation: college?.AffiliationNumber,
                CollegeId: college?.Id ?? tenantId,
                InstitutionHasLogo: !string.IsNullOrWhiteSpace(college?.LogoStorageKey),
                IsRevoked: t.IsRevoked,
                VerificationReference: FormatVerificationRef(t.VerificationHash),
                DocumentVersion: 1 + reissueCount,
                OriginalIssuedAtUtc: originalIssued,
                IsPostExamIssue: isPostExamIssue);
        }).ToList();
    }

    private static string FormatVerificationRef(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return "VER-000000000000";
        var cleaned = hash.Trim().ToUpperInvariant();
        var segment = cleaned.Length >= 12 ? cleaned[..12] : cleaned;
        return $"VER-{segment}";
    }

    private async Task<IReadOnlyList<QuestionPaperDto>> MapQuestionPapersAsync(
        Guid tenantId,
        IReadOnlyList<QuestionPaper> papers,
        CancellationToken cancellationToken)
    {
        if (papers.Count == 0) return [];

        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var paperIds = papers.Select(p => p.Id).ToArray();
        var links = await dbContext.QuestionPaperQuestions.AsNoTracking().Where(l => l.TenantId == tenantId && paperIds.Contains(l.QuestionPaperId)).OrderBy(l => l.QuestionOrder).ToListAsync(cancellationToken);
        var qIds = links.Select(l => l.QuestionBankItemId).Distinct().ToArray();
        var bank = qIds.Length == 0 ? [] : await dbContext.QuestionBankItems.AsNoTracking().Where(q => q.TenantId == tenantId && qIds.Contains(q.Id)).ToDictionaryAsync(q => q.Id, q => q, cancellationToken);

        return papers.Select(p =>
        {
            subjects.TryGetValue(p.SubjectId, out var subj);
            var qs = links.Where(l => l.QuestionPaperId == p.Id).Select(l =>
            {
                bank.TryGetValue(l.QuestionBankItemId, out var item);
                return new QuestionPaperQuestionDto(
                    l.Id, l.QuestionBankItemId, l.QuestionOrder, l.SectionLabel, l.AllocatedMarks, l.IsCompulsory,
                    item?.QuestionText ?? "", item?.QuestionType ?? QuestionType.ShortAnswer, item?.Difficulty ?? QuestionDifficulty.Medium);
            }).ToList();

            return new QuestionPaperDto(
                p.Id, p.ExamCycleId, p.SubjectId, subj?.Code ?? "SUB", subj?.Name ?? "Subject",
                p.PaperCode, p.Title, p.SetLabel, p.TotalMarks, p.DurationMinutes, p.Instructions,
                p.Status, p.ModeratedBy, p.ModeratedAtUtc, p.ApprovedBy, p.ApprovedAtUtc, qs);
        }).ToList();
    }
}
