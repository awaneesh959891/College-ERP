using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Admissions;

public sealed class AdmissionCycleConfiguration : IEntityTypeConfiguration<AdmissionCycle>
{
    public void Configure(EntityTypeBuilder<AdmissionCycle> builder)
    {
        builder.ToTable("AdmissionCycles", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.AnnouncementSummary).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.ApplicationFeeAmount).HasPrecision(12, 2);
        builder.Property(x => x.AdmissionFeeAmount).HasPrecision(12, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(8);
        builder.Property(x => x.DefaultMinimumPercentage).HasPrecision(6, 2);
        builder.Property(x => x.WorkflowStagesJson).IsRequired().HasMaxLength(8000);
        builder.Property(x => x.StudentIdPrefix).IsRequired().HasMaxLength(16);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AcademicYear>()
            .WithMany()
            .HasForeignKey(x => x.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasDatabaseName("IX_AdmissionCycles_TenantId_Code");
    }
}

public sealed class AdmissionFormConfigConfiguration : IEntityTypeConfiguration<AdmissionFormConfig>
{
    public void Configure(EntityTypeBuilder<AdmissionFormConfig> builder)
    {
        builder.ToTable("AdmissionFormConfigs", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(140);
        builder.Property(x => x.FieldsJson).IsRequired().HasMaxLength(16000);
        builder.Property(x => x.RequiredDocumentsJson).IsRequired().HasMaxLength(8000);
        builder.Property(x => x.Instructions).HasMaxLength(2000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionCycle>()
            .WithMany()
            .HasForeignKey(x => x.AdmissionCycleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.AdmissionCycleId })
            .HasDatabaseName("IX_AdmissionFormConfigs_TenantId_Cycle");
    }
}

public sealed class AdmissionQuotaRuleConfiguration : IEntityTypeConfiguration<AdmissionQuotaRule>
{
    public void Configure(EntityTypeBuilder<AdmissionQuotaRule> builder)
    {
        builder.ToTable("AdmissionQuotaRules", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReservedPercentage).HasPrecision(6, 2);
        builder.Property(x => x.MinimumQualificationPercentage).HasPrecision(6, 2);
        builder.Property(x => x.MinimumEntranceScore).HasPrecision(6, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionCycle>()
            .WithMany()
            .HasForeignKey(x => x.AdmissionCycleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.AdmissionCycleId, x.CourseId, x.BranchId, x.Category })
            .IsUnique()
            .HasDatabaseName("IX_AdmissionQuotaRules_UniqueSlot");
    }
}

public sealed class AdmissionApplicationConfiguration : IEntityTypeConfiguration<AdmissionApplication>
{
    public void Configure(EntityTypeBuilder<AdmissionApplication> builder)
    {
        builder.ToTable("AdmissionApplications", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ApplicationNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.TrackingCodeHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.FirstName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.LastName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
        builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Gender).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(300);
        builder.Property(x => x.City).IsRequired().HasMaxLength(80);
        builder.Property(x => x.State).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Country).IsRequired().HasMaxLength(80);
        builder.Property(x => x.GuardianName).HasMaxLength(120);
        builder.Property(x => x.GuardianPhone).HasMaxLength(32);
        builder.Property(x => x.PreviousQualification).IsRequired().HasMaxLength(120);
        builder.Property(x => x.PreviousInstitution).IsRequired().HasMaxLength(200);
        builder.Property(x => x.PreviousBoard).HasMaxLength(120);
        builder.Property(x => x.PreviousPercentage).HasPrecision(6, 2);
        builder.Property(x => x.CustomFormValuesJson).IsRequired().HasMaxLength(16000);
        builder.Property(x => x.EntranceExamScore).HasPrecision(6, 2);
        builder.Property(x => x.MeritScore).HasPrecision(6, 2);
        builder.Property(x => x.EligibilityNotes).HasMaxLength(1000);
        builder.Property(x => x.ReviewNotes).HasMaxLength(1000);
        builder.Property(x => x.RejectionReason).HasMaxLength(1000);
        builder.Property(x => x.GeneratedStudentId).HasMaxLength(40);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionCycle>()
            .WithMany()
            .HasForeignKey(x => x.AdmissionCycleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(x => x.PreferredCourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => x.PreferredBranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.ApplicationNumber)
            .IsUnique()
            .HasDatabaseName("IX_AdmissionApplications_ApplicationNumber");
        builder.HasIndex(x => new { x.TenantId, x.AdmissionCycleId, x.CurrentStage })
            .HasDatabaseName("IX_AdmissionApplications_Tenant_Cycle_Stage");
    }
}

public sealed class AdmissionApplicationHistoryConfiguration : IEntityTypeConfiguration<AdmissionApplicationHistory>
{
    public void Configure(EntityTypeBuilder<AdmissionApplicationHistory> builder)
    {
        builder.ToTable("AdmissionApplicationHistories", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Action).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.ActorName).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ApplicationId, x.OccurredAtUtc })
            .HasDatabaseName("IX_AdmissionHistories_Tenant_App_Time");
    }
}

public sealed class AdmissionDocumentConfiguration : IEntityTypeConfiguration<AdmissionDocument>
{
    public void Configure(EntityTypeBuilder<AdmissionDocument> builder)
    {
        builder.ToTable("AdmissionDocuments", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DocumentTypeCode).IsRequired().HasMaxLength(32);
        builder.Property(x => x.DocumentName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.StorageKey).IsRequired().HasMaxLength(300);
        builder.Property(x => x.VerificationRemarks).HasMaxLength(500);
        builder.Property(x => x.VerifiedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ApplicationId })
            .HasDatabaseName("IX_AdmissionDocuments_Tenant_App");
    }
}

