using CollegeERP.Domain.Services;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Services;

public sealed class ServicesDomainTests
{
    [Fact]
    public void StudentServiceRequest_EnforcesSequentialMultiStageApprovalsWithAuditTrail()
    {
        var tenantId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var now = DateTimeOffset.Parse("2026-12-17T10:00:00Z");

        var chain = ServiceApprovalChain.Create(tenantId, "TC_CHAIN", "3-Stage TC", StudentServiceType.TransferCertificate, null, true);
        chain.AddStep(1, "Library Clearance", "Librarian", "Library", 24);
        chain.AddStep(2, "Accounts Clearance", "Accountant", "Finance", 24);
        chain.AddStep(3, "Principal Sign-off", "Principal", "Administration", 48);

        var req = StudentServiceRequest.Create(
            tenantId, "SRV-20261217-TC01", studentId, actorId, "student@college.edu",
            StudentServiceType.TransferCertificate, chain.Id, "Graduating Transfer", null,
            "MIT", "NoDues.pdf", null, chain.Steps.Count, now);

        foreach (var s in chain.Steps.OrderBy(x => x.StepOrder))
        {
            req.AddApprovalStep(s.StepOrder, s.StepName, s.ApproverRole, s.DepartmentLabel);
        }

        // Skipping step 1 to approve step 2 directly must throw
        Should.Throw<InvalidOperationException>(() =>
            req.RecordStepDecision(2, ApprovalStepDecision.Approved, actorId, "acc@college.edu", "Accountant", "Jump", now));

        var log1 = req.RecordStepDecision(1, ApprovalStepDecision.Approved, actorId, "lib@college.edu", "Librarian", "Cleared", now);
        log1.PreviousStatus.ShouldBe(ServiceRequestStatus.InReview);
        log1.NewStatus.ShouldBe(ServiceRequestStatus.InReview);
        req.CurrentStepOrder.ShouldBe(2);

        req.RecordStepDecision(2, ApprovalStepDecision.Approved, actorId, "acc@college.edu", "Accountant", "Zero dues", now.AddMinutes(5));
        req.CurrentStepOrder.ShouldBe(3);

        var log3 = req.RecordStepDecision(3, ApprovalStepDecision.Approved, actorId, "principal@college.edu", "Principal", "Approved", now.AddMinutes(10));
        log3.NewStatus.ShouldBe(ServiceRequestStatus.Approved);
        req.Status.ShouldBe(ServiceRequestStatus.Approved);
    }

    [Fact]
    public void VerifiableStudentCertificate_VerifiesSha256IntegrityAndInvalidatesOnRevocation()
    {
        var now = DateTimeOffset.Parse("2026-12-17T12:00:00Z");
        var cert = VerifiableStudentCertificate.Issue(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            StudentServiceType.BonafideCertificate,
            "CERT-20261217-001", "QR-ABC123", "/verify-certificate/QR-ABC123",
            "Elena Vance", "STU-2026-009", "B.Tech CS", "Alpha Tech",
            "Official bonafide student certificate", "registrar@alpha.edu", now, null);

        cert.DigitalSignatureHash.Length.ShouldBe(64);
        cert.VerifyIntegrity().ShouldBeTrue();

        cert.Revoke("Duplicate issuance", now.AddHours(1));
        cert.IsRevoked.ShouldBeTrue();
        cert.VerifyIntegrity().ShouldBeFalse();
    }

    [Fact]
    public void ParentMeetingAndGrievanceAndTicket_TrackLifecycleTransitions()
    {
        var now = DateTimeOffset.UtcNow;
        var meeting = ParentMeetingRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Parent Name",
            null, "Prof. Ada", "Semester Attendance Review", "Discuss attendance",
            now.AddDays(2), "Virtual Video Call");

        meeting.Status.ShouldBe(ParentMeetingStatus.Requested);
        meeting.Respond(ParentMeetingStatus.Confirmed, now.AddDays(2).AddHours(1), "https://meet.example/ptm", "Confirmed slot", "ada@college.edu", now);
        meeting.Status.ShouldBe(ParentMeetingStatus.Confirmed);
        meeting.MeetingLocationOrLink.ShouldBe("https://meet.example/ptm");

        var grv = StudentGrievance.Create(
            Guid.NewGuid(), "GRV-1", Guid.NewGuid(), Guid.NewGuid(), true,
            GrievanceCategory.Hostel, GrievancePriority.High, "Water heater fault", "Block B floor 2", now);
        grv.UpdateStatus(GrievanceStatus.UnderInvestigation, "Warden", escalate: true, "Escalated to Chief Warden", "warden@college.edu", now);
        grv.Status.ShouldBe(GrievanceStatus.Escalated);
        grv.EscalationLevel.ShouldBe(2);

        var tkt = HelpdeskTicket.Create(
            Guid.NewGuid(), "TKT-1", Guid.NewGuid(), Guid.NewGuid(), "Student",
            HelpdeskTicketCategory.PortalAccess, GrievancePriority.Medium, "Password reset", "Locked portal", now);
        tkt.AddComment(Guid.NewGuid(), "support@college.edu", "CollegeAdmin", isInternalNote: false, "Reset link emailed", now);
        tkt.Status.ShouldBe(HelpdeskTicketStatus.InProgress);
        tkt.Comments.Count.ShouldBe(1);
    }
}
