using System.Linq.Expressions;
using CollegeERP.Application.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Campus;
using CollegeERP.Domain.Common;
using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Faculty;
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
using CollegeERP.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CollegeERP.Infrastructure.Persistence;

public sealed class CollegeErpDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IApplicationDbContext
{
    private readonly ICurrentTenantService? _currentTenantService;

    public CollegeErpDbContext(DbContextOptions<CollegeErpDbContext> options)
        : base(options)
    {
    }

    public CollegeErpDbContext(
        DbContextOptions<CollegeErpDbContext> options,
        ICurrentTenantService currentTenantService)
        : base(options)
    {
        _currentTenantService = currentTenantService;
    }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserInvitation> UserInvitations => Set<UserInvitation>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<LoginHistoryEntry> LoginHistory => Set<LoginHistoryEntry>();
    public DbSet<PasswordHistoryEntry> PasswordHistory => Set<PasswordHistoryEntry>();

    public DbSet<College> Colleges => Set<College>();
    public DbSet<CollegeERP.Domain.Tenancy.Campus> Campuses => Set<CollegeERP.Domain.Tenancy.Campus>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<CollegeSubscription> CollegeSubscriptions => Set<CollegeSubscription>();
    public DbSet<CollegeFeatureOverride> CollegeFeatureOverrides => Set<CollegeFeatureOverride>();
    public DbSet<CollegeSetting> CollegeSettings => Set<CollegeSetting>();
    public DbSet<TenantDataExportRequest> TenantDataExportRequests => Set<TenantDataExportRequest>();

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<AcademicProgram> AcademicPrograms => Set<AcademicProgram>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
    public DbSet<Semester> Semesters => Set<Semester>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<WorkingDayConfig> WorkingDayConfigs => Set<WorkingDayConfig>();
    public DbSet<AcademicCalendarEvent> AcademicCalendarEvents => Set<AcademicCalendarEvent>();
    public DbSet<CollegeNotice> CollegeNotices => Set<CollegeNotice>();
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
    public DbSet<ApprovalWorkflow> ApprovalWorkflows => Set<ApprovalWorkflow>();

    public DbSet<AdmissionCycle> AdmissionCycles => Set<AdmissionCycle>();
    public DbSet<AdmissionFormConfig> AdmissionFormConfigs => Set<AdmissionFormConfig>();
    public DbSet<AdmissionQuotaRule> AdmissionQuotaRules => Set<AdmissionQuotaRule>();
    public DbSet<AdmissionApplication> AdmissionApplications => Set<AdmissionApplication>();
    public DbSet<AdmissionApplicationHistory> AdmissionApplicationHistories => Set<AdmissionApplicationHistory>();
    public DbSet<AdmissionDocument> AdmissionDocuments => Set<AdmissionDocument>();
    public DbSet<AdmissionPayment> AdmissionPayments => Set<AdmissionPayment>();
    public DbSet<EntranceExam> EntranceExams => Set<EntranceExam>();
    public DbSet<EntranceExamScore> EntranceExamScores => Set<EntranceExamScore>();
    public DbSet<CounselingSession> CounselingSessions => Set<CounselingSession>();
    public DbSet<CounselingAppointment> CounselingAppointments => Set<CounselingAppointment>();
    public DbSet<SeatAllocation> SeatAllocations => Set<SeatAllocation>();
    public DbSet<AdmissionOfferLetter> AdmissionOfferLetters => Set<AdmissionOfferLetter>();
    public DbSet<EnrolledStudentRecord> EnrolledStudentRecords => Set<EnrolledStudentRecord>();

    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentGuardian> StudentGuardians => Set<StudentGuardian>();
    public DbSet<StudentEmergencyContact> StudentEmergencyContacts => Set<StudentEmergencyContact>();
    public DbSet<StudentAcademicHistory> StudentAcademicHistories => Set<StudentAcademicHistory>();
    public DbSet<StudentDocument> StudentDocuments => Set<StudentDocument>();
    public DbSet<StudentIdCard> StudentIdCards => Set<StudentIdCard>();
    public DbSet<StudentSemesterRegistration> StudentSemesterRegistrations => Set<StudentSemesterRegistration>();
    public DbSet<StudentCourseRegistration> StudentCourseRegistrations => Set<StudentCourseRegistration>();
    public DbSet<StudentLifecycleEvent> StudentLifecycleEvents => Set<StudentLifecycleEvent>();
    public DbSet<StudentDisciplinaryRecord> StudentDisciplinaryRecords => Set<StudentDisciplinaryRecord>();
    public DbSet<StudentRequest> StudentRequests => Set<StudentRequest>();
    public DbSet<StudentCertificate> StudentCertificates => Set<StudentCertificate>();
    public DbSet<StudentCommunication> StudentCommunications => Set<StudentCommunication>();
    public DbSet<StudentTimetableEntry> StudentTimetableEntries => Set<StudentTimetableEntry>();
    public DbSet<StudentExamSchedule> StudentExamSchedules => Set<StudentExamSchedule>();
    public DbSet<StudentAssignment> StudentAssignments => Set<StudentAssignment>();
    public DbSet<StudentFeeItem> StudentFeeItems => Set<StudentFeeItem>();
    public DbSet<StudentFeePayment> StudentFeePayments => Set<StudentFeePayment>();
    public DbSet<StudentLibraryLoan> StudentLibraryLoans => Set<StudentLibraryLoan>();

