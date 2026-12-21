using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Domain.Faculty;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Faculty.Services;

internal static class FacultyMappingHelpers
{
    public static async Task<FacultyDetailDto> BuildFacultyDetailAsync(
        CollegeErpDbContext dbContext,
        Guid facultyMemberId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var faculty = await dbContext.FacultyMembers.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        var campusName = faculty.CampusId.HasValue
            ? await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking()
                .Where(c => c.Id == faculty.CampusId.Value && c.TenantId == tenantId && !c.IsDeleted)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var departments = await dbContext.Departments.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var linkedUserEmail = faculty.UserId.HasValue
            ? await dbContext.Users.IgnoreQueryFilters().AsNoTracking()
                .Where(u => u.Id == faculty.UserId.Value && !u.IsDeleted)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var subjectHours = await dbContext.FacultySubjectAllocations.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.FacultyMemberId == facultyMemberId && s.IsActive)
            .SumAsync(s => s.WeeklyHours, cancellationToken);

        var slotList = await dbContext.FacultyTimetableSlots.AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.FacultyMemberId == facultyMemberId)
            .ToListAsync(cancellationToken);
        var timetableHours = slotList.Sum(t => t.DurationHours);
        var allocatedHours = Math.Max(subjectHours, timetableHours);

        var qualifications = await dbContext.FacultyQualifications.AsNoTracking()
            .Where(q => q.TenantId == tenantId && q.FacultyMemberId == facultyMemberId)
            .OrderByDescending(q => q.IsHighestQualification)
            .ThenByDescending(q => q.CompletionYear)
            .Select(q => new FacultyQualificationDto(
                q.Id, q.DegreeName, q.FieldOfStudy, q.Institution, q.UniversityOrBoard,
                q.CompletionYear, q.GradeOrHonors, q.IsHighestQualification))
            .ToListAsync(cancellationToken);

        var histories = await dbContext.FacultyEmploymentHistories.AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.FacultyMemberId == facultyMemberId)
            .OrderByDescending(h => h.IsCurrent)
            .ThenByDescending(h => h.StartDate)
            .Select(h => new FacultyEmploymentHistoryDto(
                h.Id, h.OrganizationName, h.RoleTitle, h.DepartmentName,
                h.StartDate, h.EndDate, h.IsCurrent, h.Responsibilities))
            .ToListAsync(cancellationToken);

        var deptAssignments = await dbContext.FacultyDepartmentAssignments.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.FacultyMemberId == facultyMemberId)
            .OrderByDescending(a => a.IsPrimary)
            .ThenByDescending(a => a.EffectiveFrom)
            .Select(a => new FacultyDepartmentAssignmentDto(
                a.Id, a.DepartmentId, departments.GetValueOrDefault(a.DepartmentId, "Department"),
                a.RoleTitle, a.IsPrimary, a.EffectiveFrom, a.EffectiveTo, a.IsActive))
            .ToListAsync(cancellationToken);

        var documents = await dbContext.FacultyDocuments.AsNoTracking()
            .Where(d => d.TenantId == tenantId && d.FacultyMemberId == facultyMemberId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => new FacultyDocumentDto(
                d.Id, d.DocumentCategory, d.DocumentName, d.FileName, d.ContentType,
                d.SizeBytes, d.Status, d.VerificationNotes, d.VerifiedBy,
                d.VerifiedAtUtc, d.ExpiresOn, d.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new FacultyDetailDto(
            faculty.Id,
            faculty.TenantId,
            faculty.UserId,
            linkedUserEmail,
            faculty.EmployeeCode,
            faculty.FirstName,
            faculty.MiddleName,
            faculty.LastName,
            faculty.FullName,
            faculty.Email,
            faculty.PhoneNumber,
            faculty.AlternatePhone,
            faculty.DateOfBirth,
            faculty.Gender,
            faculty.PhotoUrl,
            faculty.AddressLine1,
            faculty.City,
            faculty.State,
            faculty.Country,
            faculty.PostalCode,
            faculty.CampusId,
            campusName,
            faculty.PrimaryDepartmentId,
            faculty.PrimaryDepartmentId.HasValue ? departments.GetValueOrDefault(faculty.PrimaryDepartmentId.Value) : null,
            faculty.Designation,
            faculty.EmploymentType,
            faculty.Specialization,
            faculty.JoiningDate,
            faculty.ProbationEndDate,
            faculty.RelievingDate,
            faculty.MaxWeeklyHours,
            allocatedHours,
            faculty.OfficeLocation,
            faculty.Status,
            faculty.OnboardingCompleted,
            faculty.StatusReason,
            qualifications,
            histories,
            deptAssignments,
            documents);
    }
}
