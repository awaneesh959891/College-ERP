using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Application.Notifications.Validators;
using CollegeERP.Domain.Notifications;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Notifications;

public sealed class NotificationValidatorTests
{
    [Fact]
    public void NotificationValidators_ValidateTemplatesChannelsDispatchesBulkAndJobs()
    {
        var templateValidator = new CreateNotificationTemplateValidator();
        templateValidator.Validate(new CreateNotificationTemplateRequest(
            null, "", "Welcome", NotificationEventType.AdmissionUpdate, NotificationChannel.Email,
            "Subject", "Body", "en-US")).IsValid.ShouldBeFalse();
        templateValidator.Validate(new CreateNotificationTemplateRequest(
            null, "ADM_WELCOME", "Admission Welcome", NotificationEventType.AdmissionUpdate, NotificationChannel.Email,
            "Welcome {{name}}", "Hello {{name}}", "en-US")).IsValid.ShouldBeTrue();

        var channelValidator = new UpsertChannelConfigValidator();
        channelValidator.Validate(new UpsertChannelConfigRequest(
            null, NotificationChannel.WhatsApp, true, true, "MetaCloudWhatsApp", "+15550001", 0, 5, 1000))
            .IsValid.ShouldBeFalse();
        channelValidator.Validate(new UpsertChannelConfigRequest(
            null, NotificationChannel.WhatsApp, true, true, "MetaCloudWhatsApp", "+15550001", 3, 10, 5000))
            .IsValid.ShouldBeTrue();

        var dispatchValidator = new DispatchNotificationValidator();
        // Neither templateCode nor (subject + body)
        dispatchValidator.Validate(new DispatchNotificationRequest(
            null, "KEY-1", NotificationEventType.FeeReminder, NotificationChannel.Email, NotificationPriority.Normal,
            null, "user@college.edu", "Student", null, null, null, null, null, null, true))
            .IsValid.ShouldBeFalse();
        dispatchValidator.Validate(new DispatchNotificationRequest(
            null, "KEY-1", NotificationEventType.FeeReminder, NotificationChannel.Email, NotificationPriority.Normal,
            null, "user@college.edu", "Student", "FEE_REMINDER", null, null, "/finance/operations", null, null, true))
            .IsValid.ShouldBeTrue();

        var bulkValidator = new BulkNotificationValidator();
        bulkValidator.Validate(new BulkNotificationRequest(
            null, null, NotificationEventType.CollegeAnnouncement, [], NotificationPriority.Normal,
            null, "Notice", "Campus closed", null, null, [new BulkRecipientInput(null, "a@b.com", "A")], null, true))
            .IsValid.ShouldBeFalse();
        bulkValidator.Validate(new BulkNotificationRequest(
            null, "BULK-1", NotificationEventType.CollegeAnnouncement, [NotificationChannel.InApp, NotificationChannel.Email],
            NotificationPriority.High, null, "Notice", "Campus event tomorrow", null, null,
            [new BulkRecipientInput(null, "a@b.com", "A")], null, true))
            .IsValid.ShouldBeTrue();

        var jobValidator = new CreateAutomationJobValidator();
        jobValidator.Validate(new CreateAutomationJobRequest(
            null, "JOB-1", "Hourly Check", NotificationEventType.LibraryReminder, "InApp", "Every 2m",
            IntervalMinutes: 2, null, null, "Overdue", "Return books", true))
            .IsValid.ShouldBeFalse();
        jobValidator.Validate(new CreateAutomationJobRequest(
            null, "JOB-1", "Daily Library Reminder", NotificationEventType.LibraryReminder, "InApp,Email", "Daily",
            IntervalMinutes: 1440, null, null, "Overdue", "Return books", true))
            .IsValid.ShouldBeTrue();
    }
}