    public DbSet<FacultyMember> FacultyMembers => Set<FacultyMember>();
    public DbSet<FacultyQualification> FacultyQualifications => Set<FacultyQualification>();
    public DbSet<FacultyEmploymentHistory> FacultyEmploymentHistories => Set<FacultyEmploymentHistory>();
    public DbSet<FacultyDepartmentAssignment> FacultyDepartmentAssignments => Set<FacultyDepartmentAssignment>();
    public DbSet<FacultyDocument> FacultyDocuments => Set<FacultyDocument>();
    public DbSet<FacultySubjectAllocation> FacultySubjectAllocations => Set<FacultySubjectAllocation>();
    public DbSet<FacultyClassAllocation> FacultyClassAllocations => Set<FacultyClassAllocation>();
    public DbSet<FacultyTimetableSlot> FacultyTimetableSlots => Set<FacultyTimetableSlot>();
    public DbSet<FacultyExamResponsibility> FacultyExamResponsibilities => Set<FacultyExamResponsibility>();
    public DbSet<FacultyAttendanceRecord> FacultyAttendanceRecords => Set<FacultyAttendanceRecord>();
    public DbSet<FacultyLeaveRequest> FacultyLeaveRequests => Set<FacultyLeaveRequest>();
    public DbSet<FacultySubstitution> FacultySubstitutions => Set<FacultySubstitution>();
    public DbSet<FacultyAnnouncement> FacultyAnnouncements => Set<FacultyAnnouncement>();
    public DbSet<FacultyPerformanceRecord> FacultyPerformanceRecords => Set<FacultyPerformanceRecord>();
    public DbSet<ClassAttendanceSession> ClassAttendanceSessions => Set<ClassAttendanceSession>();
    public DbSet<ClassAttendanceEntry> ClassAttendanceEntries => Set<ClassAttendanceEntry>();

    public DbSet<TimetableSchedule> TimetableSchedules => Set<TimetableSchedule>();
    public DbSet<TimetableEntry> TimetableEntries => Set<TimetableEntry>();
    public DbSet<TimetableVersionSnapshot> TimetableVersionSnapshots => Set<TimetableVersionSnapshot>();
    public DbSet<TimetableChangeLog> TimetableChangeLogs => Set<TimetableChangeLog>();
    public DbSet<FacultyAvailabilitySlot> FacultyAvailabilitySlots => Set<FacultyAvailabilitySlot>();
    public DbSet<TimetableSubstitution> TimetableSubstitutions => Set<TimetableSubstitution>();
    public DbSet<AttendanceRuleConfig> AttendanceRuleConfigs => Set<AttendanceRuleConfig>();
    public DbSet<AttendanceRegisterSession> AttendanceRegisterSessions => Set<AttendanceRegisterSession>();
    public DbSet<AttendanceRegisterRecord> AttendanceRegisterRecords => Set<AttendanceRegisterRecord>();
    public DbSet<AttendanceCorrectionRequest> AttendanceCorrectionRequests => Set<AttendanceCorrectionRequest>();
    public DbSet<AttendanceShortageAlert> AttendanceShortageAlerts => Set<AttendanceShortageAlert>();
    public DbSet<BiometricDeviceIntegration> BiometricDeviceIntegrations => Set<BiometricDeviceIntegration>();
    public DbSet<BiometricPunchLog> BiometricPunchLogs => Set<BiometricPunchLog>();

