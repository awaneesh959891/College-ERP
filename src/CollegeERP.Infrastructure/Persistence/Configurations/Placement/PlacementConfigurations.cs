using CollegeERP.Domain.Placement;
using CollegeERP.Domain.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Placement;

internal sealed class PlacementCompanyConfiguration : IEntityTypeConfiguration<PlacementCompany>
{
    public void Configure(EntityTypeBuilder<PlacementCompany> builder)
    {
        builder.ToTable("Companies", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Industry).HasMaxLength(100).IsRequired();
        builder.Property(x => x.WebsiteUrl).HasMaxLength(300);
        builder.Property(x => x.HeadquartersCity).HasMaxLength(120);
        builder.Property(x => x.Description).HasMaxLength(1500);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class PlacementRecruiterConfiguration : IEntityTypeConfiguration<PlacementRecruiter>
{
    public void Configure(EntityTypeBuilder<PlacementRecruiter> builder)
    {
        builder.ToTable("Recruiters", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(140).IsRequired();
        builder.Property(x => x.Designation).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
        builder.HasOne<PlacementCompany>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PlacementDriveConfiguration : IEntityTypeConfiguration<PlacementDrive>
{
    public void Configure(EntityTypeBuilder<PlacementDrive> builder)
    {
        builder.ToTable("Drives", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DriveCode).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.JobRole).HasMaxLength(140).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(160).IsRequired();
        builder.Property(x => x.PackageCtcMin).HasPrecision(14, 2);
        builder.Property(x => x.PackageCtcMax).HasPrecision(14, 2);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.SelectionStagesCsv).HasMaxLength(600).IsRequired();
        builder.Property(x => x.MinimumCgpa).HasPrecision(5, 2);
        builder.Property(x => x.AllowedBranchIdsCsv).HasMaxLength(1000);
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.HasIndex(x => new { x.TenantId, x.DriveCode }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<PlacementCompany>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PlacementRecruiter>().WithMany().HasForeignKey(x => x.RecruiterId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StudentResumeConfiguration : IEntityTypeConfiguration<StudentResume>
{
    public void Configure(EntityTypeBuilder<StudentResume> builder)
    {
        builder.ToTable("StudentResumes", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.SkillsCsv).HasMaxLength(600);
        builder.Property(x => x.PortfolioUrl).HasMaxLength(300);
        builder.Property(x => x.VerifiedBy).HasMaxLength(256);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PlacementApplicationConfiguration : IEntityTypeConfiguration<PlacementApplication>
{
    public void Configure(EntityTypeBuilder<PlacementApplication> builder)
    {
        builder.ToTable("Applications", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ApplicationNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CurrentStage).HasMaxLength(100).IsRequired();
        builder.Property(x => x.StudentCgpaSnapshot).HasPrecision(5, 2);
        builder.Property(x => x.StageNotes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.ApplicationNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.PlacementDriveId, x.StudentId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<PlacementDrive>().WithMany().HasForeignKey(x => x.PlacementDriveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentResume>().WithMany().HasForeignKey(x => x.StudentResumeId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PlacementInterviewScheduleConfiguration : IEntityTypeConfiguration<PlacementInterviewSchedule>
{
    public void Configure(EntityTypeBuilder<PlacementInterviewSchedule> builder)
    {
        builder.ToTable("InterviewSchedules", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RoundName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LocationOrMeetingLink).HasMaxLength(300).IsRequired();
        builder.Property(x => x.PanelMembers).HasMaxLength(300).IsRequired();
        builder.Property(x => x.FeedbackScore).HasPrecision(5, 2);
        builder.Property(x => x.FeedbackNotes).HasMaxLength(1000);
        builder.HasOne<PlacementDrive>().WithMany().HasForeignKey(x => x.PlacementDriveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PlacementApplication>().WithMany().HasForeignKey(x => x.PlacementApplicationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PlacementOfferLetterConfiguration : IEntityTypeConfiguration<PlacementOfferLetter>
{
    public void Configure(EntityTypeBuilder<PlacementOfferLetter> builder)
    {
        builder.ToTable("OfferLetters", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OfferNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.JobTitle).HasMaxLength(140).IsRequired();
        builder.Property(x => x.AnnualPackageCtc).HasPrecision(14, 2);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.OfferDocumentStorageKey).HasMaxLength(500);
        builder.Property(x => x.OfferDocumentFileName).HasMaxLength(260);
        builder.Property(x => x.OfferDocumentContentType).HasMaxLength(120);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.OfferNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<PlacementDrive>().WithMany().HasForeignKey(x => x.PlacementDriveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PlacementApplication>().WithMany().HasForeignKey(x => x.PlacementApplicationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PlacementCompany>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StudentInternshipConfiguration : IEntityTypeConfiguration<StudentInternship>
{
    public void Configure(EntityTypeBuilder<StudentInternship> builder)
    {
        builder.ToTable("StudentInternships", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CompanyName).HasMaxLength(180).IsRequired();
        builder.Property(x => x.RoleTitle).HasMaxLength(140).IsRequired();
        builder.Property(x => x.MonthlyStipend).HasPrecision(14, 2);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.FacultyMentorName).HasMaxLength(140);
        builder.Property(x => x.IndustrySupervisorName).HasMaxLength(140);
        builder.Property(x => x.EvaluationRemarks).HasMaxLength(1000);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PlacementCompany>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AlumniPlacementRecordConfiguration : IEntityTypeConfiguration<AlumniPlacementRecord>
{
    public void Configure(EntityTypeBuilder<AlumniPlacementRecord> builder)
    {
        builder.ToTable("AlumniPlacements", "placement");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CompanyName).HasMaxLength(180).IsRequired();
        builder.Property(x => x.JobTitle).HasMaxLength(140).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(160);
        builder.Property(x => x.AnnualPackage).HasPrecision(14, 2);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.InstitutionName).HasMaxLength(180);
        builder.Property(x => x.LinkedInUrl).HasMaxLength(300);
        builder.Property(x => x.VerifiedBy).HasMaxLength(256);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}
