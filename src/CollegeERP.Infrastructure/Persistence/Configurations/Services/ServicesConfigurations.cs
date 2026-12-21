using CollegeERP.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Services;

internal sealed class ParentStudentLinkConfiguration : IEntityTypeConfiguration<ParentStudentLink>
{
    public void Configure(EntityTypeBuilder<ParentStudentLink> builder)
    {
        builder.ToTable("ParentStudentLinks", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ParentEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.ParentName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Relationship).HasMaxLength(64).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.ParentUserId, x.StudentId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class ParentFacultyMessageConfiguration : IEntityTypeConfiguration<ParentFacultyMessage>
{
    public void Configure(EntityTypeBuilder<ParentFacultyMessage> builder)
    {
        builder.ToTable("ParentFacultyMessages", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ParentName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.FacultyName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(200).IsRequired();
        builder.Property(x => x.MessageBody).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.FacultyReply).HasMaxLength(2000);
        builder.Property(x => x.RepliedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.SentAtUtc });
    }
}

internal sealed class ParentMeetingRequestConfiguration : IEntityTypeConfiguration<ParentMeetingRequest>
{
    public void Configure(EntityTypeBuilder<ParentMeetingRequest> builder)
    {
        builder.ToTable("ParentMeetingRequests", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ParentName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.FacultyName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Topic).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.MeetingMode).HasMaxLength(64).IsRequired();
        builder.Property(x => x.MeetingLocationOrLink).HasMaxLength(300);
        builder.Property(x => x.ResponseNotes).HasMaxLength(1000);
        builder.Property(x => x.RespondedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.PreferredDateTimeUtc });
    }
}

internal sealed class ServiceApprovalChainConfiguration : IEntityTypeConfiguration<ServiceApprovalChain>
{
    public void Configure(EntityTypeBuilder<ServiceApprovalChain> builder)
    {
        builder.ToTable("ServiceApprovalChains", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasMany(x => x.Steps)
            .WithOne()
            .HasForeignKey(s => s.ChainId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ServiceApprovalChainStepConfiguration : IEntityTypeConfiguration<ServiceApprovalChainStep>
{
    public void Configure(EntityTypeBuilder<ServiceApprovalChainStep> builder)
    {
        builder.ToTable("ServiceApprovalChainSteps", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StepName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ApproverRole).HasMaxLength(80).IsRequired();
        builder.Property(x => x.DepartmentLabel).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.ChainId, x.StepOrder });
    }
}

internal sealed class StudentServiceRequestConfiguration : IEntityTypeConfiguration<StudentServiceRequest>
{
    public void Configure(EntityTypeBuilder<StudentServiceRequest> builder)
    {
        builder.ToTable("StudentServiceRequests", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.RequestedByName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Purpose).HasMaxLength(500).IsRequired();
        builder.Property(x => x.AdditionalDetails).HasMaxLength(2000);
        builder.Property(x => x.TargetInstitutionName).HasMaxLength(200);
        builder.Property(x => x.DocumentReferenceName).HasMaxLength(200);
        builder.Property(x => x.DocumentReferenceUrl).HasMaxLength(500);
        builder.Property(x => x.VerificationNotes).HasMaxLength(1000);
        builder.Property(x => x.VerifiedBy).HasMaxLength(256);

        builder.HasIndex(x => new { x.TenantId, x.RequestNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasMany(x => x.ApprovalSteps)
            .WithOne()
            .HasForeignKey(s => s.ServiceRequestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ServiceRequestApprovalStepConfiguration : IEntityTypeConfiguration<ServiceRequestApprovalStep>
{
    public void Configure(EntityTypeBuilder<ServiceRequestApprovalStep> builder)
    {
        builder.ToTable("ServiceRequestApprovalSteps", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StepName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.RequiredRole).HasMaxLength(80).IsRequired();
        builder.Property(x => x.DepartmentLabel).HasMaxLength(120).IsRequired();
        builder.Property(x => x.DecidedByName).HasMaxLength(256);
        builder.Property(x => x.DecidedByRole).HasMaxLength(80);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.ServiceRequestId, x.StepOrder });
    }
}

internal sealed class ServiceApprovalAuditLogConfiguration : IEntityTypeConfiguration<ServiceApprovalAuditLog>
{
    public void Configure(EntityTypeBuilder<ServiceApprovalAuditLog> builder)
    {
        builder.ToTable("ServiceApprovalAuditLogs", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.StepName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(80).IsRequired();
        builder.Property(x => x.ActorEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.ActorRole).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.ServiceRequestId, x.OccurredAtUtc });
    }
}

internal sealed class VerifiableStudentCertificateConfiguration : IEntityTypeConfiguration<VerifiableStudentCertificate>
{
    public void Configure(EntityTypeBuilder<VerifiableStudentCertificate> builder)
    {
        builder.ToTable("VerifiableStudentCertificates", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CertificateNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.VerificationCode).HasMaxLength(64).IsRequired();
        builder.Property(x => x.QrPayloadUrl).HasMaxLength(300).IsRequired();
        builder.Property(x => x.DigitalSignatureHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.StudentFullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.StudentIdNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.CourseName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CollegeName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.SummaryText).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.IssuedBy).HasMaxLength(256).IsRequired();
        builder.Property(x => x.RevocationReason).HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.CertificateNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(x => x.VerificationCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class StudentGrievanceConfiguration : IEntityTypeConfiguration<StudentGrievance>
{
    public void Configure(EntityTypeBuilder<StudentGrievance> builder)
    {
        builder.ToTable("StudentGrievances", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.GrievanceNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(3000).IsRequired();
        builder.Property(x => x.AssignedToName).HasMaxLength(160);
        builder.Property(x => x.ResolutionNotes).HasMaxLength(2000);
        builder.Property(x => x.ResolvedBy).HasMaxLength(256);

        builder.HasIndex(x => new { x.TenantId, x.GrievanceNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HelpdeskTicketConfiguration : IEntityTypeConfiguration<HelpdeskTicket>
{
    public void Configure(EntityTypeBuilder<HelpdeskTicket> builder)
    {
        builder.ToTable("HelpdeskTickets", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TicketNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.RequesterName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(3000).IsRequired();
        builder.Property(x => x.AssignedToName).HasMaxLength(160);
        builder.Property(x => x.ResolutionSummary).HasMaxLength(2000);

        builder.HasIndex(x => new { x.TenantId, x.TicketNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasMany(x => x.Comments)
            .WithOne()
            .HasForeignKey(c => c.TicketId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HelpdeskTicketCommentConfiguration : IEntityTypeConfiguration<HelpdeskTicketComment>
{
    public void Configure(EntityTypeBuilder<HelpdeskTicketComment> builder)
    {
        builder.ToTable("HelpdeskTicketComments", "services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AuthorName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.AuthorRole).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.TicketId, x.CreatedAtUtc });
    }
}