    public DbSet<GradingSystem> GradingSystems => Set<GradingSystem>();
    public DbSet<GradingBand> GradingBands => Set<GradingBand>();
    public DbSet<ExamTypeConfig> ExamTypeConfigs => Set<ExamTypeConfig>();
    public DbSet<ExamCycle> ExamCycles => Set<ExamCycle>();
    public DbSet<ExamScheduleSlot> ExamScheduleSlots => Set<ExamScheduleSlot>();
    public DbSet<ExamHallAllocation> ExamHallAllocations => Set<ExamHallAllocation>();
    public DbSet<ExamSeatAssignment> ExamSeatAssignments => Set<ExamSeatAssignment>();
    public DbSet<ExamHallTicket> ExamHallTickets => Set<ExamHallTicket>();
    public DbSet<QuestionBankItem> QuestionBankItems => Set<QuestionBankItem>();
    public DbSet<QuestionPaper> QuestionPapers => Set<QuestionPaper>();
    public DbSet<QuestionPaperQuestion> QuestionPaperQuestions => Set<QuestionPaperQuestion>();
    public DbSet<StudentExamMark> StudentExamMarks => Set<StudentExamMark>();
    public DbSet<StudentSemesterResult> StudentSemesterResults => Set<StudentSemesterResult>();
    public DbSet<ExamResultVersion> ExamResultVersions => Set<ExamResultVersion>();
    public DbSet<ExamResultAuditLog> ExamResultAuditLogs => Set<ExamResultAuditLog>();
    public DbSet<RevaluationRequest> RevaluationRequests => Set<RevaluationRequest>();
    public DbSet<StudentBacklog> StudentBacklogs => Set<StudentBacklog>();

    public DbSet<TaxConfiguration> TaxConfigurations => Set<TaxConfiguration>();
    public DbSet<FeeStructure> FeeStructures => Set<FeeStructure>();
    public DbSet<FeeStructureLine> FeeStructureLines => Set<FeeStructureLine>();
    public DbSet<InstallmentPlanTemplate> InstallmentPlanTemplates => Set<InstallmentPlanTemplate>();
    public DbSet<ConcessionScholarshipScheme> ConcessionScholarshipSchemes => Set<ConcessionScholarshipScheme>();
    public DbSet<StudentFeeAssignment> StudentFeeAssignments => Set<StudentFeeAssignment>();
    public DbSet<StudentConcessionAward> StudentConcessionAwards => Set<StudentConcessionAward>();
    public DbSet<FeeInvoice> FeeInvoices => Set<FeeInvoice>();
    public DbSet<FeeInvoiceLine> FeeInvoiceLines => Set<FeeInvoiceLine>();
    public DbSet<FeeInstallment> FeeInstallments => Set<FeeInstallment>();
    public DbSet<FinancePayment> FinancePayments => Set<FinancePayment>();
    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();
    public DbSet<PaymentRefund> PaymentRefunds => Set<PaymentRefund>();
    public DbSet<LedgerAccount> LedgerAccounts => Set<LedgerAccount>();
    public DbSet<LedgerJournalEntry> LedgerJournalEntries => Set<LedgerJournalEntry>();
    public DbSet<LedgerJournalLine> LedgerJournalLines => Set<LedgerJournalLine>();
    public DbSet<FeeReminderLog> FeeReminderLogs => Set<FeeReminderLog>();

