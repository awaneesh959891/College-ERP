using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Students.Abstractions;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Students.Services;

internal sealed class StudentDirectoryService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    ITenantUsageLimitService usageLimitService,
    ITenantFileStorageService fileStorage,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IStudentDirectoryService
{
    public async Task<PagedResponse<StudentListItemDto>> GetStudentsAsync(
        StudentFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId);

        if (request.Status.HasValue)
        {
            query = query.Where(s => s.Status == request.Status.Value);
        }

        if (request.CourseId.HasValue)
        {
            query = query.Where(s => s.CourseId == request.CourseId.Value);
        }

        if (request.BranchId.HasValue)
        {
            query = query.Where(s => s.BranchId == request.BranchId.Value);
        }

        if (request.AcademicYearId.HasValue)
        {
            query = query.Where(s => s.AcademicYearId == request.AcademicYearId.Value);
        }

        if (request.SectionId.HasValue)
        {
            query = query.Where(s => s.SectionId == request.SectionId.Value);
        }

        if (request.YearOfStudy.HasValue)
        {
            query = query.Where(s => s.CurrentYearOfStudy == request.YearOfStudy.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.BatchLabel))
        {
            var batch = request.BatchLabel.Trim();
            query = query.Where(s => s.BatchLabel.Contains(batch));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(s =>
                s.StudentIdNumber.Contains(term) ||
                (s.RollNumber != null && s.RollNumber.Contains(term)) ||
                s.FirstName.Contains(term) ||
                s.LastName.Contains(term) ||
                s.Email.Contains(term) ||
                s.PhoneNumber.Contains(term));
        }

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var desc = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "studentid" or "studentidnumber" => desc ? query.OrderByDescending(s => s.StudentIdNumber) : query.OrderBy(s => s.StudentIdNumber),
            "name" or "firstname" => desc ? query.OrderByDescending(s => s.FirstName).ThenByDescending(s => s.LastName) : query.OrderBy(s => s.FirstName).ThenBy(s => s.LastName),
            "cgpa" or "cumulativegpa" => desc ? query.OrderByDescending(s => s.CumulativeGpa) : query.OrderBy(s => s.CumulativeGpa),
            "attendance" or "attendancepercentage" => desc ? query.OrderByDescending(s => s.AttendancePercentage) : query.OrderBy(s => s.AttendancePercentage),
            "year" or "currentyearofstudy" => desc ? query.OrderByDescending(s => s.CurrentYearOfStudy) : query.OrderBy(s => s.CurrentYearOfStudy),
            _ => desc ? query.OrderByDescending(s => s.CreatedAtUtc) : query.OrderBy(s => s.CreatedAtUtc)
        };

        var rows = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = await MapStudentListItemsAsync(rows, tenantId, cancellationToken);
        return new PagedResponse<StudentListItemDto>(items, pageNumber, pageSize, total);
    }

    public async Task<StudentAnalyticsDto> GetAnalyticsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == tenantId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("College", tenantId);

        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .Select(s => new
            {
                s.Id,
                s.CourseId,
                s.CurrentYearOfStudy,
                s.Status,
                s.IsHostelResident,
                s.UsesTransport,
                s.AttendancePercentage,
                s.CumulativeGpa
            })
            .ToListAsync(cancellationToken);

        var courses = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var openRequests = await dbContext.StudentRequests.AsNoTracking()
            .CountAsync(r => r.TenantId == tenantId && (r.Status == StudentRequestStatus.Submitted || r.Status == StudentRequestStatus.InReview), cancellationToken);

        var openDisciplinary = await dbContext.StudentDisciplinaryRecords.AsNoTracking()
            .CountAsync(d => d.TenantId == tenantId && (d.Status == DisciplinaryStatus.Open || d.Status == DisciplinaryStatus.UnderInvestigation || d.Status == DisciplinaryStatus.Appealed), cancellationToken);

        var byStatus = Enum.GetValues<StudentStatus>()
            .Select(st => new StatusCountDto(st, st.ToString(), students.Count(s => s.Status == st)))
            .Where(x => x.Count > 0)
            .ToArray();

        var byCourse = students
            .GroupBy(s => s.CourseId)
            .Select(g => new CourseStudentCountDto(
                g.Key,
                courses.GetValueOrDefault(g.Key, "Course"),
                g.Count()))
            .OrderByDescending(x => x.Count)
            .ToArray();

        var byYear = students
            .GroupBy(s => s.CurrentYearOfStudy)
            .OrderBy(g => g.Key)
            .Select(g => new YearStudentCountDto(g.Key, $"Year {g.Key}", g.Count()))
            .ToArray();

        var avgAttendance = students.Count > 0 ? Math.Round(students.Average(s => s.AttendancePercentage), 2) : 0m;
        var avgGpa = students.Count > 0 ? Math.Round(students.Average(s => s.CumulativeGpa), 2) : 0m;

        return new StudentAnalyticsDto(
            college.Id,
            college.Name,
            students.Count,
            students.Count(s => s.Status == StudentStatus.Active),
            students.Count(s => s.Status == StudentStatus.Suspended),
            students.Count(s => s.Status is StudentStatus.Withdrawn or StudentStatus.TransferredOut),
            students.Count(s => s.Status == StudentStatus.Alumni),
            students.Count(s => s.IsHostelResident),
            students.Count(s => s.UsesTransport),
            openRequests,
            openDisciplinary,
            avgAttendance,
            avgGpa,
            byStatus,
            byCourse,
            byYear);
    }

    public async Task<StudentDetailDto> GetStudentDetailAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, studentId, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> CreateStudentAsync(
        CreateStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await usageLimitService.EnsureWithinLimitAsync(tenantId, UsageResourceType.Students, 1, cancellationToken);
        await ValidateAcademicReferencesAsync(
            tenantId, request.CampusId, request.DepartmentId, request.AcademicProgramId,
            request.CourseId, request.BranchId, request.AcademicYearId, request.CurrentSemesterId,
            request.SectionId, request.UserId, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var studentIdNumber = string.IsNullOrWhiteSpace(request.StudentIdNumber)
            ? await GenerateStudentIdNumberAsync(tenantId, request.AdmissionDate.Year, cancellationToken)
            : request.StudentIdNumber.Trim().ToUpperInvariant();

        if (await dbContext.Students.AnyAsync(s => s.TenantId == tenantId && s.StudentIdNumber == studentIdNumber, cancellationToken))
        {
            throw new ConflictException($"Student ID '{studentIdNumber}' already exists in this college.");
        }

        var student = Student.Create(
            tenantId,
            studentIdNumber,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.DateOfBirth,
            request.Gender,
            request.BloodGroup,
            request.Nationality ?? "Domestic",
            request.ReservationCategory,
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.State,
            request.Country,
            request.PostalCode,
            request.CampusId,
            request.DepartmentId,
            request.AcademicProgramId,
            request.CourseId,
            request.BranchId,
            request.AcademicYearId,
            request.CurrentSemesterId,
            request.SectionId,
            request.CurrentYearOfStudy,
            request.BatchLabel,
            request.AdmissionDate,
            request.ExpectedGraduationDate,
            request.EnrollmentType ?? "Regular",
            request.RollNumber,
            null,
            request.UserId,
            now);

        dbContext.Students.Add(student);
        dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
            tenantId,
            student.Id,
            LifecycleActionType.Enrolled,
            "Student Created",
            $"Created SIS student profile '{student.FullName}' ({student.StudentIdNumber}).",
            null,
            StudentStatus.Active.ToString(),
            currentUserService.Email ?? "Registrar",
            now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync(
            "STUDENT_CREATED",
            nameof(Student),
            student.Id.ToString(),
            new { student.StudentIdNumber, student.Email },
            tenantId,
            cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> UpdatePersonalInfoAsync(
        Guid studentId,
        UpdateStudentPersonalRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        student.UpdatePersonalInfo(
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.PhoneNumber,
            request.AlternatePhone,
            request.DateOfBirth,
            request.Gender,
            request.BloodGroup,
            request.Nationality,
            request.ReservationCategory,
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.State,
            request.Country,
            request.PostalCode,
            request.PhotoUrl);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_PERSONAL_UPDATED", nameof(Student), student.Id.ToString(), new { student.StudentIdNumber }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> UpdateEnrollmentAsync(
        Guid studentId,
        UpdateStudentEnrollmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        await ValidateAcademicReferencesAsync(
            tenantId, request.CampusId, request.DepartmentId, request.AcademicProgramId,
            request.CourseId, request.BranchId, request.AcademicYearId, request.CurrentSemesterId,
            request.SectionId, null, cancellationToken);

        student.UpdateEnrollment(
            request.RollNumber,
            request.CampusId,
            request.DepartmentId,
            request.AcademicProgramId,
            request.CourseId,
            request.BranchId,
            request.AcademicYearId,
            request.CurrentSemesterId,
            request.SectionId,
            request.CurrentYearOfStudy,
            request.BatchLabel,
            request.ExpectedGraduationDate,
            request.EnrollmentType);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_ENROLLMENT_UPDATED", nameof(Student), student.Id.ToString(), new { student.StudentIdNumber, student.CourseId, student.CurrentYearOfStudy }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> UpdateCampusServicesAsync(
        Guid studentId,
        UpdateStudentCampusServicesRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        student.UpdateCampusServices(
            request.IsHostelResident,
            request.HostelBlockName,
            request.HostelRoomNumber,
            request.HostelBedNumber,
            request.HostelWardenName,
            request.HostelWardenPhone,
            request.HostelFeeStatus,
            request.UsesTransport,
            request.TransportRouteName,
            request.TransportBusNumber,
            request.TransportPickupStop,
            request.TransportPickupTime,
            request.TransportDriverName,
            request.TransportDriverPhone,
            request.TransportPassNumber);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_SERVICES_UPDATED", nameof(Student), student.Id.ToString(), new { student.IsHostelResident, student.UsesTransport }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task<StudentDetailDto> LinkUserAsync(
        Guid studentId,
        LinkStudentUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        if (request.UserId.HasValue)
        {
            var userExists = await dbContext.Users.IgnoreQueryFilters()
                .AnyAsync(u => u.Id == request.UserId.Value && !u.IsDeleted && u.TenantId == tenantId, cancellationToken);
            if (!userExists)
            {
                throw new NotFoundException("TenantUser", request.UserId.Value);
            }

            var usedElsewhere = await dbContext.Students
                .AnyAsync(s => s.TenantId == tenantId && s.Id != studentId && s.UserId == request.UserId.Value, cancellationToken);
            if (usedElsewhere)
            {
                throw new ConflictException("Selected portal user account is already linked to another student.");
            }
        }

        student.LinkUser(request.UserId);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_USER_LINKED", nameof(Student), student.Id.ToString(), new { request.UserId }, tenantId, cancellationToken: cancellationToken);

        return await StudentMappingHelpers.BuildStudentDetailAsync(dbContext, student.Id, tenantId, cancellationToken);
    }

    public async Task DeleteStudentAsync(
        Guid studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        student.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_DELETED", nameof(Student), student.Id.ToString(), new { student.StudentIdNumber }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<StudentGuardianDto> UpsertGuardianAsync(
        Guid studentId,
        UpsertStudentGuardianRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureStudentExistsAsync(studentId, tenantId, cancellationToken);

        StudentGuardian entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.StudentGuardians
                .FirstOrDefaultAsync(g => g.Id == request.Id.Value && g.StudentId == studentId && g.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(StudentGuardian), request.Id.Value);

            entity.Update(
                request.FullName, request.Relationship, request.PhoneNumber, request.Email,
                request.Occupation, request.Address, request.IsPrimaryGuardian, request.ReceivesPortalNotifications);
        }
        else
        {
            entity = StudentGuardian.Create(
                tenantId, studentId, request.FullName, request.Relationship, request.PhoneNumber,
                request.Email, request.Occupation, request.Address, request.IsPrimaryGuardian, request.ReceivesPortalNotifications);
            dbContext.StudentGuardians.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_GUARDIAN_SAVED", nameof(StudentGuardian), entity.Id.ToString(), new { studentId, entity.FullName }, tenantId, cancellationToken: cancellationToken);

        return new StudentGuardianDto(
            entity.Id, entity.FullName, entity.Relationship, entity.PhoneNumber, entity.Email,
            entity.Occupation, entity.Address, entity.IsPrimaryGuardian, entity.ReceivesPortalNotifications);
    }

    public async Task DeleteGuardianAsync(
        Guid studentId,
        Guid guardianId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentGuardians
            .FirstOrDefaultAsync(g => g.Id == guardianId && g.StudentId == studentId && g.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentGuardian), guardianId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<StudentEmergencyContactDto> UpsertEmergencyContactAsync(
        Guid studentId,
        UpsertStudentEmergencyContactRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureStudentExistsAsync(studentId, tenantId, cancellationToken);

        StudentEmergencyContact entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.StudentEmergencyContacts
                .FirstOrDefaultAsync(c => c.Id == request.Id.Value && c.StudentId == studentId && c.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(StudentEmergencyContact), request.Id.Value);

            entity.Update(
                request.ContactName, request.Relationship, request.PrimaryPhone, request.SecondaryPhone,
                request.Email, request.Address, request.PriorityOrder);
        }
        else
        {
            entity = StudentEmergencyContact.Create(
                tenantId, studentId, request.ContactName, request.Relationship, request.PrimaryPhone,
                request.SecondaryPhone, request.Email, request.Address, request.PriorityOrder);
            dbContext.StudentEmergencyContacts.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_EMERGENCY_CONTACT_SAVED", nameof(StudentEmergencyContact), entity.Id.ToString(), new { studentId, entity.ContactName }, tenantId, cancellationToken: cancellationToken);

        return new StudentEmergencyContactDto(
            entity.Id, entity.ContactName, entity.Relationship, entity.PrimaryPhone,
            entity.SecondaryPhone, entity.Email, entity.Address, entity.PriorityOrder);
    }

    public async Task DeleteEmergencyContactAsync(
        Guid studentId,
        Guid contactId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentEmergencyContacts
            .FirstOrDefaultAsync(c => c.Id == contactId && c.StudentId == studentId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentEmergencyContact), contactId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<StudentAcademicHistoryDto> UpsertAcademicHistoryAsync(
        Guid studentId,
        UpsertStudentAcademicHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureStudentExistsAsync(studentId, tenantId, cancellationToken);

        StudentAcademicHistory entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.StudentAcademicHistories
                .FirstOrDefaultAsync(h => h.Id == request.Id.Value && h.StudentId == studentId && h.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(StudentAcademicHistory), request.Id.Value);

            entity.Update(
                request.QualificationLevel, request.InstitutionName, request.BoardOrUniversity,
                request.PassingYear, request.PercentageOrGpa, request.GradeOrDivision,
                request.RollOrRegistrationNumber, request.Remarks);
        }
        else
        {
            entity = StudentAcademicHistory.Create(
                tenantId, studentId, request.QualificationLevel, request.InstitutionName, request.BoardOrUniversity,
                request.PassingYear, request.PercentageOrGpa, request.GradeOrDivision,
                request.RollOrRegistrationNumber, request.Remarks);
            dbContext.StudentAcademicHistories.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_ACADEMIC_HISTORY_SAVED", nameof(StudentAcademicHistory), entity.Id.ToString(), new { studentId, entity.QualificationLevel }, tenantId, cancellationToken: cancellationToken);

        return new StudentAcademicHistoryDto(
            entity.Id, entity.QualificationLevel, entity.InstitutionName, entity.BoardOrUniversity,
            entity.PassingYear, entity.PercentageOrGpa, entity.GradeOrDivision,
            entity.RollOrRegistrationNumber, entity.Remarks);
    }

    public async Task DeleteAcademicHistoryAsync(
        Guid studentId,
        Guid historyId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentAcademicHistories
            .FirstOrDefaultAsync(h => h.Id == historyId && h.StudentId == studentId && h.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentAcademicHistory), historyId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<StudentDocumentDto> UploadDocumentAsync(
        Guid studentId,
        Guid? collegeId,
        string documentCategory,
        string documentName,
        DateOnly? expiresOn,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureStudentExistsAsync(studentId, tenantId, cancellationToken);
        await usageLimitService.EnsureWithinLimitAsync(tenantId, UsageResourceType.StorageMb, 1, cancellationToken);

        var stored = await fileStorage.SaveAsync(tenantId, "student-documents", fileName, contentType, content, cancellationToken);
        var doc = StudentDocument.Create(
            tenantId,
            studentId,
            documentCategory,
            documentName,
            stored.FileName,
            stored.StorageKey,
            stored.ContentType,
            stored.SizeBytes,
            expiresOn);

        dbContext.StudentDocuments.Add(doc);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_DOCUMENT_UPLOADED", nameof(StudentDocument), doc.Id.ToString(), new { studentId, doc.DocumentCategory, doc.FileName }, tenantId, cancellationToken: cancellationToken);

        return new StudentDocumentDto(
            doc.Id, doc.DocumentCategory, doc.DocumentName, doc.FileName, doc.ContentType,
            doc.SizeBytes, doc.Status, doc.VerificationNotes, doc.VerifiedBy,
            doc.VerifiedAtUtc, doc.ExpiresOn, doc.CreatedAtUtc);
    }

    public async Task<StudentDocumentDto> VerifyDocumentAsync(
        Guid documentId,
        VerifyStudentDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.StudentDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentDocument), documentId);

        doc.Review(request.Status, request.VerificationNotes, currentUserService.Email ?? "Registrar", dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_DOCUMENT_VERIFIED", nameof(StudentDocument), doc.Id.ToString(), new { doc.Status }, tenantId, cancellationToken: cancellationToken);

        return new StudentDocumentDto(
            doc.Id, doc.DocumentCategory, doc.DocumentName, doc.FileName, doc.ContentType,
            doc.SizeBytes, doc.Status, doc.VerificationNotes, doc.VerifiedBy,
            doc.VerifiedAtUtc, doc.ExpiresOn, doc.CreatedAtUtc);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> DownloadDocumentAsync(
        Guid documentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.StudentDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentDocument), documentId);

        var stored = await fileStorage.OpenReadAsync(tenantId, doc.StorageKey, cancellationToken);
        return (stored.Content, doc.FileName, doc.ContentType);
    }

    public async Task DeleteDocumentAsync(
        Guid documentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.StudentDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentDocument), documentId);

        await fileStorage.DeleteAsync(tenantId, doc.StorageKey, cancellationToken);
        doc.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<StudentIdCardDto> IssueIdCardAsync(
        Guid studentId,
        IssueStudentIdCardRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var activeCards = await dbContext.StudentIdCards
            .Where(c => c.StudentId == studentId && c.TenantId == tenantId && c.Status == IdCardStatus.Active)
            .ToListAsync(cancellationToken);
        foreach (var existing in activeCards)
        {
            existing.UpdateStatus(IdCardStatus.Reissued, "Superseded by newly issued ID card");
        }

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var validUntil = request.ValidUntil ?? student.ExpectedGraduationDate ?? today.AddYears(4);
        var sequence = await dbContext.StudentIdCards.IgnoreQueryFilters()
            .CountAsync(c => c.TenantId == tenantId, cancellationToken) + 1;
        var cardNumber = $"IDC-{today.Year}-{sequence:D5}";
        var qrPayload = $"COLLEGEERP|SIS|{tenantId:N}|{student.StudentIdNumber}|{cardNumber}";

        var card = StudentIdCard.Create(
            tenantId,
            studentId,
            cardNumber,
            qrPayload,
            today,
            validUntil,
            request.Reason ?? "Official Student Identity Card",
            currentUserService.Email ?? "Registrar");

        dbContext.StudentIdCards.Add(card);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_ID_CARD_ISSUED", nameof(StudentIdCard), card.Id.ToString(), new { studentId, cardNumber }, tenantId, cancellationToken: cancellationToken);

        return new StudentIdCardDto(
            card.Id, card.CardNumber, card.QrPayload, card.IssuedOn, card.ValidUntil,
            card.Status, card.Reason, card.IssuedBy);
    }

    public async Task<StudentIdCardDto> UpdateIdCardStatusAsync(
        Guid cardId,
        UpdateStudentIdCardStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var card = await dbContext.StudentIdCards
            .FirstOrDefaultAsync(c => c.Id == cardId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentIdCard), cardId);

        card.UpdateStatus(request.Status, request.Reason);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("STUDENT_ID_CARD_UPDATED", nameof(StudentIdCard), card.Id.ToString(), new { card.Status }, tenantId, cancellationToken: cancellationToken);

        return new StudentIdCardDto(
            card.Id, card.CardNumber, card.QrPayload, card.IssuedOn, card.ValidUntil,
            card.Status, card.Reason, card.IssuedBy);
    }

    public async Task<BulkImportResultDto> BulkImportStudentsAsync(
        Guid? collegeId,
        Stream csvStream,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var errors = new List<BulkImportRowErrorDto>();
        var createdCount = 0;

        var courses = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var academicYears = await dbContext.AcademicYears.AsNoTracking()
            .Where(y => y.TenantId == tenantId)
            .ToDictionaryAsync(y => y.Code, y => y.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var existingIds = (await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .Select(s => s.StudentIdNumber)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = dateTimeProvider.UtcNow;
        var seq = existingIds.Count;

        foreach (var row in rows)
        {
            var firstName = row.Get("FirstName");
            var lastName = row.Get("LastName");
            var email = row.Get("Email");
            var courseCode = row.Get("CourseCode");
            var yearCode = row.Get("AcademicYearCode");

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(courseCode))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, email, "FirstName, LastName, Email, and CourseCode are required."));
                continue;
            }

            if (!courses.TryGetValue(courseCode, out var courseId))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, courseCode, $"CourseCode '{courseCode}' was not found."));
                continue;
            }

            var academicYearId = !string.IsNullOrWhiteSpace(yearCode) && academicYears.TryGetValue(yearCode, out var ayId)
                ? ayId
                : academicYears.Values.FirstOrDefault();

            if (academicYearId == Guid.Empty)
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, yearCode, "No matching AcademicYear found."));
                continue;
            }

            await usageLimitService.EnsureWithinLimitAsync(tenantId, UsageResourceType.Students, 1, cancellationToken);

            var studentIdNumber = row.Get("StudentIdNumber");
            if (string.IsNullOrWhiteSpace(studentIdNumber))
            {
                seq++;
                studentIdNumber = $"STU-{now.Year}-{seq:D5}";
            }
            else
            {
                studentIdNumber = studentIdNumber.Trim().ToUpperInvariant();
            }

            if (!existingIds.Add(studentIdNumber))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, studentIdNumber, $"Duplicate StudentIdNumber '{studentIdNumber}'."));
                continue;
            }

            var dob = DateOnly.TryParse(row.Get("DateOfBirth"), out var parsedDob)
                ? parsedDob
                : new DateOnly(2005, 1, 1);
            var gender = Enum.TryParse<StudentGender>(row.Get("Gender"), true, out var parsedGender)
                ? parsedGender
                : StudentGender.Unspecified;
            var yearOfStudy = row.GetInt("YearOfStudy", 1);
            var batchLabel = row.Get("BatchLabel", $"{now.Year}-{now.Year + 4}");

            var student = Student.Create(
                tenantId,
                studentIdNumber,
                firstName,
                null,
                lastName,
                email,
                row.Get("PhoneNumber", "0000000000"),
                dob,
                gender,
                null,
                "Domestic",
                null,
                row.Get("Address", "Campus Address"),
                null,
                row.Get("City", "City"),
                row.Get("State", "State"),
                row.Get("Country", "Country"),
                null,
                null,
                null,
                null,
                courseId,
                null,
                academicYearId,
                null,
                null,
                yearOfStudy,
                batchLabel,
                DateOnly.FromDateTime(now.UtcDateTime),
                null,
                "Regular",
                row.Get("RollNumber"),
                null,
                null,
                now);

            dbContext.Students.Add(student);
            createdCount++;
        }

        if (createdCount > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogger.LogAsync("STUDENTS_BULK_IMPORTED", nameof(Student), tenantId.ToString(), new { createdCount }, tenantId, cancellationToken: cancellationToken);
        }

        return new BulkImportResultDto(rows.Count, createdCount, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportStudentsAsync(
        StudentFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var list = await GetStudentsAsync(request with { PageNumber = 1, PageSize = 100 }, cancellationToken);
        var headers = new[]
        {
            "Student ID", "Roll Number", "Full Name", "Email", "Phone",
            "Course", "Branch", "Academic Year", "Year", "Batch",
            "CGPA", "Attendance %", "Credits", "Status"
        };

        var rows = list.Items.Select(s => (IReadOnlyList<object?>)
        [
            s.StudentIdNumber, s.RollNumber ?? "-", s.FullName, s.Email, s.PhoneNumber,
            s.CourseName, s.BranchName ?? "-", s.AcademicYearName, s.CurrentYearOfStudy, s.BatchLabel,
            s.CumulativeGpa, s.AttendancePercentage, s.TotalCreditsEarned, s.Status.ToString()
        ]).ToList();

        return XlsxWorkbookBuilder.Build("students-directory.xlsx", "Students", headers, rows);
    }

    private async Task<List<StudentListItemDto>> MapStudentListItemsAsync(
        IReadOnlyList<Student> students,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var courses = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var years = await dbContext.AcademicYears.AsNoTracking()
            .Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var semesters = await dbContext.Semesters.AsNoTracking()
            .Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var sections = await dbContext.Sections.AsNoTracking()
            .Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return students.Select(s => new StudentListItemDto(
            s.Id,
            s.TenantId,
            s.StudentIdNumber,
            s.RollNumber,
            s.FullName,
            s.FirstName,
            s.LastName,
            s.Email,
            s.PhoneNumber,
            s.CourseId,
            courses.GetValueOrDefault(s.CourseId, "Course"),
            s.BranchId,
            s.BranchId.HasValue ? branches.GetValueOrDefault(s.BranchId.Value) : null,
            s.AcademicYearId,
            years.GetValueOrDefault(s.AcademicYearId, string.Empty),
            s.CurrentSemesterId,
            s.CurrentSemesterId.HasValue ? semesters.GetValueOrDefault(s.CurrentSemesterId.Value) : null,
            s.SectionId,
            s.SectionId.HasValue ? sections.GetValueOrDefault(s.SectionId.Value) : null,
            s.CurrentYearOfStudy,
            s.BatchLabel,
            s.CumulativeGpa,
            s.AttendancePercentage,
            s.TotalCreditsEarned,
            s.Status,
            s.IsHostelResident,
            s.UsesTransport,
            s.UserId,
            s.AdmissionDate)).ToList();
    }

    private async Task<string> GenerateStudentIdNumberAsync(Guid tenantId, int year, CancellationToken cancellationToken)
    {
        var count = await dbContext.Students.IgnoreQueryFilters()
            .CountAsync(s => s.TenantId == tenantId, cancellationToken) + 1;
        string candidate;
        do
        {
            candidate = $"STU-{year}-{count:D5}";
            count++;
        }
        while (await dbContext.Students.IgnoreQueryFilters()
            .AnyAsync(s => s.TenantId == tenantId && s.StudentIdNumber == candidate, cancellationToken));

        return candidate;
    }

    private async Task EnsureStudentExistsAsync(Guid studentId, Guid tenantId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Students.AnyAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException(nameof(Student), studentId);
        }
    }

    private async Task ValidateAcademicReferencesAsync(
        Guid tenantId,
        Guid? campusId,
        Guid? departmentId,
        Guid? programId,
        Guid courseId,
        Guid? branchId,
        Guid academicYearId,
        Guid? semesterId,
        Guid? sectionId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        if (campusId.HasValue && !await dbContext.Campuses.IgnoreQueryFilters().AnyAsync(c => c.Id == campusId.Value && c.TenantId == tenantId && !c.IsDeleted, cancellationToken))
            throw new NotFoundException(nameof(Campus), campusId.Value);

        if (departmentId.HasValue && !await dbContext.Departments.AnyAsync(d => d.Id == departmentId.Value && d.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Department), departmentId.Value);

        if (programId.HasValue && !await dbContext.AcademicPrograms.AnyAsync(p => p.Id == programId.Value && p.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicProgram), programId.Value);

        if (!await dbContext.Courses.AnyAsync(c => c.Id == courseId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Course), courseId);

        if (branchId.HasValue && !await dbContext.Branches.AnyAsync(b => b.Id == branchId.Value && b.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Branch), branchId.Value);

        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == academicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), academicYearId);

        if (semesterId.HasValue && !await dbContext.Semesters.AnyAsync(s => s.Id == semesterId.Value && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Semester), semesterId.Value);

        if (sectionId.HasValue && !await dbContext.Sections.AnyAsync(s => s.Id == sectionId.Value && s.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Section), sectionId.Value);

        if (userId.HasValue)
        {
            var userExists = await dbContext.Users.IgnoreQueryFilters()
                .AnyAsync(u => u.Id == userId.Value && !u.IsDeleted && u.TenantId == tenantId, cancellationToken);
            if (!userExists)
            {
                throw new NotFoundException("TenantUser", userId.Value);
            }
        }
    }
}
