using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Campus;
using CollegeERP.Domain.Finance;
using CollegeERP.Domain.Hr;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Lms;
using CollegeERP.Domain.Notifications;
using CollegeERP.Domain.Placement;
using CollegeERP.Domain.Platform;
using CollegeERP.Domain.Reporting;
using CollegeERP.Domain.SaasPlatform;
using CollegeERP.Domain.Services;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Domain.Timetable;
using CollegeERP.Domain.Website;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserInvitation> UserInvitations { get; }
    DbSet<UserSession> UserSessions { get; }
    DbSet<LoginHistoryEntry> LoginHistory { get; }
    DbSet<PasswordHistoryEntry> PasswordHistory { get; }

    DbSet<College> Colleges { get; }
    DbSet<CollegeERP.Domain.Tenancy.Campus> Campuses { get; }
    DbSet<SubscriptionPlan> SubscriptionPlans { get; }
    DbSet<CollegeSubscription> CollegeSubscriptions { get; }
    DbSet<CollegeFeatureOverride> CollegeFeatureOverrides { get; }
    DbSet<CollegeSetting> CollegeSettings { get; }
    DbSet<TenantDataExportRequest> TenantDataExportRequests { get; }

    DbSet<Department> Departments { get; }
    DbSet<AcademicProgram> AcademicPrograms { get; }
    DbSet<Course> Courses { get; }
    DbSet<Branch> Branches { get; }
    DbSet<AcademicYear> AcademicYears { get; }
    DbSet<Semester> Semesters { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<Section> Sections { get; }
    DbSet<Building> Buildings { get; }
    DbSet<Classroom> Classrooms { get; }
    DbSet<Holiday> Holidays { get; }
    DbSet<WorkingDayConfig> WorkingDayConfigs { get; }
    DbSet<AcademicCalendarEvent> AcademicCalendarEvents { get; }
    DbSet<CollegeNotice> CollegeNotices { get; }
    DbSet<DocumentTemplate> DocumentTemplates { get; }
    DbSet<ApprovalWorkflow> ApprovalWorkflows { get; }

    DbSet<AdmissionCycle> AdmissionCycles { get; }
    DbSet<AdmissionFormConfig> AdmissionFormConfigs { get; }
    DbSet<AdmissionQuotaRule> AdmissionQuotaRules { get; }
    DbSet<AdmissionApplication> AdmissionApplications { get; }
    DbSet<AdmissionApplicationHistory> AdmissionApplicationHistories { get; }
    DbSet<AdmissionDocument> AdmissionDocuments { get; }
    DbSet<AdmissionPayment> AdmissionPayments { get; }
    DbSet<EntranceExam> EntranceExams { get; }
    DbSet<EntranceExamScore> EntranceExamScores { get; }
    DbSet<CounselingSession> CounselingSessions { get; }
    DbSet<CounselingAppointment> CounselingAppointments { get; }
    DbSet<SeatAllocation> SeatAllocations { get; }
    DbSet<AdmissionOfferLetter> AdmissionOfferLetters { get; }
    DbSet<EnrolledStudentRecord> EnrolledStudentRecords { get; }

    DbSet<Student> Students { get; }
    DbSet<StudentGuardian> StudentGuardians { get; }
    DbSet<StudentEmergencyContact> StudentEmergencyContacts { get; }
    DbSet<StudentAcademicHistory> StudentAcademicHistories { get; }
    DbSet<StudentDocument> StudentDocuments { get; }
    DbSet<StudentIdCard> StudentIdCards { get; }
    DbSet<StudentSemesterRegistration> StudentSemesterRegistrations { get; }
    DbSet<StudentCourseRegistration> StudentCourseRegistrations { get; }
    DbSet<StudentLifecycleEvent> StudentLifecycleEvents { get; }
    DbSet<StudentDisciplinaryRecord> StudentDisciplinaryRecords { get; }
    DbSet<StudentRequest> StudentRequests { get; }
    DbSet<StudentCertificate> StudentCertificates { get; }
    DbSet<StudentCommunication> StudentCommunications { get; }
    DbSet<StudentTimetableEntry> StudentTimetableEntries { get; }
    DbSet<StudentExamSchedule> StudentExamSchedules { get; }
    DbSet<StudentAssignment> StudentAssignments { get; }
    DbSet<StudentFeeItem> StudentFeeItems { get; }
    DbSet<StudentFeePayment> StudentFeePayments { get; }
    DbSet<StudentLibraryLoan> StudentLibraryLoans { get; }

    DbSet<FacultyMember> FacultyMembers { get; }
    DbSet<FacultyQualification> FacultyQualifications { get; }
    DbSet<FacultyEmploymentHistory> FacultyEmploymentHistories { get; }
    DbSet<FacultyDepartmentAssignment> FacultyDepartmentAssignments { get; }
    DbSet<FacultyDocument> FacultyDocuments { get; }
    DbSet<FacultySubjectAllocation> FacultySubjectAllocations { get; }
    DbSet<FacultyClassAllocation> FacultyClassAllocations { get; }
    DbSet<FacultyTimetableSlot> FacultyTimetableSlots { get; }
    DbSet<FacultyExamResponsibility> FacultyExamResponsibilities { get; }
    DbSet<FacultyAttendanceRecord> FacultyAttendanceRecords { get; }
    DbSet<FacultyLeaveRequest> FacultyLeaveRequests { get; }
    DbSet<FacultySubstitution> FacultySubstitutions { get; }
    DbSet<FacultyAnnouncement> FacultyAnnouncements { get; }
    DbSet<FacultyPerformanceRecord> FacultyPerformanceRecords { get; }
    DbSet<ClassAttendanceSession> ClassAttendanceSessions { get; }
    DbSet<ClassAttendanceEntry> ClassAttendanceEntries { get; }

    DbSet<TimetableSchedule> TimetableSchedules { get; }
    DbSet<TimetableEntry> TimetableEntries { get; }
    DbSet<TimetableVersionSnapshot> TimetableVersionSnapshots { get; }
    DbSet<TimetableChangeLog> TimetableChangeLogs { get; }
    DbSet<FacultyAvailabilitySlot> FacultyAvailabilitySlots { get; }
    DbSet<TimetableSubstitution> TimetableSubstitutions { get; }
    DbSet<AttendanceRuleConfig> AttendanceRuleConfigs { get; }
    DbSet<AttendanceRegisterSession> AttendanceRegisterSessions { get; }
    DbSet<AttendanceRegisterRecord> AttendanceRegisterRecords { get; }
    DbSet<AttendanceCorrectionRequest> AttendanceCorrectionRequests { get; }
    DbSet<AttendanceShortageAlert> AttendanceShortageAlerts { get; }
    DbSet<BiometricDeviceIntegration> BiometricDeviceIntegrations { get; }
    DbSet<BiometricPunchLog> BiometricPunchLogs { get; }

    DbSet<GradingSystem> GradingSystems { get; }
    DbSet<GradingBand> GradingBands { get; }
    DbSet<ExamTypeConfig> ExamTypeConfigs { get; }
    DbSet<ExamCycle> ExamCycles { get; }
    DbSet<ExamScheduleSlot> ExamScheduleSlots { get; }
    DbSet<ExamHallAllocation> ExamHallAllocations { get; }
    DbSet<ExamSeatAssignment> ExamSeatAssignments { get; }
    DbSet<ExamHallTicket> ExamHallTickets { get; }
    DbSet<QuestionBankItem> QuestionBankItems { get; }
    DbSet<QuestionPaper> QuestionPapers { get; }
    DbSet<QuestionPaperQuestion> QuestionPaperQuestions { get; }
    DbSet<StudentExamMark> StudentExamMarks { get; }
    DbSet<StudentSemesterResult> StudentSemesterResults { get; }
    DbSet<ExamResultVersion> ExamResultVersions { get; }
    DbSet<ExamResultAuditLog> ExamResultAuditLogs { get; }
    DbSet<RevaluationRequest> RevaluationRequests { get; }
    DbSet<StudentBacklog> StudentBacklogs { get; }

    DbSet<TaxConfiguration> TaxConfigurations { get; }
    DbSet<FeeStructure> FeeStructures { get; }
    DbSet<FeeStructureLine> FeeStructureLines { get; }
    DbSet<InstallmentPlanTemplate> InstallmentPlanTemplates { get; }
    DbSet<ConcessionScholarshipScheme> ConcessionScholarshipSchemes { get; }
    DbSet<StudentFeeAssignment> StudentFeeAssignments { get; }
    DbSet<StudentConcessionAward> StudentConcessionAwards { get; }
    DbSet<FeeInvoice> FeeInvoices { get; }
    DbSet<FeeInvoiceLine> FeeInvoiceLines { get; }
    DbSet<FeeInstallment> FeeInstallments { get; }
    DbSet<FinancePayment> FinancePayments { get; }
    DbSet<PaymentWebhookEvent> PaymentWebhookEvents { get; }
    DbSet<PaymentRefund> PaymentRefunds { get; }
    DbSet<LedgerAccount> LedgerAccounts { get; }
    DbSet<LedgerJournalEntry> LedgerJournalEntries { get; }
    DbSet<LedgerJournalLine> LedgerJournalLines { get; }
    DbSet<FeeReminderLog> FeeReminderLogs { get; }

    DbSet<LmsCourse> LmsCourses { get; }
    DbSet<LmsCourseEnrollment> LmsCourseEnrollments { get; }
    DbSet<LmsLearningModule> LmsLearningModules { get; }
    DbSet<LmsLesson> LmsLessons { get; }
    DbSet<LmsLessonProgress> LmsLessonProgresses { get; }
    DbSet<LmsAssignment> LmsAssignments { get; }
    DbSet<LmsAssignmentSubmission> LmsAssignmentSubmissions { get; }
    DbSet<LmsQuestionBankItem> LmsQuestionBankItems { get; }
    DbSet<LmsQuiz> LmsQuizzes { get; }
    DbSet<LmsQuizQuestion> LmsQuizQuestions { get; }
    DbSet<LmsQuizAttempt> LmsQuizAttempts { get; }
    DbSet<LmsDiscussionThread> LmsDiscussionThreads { get; }
    DbSet<LmsDiscussionReply> LmsDiscussionReplies { get; }
    DbSet<LmsCourseAnnouncement> LmsCourseAnnouncements { get; }
    DbSet<LmsFacultyFeedback> LmsFacultyFeedbacks { get; }
    DbSet<LmsCompletionCertificate> LmsCompletionCertificates { get; }

    DbSet<LibraryBook> LibraryBooks { get; }
    DbSet<LibraryBookCopy> LibraryBookCopies { get; }
    DbSet<LibraryBookIssue> LibraryBookIssues { get; }
    DbSet<LibraryBookReservation> LibraryBookReservations { get; }
    DbSet<HostelBuilding> HostelBuildings { get; }
    DbSet<HostelRoom> HostelRooms { get; }
    DbSet<HostelBed> HostelBeds { get; }
    DbSet<HostelAllocation> HostelAllocations { get; }
    DbSet<HostelVisitorLog> HostelVisitorLogs { get; }
    DbSet<HostelComplaint> HostelComplaints { get; }
    DbSet<HostelMovementLog> HostelMovementLogs { get; }
    DbSet<TransportDriver> TransportDrivers { get; }
    DbSet<TransportVehicle> TransportVehicles { get; }
    DbSet<TransportRoute> TransportRoutes { get; }
    DbSet<TransportStop> TransportStops { get; }
    DbSet<TransportStudentAssignment> TransportStudentAssignments { get; }
    DbSet<TransportVehicleMaintenance> TransportVehicleMaintenances { get; }
    DbSet<TransportTripSchedule> TransportTripSchedules { get; }

    DbSet<HrDesignation> HrDesignations { get; }
    DbSet<HrEmployee> HrEmployees { get; }
    DbSet<HrLeavePolicy> HrLeavePolicies { get; }
    DbSet<HrLeaveRequest> HrLeaveRequests { get; }
    DbSet<HrAttendanceRecord> HrAttendanceRecords { get; }
    DbSet<HrPayrollConfiguration> HrPayrollConfigurations { get; }
    DbSet<HrStatutoryRule> HrStatutoryRules { get; }
    DbSet<HrSalaryStructure> HrSalaryStructures { get; }
    DbSet<HrSalaryComponent> HrSalaryComponents { get; }
    DbSet<HrPayrollRun> HrPayrollRuns { get; }
    DbSet<HrPayslip> HrPayslips { get; }
    DbSet<HrReimbursementClaim> HrReimbursementClaims { get; }
    DbSet<HrEmployeeDocument> HrEmployeeDocuments { get; }
    DbSet<HrExitRequest> HrExitRequests { get; }

    DbSet<PlacementCompany> PlacementCompanies { get; }
    DbSet<PlacementRecruiter> PlacementRecruiters { get; }
    DbSet<PlacementDrive> PlacementDrives { get; }
    DbSet<StudentResume> StudentResumes { get; }
    DbSet<PlacementApplication> PlacementApplications { get; }
    DbSet<PlacementInterviewSchedule> PlacementInterviewSchedules { get; }
    DbSet<PlacementOfferLetter> PlacementOfferLetters { get; }
    DbSet<StudentInternship> StudentInternships { get; }
    DbSet<AlumniPlacementRecord> AlumniPlacementRecords { get; }

    DbSet<NotificationTemplate> NotificationTemplates { get; }
    DbSet<TenantChannelConfiguration> TenantChannelConfigurations { get; }
    DbSet<UserNotificationPreference> UserNotificationPreferences { get; }
    DbSet<NotificationMessage> NotificationMessages { get; }
    DbSet<NotificationDeadLetter> NotificationDeadLetters { get; }
    DbSet<NotificationIdempotencyRecord> NotificationIdempotencyRecords { get; }
    DbSet<ScheduledAutomationJob> ScheduledAutomationJobs { get; }

    DbSet<ParentStudentLink> ParentStudentLinks { get; }
    DbSet<ParentFacultyMessage> ParentFacultyMessages { get; }
    DbSet<ParentMeetingRequest> ParentMeetingRequests { get; }
    DbSet<ServiceApprovalChain> ServiceApprovalChains { get; }
    DbSet<ServiceApprovalChainStep> ServiceApprovalChainSteps { get; }
    DbSet<StudentServiceRequest> StudentServiceRequests { get; }
    DbSet<ServiceRequestApprovalStep> ServiceRequestApprovalSteps { get; }
    DbSet<ServiceApprovalAuditLog> ServiceApprovalAuditLogs { get; }
    DbSet<VerifiableStudentCertificate> VerifiableStudentCertificates { get; }
    DbSet<StudentGrievance> StudentGrievances { get; }
    DbSet<HelpdeskTicket> HelpdeskTickets { get; }
    DbSet<HelpdeskTicketComment> HelpdeskTicketComments { get; }

    DbSet<ReportExecutionRecord> ReportExecutions { get; }
    DbSet<ReportDownloadLog> ReportDownloadLogs { get; }
    DbSet<ScheduledReportDefinition> ScheduledReports { get; }

    DbSet<WebsiteSiteConfiguration> WebsiteSiteConfigurations { get; }
    DbSet<WebsiteNavigationItem> WebsiteNavigationItems { get; }
    DbSet<WebsitePage> WebsitePages { get; }
    DbSet<WebsiteContentItem> WebsiteContentItems { get; }
    DbSet<WebsiteMediaItem> WebsiteMediaItems { get; }
    DbSet<WebsiteDownloadItem> WebsiteDownloadItems { get; }
    DbSet<WebsiteContactSubmission> WebsiteContactSubmissions { get; }

    DbSet<SubscriptionInvoice> SubscriptionInvoices { get; }
    DbSet<TenantUsageMetricRecord> TenantUsageMetrics { get; }
    DbSet<TenantOnboardingTask> TenantOnboardingTasks { get; }
    DbSet<TenantCustomDomain> TenantCustomDomains { get; }
    DbSet<TenantWhiteLabelProfile> TenantWhiteLabelProfiles { get; }
    DbSet<TenantOffboardingRequest> TenantOffboardingRequests { get; }
    DbSet<SaasSupportTicket> SaasSupportTickets { get; }
    DbSet<SaasSupportTicketMessage> SaasSupportTicketMessages { get; }
    DbSet<PlatformAnnouncement> PlatformAnnouncements { get; }
    DbSet<PlatformFeatureFlag> PlatformFeatureFlags { get; }
    DbSet<PlatformMaintenanceConfiguration> PlatformMaintenanceConfigurations { get; }
    DbSet<TenantIntegrationConfig> TenantIntegrationConfigs { get; }
    DbSet<TenantWebhookSubscription> TenantWebhookSubscriptions { get; }
    DbSet<TenantWebhookDeliveryLog> TenantWebhookDeliveryLogs { get; }
    DbSet<TenantApiKey> TenantApiKeys { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
