using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Exams;

public sealed class GradingSystemConfiguration : IEntityTypeConfiguration<GradingSystem>
{
    public void Configure(EntityTypeBuilder<GradingSystem> builder)
    {
        builder.ToTable("GradingSystems", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ScaleMaxPoints).HasPrecision(5, 2);
        builder.Property(x => x.PassingPercentage).HasPrecision(5, 2);
        builder.Property(x => x.PassingGradePoints).HasPrecision(5, 2);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_GradingSystems_Tenant_Code");
    }
}

public sealed class GradingBandConfiguration : IEntityTypeConfiguration<GradingBand>
{
    public void Configure(EntityTypeBuilder<GradingBand> builder)
    {
        builder.ToTable("GradingBands", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.LetterGrade).IsRequired().HasMaxLength(8);
        builder.Property(x => x.MinPercentage).HasPrecision(5, 2);
        builder.Property(x => x.MaxPercentage).HasPrecision(5, 2);
        builder.Property(x => x.GradePoints).HasPrecision(5, 2);
        builder.Property(x => x.PerformanceLabel).HasMaxLength(80);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<GradingSystem>().WithMany().HasForeignKey(x => x.GradingSystemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.GradingSystemId, x.DisplayOrder }).HasDatabaseName("IX_GradingBands_System_Order");
    }
}