public sealed class AdmissionPaymentConfiguration : IEntityTypeConfiguration<AdmissionPayment>
{
    public void Configure(EntityTypeBuilder<AdmissionPayment> builder)
    {
        builder.ToTable("AdmissionPayments", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasPrecision(12, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(8);
        builder.Property(x => x.PaymentMethod).IsRequired().HasMaxLength(40);
        builder.Property(x => x.TransactionReference).IsRequired().HasMaxLength(80);
        builder.Property(x => x.ReceiptNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.ReceiptNumber)
            .IsUnique()
            .HasDatabaseName("IX_AdmissionPayments_ReceiptNumber");
    }
}

public sealed class EntranceExamConfiguration : IEntityTypeConfiguration<EntranceExam>
{
    public void Configure(EntityTypeBuilder<EntranceExam> builder)
    {
        builder.ToTable("EntranceExams", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.StartTime).IsRequired().HasMaxLength(16);
        builder.Property(x => x.Venue).IsRequired().HasMaxLength(200);
        builder.Property(x => x.MaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.PassingMarks).HasPrecision(6, 2);
        builder.Property(x => x.WeightagePercentage).HasPrecision(6, 2);
        builder.Property(x => x.Instructions).HasMaxLength(2000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionCycle>()
            .WithMany()
            .HasForeignKey(x => x.AdmissionCycleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasDatabaseName("IX_EntranceExams_Tenant_Code");
    }
}

public sealed class EntranceExamScoreConfiguration : IEntityTypeConfiguration<EntranceExamScore>
{
    public void Configure(EntityTypeBuilder<EntranceExamScore> builder)
    {
        builder.ToTable("EntranceExamScores", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.HallTicketNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.MarksObtained).HasPrecision(6, 2);
        builder.Property(x => x.Percentage).HasPrecision(6, 2);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<EntranceExam>()
            .WithMany()
            .HasForeignKey(x => x.EntranceExamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.EntranceExamId, x.ApplicationId })
            .IsUnique()
            .HasDatabaseName("IX_EntranceExamScores_Tenant_Exam_App");
    }
}

public sealed class CounselingSessionConfiguration : IEntityTypeConfiguration<CounselingSession>
{
    public void Configure(EntityTypeBuilder<CounselingSession> builder)
    {
        builder.ToTable("CounselingSessions", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.StartTime).IsRequired().HasMaxLength(16);
        builder.Property(x => x.EndTime).IsRequired().HasMaxLength(16);
        builder.Property(x => x.VenueOrMeetingLink).IsRequired().HasMaxLength(300);
        builder.Property(x => x.CounselorName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionCycle>()
            .WithMany()
            .HasForeignKey(x => x.AdmissionCycleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CounselingAppointmentConfiguration : IEntityTypeConfiguration<CounselingAppointment>
{
    public void Configure(EntityTypeBuilder<CounselingAppointment> builder)
    {
        builder.ToTable("CounselingAppointments", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CounselorNotes).HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<CounselingSession>()
            .WithMany()
            .HasForeignKey(x => x.CounselingSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.CounselingSessionId, x.ApplicationId })
            .IsUnique()
            .HasDatabaseName("IX_CounselingAppointments_Tenant_Session_App");
    }
}

public sealed class SeatAllocationConfiguration : IEntityTypeConfiguration<SeatAllocation>
{
    public void Configure(EntityTypeBuilder<SeatAllocation> builder)
    {
        builder.ToTable("SeatAllocations", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionCycle>()
            .WithMany()
            .HasForeignKey(x => x.AdmissionCycleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.AdmissionCycleId, x.Status })
            .HasDatabaseName("IX_SeatAllocations_Tenant_Cycle_Status");
    }
}

public sealed class AdmissionOfferLetterConfiguration : IEntityTypeConfiguration<AdmissionOfferLetter>
{
    public void Configure(EntityTypeBuilder<AdmissionOfferLetter> builder)
    {
        builder.ToTable("AdmissionOfferLetters", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OfferNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.TemplateCode).HasMaxLength(40);
        builder.Property(x => x.SubjectLine).IsRequired().HasMaxLength(200);
        builder.Property(x => x.RenderedBody).IsRequired().HasMaxLength(12000);
        builder.Property(x => x.TuitionFeeSummary).IsRequired().HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<SeatAllocation>()
            .WithMany()
            .HasForeignKey(x => x.SeatAllocationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.OfferNumber)
            .IsUnique()
            .HasDatabaseName("IX_AdmissionOfferLetters_OfferNumber");
    }
}

public sealed class EnrolledStudentRecordConfiguration : IEntityTypeConfiguration<EnrolledStudentRecord>
{
    public void Configure(EntityTypeBuilder<EnrolledStudentRecord> builder)
    {
        builder.ToTable("EnrolledStudentRecords", "admissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.StudentIdNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.FirstName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.LastName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
        builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(32);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AcademicYear>()
            .WithMany()
            .HasForeignKey(x => x.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Section>()
            .WithMany()
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentIdNumber })
            .IsUnique()
            .HasDatabaseName("IX_EnrolledStudentRecords_Tenant_StudentId");
        builder.HasIndex(x => x.ApplicationId)
            .IsUnique()
            .HasDatabaseName("IX_EnrolledStudentRecords_ApplicationId");
    }
}
