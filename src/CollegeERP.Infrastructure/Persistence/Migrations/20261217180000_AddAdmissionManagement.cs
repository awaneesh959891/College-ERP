using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdmissionManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "admissions");

            migrationBuilder.CreateTable(
                name: "AdmissionCycles",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    AnnouncementSummary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ApplicationFeeAmount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    AdmissionFeeAmount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    DefaultMinimumPercentage = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    RequiresEntranceExam = table.Column<bool>(type: "bit", nullable: false),
                    RequiresCounseling = table.Column<bool>(type: "bit", nullable: false),
                    WorkflowStagesJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    StudentIdPrefix = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    StudentIdSequence = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionCycles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionCycles_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalSchema: "admin",
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionApplications",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdmissionCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TrackingCodeHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    City = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    State = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    GuardianName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    GuardianPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    PreviousQualification = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PreviousInstitution = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PreviousBoard = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PreviousPercentage = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    PassingYear = table.Column<int>(type: "int", nullable: false),
                    PreferredCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreferredBranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SecondCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SecondBranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CustomFormValuesJson = table.Column<string>(type: "nvarchar(max)", maxLength: 16000, nullable: false),
                    EntranceExamScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    MeritScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MeritRank = table.Column<int>(type: "int", nullable: true),
                    CurrentStage = table.Column<int>(type: "int", nullable: false),
                    IsEligible = table.Column<bool>(type: "bit", nullable: true),
                    EligibilityNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ApplicationFeePaid = table.Column<bool>(type: "bit", nullable: false),
                    AdmissionFeePaid = table.Column<bool>(type: "bit", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EnrolledAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    GeneratedStudentId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    AssignedSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_AdmissionCycles_AdmissionCycleId",
                        column: x => x.AdmissionCycleId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_Branches_PreferredBranchId",
                        column: x => x.PreferredBranchId,
                        principalSchema: "admin",
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_Courses_PreferredCourseId",
                        column: x => x.PreferredCourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionFormConfigs",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdmissionCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    FieldsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 16000, nullable: false),
                    RequiredDocumentsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionFormConfigs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionFormConfigs_AdmissionCycles_AdmissionCycleId",
                        column: x => x.AdmissionCycleId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionQuotaRules",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdmissionCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    TotalSeats = table.Column<int>(type: "int", nullable: false),
                    ReservedPercentage = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MinimumQualificationPercentage = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MinimumEntranceScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MaxAgeYears = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionQuotaRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionQuotaRules_AdmissionCycles_AdmissionCycleId",
                        column: x => x.AdmissionCycleId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionQuotaRules_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "admin",
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionQuotaRules_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CounselingSessions",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdmissionCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    EndTime = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    VenueOrMeetingLink = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CounselorName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    MaxSlots = table.Column<int>(type: "int", nullable: false),
                    BookedSlots = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CounselingSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CounselingSessions_AdmissionCycles_AdmissionCycleId",
                        column: x => x.AdmissionCycleId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EntranceExams",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdmissionCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ExamDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Venue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    PassingMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    WeightagePercentage = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntranceExams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EntranceExams_AdmissionCycles_AdmissionCycleId",
                        column: x => x.AdmissionCycleId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntranceExams_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionApplicationHistories",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromStage = table.Column<int>(type: "int", nullable: false),
                    ToStage = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ActorName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionApplicationHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionApplicationHistories_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionDocuments",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentTypeCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DocumentName = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    VerificationRemarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VerifiedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionDocuments_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionPayments",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TransactionReference = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PaidAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionPayments_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EnrolledStudentRecords",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentIdNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    AdmissionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EnrolledAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrolledStudentRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnrolledStudentRecords_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalSchema: "admin",
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrolledStudentRecords_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrolledStudentRecords_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "admin",
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrolledStudentRecords_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrolledStudentRecords_Sections_SectionId",
                        column: x => x.SectionId,
                        principalSchema: "admin",
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SeatAllocations",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AdmissionCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AllocatedCategory = table.Column<int>(type: "int", nullable: false),
                    MeritRankSnapshot = table.Column<int>(type: "int", nullable: false),
                    WaitlistPosition = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AllocatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeatAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SeatAllocations_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SeatAllocations_AdmissionCycles_AdmissionCycleId",
                        column: x => x.AdmissionCycleId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SeatAllocations_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "admin",
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SeatAllocations_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CounselingAppointments",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CounselingSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SlotNumber = table.Column<int>(type: "int", nullable: false),
                    Attended = table.Column<bool>(type: "bit", nullable: false),
                    CounselorNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ScheduledAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CounselingAppointments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CounselingAppointments_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CounselingAppointments_CounselingSessions_CounselingSessionId",
                        column: x => x.CounselingSessionId,
                        principalSchema: "admissions",
                        principalTable: "CounselingSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EntranceExamScores",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntranceExamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HallTicketNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    MarksObtained = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Percentage = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    IsPresent = table.Column<bool>(type: "bit", nullable: false),
                    IsQualified = table.Column<bool>(type: "bit", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntranceExamScores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EntranceExamScores_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntranceExamScores_EntranceExams_EntranceExamId",
                        column: x => x.EntranceExamId,
                        principalSchema: "admissions",
                        principalTable: "EntranceExams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionOfferLetters",
                schema: "admissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeatAllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OfferNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TemplateCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    SubjectLine = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RenderedBody = table.Column<string>(type: "nvarchar(max)", maxLength: 12000, nullable: false),
                    TuitionFeeSummary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ValidUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RespondedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionOfferLetters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionOfferLetters_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "admissions",
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionOfferLetters_SeatAllocations_SeatAllocationId",
                        column: x => x.SeatAllocationId,
                        principalSchema: "admissions",
                        principalTable: "SeatAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplicationHistories_ApplicationId",
                schema: "admissions",
                table: "AdmissionApplicationHistories",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionHistories_Tenant_App_Time",
                schema: "admissions",
                table: "AdmissionApplicationHistories",
                columns: new[] { "TenantId", "ApplicationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AdmissionCycleId",
                schema: "admissions",
                table: "AdmissionApplications",
                column: "AdmissionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_ApplicationNumber",
                schema: "admissions",
                table: "AdmissionApplications",
                column: "ApplicationNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_PreferredBranchId",
                schema: "admissions",
                table: "AdmissionApplications",
                column: "PreferredBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_PreferredCourseId",
                schema: "admissions",
                table: "AdmissionApplications",
                column: "PreferredCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_Tenant_Cycle_Stage",
                schema: "admissions",
                table: "AdmissionApplications",
                columns: new[] { "TenantId", "AdmissionCycleId", "CurrentStage" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionCycles_AcademicYearId",
                schema: "admissions",
                table: "AdmissionCycles",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionCycles_TenantId_Code",
                schema: "admissions",
                table: "AdmissionCycles",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionDocuments_ApplicationId",
                schema: "admissions",
                table: "AdmissionDocuments",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionDocuments_Tenant_App",
                schema: "admissions",
                table: "AdmissionDocuments",
                columns: new[] { "TenantId", "ApplicationId" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionFormConfigs_AdmissionCycleId",
                schema: "admissions",
                table: "AdmissionFormConfigs",
                column: "AdmissionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionFormConfigs_TenantId_Cycle",
                schema: "admissions",
                table: "AdmissionFormConfigs",
                columns: new[] { "TenantId", "AdmissionCycleId" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionOfferLetters_ApplicationId",
                schema: "admissions",
                table: "AdmissionOfferLetters",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionOfferLetters_OfferNumber",
                schema: "admissions",
                table: "AdmissionOfferLetters",
                column: "OfferNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionOfferLetters_SeatAllocationId",
                schema: "admissions",
                table: "AdmissionOfferLetters",
                column: "SeatAllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionPayments_ApplicationId",
                schema: "admissions",
                table: "AdmissionPayments",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionPayments_ReceiptNumber",
                schema: "admissions",
                table: "AdmissionPayments",
                column: "ReceiptNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionQuotaRules_AdmissionCycleId",
                schema: "admissions",
                table: "AdmissionQuotaRules",
                column: "AdmissionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionQuotaRules_BranchId",
                schema: "admissions",
                table: "AdmissionQuotaRules",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionQuotaRules_CourseId",
                schema: "admissions",
                table: "AdmissionQuotaRules",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionQuotaRules_UniqueSlot",
                schema: "admissions",
                table: "AdmissionQuotaRules",
                columns: new[] { "TenantId", "AdmissionCycleId", "CourseId", "BranchId", "Category" },
                unique: true,
                filter: "[BranchId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CounselingAppointments_ApplicationId",
                schema: "admissions",
                table: "CounselingAppointments",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_CounselingAppointments_CounselingSessionId",
                schema: "admissions",
                table: "CounselingAppointments",
                column: "CounselingSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_CounselingAppointments_Tenant_Session_App",
                schema: "admissions",
                table: "CounselingAppointments",
                columns: new[] { "TenantId", "CounselingSessionId", "ApplicationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CounselingSessions_AdmissionCycleId",
                schema: "admissions",
                table: "CounselingSessions",
                column: "AdmissionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrolledStudentRecords_AcademicYearId",
                schema: "admissions",
                table: "EnrolledStudentRecords",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrolledStudentRecords_ApplicationId",
                schema: "admissions",
                table: "EnrolledStudentRecords",
                column: "ApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrolledStudentRecords_BranchId",
                schema: "admissions",
                table: "EnrolledStudentRecords",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrolledStudentRecords_CourseId",
                schema: "admissions",
                table: "EnrolledStudentRecords",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrolledStudentRecords_SectionId",
                schema: "admissions",
                table: "EnrolledStudentRecords",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrolledStudentRecords_Tenant_StudentId",
                schema: "admissions",
                table: "EnrolledStudentRecords",
                columns: new[] { "TenantId", "StudentIdNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntranceExams_AdmissionCycleId",
                schema: "admissions",
                table: "EntranceExams",
                column: "AdmissionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_EntranceExams_CourseId",
                schema: "admissions",
                table: "EntranceExams",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_EntranceExams_Tenant_Code",
                schema: "admissions",
                table: "EntranceExams",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntranceExamScores_ApplicationId",
                schema: "admissions",
                table: "EntranceExamScores",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_EntranceExamScores_EntranceExamId",
                schema: "admissions",
                table: "EntranceExamScores",
                column: "EntranceExamId");

            migrationBuilder.CreateIndex(
                name: "IX_EntranceExamScores_Tenant_Exam_App",
                schema: "admissions",
                table: "EntranceExamScores",
                columns: new[] { "TenantId", "EntranceExamId", "ApplicationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SeatAllocations_AdmissionCycleId",
                schema: "admissions",
                table: "SeatAllocations",
                column: "AdmissionCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatAllocations_ApplicationId",
                schema: "admissions",
                table: "SeatAllocations",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatAllocations_BranchId",
                schema: "admissions",
                table: "SeatAllocations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatAllocations_CourseId",
                schema: "admissions",
                table: "SeatAllocations",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatAllocations_Tenant_Cycle_Status",
                schema: "admissions",
                table: "SeatAllocations",
                columns: new[] { "TenantId", "AdmissionCycleId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdmissionApplicationHistories",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "AdmissionDocuments",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "AdmissionFormConfigs",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "AdmissionOfferLetters",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "AdmissionPayments",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "AdmissionQuotaRules",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "CounselingAppointments",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "EnrolledStudentRecords",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "EntranceExamScores",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "SeatAllocations",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "CounselingSessions",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "EntranceExams",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "AdmissionApplications",
                schema: "admissions");

            migrationBuilder.DropTable(
                name: "AdmissionCycles",
                schema: "admissions");
        }
    }
}
