using CollegeERP.Domain.Faculty;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Faculty;

public sealed class FacultyDomainTests
{
    [Fact]
    public void FacultyMember_OnboardingAndStatusTransitions_ShouldEnforceStateRules()
    {
        var tenantId = Guid.NewGuid();
        var member = FacultyMember.Create(
            tenantId,
            "fac-2026-0001",
            "Alan",
            "Mathison",
            "Turing",
            "ALAN.TURING@COLLEGE.EDU",
            "555-2026",
            new DateOnly(1980, 6, 23),
            "Male",
            "10 Enigma Walk",
            "Boston",
            "MA",
            "USA",
            "02115",
            null,
            null,
            FacultyDesignation.Professor,
            EmploymentType.FullTime,
            "Algorithms & Cryptography",
            new DateOnly(2026, 8, 1),
            new DateOnly(2027, 2, 1),
            18m,
            "CS-401",
            null,
            false);

        member.EmployeeCode.ShouldBe("FAC-2026-0001");
        member.Email.ShouldBe("alan.turing@college.edu");
        member.FullName.ShouldBe("Alan Mathison Turing");
        member.Status.ShouldBe(FacultyStatus.Onboarding);
        member.OnboardingCompleted.ShouldBeFalse();

        member.CompleteOnboarding();
        member.Status.ShouldBe(FacultyStatus.Active);
        member.OnboardingCompleted.ShouldBeTrue();

        var relieving = new DateOnly(2030, 5, 31);
        member.ChangeStatus(FacultyStatus.Retired, "Superannuation", relieving);
        member.Status.ShouldBe(FacultyStatus.Retired);
        member.RelievingDate.ShouldBe(relieving);

        member.ChangeStatus(FacultyStatus.Active, "Re-engaged Emeritus", null);
        member.Status.ShouldBe(FacultyStatus.Active);
        member.RelievingDate.ShouldBeNull();
    }

    [Fact]
    public void LeaveRequest_ApproveRejectCancel_ShouldRejectInvalidSecondTransition()
    {
        var tenantId = Guid.NewGuid();
        var facultyId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var leave = FacultyLeaveRequest.Create(
            tenantId,
            facultyId,
            "flv-2026-0001",
            FacultyLeaveType.Conference,
            new DateOnly(2026, 9, 10),
            new DateOnly(2026, 9, 12),
            "Presenting keynote paper");

        leave.RequestNumber.ShouldBe("FLV-2026-0001");
        leave.TotalDays.ShouldBe(3m);
        leave.Status.ShouldBe(LeaveRequestStatus.Pending);

        leave.Approve("Approved for travel", "dean@college.edu", now);
        leave.Status.ShouldBe(LeaveRequestStatus.Approved);

        Should.Throw<InvalidOperationException>(() => leave.Reject("Late override", "dean@college.edu", now.AddHours(1)));
        Should.Throw<InvalidOperationException>(() => leave.Cancel(now.AddHours(2)));
    }

    [Fact]
    public void TimetableSlot_AndSubstitution_ShouldComputeDurationAndUpdateResponse()
    {
        var tenantId = Guid.NewGuid();
        var faculty1 = Guid.NewGuid();
        var faculty2 = Guid.NewGuid();

        var slot = FacultyTimetableSlot.Create(
            tenantId,
            faculty1,
            Guid.NewGuid(),
            null,
            null,
            null,
            Guid.NewGuid(),
            "Theory of Computation",
            "Hall B2",
            DayOfWeek.Monday,
            new TimeOnly(9, 0),
            new TimeOnly(10, 30),
            "Lecture");

        slot.DurationHours.ShouldBe(1.5m);

        var sub = FacultySubstitution.Create(
            tenantId,
            faculty1,
            faculty2,
            null,
            null,
            null,
            "Theory of Computation",
            new DateOnly(2026, 9, 14),
            new TimeOnly(9, 0),
            new TimeOnly(10, 30),
            "Hall B2",
            "Conference travel cover");

        sub.Status.ShouldBe(SubstitutionStatus.Assigned);
        sub.Respond(SubstitutionStatus.Accepted, "Happy to cover the session");
        sub.Status.ShouldBe(SubstitutionStatus.Accepted);
        sub.SubstituteNotes.ShouldBe("Happy to cover the session");
    }
}
