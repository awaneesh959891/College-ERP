using CollegeERP.Domain.Exams;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Exams;

public sealed class ExamDomainTests
{
    [Fact]
    public void GradingSystem_ResolveGrade_ShouldMapBandsAndAbsentCorrectly()
    {
        var sysId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        IReadOnlyList<GradingBand> bands =
        [
            GradingBand.Create(tenantId, sysId, "O", 90m, 100m, 10m, true, "Outstanding", 1),
            GradingBand.Create(tenantId, sysId, "A", 75m, 89.99m, 8.5m, true, "Distinction", 2),
            GradingBand.Create(tenantId, sysId, "P", 40m, 74.99m, 5m, true, "Pass", 3),
            GradingBand.Create(tenantId, sysId, "F", 0m, 39.99m, 0m, false, "Fail", 4)
        ];

        GradingSystem.ResolveGrade(bands, 94m, false).ShouldBe(("O", 10m, true));
        GradingSystem.ResolveGrade(bands, 82m, false).ShouldBe(("A", 8.5m, true));
        GradingSystem.ResolveGrade(bands, 34m, false).ShouldBe(("F", 0m, false));
        GradingSystem.ResolveGrade(bands, 99m, true).ShouldBe(("AB", 0m, false));
    }

    [Fact]
    public void StudentExamMark_PublishImmutability_ShouldRejectDirectModificationAndAllowRevaluation()
    {
        var tenantId = Guid.NewGuid();
        var sysId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        IReadOnlyList<GradingBand> bands =
        [
            GradingBand.Create(tenantId, sysId, "A+", 80m, 100m, 9m, true, "Excellent", 1),
            GradingBand.Create(tenantId, sysId, "F", 0m, 39.99m, 0m, false, "Fail", 2)
        ];

        var mark = StudentExamMark.Create(
            tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null,
            12m, 0m, 20m, 0m, 100m, false, "examiner@college.edu", null, now);

        mark.Submit("examiner@college.edu", now);
        mark.Verify("verifier@college.edu", now);
        mark.Approve("approver@college.edu", now);
        mark.Publish(bands, 40m, 1, now);

        mark.IsLocked.ShouldBeTrue();
        mark.Outcome.ShouldBe(ResultOutcome.Fail);
        mark.LetterGrade.ShouldBe("F");

        Should.Throw<InvalidOperationException>(() =>
            mark.UpdateMarks(30m, 0m, 60m, 0m, false, true, "tamper@college.edu", "Silent edit", now.AddMinutes(5)));

        mark.ApplyAuthorizedRevaluationRevision(28m, 0m, 58m, 0m, bands, 40m, 2, "controller@college.edu", "Retotaling error", now.AddHours(1));
        mark.TotalMarks.ShouldBe(86m);
        mark.Outcome.ShouldBe(ResultOutcome.Pass);
        mark.LetterGrade.ShouldBe("A+");
        mark.ResultVersionNumber.ShouldBe(2);
    }

    [Fact]
    public void QuestionPaper_AndBacklog_ShouldEnforceLockAndClearingTransitions()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var paper = QuestionPaper.Create(tenantId, null, Guid.NewGuid(), "QP-101", "Midterm Set A", "Set A", 100m, 180, null);
        paper.Moderate("mod@college.edu", now);
        paper.Approve("dean@college.edu", now);
        paper.Lock();
        paper.Status.ShouldBe(QuestionPaperStatus.Locked);

        Should.Throw<InvalidOperationException>(() => paper.Moderate("late@college.edu", now.AddHours(1)));

        var backlog = StudentBacklog.Create(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        backlog.RegisterSupplementary(Guid.NewGuid());
        backlog.AttemptCount.ShouldBe(2);
        backlog.Status.ShouldBe(BacklogStatus.RegisteredSupplementary);
        backlog.MarkCleared(now.AddMonths(1));
        backlog.Status.ShouldBe(BacklogStatus.Cleared);

        Should.Throw<InvalidOperationException>(() => backlog.RegisterSupplementary(Guid.NewGuid()));
    }
}
