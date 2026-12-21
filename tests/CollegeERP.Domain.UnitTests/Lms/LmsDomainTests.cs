using CollegeERP.Domain.Lms;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Lms;

public sealed class LmsDomainTests
{
    [Fact]
    public void LmsCourseEnrollment_UpdateProgress_ShouldComputeCompletionAndTimestamp()
    {
        var now = DateTimeOffset.UtcNow;
        var en = LmsCourseEnrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);

        en.UpdateProgress(completedLessons: 2, totalPublishedLessons: 4, now);
        en.CompletionPercent.ShouldBe(50m);
        en.CompletedAtUtc.ShouldBeNull();

        en.UpdateProgress(completedLessons: 4, totalPublishedLessons: 4, now.AddHours(1));
        en.CompletionPercent.ShouldBe(100m);
        en.CompletedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void LmsAssignmentSubmission_Grade_ShouldApplyLatePenaltyWhenLate()
    {
        var due = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var lateAt = due.AddHours(4);
        var sub = LmsAssignmentSubmission.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Submitted late solution", due, lateAt);

        sub.IsLate.ShouldBeTrue();
        sub.Status.ShouldBe(LmsSubmissionStatus.LateSubmitted);

        sub.Grade(rawScore: 80m, maxScore: 100m, latePenaltyPercent: 10m, "Well structured", false, "prof@alpha.edu", lateAt.AddDays(1));
        sub.RawScore.ShouldBe(80m);
        sub.FinalScore.ShouldBe(72m);
        sub.Status.ShouldBe(LmsSubmissionStatus.Graded);
    }

    [Fact]
    public void LmsQuizAttempt_SubmitAndGrade_ShouldEvaluatePassThreshold()
    {
        var now = DateTimeOffset.UtcNow;
        var attempt = LmsQuizAttempt.Start(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, 20m, now);

        attempt.SubmitAndGrade("[]", scoreObtained: 15m, maxScore: 20m, passingPercent: 70m, now.AddMinutes(10));
        attempt.Percentage.ShouldBe(75m);
        attempt.Passed.ShouldBeTrue();
        attempt.Status.ShouldBe(QuizAttemptStatus.Graded);
    }

    [Fact]
    public void LmsCompletionCertificate_Revoke_ShouldMarkRevokedWithReason()
    {
        var cert = LmsCompletionCertificate.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "LMS-CERT-001", 100m, 92.5m, "faculty@alpha.edu", "HASH", DateTimeOffset.UtcNow);

        cert.IsRevoked.ShouldBeFalse();
        cert.Revoke("Academic integrity review");
        cert.IsRevoked.ShouldBeTrue();
        cert.RevokeReason.ShouldBe("Academic integrity review");
    }
}
