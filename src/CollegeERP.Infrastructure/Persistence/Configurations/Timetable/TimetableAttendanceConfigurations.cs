using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Timetable;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Timetable;

public sealed class TimetableScheduleConfiguration : IEntityTypeConfiguration<TimetableSchedule>
{
    public void Configure(EntityTypeBuilder<TimetableSchedule> builder)
    {
        builder.ToTable("TimetableSchedules", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.PublishedBy).HasMaxLength(128);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AcademicYear>().WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Semester>().WithMany().HasForeignKey(x => x.SemesterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Section>().WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_TimetableSchedules_Tenant_Code");
    }
}

public sealed class TimetableEntryConfiguration : IEntityTypeConfiguration<TimetableEntry>
{
    public void Configure(EntityTypeBuilder<TimetableEntry> builder)
    {
        builder.ToTable("TimetableEntries", "timetable");
        builder.HasKey(x => x.Id);
        builder.Ignore(x => x.DurationHours);

        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.RoomLabel).HasMaxLength(80);
        builder.Property(x => x.LabBatchLabel).HasMaxLength(40);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<TimetableSchedule>().WithMany().HasForeignKey(x => x.TimetableScheduleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.FacultyMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classroom>().WithMany().HasForeignKey(x => x.ClassroomId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.TimetableScheduleId, x.VersionNumber, x.DayOfWeek })
            .HasDatabaseName("IX_TimetableEntries_Schedule_Version_Day");
        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.DayOfWeek })
            .HasDatabaseName("IX_TimetableEntries_Faculty_Day");
        builder.HasIndex(x => new { x.TenantId, x.ClassroomId, x.DayOfWeek })
            .HasDatabaseName("IX_TimetableEntries_Room_Day");
    }
}

public sealed class TimetableVersionSnapshotConfiguration : IEntityTypeConfiguration<TimetableVersionSnapshot>
{
    public void Configure(EntityTypeBuilder<TimetableVersionSnapshot> builder)
    {
        builder.ToTable("TimetableVersionSnapshots", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SummaryNotes).IsRequired().HasMaxLength(500);
        builder.Property(x => x.SnapshotJson).IsRequired();
        builder.Property(x => x.CapturedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<TimetableSchedule>().WithMany().HasForeignKey(x => x.TimetableScheduleId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.TimetableScheduleId, x.VersionNumber })
            .HasDatabaseName("IX_TimetableVersionSnapshots_Schedule_Ver");
    }
}

public sealed class TimetableChangeLogConfiguration : IEntityTypeConfiguration<TimetableChangeLog>
{
    public void Configure(EntityTypeBuilder<TimetableChangeLog> builder)
    {
        builder.ToTable("TimetableChangeLogs", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Summary).IsRequired().HasMaxLength(500);
        builder.Property(x => x.PreviousDetails).HasMaxLength(500);
        builder.Property(x => x.NewDetails).HasMaxLength(500);
        builder.Property(x => x.ChangedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<TimetableSchedule>().WithMany().HasForeignKey(x => x.TimetableScheduleId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.TimetableScheduleId, x.ChangedAtUtc })
            .HasDatabaseName("IX_TimetableChangeLogs_Schedule_Time");
    }
}

public sealed class FacultyAvailabilitySlotConfiguration : IEntityTypeConfiguration<FacultyAvailabilitySlot>
{
    public void Configure(EntityTypeBuilder<FacultyAvailabilitySlot> builder)
    {
        builder.ToTable("FacultyAvailabilitySlots", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.PreferenceNote).HasMaxLength(300);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.FacultyMemberId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FacultyMemberId, x.DayOfWeek })
            .HasDatabaseName("IX_FacultyAvailabilitySlots_Faculty_Day");
    }
}

public sealed class TimetableSubstitutionConfiguration : IEntityTypeConfiguration<TimetableSubstitution>
{
    public void Configure(EntityTypeBuilder<TimetableSubstitution> builder)
    {
        builder.ToTable("TimetableSubstitutions", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OverrideRoomLabel).HasMaxLength(80);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<TimetableSchedule>().WithMany().HasForeignKey(x => x.TimetableScheduleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TimetableEntry>().WithMany().HasForeignKey(x => x.TimetableEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.OriginalFacultyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.SubstituteFacultyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classroom>().WithMany().HasForeignKey(x => x.OverrideClassroomId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.TimetableScheduleId, x.SubstitutionDate })
            .HasDatabaseName("IX_TimetableSubstitutions_Schedule_Date");
    }
}

public sealed class AttendanceRuleConfigConfiguration : IEntityTypeConfiguration<AttendanceRuleConfig>
{
    public void Configure(EntityTypeBuilder<AttendanceRuleConfig> builder)
    {
        builder.ToTable("AttendanceRuleConfigs", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RuleName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.MinimumAttendancePercentage).HasPrecision(5, 2);
        builder.Property(x => x.WarningThresholdPercentage).HasPrecision(5, 2);
        builder.Property(x => x.CriticalThresholdPercentage).HasPrecision(5, 2);
        builder.Property(x => x.LateCountWeight).HasPrecision(4, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.CourseId, x.IsActive })
            .HasDatabaseName("IX_AttendanceRuleConfigs_Tenant_Course");
    }
}

