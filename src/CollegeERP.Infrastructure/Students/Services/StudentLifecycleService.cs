using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Students.Abstractions;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Students.Services;

internal sealed class StudentLifecycleService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IStudentLifecycleService
{
    public async Task<IReadOnlyList<StudentSemesterRegistrationDto>> GetSemesterRegistrationsAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var items = await dbContext.StudentSemesterRegistrations.AsNoTracking()
            .Where(r => r.StudentId == studentId && r.TenantId == tenantId)
            .OrderByDescending(r => r.YearOfStudy)
            .ThenByDescending(r => r.RegisteredAtUtc)
            .ToListAsync(cancellationToken);

        var years = await dbContext.AcademicYears.AsNoTracking()
            .Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking()
            .Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking()
            .Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return items.Select(r => new StudentSemesterRegistrationDto(
            r.Id, r.StudentId, r.AcademicYearId, years.GetValueOrDefault(r.AcademicYearId, string.Empty),
            r.SemesterId, sems.GetValueOrDefault(r.SemesterId, string.Empty),
            r.SectionId, r.SectionId.HasValue ? sections.GetValueOrDefault(r.SectionId.Value) : null,
            r.YearOfStudy, r.Status, r.TotalCredits, r.SemesterGpa, r.AttendancePercentage,
            r.RegisteredAtUtc, r.Remarks)).ToList();
    }

    public async Task<StudentSemesterRegistrationDto> RegisterSemesterAsync(
        Guid studentId,
        CreateSemesterRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var academicYear = await dbContext.AcademicYears.AsNoTracking()
            .FirstOrDefaultAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);

        var semester = await dbContext.Semesters.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SemesterId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Semester), request.SemesterId);

        if (request.SectionId.HasValue && !await dbContext.Sections.AnyAsync(s => s.Id == request.SectionId.Value && s.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Section), request.SectionId.Value);
        }

        if (await dbContext.StudentSemesterRegistrations.AnyAsync(
                r => r.TenantId == tenantId && r.StudentId == studentId && r.SemesterId == request.SemesterId,
                cancellationToken))
        {
            throw new ConflictException($"Student is already registered for semester '{semester.Name}'.");
        }

        var credits = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.StudentId == studentId && c.SemesterId == request.SemesterId && c.Status != RegistrationStatus.Dropped)
            .SumAsync(c => c.Credits, cancellationToken);

        var entity = StudentSemesterRegistration.Create(
            tenantId, studentId, request.AcademicYearId, request.SemesterId,
            request.SectionId ?? student.SectionId, request.YearOfStudy, credits,
            request.Remarks, dateTimeProvider.UtcNow);

        dbContext.StudentSemesterRegistrations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_SEMESTER_REGISTERED", nameof(StudentSemesterRegistration), entity.Id.ToString(), new { studentId, semester = semester.Name }, tenantId, cancellationToken: cancellationToken);

        var sectionName = entity.SectionId.HasValue
            ? await dbContext.Sections.AsNoTracking().Where(s => s.Id == entity.SectionId.Value && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new StudentSemesterRegistrationDto(
            entity.Id, entity.StudentId, entity.AcademicYearId, academicYear.Name,
            entity.SemesterId, semester.Name, entity.SectionId, sectionName,
            entity.YearOfStudy, entity.Status, entity.TotalCredits, entity.SemesterGpa,
            entity.AttendancePercentage, entity.RegisteredAtUtc, entity.Remarks);
    }

    public async Task<StudentSemesterRegistrationDto> UpdateSemesterRegistrationStatusAsync(
        Guid registrationId,
        UpdateRegistrationStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentSemesterRegistrations
            .FirstOrDefaultAsync(r => r.Id == registrationId && r.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentSemesterRegistration), registrationId);

        entity.UpdateStatus(request.Status, request.SemesterGpa, request.AttendancePercentage, request.Remarks);
        await dbContext.SaveChangesAsync(cancellationToken);

        var ayName = await dbContext.AcademicYears.AsNoTracking().Where(y => y.Id == entity.AcademicYearId && y.TenantId == tenantId).Select(y => y.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        var semName = await dbContext.Semesters.AsNoTracking().Where(s => s.Id == entity.SemesterId && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        var secName = entity.SectionId.HasValue
            ? await dbContext.Sections.AsNoTracking().Where(s => s.Id == entity.SectionId.Value && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new StudentSemesterRegistrationDto(
            entity.Id, entity.StudentId, entity.AcademicYearId, ayName,
            entity.SemesterId, semName, entity.SectionId, secName,
            entity.YearOfStudy, entity.Status, entity.TotalCredits, entity.SemesterGpa,
            entity.AttendancePercentage, entity.RegisteredAtUtc, entity.Remarks);
    }

    public async Task<IReadOnlyList<StudentCourseRegistrationDto>> GetCourseRegistrationsAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var items = await dbContext.StudentCourseRegistrations.AsNoTracking()
            .Where(c => c.StudentId == studentId && c.TenantId == tenantId)
            .OrderByDescending(c => c.RegisteredAtUtc)
            .ToListAsync(cancellationToken);

        var years = await dbContext.AcademicYears.AsNoTracking()
            .Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.AsNoTracking()
            .Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking()
            .Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => new { s.Code, s.Name }, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking()
            .Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return items.Select(c =>
        {
            var subj = subjects.GetValueOrDefault(c.SubjectId);
            return new StudentCourseRegistrationDto(
                c.Id, c.StudentId, c.AcademicYearId, years.GetValueOrDefault(c.AcademicYearId, string.Empty),
                c.SemesterId, sems.GetValueOrDefault(c.SemesterId, string.Empty),
                c.SubjectId, subj?.Code ?? "SUB", subj?.Name ?? "Subject",
                c.SectionId, c.SectionId.HasValue ? sections.GetValueOrDefault(c.SectionId.Value) : null,
                c.Credits, c.Status, c.IsRepeatAttempt, c.AttendancePercentage,
                c.InternalMarks, c.ExternalMarks, c.TotalMarks, c.LetterGrade, c.GradePoints,
                c.RegisteredAtUtc);
        }).ToList();
    }

    public async Task<StudentCourseRegistrationDto> RegisterCourseAsync(
        Guid studentId,
        CreateCourseRegistrationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var academicYear = await dbContext.AcademicYears.AsNoTracking()
            .FirstOrDefaultAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);

        var semester = await dbContext.Semesters.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SemesterId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Semester), request.SemesterId);

        var subject = await dbContext.Subjects.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SubjectId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), request.SubjectId);

        if (await dbContext.StudentCourseRegistrations.AnyAsync(
                c => c.TenantId == tenantId && c.StudentId == studentId && c.SemesterId == request.SemesterId && c.SubjectId == request.SubjectId,
                cancellationToken))
        {
            throw new ConflictException($"Subject '{subject.Code} - {subject.Name}' is already registered for this semester.");
        }

        var entity = StudentCourseRegistration.Create(
            tenantId, studentId, request.AcademicYearId, request.SemesterId, request.SubjectId,
            request.SectionId ?? student.SectionId, subject.Credits, request.IsRepeatAttempt, dateTimeProvider.UtcNow);

        dbContext.StudentCourseRegistrations.Add(entity);

        var semReg = await dbContext.StudentSemesterRegistrations
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StudentId == studentId && r.SemesterId == request.SemesterId, cancellationToken);
        if (semReg is not null)
        {
            semReg.SetTotalCredits(semReg.TotalCredits + subject.Credits);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_COURSE_REGISTERED", nameof(StudentCourseRegistration), entity.Id.ToString(), new { studentId, subject = subject.Code }, tenantId, cancellationToken: cancellationToken);

        var secName = entity.SectionId.HasValue
            ? await dbContext.Sections.AsNoTracking().Where(s => s.Id == entity.SectionId.Value && s.TenantId == tenantId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new StudentCourseRegistrationDto(
            entity.Id, entity.StudentId, entity.AcademicYearId, academicYear.Name,
            entity.SemesterId, semester.Name, entity.SubjectId, subject.Code, subject.Name,
            entity.SectionId, secName, entity.Credits, entity.Status, entity.IsRepeatAttempt,
            entity.AttendancePercentage, entity.InternalMarks, entity.ExternalMarks,
            entity.TotalMarks, entity.LetterGrade, entity.GradePoints, entity.RegisteredAtUtc);
    }

    public async Task<StudentCourseRegistrationDto> UpdateCourseAcademicsAsync(
        Guid courseRegistrationId,
        UpdateCourseAcademicsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentCourseRegistrations
            .FirstOrDefaultAsync(c => c.Id == courseRegistrationId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentCourseRegistration), courseRegistrationId);

        entity.UpdateAcademics(
            request.Status, request.AttendancePercentage, request.InternalMarks,
            request.ExternalMarks, request.LetterGrade, request.GradePoints);

        await dbContext.SaveChangesAsync(cancellationToken);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == entity.StudentId && s.TenantId == tenantId, cancellationToken);
        if (student is not null)
        {
            await StudentMappingHelpers.RecalculateStudentStandingAsync(dbContext, student, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var list = await GetCourseRegistrationsAsync(entity.StudentId, tenantId, cancellationToken);
        return list.First(c => c.Id == entity.Id);
    }

    public async Task DropCourseAsync(
        Guid courseRegistrationId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentCourseRegistrations
            .FirstOrDefaultAsync(c => c.Id == courseRegistrationId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentCourseRegistration), courseRegistrationId);

        entity.UpdateAcademics(RegistrationStatus.Dropped, entity.AttendancePercentage, entity.InternalMarks, entity.ExternalMarks, entity.LetterGrade, entity.GradePoints);
        await dbContext.SaveChangesAsync(cancellationToken);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == entity.StudentId && s.TenantId == tenantId, cancellationToken);
        if (student is not null)
        {
            await StudentMappingHelpers.RecalculateStudentStandingAsync(dbContext, student, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<StudentLifecycleEventDto>> GetLifecycleEventsAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.StudentLifecycleEvents.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.TenantId == tenantId)
            .OrderByDescending(e => e.OccurredAtUtc)
            .Select(e => new StudentLifecycleEventDto(
                e.Id, e.StudentId, e.ActionType, e.Title, e.Details,
                e.PreviousState, e.NewState, e.PerformedBy, e.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentDetailDto> PromoteStudentAsync(
        Guid studentId,
        PromoteStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        await ValidateTargetTermAsync(tenantId, request.TargetAcademicYearId, request.TargetSemesterId, request.TargetSectionId, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var prevState = $"Year {student.CurrentYearOfStudy}";
        try
        {
            student.Promote(request.TargetAcademicYearId, request.TargetSemesterId, request.TargetSectionId, request.TargetYearOfStudy, request.Remarks, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId, student.Id, LifecycleActionType.Promoted,
            "Student Promoted", request.Remarks ?? $"Promoted to Year {request.TargetYearOfStudy}.",
            prevState, $"Year {request.TargetYearOfStudy}",
            currentUserService.Email ?? "Registrar", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_PROMOTED", nameof(Student), student.Id.ToString(), new { prevState, request.TargetYearOfStudy }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<BatchPromoteResultDto> BatchPromoteStudentsAsync(
        BatchPromoteStudentsRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await ValidateTargetTermAsync(tenantId, request.TargetAcademicYearId, request.TargetSemesterId, request.TargetSectionId, cancellationToken);

        var students = await dbContext.Students
            .Where(s => s.TenantId == tenantId && request.StudentIds.Contains(s.Id))
            .ToListAsync(cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var promoted = 0;
        var skipped = 0;
        var messages = new List<string>();

        foreach (var student in students)
        {
            try
            {
                var prevState = $"Year {student.CurrentYearOfStudy}";
                student.Promote(request.TargetAcademicYearId, request.TargetSemesterId, request.TargetSectionId, request.TargetYearOfStudy, request.Remarks, now);
                dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
                    tenantId, student.Id, LifecycleActionType.Promoted,
                    "Batch Promotion", request.Remarks ?? $"Batch promoted to Year {request.TargetYearOfStudy}.",
                    prevState, $"Year {request.TargetYearOfStudy}",
                    currentUserService.Email ?? "Registrar", now));
                promoted++;
            }
            catch (InvalidOperationException ex)
            {
                skipped++;
                messages.Add($"{student.StudentIdNumber}: {ex.Message}");
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENTS_BATCH_PROMOTED", nameof(Student), tenantId.ToString(), new { promoted, skipped, request.TargetYearOfStudy }, tenantId, cancellationToken: cancellationToken);

        return new BatchPromoteResultDto(promoted, skipped, messages);
    }

    public async Task<StudentDetailDto> TransferBranchAsync(
        Guid studentId,
        TransferBranchRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        if (!await dbContext.Departments.AnyAsync(d => d.Id == request.NewDepartmentId && d.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Department), request.NewDepartmentId);
        if (!await dbContext.Courses.AnyAsync(c => c.Id == request.NewCourseId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Course), request.NewCourseId);
        if (request.NewBranchId.HasValue && !await dbContext.Branches.AnyAsync(b => b.Id == request.NewBranchId.Value && b.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Branch), request.NewBranchId.Value);
        if (request.NewSectionId.HasValue && !await dbContext.Sections.AnyAsync(s => s.Id == request.NewSectionId.Value && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Section), request.NewSectionId.Value);

        var now = dateTimeProvider.UtcNow;
        var prevCourse = await dbContext.Courses.AsNoTracking().Where(c => c.Id == student.CourseId && c.TenantId == tenantId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? student.CourseId.ToString();
        var newCourse = await dbContext.Courses.AsNoTracking().Where(c => c.Id == request.NewCourseId && c.TenantId == tenantId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? request.NewCourseId.ToString();

        try
        {
            student.TransferBranch(request.NewDepartmentId, request.NewCourseId, request.NewBranchId, request.NewSectionId, request.Reason, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId, student.Id, LifecycleActionType.BranchTransferred,
            "Branch / Program Transferred", request.Reason,
            prevCourse, newCourse,
            currentUserService.Email ?? "Registrar", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_BRANCH_TRANSFERRED", nameof(Student), student.Id.ToString(), new { prevCourse, newCourse }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> TransferCollegeAsync(
        Guid studentId,
        TransferCollegeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var now = dateTimeProvider.UtcNow;
        var prevStatus = student.Status.ToString();
        try
        {
            student.TransferCollege(request.DestinationCollegeName, request.TransferDate, request.Reason, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId, student.Id, LifecycleActionType.CollegeTransferred,
            "College Transfer Out", $"Transferred to {request.DestinationCollegeName}: {request.Reason}",
            prevStatus, StudentStatus.TransferredOut.ToString(),
            currentUserService.Email ?? "Registrar", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_COLLEGE_TRANSFERRED", nameof(Student), student.Id.ToString(), new { request.DestinationCollegeName }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> SuspendStudentAsync(
        Guid studentId,
        SuspendStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var now = dateTimeProvider.UtcNow;
        var prevStatus = student.Status.ToString();
        try
        {
            student.Suspend(request.Reason, request.SuspendedUntilUtc, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId, student.Id, LifecycleActionType.Suspended,
            "Student Suspended", request.Reason,
            prevStatus, StudentStatus.Suspended.ToString(),
            currentUserService.Email ?? "Registrar", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_SUSPENDED", nameof(Student), student.Id.ToString(), new { request.Reason }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> ReinstateStudentAsync(
        Guid studentId,
        ReinstateStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var now = dateTimeProvider.UtcNow;
        var prevStatus = student.Status.ToString();
        try
        {
            student.Reinstate(request.Remarks, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId, student.Id, LifecycleActionType.Reinstated,
            "Student Reinstated", request.Remarks,
            prevStatus, StudentStatus.Active.ToString(),
            currentUserService.Email ?? "Registrar", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_REINSTATED", nameof(Student), student.Id.ToString(), new { request.Remarks }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> WithdrawStudentAsync(
        Guid studentId,
        WithdrawStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var now = dateTimeProvider.UtcNow;
        var prevStatus = student.Status.ToString();
        try
        {
            student.Withdraw(request.WithdrawalDate, request.Reason, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId, student.Id, LifecycleActionType.Withdrawn,
            "Student Withdrawn", request.Reason,
            prevStatus, StudentStatus.Withdrawn.ToString(),
            currentUserService.Email ?? "Registrar", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_WITHDRAWN", nameof(Student), student.Id.ToString(), new { request.Reason }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> ConvertToAlumniAsync(
        Guid studentId,
        ConvertToAlumniRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var now = dateTimeProvider.UtcNow;
        var prevStatus = student.Status.ToString();
        try
        {
            student.ConvertToAlumni(request.GraduationDate, request.AlumniEmail, request.CurrentEmployer, request.Remarks, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId, student.Id, LifecycleActionType.AlumniConverted,
            "Converted to Alumni", request.Remarks,
            prevStatus, StudentStatus.Alumni.ToString(),
            currentUserService.Email ?? "Registrar", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_ALUMNI_CONVERTED", nameof(Student), student.Id.ToString(), new { request.GraduationDate, request.CurrentEmployer }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<PagedResponse<StudentDisciplinaryRecordDto>> GetDisciplinaryRecordsAsync(
        DisciplinaryFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentDisciplinaryRecords.AsNoTracking().Where(d => d.TenantId == tenantId);
        if (request.StudentId.HasValue)
            query = query.Where(d => d.StudentId == request.StudentId.Value);
        if (request.Status.HasValue)
            query = query.Where(d => d.Status == request.Status.Value);
        if (request.Severity.HasValue)
            query = query.Where(d => d.Severity == request.Severity.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(d => d.IncidentCode.Contains(term) || d.Title.Contains(term));
        }

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(d => d.IncidentDate)
            .ThenByDescending(d => d.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var studentMap = await GetStudentMapAsync(tenantId, rows.Select(r => r.StudentId), cancellationToken);
        var items = rows.Select(r =>
        {
            var found = studentMap.TryGetValue(r.StudentId, out var info);
            return new StudentDisciplinaryRecordDto(
                r.Id, r.StudentId, found ? info.IdNumber : "-", found ? info.FullName : "Student",
                r.IncidentCode, r.Title, r.Description, r.IncidentDate, r.Severity,
                r.Status, r.ActionTaken, r.ReportedBy, r.ResolvedBy, r.ResolvedAtUtc);
        }).ToList();

        return new PagedResponse<StudentDisciplinaryRecordDto>(items, pageNumber, pageSize, total);
    }

    public async Task<StudentDisciplinaryRecordDto> CreateDisciplinaryRecordAsync(
        Guid studentId,
        CreateDisciplinaryRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var seq = await dbContext.StudentDisciplinaryRecords.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var code = $"DSC-{dateTimeProvider.UtcNow.Year}-{seq:D5}";

        var record = StudentDisciplinaryRecord.Create(
            tenantId, studentId, code, request.Title, request.Description,
            request.IncidentDate, request.Severity, currentUserService.Email ?? "Proctor");

        if (!string.IsNullOrWhiteSpace(request.ActionTaken))
        {
            record.Update(DisciplinaryStatus.ActionTaken, request.ActionTaken, null, dateTimeProvider.UtcNow);
        }

        dbContext.StudentDisciplinaryRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_DISCIPLINARY_CREATED", nameof(StudentDisciplinaryRecord), record.Id.ToString(), new { studentId, code }, tenantId, cancellationToken: cancellationToken);

        return new StudentDisciplinaryRecordDto(
            record.Id, record.StudentId, student.StudentIdNumber, student.FullName,
            record.IncidentCode, record.Title, record.Description, record.IncidentDate,
            record.Severity, record.Status, record.ActionTaken, record.ReportedBy,
            record.ResolvedBy, record.ResolvedAtUtc);
    }

    public async Task<StudentDisciplinaryRecordDto> UpdateDisciplinaryRecordAsync(
        Guid recordId,
        UpdateDisciplinaryRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var record = await dbContext.StudentDisciplinaryRecords
            .FirstOrDefaultAsync(d => d.Id == recordId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentDisciplinaryRecord), recordId);

        record.Update(request.Status, request.ActionTaken, currentUserService.Email ?? "Proctor", dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_DISCIPLINARY_UPDATED", nameof(StudentDisciplinaryRecord), record.Id.ToString(), new { record.Status }, tenantId, cancellationToken: cancellationToken);

        var studentMap = await GetStudentMapAsync(tenantId, [record.StudentId], cancellationToken);
        var found = studentMap.TryGetValue(record.StudentId, out var info);

        return new StudentDisciplinaryRecordDto(
            record.Id, record.StudentId, found ? info.IdNumber : "-", found ? info.FullName : "Student",
            record.IncidentCode, record.Title, record.Description, record.IncidentDate,
            record.Severity, record.Status, record.ActionTaken, record.ReportedBy,
            record.ResolvedBy, record.ResolvedAtUtc);
    }

    public async Task<PagedResponse<StudentRequestDto>> GetRequestsAsync(
        StudentRequestFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentRequests.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (request.StudentId.HasValue)
            query = query.Where(r => r.StudentId == request.StudentId.Value);
        if (request.Status.HasValue)
            query = query.Where(r => r.Status == request.Status.Value);
        if (request.Category.HasValue)
            query = query.Where(r => r.Category == request.Category.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(r => r.RequestNumber.Contains(term) || r.Subject.Contains(term));
        }

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(r => r.SubmittedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var studentMap = await GetStudentMapAsync(tenantId, rows.Select(r => r.StudentId), cancellationToken);
        var items = rows.Select(r =>
        {
            var found = studentMap.TryGetValue(r.StudentId, out var info);
            return new StudentRequestDto(
                r.Id, r.StudentId, found ? info.IdNumber : "-", found ? info.FullName : "Student",
                r.RequestNumber, r.Category, r.Priority, r.Subject, r.Description,
                r.Status, r.ResolutionNotes, r.AssignedTo, r.SubmittedAtUtc, r.ResolvedAtUtc);
        }).ToList();

        return new PagedResponse<StudentRequestDto>(items, pageNumber, pageSize, total);
    }

    public async Task<StudentRequestDto> CreateRequestAsync(
        Guid studentId,
        CreateStudentRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var now = dateTimeProvider.UtcNow;
        var seq = await dbContext.StudentRequests.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var reqNumber = $"SRQ-{now.Year}-{seq:D5}";

        var entity = StudentRequest.Create(
            tenantId, studentId, reqNumber, command.Category, command.Priority,
            command.Subject, command.Description, now);

        dbContext.StudentRequests.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_REQUEST_CREATED", nameof(StudentRequest), entity.Id.ToString(), new { studentId, reqNumber }, tenantId, cancellationToken: cancellationToken);

        return new StudentRequestDto(
            entity.Id, entity.StudentId, student.StudentIdNumber, student.FullName,
            entity.RequestNumber, entity.Category, entity.Priority, entity.Subject,
            entity.Description, entity.Status, entity.ResolutionNotes, entity.AssignedTo,
            entity.SubmittedAtUtc, entity.ResolvedAtUtc);
    }

    public async Task<StudentRequestDto> UpdateRequestStatusAsync(
        Guid requestId,
        UpdateStudentRequestStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentRequest), requestId);

        entity.UpdateStatus(command.Status, command.ResolutionNotes, command.AssignedTo, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_REQUEST_UPDATED", nameof(StudentRequest), entity.Id.ToString(), new { entity.Status }, tenantId, cancellationToken: cancellationToken);

        var studentMap = await GetStudentMapAsync(tenantId, [entity.StudentId], cancellationToken);
        var found = studentMap.TryGetValue(entity.StudentId, out var info);

        return new StudentRequestDto(
            entity.Id, entity.StudentId, found ? info.IdNumber : "-", found ? info.FullName : "Student",
            entity.RequestNumber, entity.Category, entity.Priority, entity.Subject,
            entity.Description, entity.Status, entity.ResolutionNotes, entity.AssignedTo,
            entity.SubmittedAtUtc, entity.ResolvedAtUtc);
    }

    public async Task<PagedResponse<StudentCertificateDto>> GetCertificatesAsync(
        CertificateFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentCertificates.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (request.StudentId.HasValue)
            query = query.Where(c => c.StudentId == request.StudentId.Value);
        if (request.CertificateType.HasValue)
            query = query.Where(c => c.CertificateType == request.CertificateType.Value);
        if (request.Status.HasValue)
            query = query.Where(c => c.Status == request.Status.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(c => c.CertificateNumber.Contains(term) || c.Title.Contains(term));
        }

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(c => c.IssuedDate)
            .ThenByDescending(c => c.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var studentMap = await GetStudentMapAsync(tenantId, rows.Select(r => r.StudentId), cancellationToken);
        var items = rows.Select(c =>
        {
            var found = studentMap.TryGetValue(c.StudentId, out var info);
            return new StudentCertificateDto(
                c.Id, c.StudentId, found ? info.IdNumber : "-", found ? info.FullName : "Student",
                c.CertificateNumber, c.CertificateType, c.Title, c.Purpose, c.RenderedBody,
                c.VerificationCode, c.Status, c.IssuedDate, c.IssuedBy, c.RevocationReason, c.RevokedAtUtc);
        }).ToList();

        return new PagedResponse<StudentCertificateDto>(items, pageNumber, pageSize, total);
    }

    public async Task<StudentCertificateDto> IssueCertificateAsync(
        Guid studentId,
        IssueStudentCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "College";
        var courseName = await dbContext.Courses.AsNoTracking()
            .Where(c => c.Id == student.CourseId && c.TenantId == tenantId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "Course";
        var branchName = student.BranchId.HasValue
            ? await dbContext.Branches.AsNoTracking().Where(b => b.Id == student.BranchId.Value && b.TenantId == tenantId).Select(b => b.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty
            : string.Empty;

        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var seq = await dbContext.StudentCertificates.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var certNumber = $"CRT-{today.Year}-{seq:D5}";
        var verificationCode = $"VRF-{Guid.NewGuid():N}"[..12].ToUpperInvariant();

        var templateBody = request.CustomBody;
        if (string.IsNullOrWhiteSpace(templateBody) && request.DocumentTemplateId.HasValue)
        {
            var tpl = await dbContext.DocumentTemplates.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.DocumentTemplateId.Value && t.TenantId == tenantId, cancellationToken);
            templateBody = tpl?.BodyTemplate;
        }

        if (string.IsNullOrWhiteSpace(templateBody))
        {
            templateBody =
                $"This is to certify that {{{{StudentName}}}} (Student ID: {{{{StudentIdNumber}}}}) is enrolled in {{{{CourseName}}}} " +
                $"({{{{BranchName}}}}) at {{{{CollegeName}}}}. Issued for: {{{{Purpose}}}}. Certificate No: {{{{CertificateNumber}}}} on {{{{IssuedDate}}}}.";
        }

        var renderedBody = templateBody
            .Replace("{{StudentName}}", student.FullName, StringComparison.OrdinalIgnoreCase)
            .Replace("{{StudentIdNumber}}", student.StudentIdNumber, StringComparison.OrdinalIgnoreCase)
            .Replace("{{CourseName}}", courseName, StringComparison.OrdinalIgnoreCase)
            .Replace("{{BranchName}}", branchName, StringComparison.OrdinalIgnoreCase)
            .Replace("{{CollegeName}}", collegeName, StringComparison.OrdinalIgnoreCase)
            .Replace("{{CertificateNumber}}", certNumber, StringComparison.OrdinalIgnoreCase)
            .Replace("{{IssuedDate}}", today.ToString("yyyy-MM-dd"), StringComparison.OrdinalIgnoreCase)
            .Replace("{{Purpose}}", request.Purpose, StringComparison.OrdinalIgnoreCase);

        var cert = StudentCertificate.Create(
            tenantId, studentId, certNumber, request.CertificateType, request.Title,
            request.Purpose, renderedBody, verificationCode, today, currentUserService.Email ?? "Registrar");

        dbContext.StudentCertificates.Add(cert);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_CERTIFICATE_ISSUED", nameof(StudentCertificate), cert.Id.ToString(), new { studentId, certNumber }, tenantId, cancellationToken: cancellationToken);

        return new StudentCertificateDto(
            cert.Id, cert.StudentId, student.StudentIdNumber, student.FullName,
            cert.CertificateNumber, cert.CertificateType, cert.Title, cert.Purpose,
            cert.RenderedBody, cert.VerificationCode, cert.Status, cert.IssuedDate,
            cert.IssuedBy, cert.RevocationReason, cert.RevokedAtUtc);
    }

    public async Task<StudentCertificateDto> RevokeCertificateAsync(
        Guid certificateId,
        RevokeCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cert = await dbContext.StudentCertificates
            .FirstOrDefaultAsync(c => c.Id == certificateId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentCertificate), certificateId);

        try
        {
            cert.Revoke(request.Reason, dateTimeProvider.UtcNow);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_CERTIFICATE_REVOKED", nameof(StudentCertificate), cert.Id.ToString(), new { request.Reason }, tenantId, cancellationToken: cancellationToken);

        var studentMap = await GetStudentMapAsync(tenantId, [cert.StudentId], cancellationToken);
        var found = studentMap.TryGetValue(cert.StudentId, out var info);

        return new StudentCertificateDto(
            cert.Id, cert.StudentId, found ? info.IdNumber : "-", found ? info.FullName : "Student",
            cert.CertificateNumber, cert.CertificateType, cert.Title, cert.Purpose,
            cert.RenderedBody, cert.VerificationCode, cert.Status, cert.IssuedDate,
            cert.IssuedBy, cert.RevocationReason, cert.RevokedAtUtc);
    }

    public async Task<IReadOnlyList<StudentCommunicationDto>> GetCommunicationsAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.StudentCommunications.AsNoTracking()
            .Where(c => c.StudentId == studentId && c.TenantId == tenantId)
            .OrderByDescending(c => c.SentAtUtc)
            .Select(c => new StudentCommunicationDto(
                c.Id, c.StudentId, c.Channel, c.Subject, c.MessageBody,
                c.RecipientAddress, c.SentBy, c.SentAtUtc, c.IsRead, c.ReadAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentCommunicationDto> SendCommunicationAsync(
        Guid studentId,
        SendStudentCommunicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var recipient = request.Channel is CommunicationChannel.Sms or CommunicationChannel.Phone
            ? student.PhoneNumber
            : student.Email;

        var comm = StudentCommunication.Create(
            tenantId, studentId, request.Channel, request.Subject, request.MessageBody,
            recipient, currentUserService.Email ?? "Administration", dateTimeProvider.UtcNow);

        dbContext.StudentCommunications.Add(comm);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_COMMUNICATION_SENT", nameof(StudentCommunication), comm.Id.ToString(), new { studentId, request.Channel }, tenantId, cancellationToken: cancellationToken);

        return new StudentCommunicationDto(
            comm.Id, comm.StudentId, comm.Channel, comm.Subject, comm.MessageBody,
            comm.RecipientAddress, comm.SentBy, comm.SentAtUtc, comm.IsRead, comm.ReadAtUtc);
    }

    private async Task ValidateTargetTermAsync(
        Guid tenantId,
        Guid academicYearId,
        Guid? semesterId,
        Guid? sectionId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == academicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), academicYearId);
        if (semesterId.HasValue && !await dbContext.Semesters.AnyAsync(s => s.Id == semesterId.Value && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Semester), semesterId.Value);
        if (sectionId.HasValue && !await dbContext.Sections.AnyAsync(s => s.Id == sectionId.Value && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Section), sectionId.Value);
    }

    private async Task<Dictionary<Guid, (string IdNumber, string FullName)>> GetStudentMapAsync(
        Guid tenantId,
        IEnumerable<Guid> studentIds,
        CancellationToken cancellationToken)
    {
        var ids = studentIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return [];
        }

        var rows = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && ids.Contains(s.Id))
            .Select(s => new { s.Id, s.StudentIdNumber, s.FirstName, s.LastName })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(x => x.Id, x => (x.StudentIdNumber, $"{x.FirstName} {x.LastName}".Trim()));
    }
}
