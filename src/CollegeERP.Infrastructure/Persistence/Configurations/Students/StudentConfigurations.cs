using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Students;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.StudentIdNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.RollNumber).HasMaxLength(40);
        builder.Property(x => x.FirstName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.MiddleName).HasMaxLength(80);
        builder.Property(x => x.LastName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
        builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(32);
        builder.Property(x => x.AlternatePhone).HasMaxLength(32);
        builder.Property(x => x.BloodGroup).HasMaxLength(16);
        builder.Property(x => x.Nationality).IsRequired().HasMaxLength(80);
        builder.Property(x => x.ReservationCategory).HasMaxLength(40);
        builder.Property(x => x.PhotoUrl).HasMaxLength(500);
        builder.Property(x => x.AddressLine1).IsRequired().HasMaxLength(300);
        builder.Property(x => x.AddressLine2).HasMaxLength(200);
        builder.Property(x => x.City).IsRequired().HasMaxLength(80);
        builder.Property(x => x.State).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Country).IsRequired().HasMaxLength(80);
        builder.Property(x => x.PostalCode).HasMaxLength(24);

        builder.Property(x => x.BatchLabel).IsRequired().HasMaxLength(40);
        builder.Property(x => x.EnrollmentType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.CumulativeGpa).HasPrecision(5, 2);
        builder.Property(x => x.AttendancePercentage).HasPrecision(5, 2);
        builder.Property(x => x.TotalCreditsEarned).HasPrecision(7, 2);

        builder.Property(x => x.StatusReason).HasMaxLength(500);
        builder.Property(x => x.AlumniEmail).HasMaxLength(256);
        builder.Property(x => x.CurrentEmployer).HasMaxLength(160);
        builder.Property(x => x.TransferredToCollegeName).HasMaxLength(200);

        builder.Property(x => x.HostelBlockName).HasMaxLength(80);
        builder.Property(x => x.HostelRoomNumber).HasMaxLength(40);
        builder.Property(x => x.HostelBedNumber).HasMaxLength(24);
        builder.Property(x => x.HostelWardenName).HasMaxLength(120);
        builder.Property(x => x.HostelWardenPhone).HasMaxLength(32);
        builder.Property(x => x.HostelFeeStatus).HasMaxLength(40);

        builder.Property(x => x.TransportRouteName).HasMaxLength(120);
        builder.Property(x => x.TransportBusNumber).HasMaxLength(40);
        builder.Property(x => x.TransportPickupStop).HasMaxLength(120);
        builder.Property(x => x.TransportPickupTime).HasMaxLength(24);
        builder.Property(x => x.TransportDriverName).HasMaxLength(120);
        builder.Property(x => x.TransportDriverPhone).HasMaxLength(32);
        builder.Property(x => x.TransportPassNumber).HasMaxLength(40);

        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Campus>()
            .WithMany()
            .HasForeignKey(x => x.CampusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AcademicProgram>()
            .WithMany()
            .HasForeignKey(x => x.AcademicProgramId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AcademicYear>()
            .WithMany()
            .HasForeignKey(x => x.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Semester>()
            .WithMany()
            .HasForeignKey(x => x.CurrentSemesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Section>()
            .WithMany()
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AdmissionApplication>()
            .WithMany()
            .HasForeignKey(x => x.AdmissionApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentIdNumber })
            .IsUnique()
            .HasDatabaseName("IX_SisStudents_Tenant_StudentIdNumber");

        builder.HasIndex(x => new { x.TenantId, x.Email })
            .HasDatabaseName("IX_SisStudents_Tenant_Email");

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_SisStudents_UserId");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("IX_SisStudents_Tenant_Status");
    }
}

public sealed class StudentGuardianConfiguration : IEntityTypeConfiguration<StudentGuardian>
{
    public void Configure(EntityTypeBuilder<StudentGuardian> builder)
    {
        builder.ToTable("StudentGuardians", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FullName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Occupation).HasMaxLength(120);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisStudentGuardians_Tenant_Student");
    }
}

public sealed class StudentEmergencyContactConfiguration : IEntityTypeConfiguration<StudentEmergencyContact>
{
    public void Configure(EntityTypeBuilder<StudentEmergencyContact> builder)
    {
        builder.ToTable("StudentEmergencyContacts", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ContactName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Relationship).IsRequired().HasMaxLength(60);
        builder.Property(x => x.PrimaryPhone).IsRequired().HasMaxLength(32);
        builder.Property(x => x.SecondaryPhone).HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisStudentEmergencyContacts_Tenant_Student");
    }
}

public sealed class StudentAcademicHistoryConfiguration : IEntityTypeConfiguration<StudentAcademicHistory>
{
    public void Configure(EntityTypeBuilder<StudentAcademicHistory> builder)
    {
        builder.ToTable("StudentAcademicHistories", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.QualificationLevel).IsRequired().HasMaxLength(120);
        builder.Property(x => x.InstitutionName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.BoardOrUniversity).HasMaxLength(160);
        builder.Property(x => x.PercentageOrGpa).HasPrecision(6, 2);
        builder.Property(x => x.GradeOrDivision).HasMaxLength(40);
        builder.Property(x => x.RollOrRegistrationNumber).HasMaxLength(64);
        builder.Property(x => x.Remarks).HasMaxLength(400);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisStudentAcademicHistories_Tenant_Student");
    }
}

public sealed class StudentDocumentConfiguration : IEntityTypeConfiguration<StudentDocument>
{
    public void Configure(EntityTypeBuilder<StudentDocument> builder)
    {
        builder.ToTable("StudentDocuments", "sis");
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

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisStudentDocuments_Tenant_Student");
    }
}

public sealed class StudentIdCardConfiguration : IEntityTypeConfiguration<StudentIdCard>
{
    public void Configure(EntityTypeBuilder<StudentIdCard> builder)
    {
        builder.ToTable("StudentIdCards", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CardNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.QrPayload).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Reason).HasMaxLength(300);
        builder.Property(x => x.IssuedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CardNumber)
            .IsUnique()
            .HasDatabaseName("IX_SisStudentIdCards_CardNumber");

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisStudentIdCards_Tenant_Student");
    }
}