    public DbSet<LmsCourse> LmsCourses => Set<LmsCourse>();
    public DbSet<LmsCourseEnrollment> LmsCourseEnrollments => Set<LmsCourseEnrollment>();
    public DbSet<LmsLearningModule> LmsLearningModules => Set<LmsLearningModule>();
    public DbSet<LmsLesson> LmsLessons => Set<LmsLesson>();
    public DbSet<LmsLessonProgress> LmsLessonProgresses => Set<LmsLessonProgress>();
    public DbSet<LmsAssignment> LmsAssignments => Set<LmsAssignment>();
    public DbSet<LmsAssignmentSubmission> LmsAssignmentSubmissions => Set<LmsAssignmentSubmission>();
    public DbSet<LmsQuestionBankItem> LmsQuestionBankItems => Set<LmsQuestionBankItem>();
    public DbSet<LmsQuiz> LmsQuizzes => Set<LmsQuiz>();
    public DbSet<LmsQuizQuestion> LmsQuizQuestions => Set<LmsQuizQuestion>();
    public DbSet<LmsQuizAttempt> LmsQuizAttempts => Set<LmsQuizAttempt>();
    public DbSet<LmsDiscussionThread> LmsDiscussionThreads => Set<LmsDiscussionThread>();
    public DbSet<LmsDiscussionReply> LmsDiscussionReplies => Set<LmsDiscussionReply>();
    public DbSet<LmsCourseAnnouncement> LmsCourseAnnouncements => Set<LmsCourseAnnouncement>();
    public DbSet<LmsFacultyFeedback> LmsFacultyFeedbacks => Set<LmsFacultyFeedback>();
    public DbSet<LmsCompletionCertificate> LmsCompletionCertificates => Set<LmsCompletionCertificate>();

    public DbSet<LibraryBook> LibraryBooks => Set<LibraryBook>();
    public DbSet<LibraryBookCopy> LibraryBookCopies => Set<LibraryBookCopy>();
    public DbSet<LibraryBookIssue> LibraryBookIssues => Set<LibraryBookIssue>();
    public DbSet<LibraryBookReservation> LibraryBookReservations => Set<LibraryBookReservation>();
    public DbSet<HostelBuilding> HostelBuildings => Set<HostelBuilding>();
    public DbSet<HostelRoom> HostelRooms => Set<HostelRoom>();
    public DbSet<HostelBed> HostelBeds => Set<HostelBed>();
    public DbSet<HostelAllocation> HostelAllocations => Set<HostelAllocation>();
    public DbSet<HostelVisitorLog> HostelVisitorLogs => Set<HostelVisitorLog>();
    public DbSet<HostelComplaint> HostelComplaints => Set<HostelComplaint>();
    public DbSet<HostelMovementLog> HostelMovementLogs => Set<HostelMovementLog>();
    public DbSet<TransportDriver> TransportDrivers => Set<TransportDriver>();
    public DbSet<TransportVehicle> TransportVehicles => Set<TransportVehicle>();
    public DbSet<TransportRoute> TransportRoutes => Set<TransportRoute>();
    public DbSet<TransportStop> TransportStops => Set<TransportStop>();
    public DbSet<TransportStudentAssignment> TransportStudentAssignments => Set<TransportStudentAssignment>();
    public DbSet<TransportVehicleMaintenance> TransportVehicleMaintenances => Set<TransportVehicleMaintenance>();
    public DbSet<TransportTripSchedule> TransportTripSchedules => Set<TransportTripSchedule>();

    public DbSet<HrDesignation> HrDesignations => Set<HrDesignation>();
    public DbSet<HrEmployee> HrEmployees => Set<HrEmployee>();
    public DbSet<HrLeavePolicy> HrLeavePolicies => Set<HrLeavePolicy>();
    public DbSet<HrLeaveRequest> HrLeaveRequests => Set<HrLeaveRequest>();
    public DbSet<HrAttendanceRecord> HrAttendanceRecords => Set<HrAttendanceRecord>();
    public DbSet<HrPayrollConfiguration> HrPayrollConfigurations => Set<HrPayrollConfiguration>();
    public DbSet<HrStatutoryRule> HrStatutoryRules => Set<HrStatutoryRule>();
    public DbSet<HrSalaryStructure> HrSalaryStructures => Set<HrSalaryStructure>();
    public DbSet<HrSalaryComponent> HrSalaryComponents => Set<HrSalaryComponent>();
    public DbSet<HrPayrollRun> HrPayrollRuns => Set<HrPayrollRun>();
    public DbSet<HrPayslip> HrPayslips => Set<HrPayslip>();
    public DbSet<HrReimbursementClaim> HrReimbursementClaims => Set<HrReimbursementClaim>();
    public DbSet<HrEmployeeDocument> HrEmployeeDocuments => Set<HrEmployeeDocument>();
    public DbSet<HrExitRequest> HrExitRequests => Set<HrExitRequest>();

