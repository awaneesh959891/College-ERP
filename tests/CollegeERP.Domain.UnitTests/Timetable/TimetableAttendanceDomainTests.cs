using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Timetable;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Timetable;

public sealed class TimetableAttendanceDomainTests
{
    [Fact]
    public void TimetableSchedule_PublishNewVersionAndArchive_ShouldTrackVersionsCleanly()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var schedule = TimetableSchedule.Create(
            tenantId,
            "tt-2026-0001",
            "B.Tech CS Sem 1",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 12, 20),
            "Master section timetable");

        schedule.Code.ShouldBe("TT-2026-0001");
        schedule.Status.ShouldBe(TimetableStatus.Draft);
        schedule.CurrentVersionNumber.ShouldBe(1);

        schedule.Publish("registrar@college.edu", now);
        schedule.Status.ShouldBe(TimetableStatus.Published);
        schedule.PublishedBy.ShouldBe("registrar@college.edu");

        var nextVer = schedule.CreateNewDraftVersion();
        nextVer.ShouldBe(2);
        schedule.CurrentVersionNumber.ShouldBe(2);
        schedule.Status.ShouldBe(TimetableStatus.Draft);

        schedule.Archive();
        schedule.Status.ShouldBe(TimetableStatus.Archived);
    }

    [Fact]
    public void AttendanceRuleConfig_CalculateEffectivePercentage_ShouldApplyLateWeightAndConversions()
    {
        var rule = AttendanceRuleConfig.Create(
            Guid.NewGuid(),
            null,
            "Strict Engineering Rule",
            75m,
            80m,
            65m,
            10,
            0.5m,
            3,
            false,
            true,
            10,
            true,
            true,
            7,
            true);

        // Total = 10 sessions: 6 Present, 3 Late (3 / 3 = 1 converted to Absent, remaining 2 credited @ 0.5 = 1.0), 1 Absent
        // Effective present = 6 + 1.0 = 7.0 / 10 = 70.0%
        var pct = rule.CalculateEffectiveAttendancePercentage(presentCount: 6, excusedCount: 0, lateCount: 3, absentCount: 1);
        pct.ShouldBe(70.00m);
    }

    [Fact]
    public void AttendanceSession_AndCorrectionRequest_ShouldEnforceStateTransitions()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var session = AttendanceRegisterSession.Create(
            tenantId,
            null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            new DateOnly(2026, 9, 10),
            new TimeOnly(9, 0),
            new TimeOnly(10, 0),
            "Graph Algorithms",
            AttendanceCaptureMethod.Manual,
            true,
            "prof@college.edu",
            now);

        session.ApprovalStatus.ShouldBe(AttendanceSessionApprovalStatus.PendingApproval);
        session.OpenQrWindow("QR-TEST1234", "HASH", now.AddMinutes(10));
        session.IsQrActive.ShouldBeTrue();
        session.CloseQrWindow();
        session.IsQrActive.ShouldBeFalse();

        session.Approve("hod@college.edu", "Verified register", now.AddMinutes(15));
        session.ApprovalStatus.ShouldBe(AttendanceSessionApprovalStatus.Approved);
        session.Lock("dean@college.edu", now.AddDays(1));
        session.ApprovalStatus.ShouldBe(AttendanceSessionApprovalStatus.Locked);

        Should.Throw<InvalidOperationException>(() => session.Reject("hod@college.edu", "Too late", now.AddDays(2)));

        var correction = AttendanceCorrectionRequest.Create(
            tenantId,
            session.Id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "acr-2026-00001",
            StudentSessionAttendanceStatus.Absent,
            StudentSessionAttendanceStatus.Present,
            "Attended lab demo concurrently",
            null,
            "student@college.edu");

        correction.Approve("faculty@college.edu", "Confirmed attendance", now);
        correction.Status.ShouldBe(AttendanceCorrectionStatus.Approved);
        Should.Throw<InvalidOperationException>(() => correction.Reject("faculty@college.edu", "Duplicate", now.AddMinutes(5)));
    }
}
