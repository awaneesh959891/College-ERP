using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Faculty;

public sealed class FacultyMemberConfiguration : IEntityTypeConfiguration<FacultyMember>
{
    public void Configure(EntityTypeBuilder<FacultyMember> builder)
    {
        builder.ToTable("FacultyMembers", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EmployeeCode).IsRequired().HasMaxLength(40);
        builder.Property(x => x.FirstName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.MiddleName).HasMaxLength(80);
        builder.Property(x => x.LastName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
        builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(32);
        builder.Property(x => x.AlternatePhone).HasMaxLength(32);
        builder.Property(x => x.Gender).IsRequired().HasMaxLength(32);
        builder.Property(x => x.PhotoUrl).HasMaxLength(500);
        builder.Property(x => x.AddressLine1).IsRequired().HasMaxLength(300);
        builder.Property(x => x.City).IsRequired().HasMaxLength(80);
        builder.Property(x => x.State).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Country).IsRequired().HasMaxLength(80);
        builder.Property(x => x.PostalCode).HasMaxLength(24);
        builder.Property(x => x.Specialization).HasMaxLength(200);
        builder.Property(x => x.MaxWeeklyHours).HasPrecision(5, 2);
        builder.Property(x => x.OfficeLocation).HasMaxLength(120);
        builder.Property(x => x.StatusReason).HasMaxLength(500);

        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Campus>()
            .WithMany()
            .HasForeignKey(x => x.CampusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(x => x.PrimaryDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.EmployeeCode })
            .IsUnique()
            .HasDatabaseName("IX_FacultyMembers_Tenant_EmployeeCode");

        builder.HasIndex(x => new { x.TenantId, x.Email })
            .HasDatabaseName("IX_FacultyMembers_Tenant_Email");

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_FacultyMembers_UserId");
    }
}

public sealed class FacultyQualificationConfiguration : IEntityTypeConfiguration<FacultyQualification>
{
    public void Configure(EntityTypeBuilder<FacultyQualification> builder)
    {
        builder.ToTable("FacultyQualifications", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DegreeName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.FieldOfStudy).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Institution).IsRequired().HasMaxLength(200);
        builder.Property(x => x.UniversityOrBoard).HasMaxLength(160);
        builder.Property(x => x.GradeOrHonors).HasMaxLength(80);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId })
            .HasDatabaseName("IX_FacultyQualifications_Tenant_Faculty");
    }
}

public sealed class FacultyEmploymentHistoryConfiguration : IEntityTypeConfiguration<FacultyEmploymentHistory>
{
    public void Configure(EntityTypeBuilder<FacultyEmploymentHistory> builder)
    {
        builder.ToTable("FacultyEmploymentHistories", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizationName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.RoleTitle).IsRequired().HasMaxLength(120);
        builder.Property(x => x.DepartmentName).HasMaxLength(120);
        builder.Property(x => x.Responsibilities).HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId })
            .HasDatabaseName("IX_FacultyEmploymentHistories_Tenant_Faculty");
    }
}

public sealed class FacultyDepartmentAssignmentConfiguration : IEntityTypeConfiguration<FacultyDepartmentAssignment>
{
    public void Configure(EntityTypeBuilder<FacultyDepartmentAssignment> builder)
    {
        builder.ToTable("FacultyDepartmentAssignments", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RoleTitle).IsRequired().HasMaxLength(80);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId })
            .HasDatabaseName("IX_FacultyDepartmentAssignments_Tenant_Faculty");
    }
}

public sealed class FacultyDocumentConfiguration : IEntityTypeConfiguration<FacultyDocument>
{
    public void Configure(EntityTypeBuilder<FacultyDocument> builder)
    {
        builder.ToTable("FacultyDocuments", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DocumentCategory).IsRequired().HasMaxLength(80);
        builder.Property(x => x.DocumentName).IsRequired().HasMaxLength(160);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(260);
        builder.Property(x => x.StorageKey).IsRequired().HasMaxLength(500);
        builder.Property(x => x.ContentType).IsRequired().HasMaxLength(128);
        builder.Property(x => x.VerificationNotes).HasMaxLength(500);
        builder.Property(x => x.VerifiedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId })
            .HasDatabaseName("IX_FacultyDocuments_Tenant_Faculty");
    }
}

public sealed class FacultySubjectAllocationConfiguration : IEntityTypeConfiguration<FacultySubjectAllocation>
{
    public void Configure(EntityTypeBuilder<FacultySubjectAllocation> builder)
    {
        builder.ToTable("FacultySubjectAllocations", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.WeeklyHours).HasPrecision(5, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Subject>()
            .WithMany()
            .HasForeignKey(x => x.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.AcademicYearId, x.SubjectId, x.SectionId })
            .IsUnique()
            .HasDatabaseName("IX_FacultySubjectAlloc_Unique");
    }
}

public sealed class FacultyClassAllocationConfiguration : IEntityTypeConfiguration<FacultyClassAllocation>
{
    public void Configure(EntityTypeBuilder<FacultyClassAllocation> builder)
    {
        builder.ToTable("FacultyClassAllocations", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RoleLabel).IsRequired().HasMaxLength(80);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Section>()
            .WithMany()
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.AcademicYearId, x.SectionId })
            .IsUnique()
            .HasDatabaseName("IX_FacultyClassAlloc_Unique");
    }
}

