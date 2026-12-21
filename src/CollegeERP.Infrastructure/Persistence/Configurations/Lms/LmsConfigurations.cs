using CollegeERP.Domain.Lms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Lms;

internal sealed class LmsCourseConfiguration : IEntityTypeConfiguration<LmsCourse>
{
    public void Configure(EntityTypeBuilder<LmsCourse> builder)
    {
        builder.ToTable("LmsCourses", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Subtitle).HasMaxLength(240);
        builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.InstructorName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.MinimumCompletionPercentForCertificate).HasPrecision(5, 2);
        builder.Property(x => x.MinimumPassScorePercent).HasPrecision(5, 2);
        builder.Property(x => x.CoverColorTheme).HasMaxLength(32);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status, x.SubjectId });
    }
}

internal sealed class LmsCourseEnrollmentConfiguration : IEntityTypeConfiguration<LmsCourseEnrollment>
{
    public void Configure(EntityTypeBuilder<LmsCourseEnrollment> builder)
    {
        builder.ToTable("LmsCourseEnrollments", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CompletionPercent).HasPrecision(5, 2);
        builder.Property(x => x.AverageAssignmentPercent).HasPrecision(5, 2);
        builder.Property(x => x.AverageQuizPercent).HasPrecision(5, 2);
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.StudentId }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsLearningModuleConfiguration : IEntityTypeConfiguration<LmsLearningModule>
{
    public void Configure(EntityTypeBuilder<LmsLearningModule> builder)
    {
        builder.ToTable("LmsLearningModules", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.SequenceOrder });

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsLessonConfiguration : IEntityTypeConfiguration<LmsLesson>
{
    public void Configure(EntityTypeBuilder<LmsLesson> builder)
    {
        builder.ToTable("LmsLessons", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(1000);
        builder.Property(x => x.VideoUrl).HasMaxLength(512);
        builder.Property(x => x.ExternalResourceUrl).HasMaxLength(512);
        builder.Property(x => x.AttachmentFileName).HasMaxLength(256);
        builder.Property(x => x.AttachmentContentType).HasMaxLength(128);
        builder.Property(x => x.AttachmentStorageKey).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.LmsLearningModuleId, x.SequenceOrder });

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LmsLearningModule>()
            .WithMany()
            .HasForeignKey(x => x.LmsLearningModuleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsLessonProgressConfiguration : IEntityTypeConfiguration<LmsLessonProgress>
{
    public void Configure(EntityTypeBuilder<LmsLessonProgress> builder)
    {
        builder.ToTable("LmsLessonProgresses", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProgressPercent).HasPrecision(5, 2);
        builder.HasIndex(x => new { x.TenantId, x.LmsLessonId, x.StudentId }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LmsLesson>()
            .WithMany()
            .HasForeignKey(x => x.LmsLessonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsAssignmentConfiguration : IEntityTypeConfiguration<LmsAssignment>
{
    public void Configure(EntityTypeBuilder<LmsAssignment> builder)
    {
        builder.ToTable("LmsAssignments", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.MaxScore).HasPrecision(10, 2);
        builder.Property(x => x.LatePenaltyPercent).HasPrecision(5, 2);
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.DueAtUtc });

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LmsLearningModule>()
            .WithMany()
            .HasForeignKey(x => x.LmsLearningModuleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsAssignmentSubmissionConfiguration : IEntityTypeConfiguration<LmsAssignmentSubmission>
{
    public void Configure(EntityTypeBuilder<LmsAssignmentSubmission> builder)
    {
        builder.ToTable("LmsAssignmentSubmissions", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SubmissionText).HasMaxLength(8000).IsRequired();
        builder.Property(x => x.AttachmentFileName).HasMaxLength(256);
        builder.Property(x => x.AttachmentContentType).HasMaxLength(128);
        builder.Property(x => x.AttachmentStorageKey).HasMaxLength(512);
        builder.Property(x => x.RawScore).HasPrecision(10, 2);
        builder.Property(x => x.FinalScore).HasPrecision(10, 2);
        builder.Property(x => x.FeedbackNotes).HasMaxLength(2000);
        builder.Property(x => x.GradedBy).HasMaxLength(160);
        builder.HasIndex(x => new { x.TenantId, x.LmsAssignmentId, x.StudentId }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LmsAssignment>()
            .WithMany()
            .HasForeignKey(x => x.LmsAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsQuestionBankItemConfiguration : IEntityTypeConfiguration<LmsQuestionBankItem>
{
    public void Configure(EntityTypeBuilder<LmsQuestionBankItem> builder)
    {
        builder.ToTable("LmsQuestionBankItems", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Topic).HasMaxLength(120).IsRequired();
        builder.Property(x => x.QuestionText).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Explanation).HasMaxLength(2000);
        builder.Property(x => x.DefaultMarks).HasPrecision(10, 2);
        builder.Property(x => x.Difficulty).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.SubjectId });
    }
}

internal sealed class LmsQuizConfiguration : IEntityTypeConfiguration<LmsQuiz>
{
    public void Configure(EntityTypeBuilder<LmsQuiz> builder)
    {
        builder.ToTable("LmsQuizzes", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(2000);
        builder.Property(x => x.PassingPercent).HasPrecision(5, 2);
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId });

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsQuizQuestionConfiguration : IEntityTypeConfiguration<LmsQuizQuestion>
{
    public void Configure(EntityTypeBuilder<LmsQuizQuestion> builder)
    {
        builder.ToTable("LmsQuizQuestions", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MarksOverride).HasPrecision(10, 2);
        builder.HasIndex(x => new { x.TenantId, x.LmsQuizId, x.LmsQuestionBankItemId }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LmsQuiz>()
            .WithMany()
            .HasForeignKey(x => x.LmsQuizId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LmsQuestionBankItem>()
            .WithMany()
            .HasForeignKey(x => x.LmsQuestionBankItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsQuizAttemptConfiguration : IEntityTypeConfiguration<LmsQuizAttempt>
{
    public void Configure(EntityTypeBuilder<LmsQuizAttempt> builder)
    {
        builder.ToTable("LmsQuizAttempts", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ScoreObtained).HasPrecision(10, 2);
        builder.Property(x => x.MaxScore).HasPrecision(10, 2);
        builder.Property(x => x.Percentage).HasPrecision(5, 2);
        builder.Property(x => x.FacultyFeedback).HasMaxLength(2000);
        builder.HasIndex(x => new { x.TenantId, x.LmsQuizId, x.StudentId, x.AttemptNumber });

        builder.HasOne<LmsQuiz>()
            .WithMany()
            .HasForeignKey(x => x.LmsQuizId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsDiscussionThreadConfiguration : IEntityTypeConfiguration<LmsDiscussionThread>
{
    public void Configure(EntityTypeBuilder<LmsDiscussionThread> builder)
    {
        builder.ToTable("LmsDiscussionThreads", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.AuthorName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.AuthorEmail).HasMaxLength(160).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.LastActivityAtUtc });

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsDiscussionReplyConfiguration : IEntityTypeConfiguration<LmsDiscussionReply>
{
    public void Configure(EntityTypeBuilder<LmsDiscussionReply> builder)
    {
        builder.ToTable("LmsDiscussionReplies", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Body).HasMaxLength(3000).IsRequired();
        builder.Property(x => x.AuthorName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.AuthorEmail).HasMaxLength(160).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.LmsDiscussionThreadId, x.PostedAtUtc });

        builder.HasOne<LmsDiscussionThread>()
            .WithMany()
            .HasForeignKey(x => x.LmsDiscussionThreadId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsCourseAnnouncementConfiguration : IEntityTypeConfiguration<LmsCourseAnnouncement>
{
    public void Configure(EntityTypeBuilder<LmsCourseAnnouncement> builder)
    {
        builder.ToTable("LmsCourseAnnouncements", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.PublishedBy).HasMaxLength(160).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.PublishedAtUtc });

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsFacultyFeedbackConfiguration : IEntityTypeConfiguration<LmsFacultyFeedback>
{
    public void Configure(EntityTypeBuilder<LmsFacultyFeedback> builder)
    {
        builder.ToTable("LmsFacultyFeedbacks", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FeedbackCategory).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Comments).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.AuthorName).HasMaxLength(160).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.StudentId });

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LmsCompletionCertificateConfiguration : IEntityTypeConfiguration<LmsCompletionCertificate>
{
    public void Configure(EntityTypeBuilder<LmsCompletionCertificate> builder)
    {
        builder.ToTable("LmsCompletionCertificates", "lms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CertificateNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.CompletionPercent).HasPrecision(5, 2);
        builder.Property(x => x.FinalScorePercent).HasPrecision(5, 2);
        builder.Property(x => x.IssuedBy).HasMaxLength(160).IsRequired();
        builder.Property(x => x.VerificationHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.RevokeReason).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.CertificateNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.LmsCourseId, x.StudentId }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LmsCourse>()
            .WithMany()
            .HasForeignKey(x => x.LmsCourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