public sealed class StudentSemesterRegistrationConfiguration : IEntityTypeConfiguration<StudentSemesterRegistration>
{
    public void Configure(EntityTypeBuilder<StudentSemesterRegistration> builder)
    {
        builder.ToTable("StudentSemesterRegistrations", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TotalCredits).HasPrecision(7, 2);
        builder.Property(x => x.SemesterGpa).HasPrecision(5, 2);
        builder.Property(x => x.AttendancePercentage).HasPrecision(5, 2);
        builder.Property(x => x.Remarks).HasMaxLength(400);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AcademicYear>()
            .WithMany()
            .HasForeignKey(x => x.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Semester>()
            .WithMany()
            .HasForeignKey(x => x.SemesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Section>()
            .WithMany()
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.SemesterId })
            .IsUnique()
            .HasDatabaseName("IX_SisSemesterReg_Tenant_Student_Sem");
    }
}

public sealed class StudentCourseRegistrationConfiguration : IEntityTypeConfiguration<StudentCourseRegistration>
{
    public void Configure(EntityTypeBuilder<StudentCourseRegistration> builder)
    {
        builder.ToTable("StudentCourseRegistrations", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Credits).HasPrecision(5, 2);
        builder.Property(x => x.AttendancePercentage).HasPrecision(5, 2);
        builder.Property(x => x.InternalMarks).HasPrecision(6, 2);
        builder.Property(x => x.ExternalMarks).HasPrecision(6, 2);
        builder.Property(x => x.TotalMarks).HasPrecision(6, 2);
        builder.Property(x => x.LetterGrade).HasMaxLength(12);
        builder.Property(x => x.GradePoints).HasPrecision(4, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AcademicYear>()
            .WithMany()
            .HasForeignKey(x => x.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Semester>()
            .WithMany()
            .HasForeignKey(x => x.SemesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Subject>()
            .WithMany()
            .HasForeignKey(x => x.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Section>()
            .WithMany()
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.SemesterId, x.SubjectId })
            .IsUnique()
            .HasDatabaseName("IX_SisCourseReg_Tenant_Student_Sem_Sub");
    }
}

public sealed class StudentLifecycleEventConfiguration : IEntityTypeConfiguration<StudentLifecycleEvent>
{
    public void Configure(EntityTypeBuilder<StudentLifecycleEvent> builder)
    {
        builder.ToTable("StudentLifecycleEvents", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Details).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.PreviousState).HasMaxLength(160);
        builder.Property(x => x.NewState).HasMaxLength(160);
        builder.Property(x => x.PerformedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.OccurredAtUtc })
            .HasDatabaseName("IX_SisLifecycleEvents_Tenant_Student_Time");
    }
}

public sealed class StudentDisciplinaryRecordConfiguration : IEntityTypeConfiguration<StudentDisciplinaryRecord>
{
    public void Configure(EntityTypeBuilder<StudentDisciplinaryRecord> builder)
    {
        builder.ToTable("StudentDisciplinaryRecords", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.IncidentCode).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.ActionTaken).HasMaxLength(1000);
        builder.Property(x => x.ReportedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ResolvedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.IncidentCode)
            .IsUnique()
            .HasDatabaseName("IX_SisDisciplinary_IncidentCode");

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisDisciplinary_Tenant_Student");
    }
}

public sealed class StudentRequestConfiguration : IEntityTypeConfiguration<StudentRequest>
{
    public void Configure(EntityTypeBuilder<StudentRequest> builder)
    {
        builder.ToTable("StudentRequests", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.ResolutionNotes).HasMaxLength(1000);
        builder.Property(x => x.AssignedTo).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.RequestNumber)
            .IsUnique()
            .HasDatabaseName("IX_SisRequests_RequestNumber");

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.Status })
            .HasDatabaseName("IX_SisRequests_Tenant_Student_Status");
    }
}