public sealed class FacultyTimetableSlotConfiguration : IEntityTypeConfiguration<FacultyTimetableSlot>
{
    public void Configure(EntityTypeBuilder<FacultyTimetableSlot> builder)
    {
        builder.ToTable("FacultyTimetableSlots", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.RoomLabel).HasMaxLength(64);
        builder.Property(x => x.SessionType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.DayOfWeek })
            .HasDatabaseName("IX_FacultyTimetable_Tenant_Faculty_Day");
    }
}

public sealed class FacultyExamResponsibilityConfiguration : IEntityTypeConfiguration<FacultyExamResponsibility>
{
    public void Configure(EntityTypeBuilder<FacultyExamResponsibility> builder)
    {
        builder.ToTable("FacultyExamResponsibilities", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExamName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.HallOrRoom).HasMaxLength(64);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.ExamDate })
            .HasDatabaseName("IX_FacultyExamDuties_Tenant_Faculty_Date");
    }
}

public sealed class FacultyAttendanceRecordConfiguration : IEntityTypeConfiguration<FacultyAttendanceRecord>
{
    public void Configure(EntityTypeBuilder<FacultyAttendanceRecord> builder)
    {
        builder.ToTable("FacultyAttendanceRecords", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.HoursWorked).HasPrecision(5, 2);
        builder.Property(x => x.Remarks).HasMaxLength(400);
        builder.Property(x => x.MarkedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.AttendanceDate })
            .IsUnique()
            .HasDatabaseName("IX_FacultyAttendance_Tenant_Faculty_Date");
    }
}

public sealed class FacultyLeaveRequestConfiguration : IEntityTypeConfiguration<FacultyLeaveRequest>
{
    public void Configure(EntityTypeBuilder<FacultyLeaveRequest> builder)
    {
        builder.ToTable("FacultyLeaveRequests", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.TotalDays).HasPrecision(5, 1);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.ReviewerComments).HasMaxLength(500);
        builder.Property(x => x.ReviewedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.RequestNumber)
            .IsUnique()
            .HasDatabaseName("IX_FacultyLeaveRequests_RequestNumber");

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.Status })
            .HasDatabaseName("IX_FacultyLeaveRequests_Tenant_Faculty_Status");
    }
}

public sealed class FacultySubstitutionConfiguration : IEntityTypeConfiguration<FacultySubstitution>
{
    public void Configure(EntityTypeBuilder<FacultySubstitution> builder)
    {
        builder.ToTable("FacultySubstitutions", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.RoomLabel).HasMaxLength(64);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.SubstituteNotes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.OriginalFacultyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.SubstituteFacultyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.SubstitutionDate })
            .HasDatabaseName("IX_FacultySubstitutions_Tenant_Date");
    }
}

public sealed class FacultyAnnouncementConfiguration : IEntityTypeConfiguration<FacultyAnnouncement>
{
    public void Configure(EntityTypeBuilder<FacultyAnnouncement> builder)
    {
        builder.ToTable("FacultyAnnouncements", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.MessageBody).IsRequired().HasMaxLength(4000);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Priority).IsRequired().HasMaxLength(24);
        builder.Property(x => x.PublishedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.TenantId, x.PublishedAtUtc })
            .HasDatabaseName("IX_FacultyAnnouncements_Tenant_Published");
    }
}

public sealed class FacultyPerformanceRecordConfiguration : IEntityTypeConfiguration<FacultyPerformanceRecord>
{
    public void Configure(EntityTypeBuilder<FacultyPerformanceRecord> builder)
    {
        builder.ToTable("FacultyPerformanceRecords", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReviewPeriodLabel).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Summary).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.Score).HasPrecision(6, 2);
        builder.Property(x => x.MaxScore).HasPrecision(6, 2);
        builder.Property(x => x.RatingLabel).HasMaxLength(40);
        builder.Property(x => x.ReviewedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.RecordedDate })
            .HasDatabaseName("IX_FacultyPerformance_Tenant_Faculty_Date");
    }
}

public sealed class ClassAttendanceSessionConfiguration : IEntityTypeConfiguration<ClassAttendanceSession>
{
    public void Configure(EntityTypeBuilder<ClassAttendanceSession> builder)
    {
        builder.ToTable("ClassAttendanceSessions", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TopicCovered).IsRequired().HasMaxLength(240);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>()
            .WithMany()
            .HasForeignKey(x => x.FacultyMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.SubjectId, x.SessionDate })
            .HasDatabaseName("IX_FacultyClassAttSessions_Tenant_Subject");
    }
}

public sealed class ClassAttendanceEntryConfiguration : IEntityTypeConfiguration<ClassAttendanceEntry>
{
    public void Configure(EntityTypeBuilder<ClassAttendanceEntry> builder)
    {
        builder.ToTable("ClassAttendanceEntries", "faculty");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Remarks).HasMaxLength(240);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ClassAttendanceSession>()
            .WithMany()
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.SessionId, x.StudentId })
            .IsUnique()
            .HasDatabaseName("IX_FacultyClassAttEntries_Session_Student");
    }
}
