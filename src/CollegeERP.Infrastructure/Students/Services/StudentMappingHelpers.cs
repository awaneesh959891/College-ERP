using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Students.Services;

internal static class StudentMappingHelpers
{
    public static async Task<StudentDetailDto> BuildStudentDetailAsync(
        CollegeErpDbContext dbContext,
        Guid studentId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), studentId);

        var campusName = student.CampusId.HasValue
            ? await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking()
                .Where(c => c.Id == student.CampusId.Value && c.TenantId == tenantId && !c.IsDeleted)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var departmentName = student.DepartmentId.HasValue
            ? await dbContext.Departments.AsNoTracking()
                .Where(d => d.Id == student.DepartmentId.Value && d.TenantId == tenantId)
                .Select(d => d.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var programName = student.AcademicProgramId.HasValue
            ? await dbContext.AcademicPrograms.AsNoTracking()
                .Where(p => p.Id == student.AcademicProgramId.Value && p.TenantId == tenantId)
                .Select(p => p.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var courseName = await dbContext.Courses.AsNoTracking()
            .Where(c => c.Id == student.CourseId && c.TenantId == tenantId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Course";

        var branchName = student.BranchId.HasValue
            ? await dbContext.Branches.AsNoTracking()
                .Where(b => b.Id == student.BranchId.Value && b.TenantId == tenantId)
                .Select(b => b.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var academicYearName = await dbContext.AcademicYears.AsNoTracking()
            .Where(y => y.Id == student.AcademicYearId && y.TenantId == tenantId)
            .Select(y => y.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        var semesterName = student.CurrentSemesterId.HasValue
            ? await dbContext.Semesters.AsNoTracking()
                .Where(s => s.Id == student.CurrentSemesterId.Value && s.TenantId == tenantId)
                .Select(s => s.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var sectionName = student.SectionId.HasValue
            ? await dbContext.Sections.AsNoTracking()
                .Where(s => s.Id == student.SectionId.Value && s.TenantId == tenantId)
                .Select(s => s.Name)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var linkedUserEmail = student.UserId.HasValue
            ? await dbContext.Users.IgnoreQueryFilters().AsNoTracking()
                .Where(u => u.Id == student.UserId.Value && !u.IsDeleted)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var guardians = await dbContext.StudentGuardians.AsNoTracking()
            .Where(g => g.StudentId == studentId && g.TenantId == tenantId)
            .OrderByDescending(g => g.IsPrimaryGuardian)
            .ThenBy(g => g.FullName)
            .Select(g => new StudentGuardianDto(
                g.Id, g.FullName, g.Relationship, g.PhoneNumber, g.Email,
                g.Occupation, g.Address, g.IsPrimaryGuardian, g.ReceivesPortalNotifications))
            .ToListAsync(cancellationToken);

        var emergencyContacts = await dbContext.StudentEmergencyContacts.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.TenantId == tenantId)
            .OrderBy(e => e.PriorityOrder)
            .ThenBy(e => e.ContactName)
            .Select(e => new StudentEmergencyContactDto(
                e.Id, e.ContactName, e.Relationship, e.PrimaryPhone, e.SecondaryPhone,
                e.Email, e.Address, e.PriorityOrder))
            .ToListAsync(cancellationToken);

        var academicHistories = await dbContext.StudentAcademicHistories.AsNoTracking()
            .Where(h => h.StudentId == studentId && h.TenantId == tenantId)
            .OrderByDescending(h => h.PassingYear)
            .Select(h => new StudentAcademicHistoryDto(
                h.Id, h.QualificationLevel, h.InstitutionName, h.BoardOrUniversity,
                h.PassingYear, h.PercentageOrGpa, h.GradeOrDivision,
                h.RollOrRegistrationNumber, h.Remarks))
            .ToListAsync(cancellationToken);

        var documents = await dbContext.StudentDocuments.AsNoTracking()
            .Where(d => d.StudentId == studentId && d.TenantId == tenantId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => new StudentDocumentDto(
                d.Id, d.DocumentCategory, d.DocumentName, d.FileName, d.ContentType,
                d.SizeBytes, d.Status, d.VerificationNotes, d.VerifiedBy,
                d.VerifiedAtUtc, d.ExpiresOn, d.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var idCards = await dbContext.StudentIdCards.AsNoTracking()
            .Where(c => c.StudentId == studentId && c.TenantId == tenantId)
            .OrderByDescending(c => c.IssuedOn)
            .ThenByDescending(c => c.CreatedAtUtc)
            .Select(c => new StudentIdCardDto(
                c.Id, c.CardNumber, c.QrPayload, c.IssuedOn, c.ValidUntil,
                c.Status, c.Reason, c.IssuedBy))
            .ToListAsync(cancellationToken);

        return new StudentDetailDto(
            student.Id,
            student.TenantId,
            student.UserId,
            linkedUserEmail,
            student.AdmissionApplicationId,
            student.StudentIdNumber,
            student.RollNumber,
            student.FirstName,
            student.MiddleName,
            student.LastName,
            student.FullName,
            student.Email,
            student.PhoneNumber,
            student.AlternatePhone,
            student.DateOfBirth,
            student.Gender,
            student.BloodGroup,
            student.Nationality,
            student.ReservationCategory,
            student.PhotoUrl,
            student.AddressLine1,
            student.AddressLine2,
            student.City,
            student.State,
            student.Country,
            student.PostalCode,
            student.CampusId,
            campusName,
            student.DepartmentId,
            departmentName,
            student.AcademicProgramId,
            programName,
            student.CourseId,
            courseName,
            student.BranchId,
            branchName,
            student.AcademicYearId,
            academicYearName,
            student.CurrentSemesterId,
            semesterName,
            student.SectionId,
            sectionName,
            student.CurrentYearOfStudy,
            student.BatchLabel,
            student.AdmissionDate,
            student.ExpectedGraduationDate,
            student.EnrollmentType,
            student.CumulativeGpa,
            student.AttendancePercentage,
            student.TotalCreditsEarned,
            student.Status,
            student.StatusReason,
            student.StatusChangedAtUtc,
            student.SuspendedUntilUtc,
            student.WithdrawalDate,
            student.AlumniGraduationDate,
            student.AlumniEmail,
            student.CurrentEmployer,
            student.TransferredToCollegeName,
            student.IsHostelResident,
            student.HostelBlockName,
            student.HostelRoomNumber,
            student.HostelBedNumber,
            student.HostelWardenName,
            student.HostelWardenPhone,
            student.HostelFeeStatus,
            student.UsesTransport,
            student.TransportRouteName,
            student.TransportBusNumber,
            student.TransportPickupStop,
            student.TransportPickupTime,
            student.TransportDriverName,
            student.TransportDriverPhone,
            student.TransportPassNumber,
            guardians,
            emergencyContacts,
            academicHistories,
            documents,
            idCards);
    }

    public static async Task RecalculateStudentStandingAsync(
        CollegeErpDbContext dbContext,
        Student student,
        CancellationToken cancellationToken)
    {
        var activeCourses = await dbContext.StudentCourseRegistrations
            .AsNoTracking()
            .Where(c => c.StudentId == student.Id &&
                        c.TenantId == student.TenantId &&
                        c.Status != RegistrationStatus.Dropped)
            .ToListAsync(cancellationToken);

        if (activeCourses.Count == 0)
        {
            return;
        }

        var attendanceItems = activeCourses.Where(c => c.AttendancePercentage.HasValue).ToList();
        var attendanceAvg = attendanceItems.Count > 0
            ? attendanceItems.Average(c => c.AttendancePercentage!.Value)
            : student.AttendancePercentage;

        var gradedItems = activeCourses.Where(c => c.GradePoints.HasValue).ToList();
        decimal cgpa = student.CumulativeGpa;
        if (gradedItems.Count > 0)
        {
            var creditSum = gradedItems.Sum(c => c.Credits > 0 ? c.Credits : 1m);
            cgpa = gradedItems.Sum(c => c.GradePoints!.Value * (c.Credits > 0 ? c.Credits : 1m)) / creditSum;
        }

        var completedCredits = activeCourses
            .Where(c => c.Status == RegistrationStatus.Completed || c.GradePoints is > 0m)
            .Sum(c => c.Credits);

        student.UpdateAcademicStanding(cgpa, attendanceAvg, completedCredits);
    }
}
