using CollegeERP.Domain.Students;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Students;

public sealed class StudentDomainTests
{
    [Fact]
    public void LifecycleTransitions_PromoteSuspendReinstateAndAlumni_ShouldFollowInvariants()
    {
        var tenantId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var year1Id = Guid.NewGuid();
        var year2Id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var student = Student.Create(
            tenantId,
            "STU-2026-00001",
            "Nadia",
            null,
            "Chen",
            "nadia.chen@college.edu",
            "555-0101",
            new DateOnly(2006, 4, 12),
            StudentGender.Female,
            "O+",
            "Domestic",
            "General",
            "100 Campus Way",
            null,
            "Boston",
            "MA",
            "USA",
            "02115",
            null,
            null,
            null,
            courseId,
            null,
            year1Id,
            null,
            null,
            1,
            "2026-2030",
            new DateOnly(2026, 8, 1),
            new DateOnly(2030, 5, 30),
            "Regular",
            null,
            null,
            null,
            now);

        student.Status.ShouldBe(StudentStatus.Active);

        student.Promote(year2Id, null, null, 2, "Promoted cleanly", now.AddMonths(10));
        student.AcademicYearId.ShouldBe(year2Id);
        student.CurrentYearOfStudy.ShouldBe(2);

        student.Suspend("Disciplinary hold", now.AddDays(14), now.AddMonths(11));
        student.Status.ShouldBe(StudentStatus.Suspended);

        student.Reinstate("Hold cleared", now.AddMonths(11).AddDays(5));
        student.Status.ShouldBe(StudentStatus.Active);
        student.SuspendedUntilUtc.ShouldBeNull();

        student.ConvertToAlumni(new DateOnly(2030, 5, 30), "nadia.alumni@gmail.com", "DeepMind", "Graduated", now.AddYears(4));
        student.Status.ShouldBe(StudentStatus.Alumni);
        student.CurrentEmployer.ShouldBe("DeepMind");

        Should.Throw<InvalidOperationException>(() =>
            student.Suspend("Late suspend", null, now.AddYears(5)));
    }

    [Fact]
    public void FeeItem_AndAssignment_ShouldEnforceBalancesAndSubmissionStates()
    {
        var tenantId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var fee = StudentFeeItem.Create(
            tenantId,
            studentId,
            null,
            null,
            "TUI-SEM1",
            "Semester 1 Tuition",
            "Tuition",
            1000m,
            "USD",
            DateOnly.FromDateTime(now.AddDays(30).UtcDateTime));

        fee.RecordPayment(400m);
        fee.Status.ShouldBe(StudentFeeStatus.PartiallyPaid);
        fee.BalanceAmount.ShouldBe(600m);

        Should.Throw<InvalidOperationException>(() => fee.RecordPayment(700m));

        fee.RecordPayment(600m);
        fee.Status.ShouldBe(StudentFeeStatus.Paid);
        fee.BalanceAmount.ShouldBe(0m);

        var assignment = StudentAssignment.Create(
            tenantId,
            studentId,
            null,
            "Algorithms",
            "Graph Traversal Lab",
            "Implement BFS and DFS",
            now.AddDays(5),
            100m);

        assignment.Submit("https://git.example.edu/lab1", now.AddDays(1));
        assignment.Status.ShouldBe(AssignmentSubmissionStatus.Submitted);

        assignment.Grade(96m, "Excellent asymptotic analysis");
        assignment.Status.ShouldBe(AssignmentSubmissionStatus.Graded);
        assignment.Score.ShouldBe(96m);

        Should.Throw<InvalidOperationException>(() =>
            assignment.Submit("Attempt after grading", now.AddDays(2)));
    }
}