    public DbSet<PlacementCompany> PlacementCompanies => Set<PlacementCompany>();
    public DbSet<PlacementRecruiter> PlacementRecruiters => Set<PlacementRecruiter>();
    public DbSet<PlacementDrive> PlacementDrives => Set<PlacementDrive>();
    public DbSet<StudentResume> StudentResumes => Set<StudentResume>();
    public DbSet<PlacementApplication> PlacementApplications => Set<PlacementApplication>();
    public DbSet<PlacementInterviewSchedule> PlacementInterviewSchedules => Set<PlacementInterviewSchedule>();
    public DbSet<PlacementOfferLetter> PlacementOfferLetters => Set<PlacementOfferLetter>();
    public DbSet<StudentInternship> StudentInternships => Set<StudentInternship>();
    public DbSet<AlumniPlacementRecord> AlumniPlacementRecords => Set<AlumniPlacementRecord>();

    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<TenantChannelConfiguration> TenantChannelConfigurations => Set<TenantChannelConfiguration>();
    public DbSet<UserNotificationPreference> UserNotificationPreferences => Set<UserNotificationPreference>();
    public DbSet<NotificationMessage> NotificationMessages => Set<NotificationMessage>();
    public DbSet<NotificationDeadLetter> NotificationDeadLetters => Set<NotificationDeadLetter>();
    public DbSet<NotificationIdempotencyRecord> NotificationIdempotencyRecords => Set<NotificationIdempotencyRecord>();
    public DbSet<ScheduledAutomationJob> ScheduledAutomationJobs => Set<ScheduledAutomationJob>();

    public DbSet<ParentStudentLink> ParentStudentLinks => Set<ParentStudentLink>();
    public DbSet<ParentFacultyMessage> ParentFacultyMessages => Set<ParentFacultyMessage>();
    public DbSet<ParentMeetingRequest> ParentMeetingRequests => Set<ParentMeetingRequest>();
    public DbSet<ServiceApprovalChain> ServiceApprovalChains => Set<ServiceApprovalChain>();
    public DbSet<ServiceApprovalChainStep> ServiceApprovalChainSteps => Set<ServiceApprovalChainStep>();
    public DbSet<StudentServiceRequest> StudentServiceRequests => Set<StudentServiceRequest>();
    public DbSet<ServiceRequestApprovalStep> ServiceRequestApprovalSteps => Set<ServiceRequestApprovalStep>();
    public DbSet<ServiceApprovalAuditLog> ServiceApprovalAuditLogs => Set<ServiceApprovalAuditLog>();
    public DbSet<VerifiableStudentCertificate> VerifiableStudentCertificates => Set<VerifiableStudentCertificate>();
    public DbSet<StudentGrievance> StudentGrievances => Set<StudentGrievance>();
    public DbSet<HelpdeskTicket> HelpdeskTickets => Set<HelpdeskTicket>();
    public DbSet<HelpdeskTicketComment> HelpdeskTicketComments => Set<HelpdeskTicketComment>();

    public DbSet<ReportExecutionRecord> ReportExecutions => Set<ReportExecutionRecord>();
    public DbSet<ReportDownloadLog> ReportDownloadLogs => Set<ReportDownloadLog>();
    public DbSet<ScheduledReportDefinition> ScheduledReports => Set<ScheduledReportDefinition>();

    public DbSet<WebsiteSiteConfiguration> WebsiteSiteConfigurations => Set<WebsiteSiteConfiguration>();
    public DbSet<WebsiteNavigationItem> WebsiteNavigationItems => Set<WebsiteNavigationItem>();
    public DbSet<WebsitePage> WebsitePages => Set<WebsitePage>();
    public DbSet<WebsiteContentItem> WebsiteContentItems => Set<WebsiteContentItem>();
    public DbSet<WebsiteMediaItem> WebsiteMediaItems => Set<WebsiteMediaItem>();
    public DbSet<WebsiteDownloadItem> WebsiteDownloadItems => Set<WebsiteDownloadItem>();
    public DbSet<WebsiteContactSubmission> WebsiteContactSubmissions => Set<WebsiteContactSubmission>();

