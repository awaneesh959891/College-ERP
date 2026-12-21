using System.Text.Encodings.Web;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Abstractions;
using CollegeERP.Application.Admissions.Abstractions;
using CollegeERP.Application.Campus.Abstractions;
using CollegeERP.Application.Exams.Abstractions;
using CollegeERP.Application.Faculty.Abstractions;
using CollegeERP.Application.Finance.Abstractions;
using CollegeERP.Application.Hr.Abstractions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Lms.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Placement.Abstractions;
using CollegeERP.Application.Reporting.Abstractions;
using CollegeERP.Application.Services.Abstractions;
using CollegeERP.Application.Students.Abstractions;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Timetable.Abstractions;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Admissions.Services;
using CollegeERP.Infrastructure.CampusOps.Services;
using CollegeERP.Infrastructure.Faculty.Services;
using CollegeERP.Infrastructure.Configuration;
using CollegeERP.Infrastructure.Exams.Services;
using CollegeERP.Infrastructure.Finance.Configuration;
using CollegeERP.Infrastructure.Finance.Gateways;
using CollegeERP.Infrastructure.Finance.Services;
using CollegeERP.Infrastructure.Hr.Services;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Lms.Services;
using CollegeERP.Infrastructure.Notifications.Providers;
using CollegeERP.Infrastructure.Notifications.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Placement.Services;
using CollegeERP.Infrastructure.Persistence.Interceptors;
using CollegeERP.Infrastructure.Persistence.Seeding;
using CollegeERP.Application.Website.Abstractions;
using CollegeERP.Application.SaasPlatform.Abstractions;
using CollegeERP.Infrastructure.Reporting.Generators;
using CollegeERP.Infrastructure.Reporting.Services;
using CollegeERP.Infrastructure.SaasPlatform.Services;
using CollegeERP.Infrastructure.Website.Services;
using CollegeERP.Infrastructure.Services;
using CollegeERP.Infrastructure.Storage;
using CollegeERP.Infrastructure.Students.Services;
using CollegeERP.Infrastructure.Tenancy.Services;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace CollegeERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<PlatformOptions>()
            .BindConfiguration(PlatformOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CorsOptions>()
            .BindConfiguration(CorsOptions.SectionName);

        services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName);

        services.AddOptions<SecurityOptions>()
            .BindConfiguration(SecurityOptions.SectionName);

        services.AddOptions<OidcOptions>()
            .BindConfiguration(OidcOptions.SectionName);

        services.AddOptions<BootstrapAdminOptions>()
            .BindConfiguration(BootstrapAdminOptions.SectionName);

        services.AddOptions<PaymentGatewayOptions>()
            .BindConfiguration(PaymentGatewayOptions.SectionName);

        services.AddOptions<DemoDataOptions>()
            .BindConfiguration(DemoDataOptions.SectionName);

        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddDataProtection();
        services.TryAddSingleton(UrlEncoder.Default);
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<ITenantExecutionScope, TenantExecutionScope>();
        services.AddScoped<ICurrentTenantService, CurrentTenantService>();
        services.AddScoped<ITenantAccessGuard, TenantAccessGuard>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<TenantEnforcementInterceptor>();

        var dbOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()
                        ?? new DatabaseOptions();

        var connectionString = configuration.GetConnectionString(dbOptions.ConnectionStringName)
                               ?? configuration.GetConnectionString("CollegeErpDb");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Database connection string '{dbOptions.ConnectionStringName}' is not configured. " +
                "Configure it via user secrets, environment variables, or Aspire resource bindings.");
        }

        services.AddDbContext<CollegeErpDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(CollegeErpDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", "platform");
                sql.CommandTimeout(dbOptions.CommandTimeoutSeconds);
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            });

            if (environment.IsDevelopment() && dbOptions.EnableSensitiveDataLogging)
            {
                options.EnableSensitiveDataLogging();
            }

            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<TenantEnforcementInterceptor>());
        });

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredUniqueChars = 4;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<CollegeErpDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<CollegeErpDbContext>());
        services.AddScoped<ISystemStatusService, SystemStatusService>();

        services.AddScoped<ISecurityAuditLogger, SecurityAuditLogger>();
        services.AddScoped<IEmailSenderService, EmailSenderService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IRoleManagementService, RoleManagementService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<ISecurityAuditService, SecurityAuditService>();
        services.AddScoped<IdentityDatabaseSeeder>();

        services.AddScoped<ITenantFileStorageService, LocalTenantFileStorageService>();
        services.AddScoped<ITenantCacheService, TenantCacheService>();
        services.AddScoped<ITenantFeatureService, TenantFeatureService>();
        services.AddScoped<ITenantUsageLimitService, TenantUsageLimitService>();
        services.AddScoped<ICollegeManagementService, CollegeManagementService>();
        services.AddScoped<ISubscriptionManagementService, SubscriptionManagementService>();
        services.AddScoped<ISaasDashboardService, SaasDashboardService>();
        services.AddScoped<ITenantDataExportService, TenantDataExportService>();
        services.AddScoped<TenancyDatabaseSeeder>();
        services.AddScoped<DemoDataDatabaseSeeder>();

        services.AddScoped<AdminTenantResolver>();
        services.AddScoped<IAcademicStructureService, AcademicStructureService>();
        services.AddScoped<IFacilitiesAndCalendarService, FacilitiesAndCalendarService>();
        services.AddScoped<ICollegeGovernanceService, CollegeGovernanceService>();

        services.AddScoped<IAdmissionSetupService, AdmissionSetupService>();
        services.AddScoped<IAdmissionWorkflowService, AdmissionWorkflowService>();
        services.AddScoped<IPublicAdmissionService, PublicAdmissionService>();

        services.AddScoped<IStudentDirectoryService, StudentDirectoryService>();
        services.AddScoped<IStudentLifecycleService, StudentLifecycleService>();
        services.AddScoped<IStudentPortalService, StudentPortalService>();

        services.AddScoped<IFacultyDirectoryService, FacultyDirectoryService>();
        services.AddScoped<IFacultyOperationsService, FacultyOperationsService>();
        services.AddScoped<IFacultyPortalService, FacultyPortalService>();

        services.AddScoped<ITimetableService, TimetableService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IBiometricAttendanceGateway, BiometricAttendanceGateway>();

        services.AddScoped<IExamSetupService, ExamSetupService>();
        services.AddScoped<IExamResultsService, ExamResultsService>();

        services.AddScoped<IPaymentGatewayProvider, HmacHostedPaymentGatewayProvider>();
        services.AddScoped<IPaymentGatewayResolver, PaymentGatewayResolver>();
        services.AddScoped<IFinanceSetupService, FinanceSetupService>();
        services.AddScoped<IFinanceOperationsService, FinanceOperationsService>();

        services.AddScoped<ILmsCourseService, LmsCourseService>();
        services.AddScoped<ILmsAssessmentService, LmsAssessmentService>();

        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<IHostelService, HostelService>();
        services.AddScoped<ITransportGpsGateway, DefaultTransportGpsGateway>();
        services.AddScoped<ITransportService, TransportService>();

        services.AddScoped<IHrCoreService, HrCoreService>();
        services.AddScoped<IHrPayrollService, HrPayrollService>();
        services.AddScoped<IPlacementService, PlacementService>();

        services.TryAddSingleton<IRealTimeNotificationPublisher, NullRealTimeNotificationPublisher>();
        services.AddSingleton<INotificationChannelProvider, InAppNotificationProvider>();
        services.AddScoped<INotificationChannelProvider, EmailNotificationProvider>();
        services.AddSingleton<INotificationChannelProvider, SmsNotificationProvider>();
        services.AddSingleton<INotificationChannelProvider, PushNotificationProvider>();
        services.AddSingleton<INotificationChannelProvider, WhatsAppNotificationProvider>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IBackgroundJobScheduler, NotificationService>();

        services.AddScoped<IParentPortalService, ParentPortalService>();
        services.AddScoped<IStudentServicesService, StudentServicesService>();

        services.AddSingleton<IReportDocumentGenerator, PdfSharpAndClosedXmlReportGenerator>();
        services.AddScoped<IReportingService, ReportingService>();

        services.AddScoped<IWebsiteCmsService, WebsiteCmsService>();
        services.AddScoped<IPublicWebsiteService, PublicWebsiteService>();

        services.AddScoped<ISaasCommercialService, SaasCommercialService>();
        services.AddScoped<ISaasPlatformGovernanceService, SaasPlatformGovernanceService>();

        services.AddHealthChecks()
            .AddDbContextCheck<CollegeErpDbContext>(
                name: "sqlserver",
                failureStatus: HealthStatus.Degraded,
                tags: ["ready", "db"]);

        return services;
    }
}