public sealed class StudentCertificateConfiguration : IEntityTypeConfiguration<StudentCertificate>
{
    public void Configure(EntityTypeBuilder<StudentCertificate> builder)
    {
        builder.ToTable("StudentCertificates", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CertificateNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Purpose).IsRequired().HasMaxLength(400);
        builder.Property(x => x.RenderedBody).IsRequired().HasMaxLength(12000);
        builder.Property(x => x.VerificationCode).IsRequired().HasMaxLength(40);
        builder.Property(x => x.IssuedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.RevocationReason).HasMaxLength(400);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CertificateNumber)
            .IsUnique()
            .HasDatabaseName("IX_SisCertificates_CertificateNumber");

        builder.HasIndex(x => x.VerificationCode)
            .IsUnique()
            .HasDatabaseName("IX_SisCertificates_VerificationCode");

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisCertificates_Tenant_Student");
    }
}

public sealed class StudentCommunicationConfiguration : IEntityTypeConfiguration<StudentCommunication>
{
    public void Configure(EntityTypeBuilder<StudentCommunication> builder)
    {
        builder.ToTable("StudentCommunications", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Subject).IsRequired().HasMaxLength(160);
        builder.Property(x => x.MessageBody).IsRequired().HasMaxLength(4000);
        builder.Property(x => x.RecipientAddress).IsRequired().HasMaxLength(256);
        builder.Property(x => x.SentBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.SentAtUtc })
            .HasDatabaseName("IX_SisCommunications_Tenant_Student_Time");
    }
}

public sealed class StudentTimetableEntryConfiguration : IEntityTypeConfiguration<StudentTimetableEntry>
{
    public void Configure(EntityTypeBuilder<StudentTimetableEntry> builder)
    {
        builder.ToTable("StudentTimetableEntries", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.FacultyName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.RoomLabel).HasMaxLength(64);
        builder.Property(x => x.SessionType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.TenantId, x.CourseId, x.DayOfWeek })
            .HasDatabaseName("IX_SisTimetable_Tenant_Course_Day");
    }
}

public sealed class StudentExamScheduleConfiguration : IEntityTypeConfiguration<StudentExamSchedule>
{
    public void Configure(EntityTypeBuilder<StudentExamSchedule> builder)
    {
        builder.ToTable("StudentExamSchedules", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExamName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.ExamType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.HallOrRoom).HasMaxLength(64);
        builder.Property(x => x.SeatNumber).HasMaxLength(32);
        builder.Property(x => x.MaxMarks).HasPrecision(6, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.TenantId, x.CourseId, x.ExamDate })
            .HasDatabaseName("IX_SisExams_Tenant_Course_Date");
    }
}

public sealed class StudentAssignmentConfiguration : IEntityTypeConfiguration<StudentAssignment>
{
    public void Configure(EntityTypeBuilder<StudentAssignment> builder)
    {
        builder.ToTable("StudentAssignments", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SubjectName).IsRequired().HasMaxLength(140);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.MaxScore).HasPrecision(6, 2);
        builder.Property(x => x.SubmissionNotes).HasMaxLength(4000);
        builder.Property(x => x.Score).HasPrecision(6, 2);
        builder.Property(x => x.Feedback).HasMaxLength(1000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.DueAtUtc })
            .HasDatabaseName("IX_SisAssignments_Tenant_Student_Due");
    }
}

public sealed class StudentFeeItemConfiguration : IEntityTypeConfiguration<StudentFeeItem>
{
    public void Configure(EntityTypeBuilder<StudentFeeItem> builder)
    {
        builder.ToTable("StudentFeeItems", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FeeCode).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Amount).HasPrecision(14, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(14, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(8);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.FeeCode })
            .IsUnique()
            .HasDatabaseName("IX_SisFeeItems_Tenant_Student_Code");
    }
}

public sealed class StudentFeePaymentConfiguration : IEntityTypeConfiguration<StudentFeePayment>
{
    public void Configure(EntityTypeBuilder<StudentFeePayment> builder)
    {
        builder.ToTable("StudentFeePayments", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReceiptNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Amount).HasPrecision(14, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(8);
        builder.Property(x => x.PaymentMethod).IsRequired().HasMaxLength(48);
        builder.Property(x => x.TransactionReference).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<StudentFeeItem>()
            .WithMany()
            .HasForeignKey(x => x.FeeItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.ReceiptNumber)
            .IsUnique()
            .HasDatabaseName("IX_SisFeePayments_ReceiptNumber");

        builder.HasIndex(x => new { x.TenantId, x.StudentId })
            .HasDatabaseName("IX_SisFeePayments_Tenant_Student");
    }
}

public sealed class StudentLibraryLoanConfiguration : IEntityTypeConfiguration<StudentLibraryLoan>
{
    public void Configure(EntityTypeBuilder<StudentLibraryLoan> builder)
    {
        builder.ToTable("StudentLibraryLoans", "sis");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.BookCode).IsRequired().HasMaxLength(40);
        builder.Property(x => x.BookTitle).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Author).IsRequired().HasMaxLength(140);
        builder.Property(x => x.Isbn).HasMaxLength(32);
        builder.Property(x => x.FineAmount).HasPrecision(10, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.Status })
            .HasDatabaseName("IX_SisLibraryLoans_Tenant_Student_Status");
    }
}