public sealed class AttendanceRegisterSessionConfiguration : IEntityTypeConfiguration<AttendanceRegisterSession>
{
    public void Configure(EntityTypeBuilder<AttendanceRegisterSession> builder)
    {
        builder.ToTable("AttendanceRegisterSessions", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TopicCovered).IsRequired().HasMaxLength(240);
        builder.Property(x => x.ApprovedBy).HasMaxLength(128);
        builder.Property(x => x.ApprovalNotes).HasMaxLength(500);
        builder.Property(x => x.QrCodeToken).HasMaxLength(128);
        builder.Property(x => x.QrTokenHash).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<TimetableEntry>().WithMany().HasForeignKey(x => x.TimetableEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AcademicYear>().WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Semester>().WithMany().HasForeignKey(x => x.SemesterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Section>().WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.FacultyMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classroom>().WithMany().HasForeignKey(x => x.ClassroomId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.SubjectId, x.SectionId, x.SessionDate, x.StartTime })
            .HasDatabaseName("IX_AttendanceRegisterSessions_SlotKey");
        builder.HasIndex(x => new { x.TenantId, x.QrCodeToken })
            .HasDatabaseName("IX_AttendanceRegisterSessions_QrToken");
    }
}

public sealed class AttendanceRegisterRecordConfiguration : IEntityTypeConfiguration<AttendanceRegisterRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRegisterRecord> builder)
    {
        builder.ToTable("AttendanceRegisterRecords", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.MarkedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.BiometricPunchId).HasMaxLength(80);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AttendanceRegisterSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentCourseRegistration>().WithMany().HasForeignKey(x => x.CourseRegistrationId).OnDelete(DeleteBehavior.Restrict);

        // Enforce no duplicate student attendance entries per session
        builder.HasIndex(x => new { x.TenantId, x.SessionId, x.StudentId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_AttendanceRegisterRecords_Tenant_Session_Student");
    }
}

public sealed class AttendanceCorrectionRequestConfiguration : IEntityTypeConfiguration<AttendanceCorrectionRequest>
{
    public void Configure(EntityTypeBuilder<AttendanceCorrectionRequest> builder)
    {
        builder.ToTable("AttendanceCorrectionRequests", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.SupportingNotes).HasMaxLength(1000);
        builder.Property(x => x.RequestedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ReviewedBy).HasMaxLength(128);
        builder.Property(x => x.ReviewerComments).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AttendanceRegisterSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AttendanceRegisterRecord>().WithMany().HasForeignKey(x => x.AttendanceRecordId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAtUtc })
            .HasDatabaseName("IX_AttendanceCorrectionRequests_Tenant_Status");
    }
}

public sealed class AttendanceShortageAlertConfiguration : IEntityTypeConfiguration<AttendanceShortageAlert>
{
    public void Configure(EntityTypeBuilder<AttendanceShortageAlert> builder)
    {
        builder.ToTable("AttendanceShortageAlerts", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CurrentPercentage).HasPrecision(5, 2);
        builder.Property(x => x.RequiredPercentage).HasPrecision(5, 2);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Semester>().WithMany().HasForeignKey(x => x.SemesterId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.SubjectId })
            .HasDatabaseName("IX_AttendanceShortageAlerts_Tenant_Student");
    }
}

public sealed class BiometricDeviceIntegrationConfiguration : IEntityTypeConfiguration<BiometricDeviceIntegration>
{
    public void Configure(EntityTypeBuilder<BiometricDeviceIntegration> builder)
    {
        builder.ToTable("BiometricDeviceIntegrations", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DeviceCode).IsRequired().HasMaxLength(40);
        builder.Property(x => x.DeviceName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.LocationLabel).IsRequired().HasMaxLength(120);
        builder.Property(x => x.EndpointUrl).HasMaxLength(300);
        builder.Property(x => x.ApiKeyHash).HasMaxLength(128);
        builder.Property(x => x.LastSyncMessage).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Classroom>().WithMany().HasForeignKey(x => x.ClassroomId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.DeviceCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_BiometricDeviceIntegrations_Tenant_Code");
    }
}

public sealed class BiometricPunchLogConfiguration : IEntityTypeConfiguration<BiometricPunchLog>
{
    public void Configure(EntityTypeBuilder<BiometricPunchLog> builder)
    {
        builder.ToTable("BiometricPunchLogs", "timetable");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExternalPunchId).IsRequired().HasMaxLength(80);
        builder.Property(x => x.PersonIdentifier).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Direction).IsRequired().HasMaxLength(16);
        builder.Property(x => x.ProcessingOutcome).IsRequired().HasMaxLength(300);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<BiometricDeviceIntegration>().WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.MatchedStudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AttendanceRegisterSession>().WithMany().HasForeignKey(x => x.MatchedSessionId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.DeviceId, x.ExternalPunchId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_BiometricPunchLogs_Device_PunchId");
    }
}