public sealed class ExamTypeConfigConfiguration : IEntityTypeConfiguration<ExamTypeConfig>
{
    public void Configure(EntityTypeBuilder<ExamTypeConfig> builder)
    {
        builder.ToTable("ExamTypeConfigs", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.DefaultWeightagePercentage).HasPrecision(5, 2);
        builder.Property(x => x.DefaultInternalMaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.DefaultExternalMaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.DefaultPracticalMaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.PassingPercentage).HasPrecision(5, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_ExamTypeConfigs_Tenant_Code");
    }
}

public sealed class ExamCycleConfiguration : IEntityTypeConfiguration<ExamCycle>
{
    public void Configure(EntityTypeBuilder<ExamCycle> builder)
    {
        builder.ToTable("ExamCycles", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(160);
        builder.Property(x => x.MinimumAttendanceForHallTicket).HasPrecision(5, 2);
        builder.Property(x => x.ResultsPublishedBy).HasMaxLength(128);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AcademicYear>().WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Semester>().WithMany().HasForeignKey(x => x.SemesterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamTypeConfig>().WithMany().HasForeignKey(x => x.ExamTypeConfigId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<GradingSystem>().WithMany().HasForeignKey(x => x.GradingSystemId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_ExamCycles_Tenant_Code");
    }
}

public sealed class ExamScheduleSlotConfiguration : IEntityTypeConfiguration<ExamScheduleSlot>
{
    public void Configure(EntityTypeBuilder<ExamScheduleSlot> builder)
    {
        builder.ToTable("ExamScheduleSlots", "exams");
        builder.HasKey(x => x.Id);
        builder.Ignore(x => x.TotalMaxMarks);

        builder.Property(x => x.SubjectCode).IsRequired().HasMaxLength(40);
        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.InternalMaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.ExternalMaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.PracticalMaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.PassingMarks).HasPrecision(6, 2);
        builder.Property(x => x.Instructions).HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<QuestionPaper>().WithMany().HasForeignKey(x => x.QuestionPaperId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ExamCycleId, x.ExamDate }).HasDatabaseName("IX_ExamScheduleSlots_Cycle_Date");
    }
}

public sealed class ExamHallAllocationConfiguration : IEntityTypeConfiguration<ExamHallAllocation>
{
    public void Configure(EntityTypeBuilder<ExamHallAllocation> builder)
    {
        builder.ToTable("ExamHallAllocations", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RoomLabel).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamScheduleSlot>().WithMany().HasForeignKey(x => x.ExamScheduleSlotId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classroom>().WithMany().HasForeignKey(x => x.ClassroomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.ChiefInvigilatorFacultyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.AssistantInvigilatorFacultyId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ExamScheduleSlotId, x.ClassroomId }).HasDatabaseName("IX_ExamHallAllocations_Slot_Room");
    }
}

public sealed class ExamSeatAssignmentConfiguration : IEntityTypeConfiguration<ExamSeatAssignment>
{
    public void Configure(EntityTypeBuilder<ExamSeatAssignment> builder)
    {
        builder.ToTable("ExamSeatAssignments", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SeatNumber).IsRequired().HasMaxLength(32);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamScheduleSlot>().WithMany().HasForeignKey(x => x.ExamScheduleSlotId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamHallAllocation>().WithMany().HasForeignKey(x => x.HallAllocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ExamScheduleSlotId, x.StudentId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_ExamSeatAssignments_Slot_Student");
    }
}

public sealed class ExamHallTicketConfiguration : IEntityTypeConfiguration<ExamHallTicket>
{
    public void Configure(EntityTypeBuilder<ExamHallTicket> builder)
    {
        builder.ToTable("ExamHallTickets", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TicketNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.AttendancePercentageAtIssue).HasPrecision(5, 2);
        builder.Property(x => x.IneligibilityReason).HasMaxLength(300);
        builder.Property(x => x.VerificationHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.IssuedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ExamCycleId, x.StudentId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_ExamHallTickets_Cycle_Student");
    }
}

public sealed class QuestionBankItemConfiguration : IEntityTypeConfiguration<QuestionBankItem>
{
    public void Configure(EntityTypeBuilder<QuestionBankItem> builder)
    {
        builder.ToTable("QuestionBankItems", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.UnitOrTopic).IsRequired().HasMaxLength(120);
        builder.Property(x => x.QuestionText).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.Marks).HasPrecision(6, 2);
        builder.Property(x => x.BloomsLevel).HasMaxLength(40);
        builder.Property(x => x.ModelAnswer).HasMaxLength(4000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FacultyMember>().WithMany().HasForeignKey(x => x.AuthoredByFacultyId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class QuestionPaperConfiguration : IEntityTypeConfiguration<QuestionPaper>
{
    public void Configure(EntityTypeBuilder<QuestionPaper> builder)
    {
        builder.ToTable("QuestionPapers", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.PaperCode).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.SetLabel).HasMaxLength(32);
        builder.Property(x => x.TotalMarks).HasPrecision(6, 2);
        builder.Property(x => x.Instructions).HasMaxLength(1000);
        builder.Property(x => x.ModeratedBy).HasMaxLength(128);
        builder.Property(x => x.ApprovedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class QuestionPaperQuestionConfiguration : IEntityTypeConfiguration<QuestionPaperQuestion>
{
    public void Configure(EntityTypeBuilder<QuestionPaperQuestion> builder)
    {
        builder.ToTable("QuestionPaperQuestions", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SectionLabel).IsRequired().HasMaxLength(40);
        builder.Property(x => x.AllocatedMarks).HasPrecision(6, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<QuestionPaper>().WithMany().HasForeignKey(x => x.QuestionPaperId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<QuestionBankItem>().WithMany().HasForeignKey(x => x.QuestionBankItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StudentExamMarkConfiguration : IEntityTypeConfiguration<StudentExamMark>
{
    public void Configure(EntityTypeBuilder<StudentExamMark> builder)
    {
        builder.ToTable("StudentExamMarks", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.InternalMarks).HasPrecision(6, 2);
        builder.Property(x => x.PracticalMarks).HasPrecision(6, 2);
        builder.Property(x => x.ExternalMarks).HasPrecision(6, 2);
        builder.Property(x => x.GraceMarks).HasPrecision(6, 2);
        builder.Property(x => x.TotalMarks).HasPrecision(6, 2);
        builder.Property(x => x.MaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.Percentage).HasPrecision(5, 2);
        builder.Property(x => x.LetterGrade).IsRequired().HasMaxLength(8);
        builder.Property(x => x.GradePoints).HasPrecision(5, 2);
        builder.Property(x => x.EnteredBy).HasMaxLength(128);
        builder.Property(x => x.VerifiedBy).HasMaxLength(128);
        builder.Property(x => x.ApprovedBy).HasMaxLength(128);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamScheduleSlot>().WithMany().HasForeignKey(x => x.ExamScheduleSlotId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentCourseRegistration>().WithMany().HasForeignKey(x => x.CourseRegistrationId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ExamScheduleSlotId, x.StudentId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_StudentExamMarks_Slot_Student");
    }
}

public sealed class StudentSemesterResultConfiguration : IEntityTypeConfiguration<StudentSemesterResult>
{
    public void Configure(EntityTypeBuilder<StudentSemesterResult> builder)
    {
        builder.ToTable("StudentSemesterResults", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.GradeCardNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.TotalCreditsAttempted).HasPrecision(6, 2);
        builder.Property(x => x.TotalCreditsEarned).HasPrecision(6, 2);
        builder.Property(x => x.SemesterGpa).HasPrecision(5, 2);
        builder.Property(x => x.CumulativeGpa).HasPrecision(5, 2);
        builder.Property(x => x.OverallPercentage).HasPrecision(5, 2);
        builder.Property(x => x.PublishedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AcademicYear>().WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Semester>().WithMany().HasForeignKey(x => x.SemesterId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ExamCycleId, x.StudentId, x.ResultVersionNumber })
            .HasDatabaseName("IX_StudentSemesterResults_Cycle_Student_Ver");
    }
}

public sealed class ExamResultVersionConfiguration : IEntityTypeConfiguration<ExamResultVersion>
{
    public void Configure(EntityTypeBuilder<ExamResultVersion> builder)
    {
        builder.ToTable("ExamResultVersions", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TriggerReason).IsRequired().HasMaxLength(300);
        builder.Property(x => x.AverageSgpa).HasPrecision(5, 2);
        builder.Property(x => x.SnapshotJson).IsRequired();
        builder.Property(x => x.PublishedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.ExamCycleId, x.VersionNumber }).HasDatabaseName("IX_ExamResultVersions_Cycle_Ver");
    }
}

public sealed class ExamResultAuditLogConfiguration : IEntityTypeConfiguration<ExamResultAuditLog>
{
    public void Configure(EntityTypeBuilder<ExamResultAuditLog> builder)
    {
        builder.ToTable("ExamResultAuditLogs", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ActionType).IsRequired().HasMaxLength(64);
        builder.Property(x => x.PreviousValueJson).HasMaxLength(2000);
        builder.Property(x => x.NewValueJson).HasMaxLength(2000);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.PerformedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.ExamCycleId, x.PerformedAtUtc }).HasDatabaseName("IX_ExamResultAuditLogs_Cycle_Time");
    }
}

public sealed class RevaluationRequestConfiguration : IEntityTypeConfiguration<RevaluationRequest>
{
    public void Configure(EntityTypeBuilder<RevaluationRequest> builder)
    {
        builder.ToTable("RevaluationRequests", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.OriginalTotalMarks).HasPrecision(6, 2);
        builder.Property(x => x.RevisedTotalMarks).HasPrecision(6, 2);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.RequestedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ReviewedBy).HasMaxLength(128);
        builder.Property(x => x.ReviewerNotes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.ExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentExamMark>().WithMany().HasForeignKey(x => x.StudentExamMarkId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StudentBacklogConfiguration : IEntityTypeConfiguration<StudentBacklog>
{
    public void Configure(EntityTypeBuilder<StudentBacklog> builder)
    {
        builder.ToTable("StudentBacklogs", "exams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Subject>().WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.OriginalExamCycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamCycle>().WithMany().HasForeignKey(x => x.SupplementaryExamCycleId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.Status }).HasDatabaseName("IX_StudentBacklogs_Student_Status");
    }
}
