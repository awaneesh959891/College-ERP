using CollegeERP.Domain.Notifications;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Notifications;

public sealed class NotificationDomainTests
{
    [Fact]
    public void NotificationTemplateRenderer_ReplacesPlaceholdersCaseInsensitivelyAndPreservesMissing()
    {
        var template = "Hello {{studentName}}, your {{FeeTerm}} balance is {{amount}} ({{unknown}}).";
        var vars = new Dictionary<string, string>
        {
            ["StudentName"] = "Mia Patel",
            ["feeterm"] = "Fall 2026",
            ["AMOUNT"] = "$1,250.00"
        };

        var rendered = NotificationTemplateRenderer.Render(template, vars);

        rendered.ShouldBe("Hello Mia Patel, your Fall 2026 balance is $1,250.00 ({{unknown}}).");
    }

    [Fact]
    public void NotificationMessage_AppliesExponentialBackoffThenDeadLettersAndRequeues()
    {
        var tenantId = Guid.NewGuid();
        var t0 = DateTimeOffset.Parse("2026-12-17T10:00:00Z");

        var message = NotificationMessage.Create(
            tenantId,
            "IDEM-RETRY-1",
            batchId: null,
            NotificationEventType.FeeReminder,
            NotificationChannel.Email,
            NotificationPriority.High,
            Guid.NewGuid(),
            "fail://bounce@college.edu",
            "Bounce Test",
            "Fee Due",
            "Please pay",
            "/finance/operations",
            scheduledForUtc: null,
            now: t0,
            maxRetries: 3);

        message.Status.ShouldBe(NotificationDeliveryStatus.Queued);

        // Retry 1: backoff = 10 * 2^0 = 10s
        var dl1 = message.RecordFailureAndScheduleRetryOrDeadLetter("SMTP 421", t0, baseRetryDelaySeconds: 10);
        dl1.ShouldBeFalse();
        message.Status.ShouldBe(NotificationDeliveryStatus.Retrying);
        message.RetryCount.ShouldBe(1);
        message.NextRetryAtUtc.ShouldBe(t0.AddSeconds(10));

        // Retry 2: backoff = 10 * 2^1 = 20s
        var t1 = t0.AddSeconds(15);
        var dl2 = message.RecordFailureAndScheduleRetryOrDeadLetter("SMTP 421 again", t1, baseRetryDelaySeconds: 10);
        dl2.ShouldBeFalse();
        message.Status.ShouldBe(NotificationDeliveryStatus.Retrying);
        message.RetryCount.ShouldBe(2);
        message.NextRetryAtUtc.ShouldBe(t1.AddSeconds(20));

        // Retry 3 (== MaxRetries): dead-lettered
        var t2 = t1.AddSeconds(25);
        var dl3 = message.RecordFailureAndScheduleRetryOrDeadLetter("SMTP 550 permanent", t2, baseRetryDelaySeconds: 10);
        dl3.ShouldBeTrue();
        message.Status.ShouldBe(NotificationDeliveryStatus.DeadLettered);
        message.DeadLetteredAtUtc.ShouldBe(t2);
        message.NextRetryAtUtc.ShouldBeNull();

        // Requeue from DLQ with corrected recipient address
        var t3 = t2.AddMinutes(5);
        message.RequeueFromDeadLetter("fixed@college.edu", t3);
        message.Status.ShouldBe(NotificationDeliveryStatus.Queued);
        message.RecipientAddress.ShouldBe("fixed@college.edu");
        message.RetryCount.ShouldBe(0);
        message.DeadLetteredAtUtc.ShouldBeNull();
        message.NextRetryAtUtc.ShouldBe(t3);
    }

    [Fact]
    public void NotificationMessage_FutureScheduledStartsInScheduledStatusAndMarksReadOnce()
    {
        var now = DateTimeOffset.UtcNow;
        var msg = NotificationMessage.Create(
            Guid.NewGuid(), "SCHED-1", null, NotificationEventType.ExamAnnouncement,
            NotificationChannel.InApp, NotificationPriority.Normal, Guid.NewGuid(),
            "user@college.edu", "Student", "Exam Hall", "Hall A", null,
            scheduledForUtc: now.AddHours(2), now: now);

        msg.Status.ShouldBe(NotificationDeliveryStatus.Scheduled);
        msg.MarkDelivered("INAPP-1", now.AddHours(2));
        msg.Status.ShouldBe(NotificationDeliveryStatus.Delivered);

        var firstRead = now.AddHours(2).AddMinutes(1);
        msg.MarkRead(firstRead);
        msg.MarkRead(firstRead.AddMinutes(10));
        msg.ReadAtUtc.ShouldBe(firstRead);
    }

    [Fact]
    public void UserPreferenceAndAutomationJob_EnforceChannelOptOutAndRecurringScheduleAdvance()
    {
        var pref = UserNotificationPreference.Create(
            Guid.NewGuid(), Guid.NewGuid(), NotificationEventType.FeeReminder,
            enableInApp: true, enableEmail: false, enableSms: true, enablePush: false, enableWhatsApp: false);

        pref.IsChannelEnabled(NotificationChannel.InApp).ShouldBeTrue();
        pref.IsChannelEnabled(NotificationChannel.Email).ShouldBeFalse();
        pref.IsChannelEnabled(NotificationChannel.Sms).ShouldBeTrue();
        pref.IsChannelEnabled(NotificationChannel.Push).ShouldBeFalse();
        pref.IsChannelEnabled(NotificationChannel.WhatsApp).ShouldBeFalse();

        var runAt = DateTimeOffset.Parse("2026-12-17T08:00:00Z");
        var recurringJob = ScheduledAutomationJob.Create(
            Guid.NewGuid(), "FEE-DAILY", "Daily Fee Reminder", NotificationEventType.FeeReminder,
            "InApp,Email", "Every 60m", intervalMinutes: 60, nextRunAtUtc: runAt,
            templateCode: "FEE_DUE", payloadJson: "{}", isRecurring: true);

        recurringJob.MarkExecuted(runAt, "Dispatched 12 reminders");
        recurringJob.ExecutionCount.ShouldBe(1);
        recurringJob.Status.ShouldBe(AutomationJobStatus.Scheduled);
        recurringJob.NextRunAtUtc.ShouldBe(runAt.AddMinutes(60));

        var oneShotJob = ScheduledAutomationJob.Create(
            Guid.NewGuid(), "RESULT-ONESHOT", "Result Blast", NotificationEventType.ResultPublished,
            "InApp", "Once", intervalMinutes: 60, nextRunAtUtc: runAt,
            templateCode: null, payloadJson: "{}", isRecurring: false);

        oneShotJob.MarkExecuted(runAt, "Published 100");
        oneShotJob.Status.ShouldBe(AutomationJobStatus.Completed);
    }
}
