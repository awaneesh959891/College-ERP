using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Identity;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests;

public sealed class AdmissionsDomainTests
{
    [Fact]
    public void AdmissionCycle_ShouldGenerateSequentialStudentIds()
    {
        var cycle = AdmissionCycle.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "adm2026",
            "Fall 2026 Admissions",
            "Applications open",
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 8, 31),
            50m,
            500m,
            "usd",
            60m,
            true,
            true,
            "[]",
            "mit",
            true);

        cycle.Code.ShouldBe("ADM2026");
        cycle.CurrencyCode.ShouldBe("USD");
        cycle.GenerateNextStudentId(2026).ShouldBe("MIT-2026-00001");
        cycle.GenerateNextStudentId(2026).ShouldBe("MIT-2026-00002");
        cycle.StudentIdSequence.ShouldBe(2);
    }

    [Fact]
    public void AdmissionApplication_ShouldTrackEligibilityPaymentsAndEnrollment()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var app = AdmissionApplication.Create(
            tenantId,
            Guid.NewGuid(),
            "app-mit-2026-0001",
            "hash",
            "Ada",
            "Lovelace",
            "Ada@Example.EDU",
            "+1-555-0100",
            new DateOnly(2007, 12, 10),
            "Female",
            "101 Science St",
            "Boston",
            "MA",
            "USA",
            null,
            null,
            ReservationCategory.General,
            "High School",
            "Academy",
            "CBSE",
            94.5m,
            2026,
            Guid.NewGuid(),
            null,
            null,
            null,
            "{}",
            true,
            now);

        app.ApplicationNumber.ShouldBe("APP-MIT-2026-0001");
        app.Email.ShouldBe("ada@example.edu");
        app.CurrentStage.ShouldBe(AdmissionStage.Submitted);

        app.SetEligibility(true, "Meets all cutoffs", advanceStage: true);
        app.CurrentStage.ShouldBe(AdmissionStage.EligibilityReview);

        app.Approve(now.AddHours(1), "Approved");
        app.CurrentStage.ShouldBe(AdmissionStage.Approved);

        app.MarkPayment(PaymentPurpose.ApplicationFee);
        app.MarkPayment(PaymentPurpose.AdmissionFee);
        app.ApplicationFeePaid.ShouldBeTrue();
        app.AdmissionFeePaid.ShouldBeTrue();
        app.CurrentStage.ShouldBe(AdmissionStage.FeePaid);

        app.CompleteEnrollment("MIT-2026-00001", Guid.NewGuid(), now.AddHours(2));
        app.CurrentStage.ShouldBe(AdmissionStage.Enrolled);
        app.GeneratedStudentId.ShouldBe("MIT-2026-00001");
    }

    [Fact]
    public void EntranceScore_Counseling_SeatAllocation_AndPermissions_ShouldEnforceInvariants()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var score = EntranceExamScore.Record(tenantId, Guid.NewGuid(), Guid.NewGuid(), "ht001", 82m, 100m, 40m, true, null, now);
        score.HallTicketNumber.ShouldBe("HT001");
        score.IsQualified.ShouldBeTrue();
        score.Percentage.ShouldBe(82m);

        var session = CounselingSession.Create(tenantId, Guid.NewGuid(), "Round 1", new DateOnly(2026, 7, 1), "10:00", "12:00", "Room 1", "Dr. Rao", 1, CounselingSessionStatus.Open, null);
        session.ReserveNextSlot().ShouldBe(1);
        session.Status.ShouldBe(CounselingSessionStatus.Full);

        var seat = SeatAllocation.CreateWaitlisted(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, ReservationCategory.OBC, 5, 1, now, null);
        seat.Status.ShouldBe(SeatAllocationStatus.Waitlisted);
        seat.PromoteFromWaitlist(now.AddDays(1), now.AddDays(8), "Promoted");
        seat.Status.ShouldBe(SeatAllocationStatus.Promoted);
        seat.WaitlistPosition.ShouldBeNull();

        var ownerPerms = Permissions.GetDefaultPermissionsForRole(SystemRoles.CollegeOwner);
        ownerPerms.ShouldContain(Permissions.Admissions.Manage);
        ownerPerms.ShouldContain(Permissions.Admissions.Review);
        ownerPerms.ShouldContain(Permissions.Admissions.Enroll);
    }
}