    public DbSet<SubscriptionInvoice> SubscriptionInvoices => Set<SubscriptionInvoice>();
    public DbSet<TenantUsageMetricRecord> TenantUsageMetrics => Set<TenantUsageMetricRecord>();
    public DbSet<TenantOnboardingTask> TenantOnboardingTasks => Set<TenantOnboardingTask>();
    public DbSet<TenantCustomDomain> TenantCustomDomains => Set<TenantCustomDomain>();
    public DbSet<TenantWhiteLabelProfile> TenantWhiteLabelProfiles => Set<TenantWhiteLabelProfile>();
    public DbSet<TenantOffboardingRequest> TenantOffboardingRequests => Set<TenantOffboardingRequest>();
    public DbSet<SaasSupportTicket> SaasSupportTickets => Set<SaasSupportTicket>();
    public DbSet<SaasSupportTicketMessage> SaasSupportTicketMessages => Set<SaasSupportTicketMessage>();
    public DbSet<PlatformAnnouncement> PlatformAnnouncements => Set<PlatformAnnouncement>();
    public DbSet<PlatformFeatureFlag> PlatformFeatureFlags => Set<PlatformFeatureFlag>();
    public DbSet<PlatformMaintenanceConfiguration> PlatformMaintenanceConfigurations => Set<PlatformMaintenanceConfiguration>();
    public DbSet<TenantIntegrationConfig> TenantIntegrationConfigs => Set<TenantIntegrationConfig>();
    public DbSet<TenantWebhookSubscription> TenantWebhookSubscriptions => Set<TenantWebhookSubscription>();
    public DbSet<TenantWebhookDeliveryLog> TenantWebhookDeliveryLogs => Set<TenantWebhookDeliveryLog>();
    public DbSet<TenantApiKey> TenantApiKeys => Set<TenantApiKey>();

    internal bool IsPlatformScope => _currentTenantService?.IsPlatformScope ?? true;
    internal Guid? CurrentTenantId => _currentTenantService?.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CollegeErpDbContext).Assembly);
        ApplyGlobalQueryFilters(modelBuilder);

        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            var converter = new DateTimeOffsetToBinaryConverter();
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?))
                    {
                        property.SetValueConverter(converter);
                    }
                }
            }
        }
    }

    private void ApplyGlobalQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            var isSoftDeletable = typeof(ISoftDeletable).IsAssignableFrom(clrType);
            var isTenantEntity = typeof(ITenantEntity).IsAssignableFrom(clrType);

            if (!isSoftDeletable && !isTenantEntity)
            {
                continue;
            }

            var parameter = Expression.Parameter(clrType, "e");
            Expression? filterExpression = null;

            if (isSoftDeletable)
            {
                var isDeletedProp = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                filterExpression = Expression.Equal(isDeletedProp, Expression.Constant(false));
            }

            if (isTenantEntity)
            {
                var contextConst = Expression.Constant(this);
                var isPlatformScopeProp = Expression.Property(contextConst, nameof(IsPlatformScope));
                var currentTenantIdProp = Expression.Property(contextConst, nameof(CurrentTenantId));
                var entityTenantIdProp = Expression.Convert(
                    Expression.Property(parameter, nameof(ITenantEntity.TenantId)),
                    typeof(Guid?));

                var tenantMatch = Expression.OrElse(
                    isPlatformScopeProp,
                    Expression.Equal(entityTenantIdProp, currentTenantIdProp));

                filterExpression = filterExpression is null
                    ? tenantMatch
                    : Expression.AndAlso(filterExpression, tenantMatch);
            }

            if (filterExpression is not null)
            {
                var lambda = Expression.Lambda(filterExpression, parameter);
                modelBuilder.Entity(clrType).HasQueryFilter(lambda);
            }
        }
    }
}
