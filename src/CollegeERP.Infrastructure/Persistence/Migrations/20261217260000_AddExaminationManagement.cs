using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExaminationManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "exams");

            migrationBuilder.CreateTable(
                name: "ExamTypeConfigs",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    DefaultWeightagePercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    DefaultInternalMaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    DefaultExternalMaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    DefaultPracticalMaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    PassingPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    RequiresHallTicket = table.Column<bool>(type: "bit", nullable: false),
                    AllowsRevaluation = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_ExamTypeConfigs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GradingSystems",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ScaleMaxPoints = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    PassingPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    PassingGradePoints = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_GradingSystems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QuestionBankItems",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitOrTopic = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    QuestionText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    QuestionType = table.Column<int>(type: "int", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    BloomsLevel = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    ModelAnswer = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    AuthoredByFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_QuestionBankItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionBankItems_FacultyMembers_AuthoredByFacultyId",
                        column: x => x.AuthoredByFacultyId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuestionBankItems_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamCycles",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExamTypeConfigId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GradingSystemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MinimumAttendanceForHallTicket = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    RevaluationDeadline = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CurrentResultVersion = table.Column<int>(type: "int", nullable: false),
                    ResultsPublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ResultsPublishedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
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
                    table.PrimaryKey("PK_ExamCycles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamCycles_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalSchema: "admin",
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamCycles_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "admin",
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamCycles_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamCycles_ExamTypeConfigs_ExamTypeConfigId",
                        column: x => x.ExamTypeConfigId,
                        principalSchema: "exams",
                        principalTable: "ExamTypeConfigs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamCycles_GradingSystems_GradingSystemId",
                        column: x => x.GradingSystemId,
                        principalSchema: "exams",
                        principalTable: "GradingSystems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamCycles_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalSchema: "admin",
                        principalTable: "Semesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GradingBands",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GradingSystemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LetterGrade = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    MinPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    GradePoints = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsPassingGrade = table.Column<bool>(type: "bit", nullable: false),
                    PerformanceLabel = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_GradingBands", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GradingBands_GradingSystems_GradingSystemId",
                        column: x => x.GradingSystemId,
                        principalSchema: "exams",
                        principalTable: "GradingSystems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamHallTickets",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TicketNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    AttendancePercentageAtIssue = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsEligible = table.Column<bool>(type: "bit", nullable: false),
                    IneligibilityReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false),
                    VerificationHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IssuedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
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
                    table.PrimaryKey("PK_ExamHallTickets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamHallTickets_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamHallTickets_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamResultAuditLogs",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentExamMarkId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActionType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ResultVersionNumber = table.Column<int>(type: "int", nullable: false),
                    PreviousValueJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    NewValueJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PerformedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    PerformedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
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
                    table.PrimaryKey("PK_ExamResultAuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamResultAuditLogs_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamResultVersions",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    TriggerReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    StudentsPublishedCount = table.Column<int>(type: "int", nullable: false),
                    PassCount = table.Column<int>(type: "int", nullable: false),
                    FailCount = table.Column<int>(type: "int", nullable: false),
                    AverageSgpa = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PublishedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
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
                    table.PrimaryKey("PK_ExamResultVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamResultVersions_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuestionPapers",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaperCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    SetLabel = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    TotalMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ModeratedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ModeratedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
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
                    table.PrimaryKey("PK_QuestionPapers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionPapers_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuestionPapers_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentBacklogs",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplementaryExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ClearedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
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
                    table.PrimaryKey("PK_StudentBacklogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentBacklogs_ExamCycles_OriginalExamCycleId",
                        column: x => x.OriginalExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentBacklogs_ExamCycles_SupplementaryExamCycleId",
                        column: x => x.SupplementaryExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentBacklogs_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentBacklogs_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentSemesterResults",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GradeCardNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ResultVersionNumber = table.Column<int>(type: "int", nullable: false),
                    IsLatestVersion = table.Column<bool>(type: "bit", nullable: false),
                    TotalCreditsAttempted = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    TotalCreditsEarned = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    SemesterGpa = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CumulativeGpa = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    OverallPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    OverallOutcome = table.Column<int>(type: "int", nullable: false),
                    BacklogSubjectsCount = table.Column<int>(type: "int", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PublishedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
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
                    table.PrimaryKey("PK_StudentSemesterResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentSemesterResults_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalSchema: "admin",
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSemesterResults_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSemesterResults_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalSchema: "admin",
                        principalTable: "Semesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSemesterResults_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamScheduleSlots",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SubjectName = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    IsPracticalExam = table.Column<bool>(type: "bit", nullable: false),
                    ExamDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    InternalMaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    ExternalMaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    PracticalMaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    PassingMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    QuestionPaperId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_ExamScheduleSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamScheduleSlots_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamScheduleSlots_QuestionPapers_QuestionPaperId",
                        column: x => x.QuestionPaperId,
                        principalSchema: "exams",
                        principalTable: "QuestionPapers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamScheduleSlots_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuestionPaperQuestions",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionPaperId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionBankItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionOrder = table.Column<int>(type: "int", nullable: false),
                    SectionLabel = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    AllocatedMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    IsCompulsory = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_QuestionPaperQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionPaperQuestions_QuestionBankItems_QuestionBankItemId",
                        column: x => x.QuestionBankItemId,
                        principalSchema: "exams",
                        principalTable: "QuestionBankItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuestionPaperQuestions_QuestionPapers_QuestionPaperId",
                        column: x => x.QuestionPaperId,
                        principalSchema: "exams",
                        principalTable: "QuestionPapers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamHallAllocations",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamScheduleSlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoomLabel = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    AllocatedCapacity = table.Column<int>(type: "int", nullable: false),
                    ChiefInvigilatorFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssistantInvigilatorFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_ExamHallAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamHallAllocations_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalSchema: "admin",
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamHallAllocations_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamHallAllocations_ExamScheduleSlots_ExamScheduleSlotId",
                        column: x => x.ExamScheduleSlotId,
                        principalSchema: "exams",
                        principalTable: "ExamScheduleSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamHallAllocations_FacultyMembers_AssistantInvigilatorFacultyId",
                        column: x => x.AssistantInvigilatorFacultyId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamHallAllocations_FacultyMembers_ChiefInvigilatorFacultyId",
                        column: x => x.ChiefInvigilatorFacultyId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentExamMarks",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamScheduleSlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InternalMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    PracticalMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    ExternalMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    GraceMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    TotalMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MaxMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Percentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    LetterGrade = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    GradePoints = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsAbsent = table.Column<bool>(type: "bit", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsLocked = table.Column<bool>(type: "bit", nullable: false),
                    ResultVersionNumber = table.Column<int>(type: "int", nullable: false),
                    EnteredBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    EnteredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VerifiedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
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
                    table.PrimaryKey("PK_StudentExamMarks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentExamMarks_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentExamMarks_ExamScheduleSlots_ExamScheduleSlotId",
                        column: x => x.ExamScheduleSlotId,
                        principalSchema: "exams",
                        principalTable: "ExamScheduleSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentExamMarks_StudentCourseRegistrations_CourseRegistrationId",
                        column: x => x.CourseRegistrationId,
                        principalSchema: "sis",
                        principalTable: "StudentCourseRegistrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentExamMarks_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentExamMarks_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamSeatAssignments",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamScheduleSlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HallAllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeatNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    ColumnNumber = table.Column<int>(type: "int", nullable: false),
                    IsAttendanceMarked = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_ExamSeatAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamSeatAssignments_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamSeatAssignments_ExamHallAllocations_HallAllocationId",
                        column: x => x.HallAllocationId,
                        principalSchema: "exams",
                        principalTable: "ExamHallAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamSeatAssignments_ExamScheduleSlots_ExamScheduleSlotId",
                        column: x => x.ExamScheduleSlotId,
                        principalSchema: "exams",
                        principalTable: "ExamScheduleSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamSeatAssignments_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RevaluationRequests",
                schema: "exams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentExamMarkId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OriginalTotalMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    RevisedTotalMarks = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ReviewedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewerNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_RevaluationRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RevaluationRequests_ExamCycles_ExamCycleId",
                        column: x => x.ExamCycleId,
                        principalSchema: "exams",
                        principalTable: "ExamCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RevaluationRequests_StudentExamMarks_StudentExamMarkId",
                        column: x => x.StudentExamMarkId,
                        principalSchema: "exams",
                        principalTable: "StudentExamMarks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RevaluationRequests_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExamCycles_AcademicYearId",
                schema: "exams",
                table: "ExamCycles",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCycles_BranchId",
                schema: "exams",
                table: "ExamCycles",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCycles_CourseId",
                schema: "exams",
                table: "ExamCycles",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCycles_ExamTypeConfigId",
                schema: "exams",
                table: "ExamCycles",
                column: "ExamTypeConfigId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCycles_GradingSystemId",
                schema: "exams",
                table: "ExamCycles",
                column: "GradingSystemId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCycles_SemesterId",
                schema: "exams",
                table: "ExamCycles",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCycles_Tenant_Code",
                schema: "exams",
                table: "ExamCycles",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallAllocations_AssistantInvigilatorFacultyId",
                schema: "exams",
                table: "ExamHallAllocations",
                column: "AssistantInvigilatorFacultyId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallAllocations_ChiefInvigilatorFacultyId",
                schema: "exams",
                table: "ExamHallAllocations",
                column: "ChiefInvigilatorFacultyId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallAllocations_ClassroomId",
                schema: "exams",
                table: "ExamHallAllocations",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallAllocations_ExamCycleId",
                schema: "exams",
                table: "ExamHallAllocations",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallAllocations_ExamScheduleSlotId",
                schema: "exams",
                table: "ExamHallAllocations",
                column: "ExamScheduleSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallAllocations_Slot_Room",
                schema: "exams",
                table: "ExamHallAllocations",
                columns: new[] { "TenantId", "ExamScheduleSlotId", "ClassroomId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallTickets_Cycle_Student",
                schema: "exams",
                table: "ExamHallTickets",
                columns: new[] { "TenantId", "ExamCycleId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallTickets_ExamCycleId",
                schema: "exams",
                table: "ExamHallTickets",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHallTickets_StudentId",
                schema: "exams",
                table: "ExamHallTickets",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamResultAuditLogs_Cycle_Time",
                schema: "exams",
                table: "ExamResultAuditLogs",
                columns: new[] { "TenantId", "ExamCycleId", "PerformedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamResultAuditLogs_ExamCycleId",
                schema: "exams",
                table: "ExamResultAuditLogs",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamResultVersions_Cycle_Ver",
                schema: "exams",
                table: "ExamResultVersions",
                columns: new[] { "TenantId", "ExamCycleId", "VersionNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamResultVersions_ExamCycleId",
                schema: "exams",
                table: "ExamResultVersions",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamScheduleSlots_Cycle_Date",
                schema: "exams",
                table: "ExamScheduleSlots",
                columns: new[] { "TenantId", "ExamCycleId", "ExamDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamScheduleSlots_ExamCycleId",
                schema: "exams",
                table: "ExamScheduleSlots",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamScheduleSlots_QuestionPaperId",
                schema: "exams",
                table: "ExamScheduleSlots",
                column: "QuestionPaperId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamScheduleSlots_SubjectId",
                schema: "exams",
                table: "ExamScheduleSlots",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSeatAssignments_ExamCycleId",
                schema: "exams",
                table: "ExamSeatAssignments",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSeatAssignments_ExamScheduleSlotId",
                schema: "exams",
                table: "ExamSeatAssignments",
                column: "ExamScheduleSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSeatAssignments_HallAllocationId",
                schema: "exams",
                table: "ExamSeatAssignments",
                column: "HallAllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSeatAssignments_Slot_Student",
                schema: "exams",
                table: "ExamSeatAssignments",
                columns: new[] { "TenantId", "ExamScheduleSlotId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSeatAssignments_StudentId",
                schema: "exams",
                table: "ExamSeatAssignments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamTypeConfigs_Tenant_Code",
                schema: "exams",
                table: "ExamTypeConfigs",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_GradingBands_GradingSystemId",
                schema: "exams",
                table: "GradingBands",
                column: "GradingSystemId");

            migrationBuilder.CreateIndex(
                name: "IX_GradingBands_System_Order",
                schema: "exams",
                table: "GradingBands",
                columns: new[] { "TenantId", "GradingSystemId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_GradingSystems_Tenant_Code",
                schema: "exams",
                table: "GradingSystems",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionBankItems_AuthoredByFacultyId",
                schema: "exams",
                table: "QuestionBankItems",
                column: "AuthoredByFacultyId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionBankItems_SubjectId",
                schema: "exams",
                table: "QuestionBankItems",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionPaperQuestions_QuestionBankItemId",
                schema: "exams",
                table: "QuestionPaperQuestions",
                column: "QuestionBankItemId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionPaperQuestions_QuestionPaperId",
                schema: "exams",
                table: "QuestionPaperQuestions",
                column: "QuestionPaperId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionPapers_ExamCycleId",
                schema: "exams",
                table: "QuestionPapers",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionPapers_SubjectId",
                schema: "exams",
                table: "QuestionPapers",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRequests_ExamCycleId",
                schema: "exams",
                table: "RevaluationRequests",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRequests_StudentExamMarkId",
                schema: "exams",
                table: "RevaluationRequests",
                column: "StudentExamMarkId");

            migrationBuilder.CreateIndex(
                name: "IX_RevaluationRequests_StudentId",
                schema: "exams",
                table: "RevaluationRequests",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentBacklogs_OriginalExamCycleId",
                schema: "exams",
                table: "StudentBacklogs",
                column: "OriginalExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentBacklogs_Student_Status",
                schema: "exams",
                table: "StudentBacklogs",
                columns: new[] { "TenantId", "StudentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentBacklogs_StudentId",
                schema: "exams",
                table: "StudentBacklogs",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentBacklogs_SubjectId",
                schema: "exams",
                table: "StudentBacklogs",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentBacklogs_SupplementaryExamCycleId",
                schema: "exams",
                table: "StudentBacklogs",
                column: "SupplementaryExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentExamMarks_CourseRegistrationId",
                schema: "exams",
                table: "StudentExamMarks",
                column: "CourseRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentExamMarks_ExamCycleId",
                schema: "exams",
                table: "StudentExamMarks",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentExamMarks_ExamScheduleSlotId",
                schema: "exams",
                table: "StudentExamMarks",
                column: "ExamScheduleSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentExamMarks_Slot_Student",
                schema: "exams",
                table: "StudentExamMarks",
                columns: new[] { "TenantId", "ExamScheduleSlotId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_StudentExamMarks_StudentId",
                schema: "exams",
                table: "StudentExamMarks",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentExamMarks_SubjectId",
                schema: "exams",
                table: "StudentExamMarks",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSemesterResults_AcademicYearId",
                schema: "exams",
                table: "StudentSemesterResults",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSemesterResults_Cycle_Student_Ver",
                schema: "exams",
                table: "StudentSemesterResults",
                columns: new[] { "TenantId", "ExamCycleId", "StudentId", "ResultVersionNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentSemesterResults_ExamCycleId",
                schema: "exams",
                table: "StudentSemesterResults",
                column: "ExamCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSemesterResults_SemesterId",
                schema: "exams",
                table: "StudentSemesterResults",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSemesterResults_StudentId",
                schema: "exams",
                table: "StudentSemesterResults",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExamHallTickets",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamResultAuditLogs",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamResultVersions",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamSeatAssignments",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "GradingBands",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "QuestionPaperQuestions",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "RevaluationRequests",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "StudentBacklogs",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "StudentSemesterResults",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamHallAllocations",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "QuestionBankItems",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "StudentExamMarks",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamScheduleSlots",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "QuestionPapers",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamCycles",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "ExamTypeConfigs",
                schema: "exams");

            migrationBuilder.DropTable(
                name: "GradingSystems",
                schema: "exams");
        }
    }
}
