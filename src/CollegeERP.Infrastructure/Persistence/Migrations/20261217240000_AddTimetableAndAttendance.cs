using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTimetableAndAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "timetable");

            migrationBuilder.CreateTable(
                name: "AttendanceRuleConfigs",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RuleName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    MinimumAttendancePercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    WarningThresholdPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CriticalThresholdPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    LateGraceMinutes = table.Column<int>(type: "int", nullable: false),
                    LateCountWeight = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    LateToAbsentConversionCount = table.Column<int>(type: "int", nullable: false),
                    RequireSessionApproval = table.Column<bool>(type: "bit", nullable: false),
                    AllowQrCheckIn = table.Column<bool>(type: "bit", nullable: false),
                    QrTokenExpiryMinutes = table.Column<int>(type: "int", nullable: false),
                    AutoNotifyParentsOnAbsence = table.Column<bool>(type: "bit", nullable: false),
                    AutoNotifyParentsOnShortage = table.Column<bool>(type: "bit", nullable: false),
                    CorrectionWindowDays = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_AttendanceRuleConfigs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceRuleConfigs_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceShortageAlerts",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CurrentPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    RequiredPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Severity = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    AcknowledgedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ParentNotified = table.Column<bool>(type: "bit", nullable: false),
                    ParentNotifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    GeneratedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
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
                    table.PrimaryKey("PK_AttendanceShortageAlerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceShortageAlerts_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalSchema: "admin",
                        principalTable: "Semesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceShortageAlerts_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceShortageAlerts_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BiometricDeviceIntegrations",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ProviderType = table.Column<int>(type: "int", nullable: false),
                    LocationLabel = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ClassroomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EndpointUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ApiKeyHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LastSyncAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSyncMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TotalPunchesProcessed = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_BiometricDeviceIntegrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BiometricDeviceIntegrations_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalSchema: "admin",
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyAvailabilitySlots",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false),
                    PreferenceNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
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
                    table.PrimaryKey("PK_FacultyAvailabilitySlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyAvailabilitySlots_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimetableSchedules",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CurrentVersionNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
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
                    table.PrimaryKey("PK_TimetableSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimetableSchedules_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalSchema: "admin",
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSchedules_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "admin",
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSchedules_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSchedules_Sections_SectionId",
                        column: x => x.SectionId,
                        principalSchema: "admin",
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSchedules_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalSchema: "admin",
                        principalTable: "Semesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimetableChangeLogs",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimetableScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimetableEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    ChangeType = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PreviousDetails = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NewDetails = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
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
                    table.PrimaryKey("PK_TimetableChangeLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimetableChangeLogs_TimetableSchedules_TimetableScheduleId",
                        column: x => x.TimetableScheduleId,
                        principalSchema: "timetable",
                        principalTable: "TimetableSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimetableEntries",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimetableScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    SlotKind = table.Column<int>(type: "int", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectName = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ClassroomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RoomLabel = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IsLabSession = table.Column<bool>(type: "bit", nullable: false),
                    LabBatchLabel = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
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
                    table.PrimaryKey("PK_TimetableEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimetableEntries_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalSchema: "admin",
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableEntries_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableEntries_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableEntries_TimetableSchedules_TimetableScheduleId",
                        column: x => x.TimetableScheduleId,
                        principalSchema: "timetable",
                        principalTable: "TimetableSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimetableVersionSnapshots",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimetableScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    StatusAtSnapshot = table.Column<int>(type: "int", nullable: false),
                    SummaryNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SlotCount = table.Column<int>(type: "int", nullable: false),
                    CapturedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CapturedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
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
                    table.PrimaryKey("PK_TimetableVersionSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimetableVersionSnapshots_TimetableSchedules_TimetableScheduleId",
                        column: x => x.TimetableScheduleId,
                        principalSchema: "timetable",
                        principalTable: "TimetableSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRegisterSessions",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimetableEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    TopicCovered = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    CaptureMethod = table.Column<int>(type: "int", nullable: false),
                    ApprovalStatus = table.Column<int>(type: "int", nullable: false),
                    ApprovedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ApprovedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovalNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    QrCodeToken = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    QrTokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    QrExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsQrActive = table.Column<bool>(type: "bit", nullable: false),
                    PresentCount = table.Column<int>(type: "int", nullable: false),
                    AbsentCount = table.Column<int>(type: "int", nullable: false),
                    LateCount = table.Column<int>(type: "int", nullable: false),
                    ExcusedCount = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_AttendanceRegisterSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalSchema: "admin",
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "admin",
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalSchema: "admin",
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_Courses_CourseId",
                        column: x => x.CourseId,
                        principalSchema: "admin",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_Sections_SectionId",
                        column: x => x.SectionId,
                        principalSchema: "admin",
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalSchema: "admin",
                        principalTable: "Semesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterSessions_TimetableEntries_TimetableEntryId",
                        column: x => x.TimetableEntryId,
                        principalSchema: "timetable",
                        principalTable: "TimetableEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimetableSubstitutions",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimetableScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimetableEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubstitutionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OriginalFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubstituteFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OverrideClassroomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OverrideRoomLabel = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LinkedFacultySubstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_TimetableSubstitutions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimetableSubstitutions_Classrooms_OverrideClassroomId",
                        column: x => x.OverrideClassroomId,
                        principalSchema: "admin",
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSubstitutions_FacultyMembers_OriginalFacultyId",
                        column: x => x.OriginalFacultyId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSubstitutions_FacultyMembers_SubstituteFacultyId",
                        column: x => x.SubstituteFacultyId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSubstitutions_TimetableEntries_TimetableEntryId",
                        column: x => x.TimetableEntryId,
                        principalSchema: "timetable",
                        principalTable: "TimetableEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableSubstitutions_TimetableSchedules_TimetableScheduleId",
                        column: x => x.TimetableScheduleId,
                        principalSchema: "timetable",
                        principalTable: "TimetableSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRegisterRecords",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CaptureMethod = table.Column<int>(type: "int", nullable: false),
                    MarkedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MarkedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    LateByMinutes = table.Column<int>(type: "int", nullable: true),
                    BiometricDeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BiometricPunchId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ParentNotified = table.Column<bool>(type: "bit", nullable: false),
                    ParentNotifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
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
                    table.PrimaryKey("PK_AttendanceRegisterRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterRecords_AttendanceRegisterSessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "timetable",
                        principalTable: "AttendanceRegisterSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterRecords_StudentCourseRegistrations_CourseRegistrationId",
                        column: x => x.CourseRegistrationId,
                        principalSchema: "sis",
                        principalTable: "StudentCourseRegistrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRegisterRecords_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BiometricPunchLogs",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExternalPunchId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PersonIdentifier = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MatchedStudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MatchedSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PunchedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Processed = table.Column<bool>(type: "bit", nullable: false),
                    ProcessingOutcome = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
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
                    table.PrimaryKey("PK_BiometricPunchLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BiometricPunchLogs_AttendanceRegisterSessions_MatchedSessionId",
                        column: x => x.MatchedSessionId,
                        principalSchema: "timetable",
                        principalTable: "AttendanceRegisterSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BiometricPunchLogs_BiometricDeviceIntegrations_DeviceId",
                        column: x => x.DeviceId,
                        principalSchema: "timetable",
                        principalTable: "BiometricDeviceIntegrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BiometricPunchLogs_Students_MatchedStudentId",
                        column: x => x.MatchedStudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceCorrectionRequests",
                schema: "timetable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttendanceRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CurrentStatus = table.Column<int>(type: "int", nullable: false),
                    RequestedStatus = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    SupportingNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequestedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReviewedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewerComments = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_AttendanceCorrectionRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionRequests_AttendanceRegisterRecords_AttendanceRecordId",
                        column: x => x.AttendanceRecordId,
                        principalSchema: "timetable",
                        principalTable: "AttendanceRegisterRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionRequests_AttendanceRegisterSessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "timetable",
                        principalTable: "AttendanceRegisterSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrectionRequests_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionRequests_AttendanceRecordId",
                schema: "timetable",
                table: "AttendanceCorrectionRequests",
                column: "AttendanceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionRequests_SessionId",
                schema: "timetable",
                table: "AttendanceCorrectionRequests",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionRequests_StudentId",
                schema: "timetable",
                table: "AttendanceCorrectionRequests",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrectionRequests_Tenant_Status",
                schema: "timetable",
                table: "AttendanceCorrectionRequests",
                columns: new[] { "TenantId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterRecords_CourseRegistrationId",
                schema: "timetable",
                table: "AttendanceRegisterRecords",
                column: "CourseRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterRecords_SessionId",
                schema: "timetable",
                table: "AttendanceRegisterRecords",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterRecords_StudentId",
                schema: "timetable",
                table: "AttendanceRegisterRecords",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterRecords_Tenant_Session_Student",
                schema: "timetable",
                table: "AttendanceRegisterRecords",
                columns: new[] { "TenantId", "SessionId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_AcademicYearId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_BranchId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_ClassroomId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_CourseId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_FacultyMemberId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_QrToken",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                columns: new[] { "TenantId", "QrCodeToken" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_SectionId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_SemesterId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_SlotKey",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                columns: new[] { "TenantId", "SubjectId", "SectionId", "SessionDate", "StartTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_SubjectId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRegisterSessions_TimetableEntryId",
                schema: "timetable",
                table: "AttendanceRegisterSessions",
                column: "TimetableEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRuleConfigs_CourseId",
                schema: "timetable",
                table: "AttendanceRuleConfigs",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRuleConfigs_Tenant_Course",
                schema: "timetable",
                table: "AttendanceRuleConfigs",
                columns: new[] { "TenantId", "CourseId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceShortageAlerts_SemesterId",
                schema: "timetable",
                table: "AttendanceShortageAlerts",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceShortageAlerts_StudentId",
                schema: "timetable",
                table: "AttendanceShortageAlerts",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceShortageAlerts_SubjectId",
                schema: "timetable",
                table: "AttendanceShortageAlerts",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceShortageAlerts_Tenant_Student",
                schema: "timetable",
                table: "AttendanceShortageAlerts",
                columns: new[] { "TenantId", "StudentId", "SubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_BiometricDeviceIntegrations_ClassroomId",
                schema: "timetable",
                table: "BiometricDeviceIntegrations",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_BiometricDeviceIntegrations_Tenant_Code",
                schema: "timetable",
                table: "BiometricDeviceIntegrations",
                columns: new[] { "TenantId", "DeviceCode" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_BiometricPunchLogs_Device_PunchId",
                schema: "timetable",
                table: "BiometricPunchLogs",
                columns: new[] { "TenantId", "DeviceId", "ExternalPunchId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_BiometricPunchLogs_DeviceId",
                schema: "timetable",
                table: "BiometricPunchLogs",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_BiometricPunchLogs_MatchedSessionId",
                schema: "timetable",
                table: "BiometricPunchLogs",
                column: "MatchedSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_BiometricPunchLogs_MatchedStudentId",
                schema: "timetable",
                table: "BiometricPunchLogs",
                column: "MatchedStudentId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyAvailabilitySlots_Faculty_Day",
                schema: "timetable",
                table: "FacultyAvailabilitySlots",
                columns: new[] { "TenantId", "FacultyMemberId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyAvailabilitySlots_FacultyMemberId",
                schema: "timetable",
                table: "FacultyAvailabilitySlots",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableChangeLogs_Schedule_Time",
                schema: "timetable",
                table: "TimetableChangeLogs",
                columns: new[] { "TenantId", "TimetableScheduleId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TimetableChangeLogs_TimetableScheduleId",
                schema: "timetable",
                table: "TimetableChangeLogs",
                column: "TimetableScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableEntries_ClassroomId",
                schema: "timetable",
                table: "TimetableEntries",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableEntries_Faculty_Day",
                schema: "timetable",
                table: "TimetableEntries",
                columns: new[] { "TenantId", "FacultyMemberId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_TimetableEntries_FacultyMemberId",
                schema: "timetable",
                table: "TimetableEntries",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableEntries_Room_Day",
                schema: "timetable",
                table: "TimetableEntries",
                columns: new[] { "TenantId", "ClassroomId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_TimetableEntries_Schedule_Version_Day",
                schema: "timetable",
                table: "TimetableEntries",
                columns: new[] { "TenantId", "TimetableScheduleId", "VersionNumber", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_TimetableEntries_SubjectId",
                schema: "timetable",
                table: "TimetableEntries",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableEntries_TimetableScheduleId",
                schema: "timetable",
                table: "TimetableEntries",
                column: "TimetableScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSchedules_AcademicYearId",
                schema: "timetable",
                table: "TimetableSchedules",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSchedules_BranchId",
                schema: "timetable",
                table: "TimetableSchedules",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSchedules_CourseId",
                schema: "timetable",
                table: "TimetableSchedules",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSchedules_SectionId",
                schema: "timetable",
                table: "TimetableSchedules",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSchedules_SemesterId",
                schema: "timetable",
                table: "TimetableSchedules",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSchedules_Tenant_Code",
                schema: "timetable",
                table: "TimetableSchedules",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSubstitutions_OriginalFacultyId",
                schema: "timetable",
                table: "TimetableSubstitutions",
                column: "OriginalFacultyId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSubstitutions_OverrideClassroomId",
                schema: "timetable",
                table: "TimetableSubstitutions",
                column: "OverrideClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSubstitutions_Schedule_Date",
                schema: "timetable",
                table: "TimetableSubstitutions",
                columns: new[] { "TenantId", "TimetableScheduleId", "SubstitutionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSubstitutions_SubstituteFacultyId",
                schema: "timetable",
                table: "TimetableSubstitutions",
                column: "SubstituteFacultyId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSubstitutions_TimetableEntryId",
                schema: "timetable",
                table: "TimetableSubstitutions",
                column: "TimetableEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableSubstitutions_TimetableScheduleId",
                schema: "timetable",
                table: "TimetableSubstitutions",
                column: "TimetableScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableVersionSnapshots_Schedule_Ver",
                schema: "timetable",
                table: "TimetableVersionSnapshots",
                columns: new[] { "TenantId", "TimetableScheduleId", "VersionNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_TimetableVersionSnapshots_TimetableScheduleId",
                schema: "timetable",
                table: "TimetableVersionSnapshots",
                column: "TimetableScheduleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceCorrectionRequests",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "AttendanceRuleConfigs",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "AttendanceShortageAlerts",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "BiometricPunchLogs",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "FacultyAvailabilitySlots",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "TimetableChangeLogs",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "TimetableSubstitutions",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "TimetableVersionSnapshots",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "AttendanceRegisterRecords",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "BiometricDeviceIntegrations",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "AttendanceRegisterSessions",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "TimetableEntries",
                schema: "timetable");

            migrationBuilder.DropTable(
                name: "TimetableSchedules",
                schema: "timetable");
        }
    }
}
