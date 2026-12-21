using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFacultyManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "faculty");

            migrationBuilder.CreateTable(
                name: "FacultyAnnouncements",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TargetFacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    MessageBody = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    PublishedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsPinned = table.Column<bool>(type: "bit", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_FacultyAnnouncements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FacultyMembers",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EmployeeCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MiddleName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AlternatePhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                    Gender = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PhotoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AddressLine1 = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    City = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    State = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                    CampusId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PrimaryDepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Designation = table.Column<int>(type: "int", nullable: false),
                    EmploymentType = table.Column<int>(type: "int", nullable: false),
                    Specialization = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    JoiningDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ProbationEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RelievingDate = table.Column<DateOnly>(type: "date", nullable: true),
                    MaxWeeklyHours = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    OfficeLocation = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    OnboardingCompleted = table.Column<bool>(type: "bit", nullable: false),
                    StatusReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_FacultyMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyMembers_Campuses_CampusId",
                        column: x => x.CampusId,
                        principalSchema: "tenancy",
                        principalTable: "Campuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacultyMembers_Departments_PrimaryDepartmentId",
                        column: x => x.PrimaryDepartmentId,
                        principalSchema: "admin",
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassAttendanceSessions",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    TopicCovered = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    PresentCount = table.Column<int>(type: "int", nullable: false),
                    AbsentCount = table.Column<int>(type: "int", nullable: false),
                    LateCount = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_ClassAttendanceSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassAttendanceSessions_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyAttendanceRecords",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttendanceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CheckInTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    CheckOutTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    HoursWorked = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    MarkedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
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
                    table.PrimaryKey("PK_FacultyAttendanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyAttendanceRecords_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyClassAllocations",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleLabel = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    IsClassAdvisor = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_FacultyClassAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyClassAllocations_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacultyClassAllocations_Sections_SectionId",
                        column: x => x.SectionId,
                        principalSchema: "admin",
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyDepartmentAssignments",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleTitle = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("PK_FacultyDepartmentAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyDepartmentAssignments_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalSchema: "admin",
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacultyDepartmentAssignments_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyDocuments",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentCategory = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DocumentName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    VerificationNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VerifiedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("PK_FacultyDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyDocuments_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyEmploymentHistories",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RoleTitle = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DepartmentName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    Responsibilities = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_FacultyEmploymentHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyEmploymentHistories_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyExamResponsibilities",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExamName = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    SubjectName = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    DutyRole = table.Column<int>(type: "int", nullable: false),
                    ExamDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    HallOrRoom = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsCompleted = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_FacultyExamResponsibilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyExamResponsibilities_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyLeaveRequests",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    LeaveType = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TotalDays = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReviewerComments = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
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
                    table.PrimaryKey("PK_FacultyLeaveRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyLeaveRequests_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyPerformanceRecords",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RecordType = table.Column<int>(type: "int", nullable: false),
                    ReviewPeriodLabel = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Score = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    MaxScore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    RatingLabel = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReviewedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RecordedDate = table.Column<DateOnly>(type: "date", nullable: false),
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
                    table.PrimaryKey("PK_FacultyPerformanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyPerformanceRecords_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyQualifications",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DegreeName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FieldOfStudy = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Institution = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UniversityOrBoard = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    CompletionYear = table.Column<int>(type: "int", nullable: false),
                    GradeOrHonors = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IsHighestQualification = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_FacultyQualifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyQualifications_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultySubjectAllocations",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    WeeklyHours = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsPrimaryInstructor = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_FacultySubjectAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultySubjectAllocations_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacultySubjectAllocations_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalSchema: "admin",
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultySubstitutions",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubstituteFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectName = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    SubstitutionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    RoomLabel = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SubstituteNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_FacultySubstitutions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultySubstitutions_FacultyMembers_OriginalFacultyId",
                        column: x => x.OriginalFacultyId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacultySubstitutions_FacultyMembers_SubstituteFacultyId",
                        column: x => x.SubstituteFacultyId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FacultyTimetableSlots",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacultyMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectName = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                    RoomLabel = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    SessionType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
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
                    table.PrimaryKey("PK_FacultyTimetableSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacultyTimetableSlots_FacultyMembers_FacultyMemberId",
                        column: x => x.FacultyMemberId,
                        principalSchema: "faculty",
                        principalTable: "FacultyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassAttendanceEntries",
                schema: "faculty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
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
                    table.PrimaryKey("PK_ClassAttendanceEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassAttendanceEntries_ClassAttendanceSessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "faculty",
                        principalTable: "ClassAttendanceSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassAttendanceEntries_Students_StudentId",
                        column: x => x.StudentId,
                        principalSchema: "sis",
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassAttendanceEntries_StudentId",
                schema: "faculty",
                table: "ClassAttendanceEntries",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyClassAttEntries_Session_Student",
                schema: "faculty",
                table: "ClassAttendanceEntries",
                columns: new[] { "SessionId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassAttendanceSessions_FacultyMemberId",
                schema: "faculty",
                table: "ClassAttendanceSessions",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyClassAttSessions_Tenant_Subject",
                schema: "faculty",
                table: "ClassAttendanceSessions",
                columns: new[] { "TenantId", "FacultyMemberId", "SubjectId", "SessionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyAnnouncements_Tenant_Published",
                schema: "faculty",
                table: "FacultyAnnouncements",
                columns: new[] { "TenantId", "PublishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyAttendance_Tenant_Faculty_Date",
                schema: "faculty",
                table: "FacultyAttendanceRecords",
                columns: new[] { "TenantId", "FacultyMemberId", "AttendanceDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacultyAttendanceRecords_FacultyMemberId",
                schema: "faculty",
                table: "FacultyAttendanceRecords",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyClassAlloc_Unique",
                schema: "faculty",
                table: "FacultyClassAllocations",
                columns: new[] { "TenantId", "FacultyMemberId", "AcademicYearId", "SectionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacultyClassAllocations_FacultyMemberId",
                schema: "faculty",
                table: "FacultyClassAllocations",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyClassAllocations_SectionId",
                schema: "faculty",
                table: "FacultyClassAllocations",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyDepartmentAssignments_DepartmentId",
                schema: "faculty",
                table: "FacultyDepartmentAssignments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyDepartmentAssignments_FacultyMemberId",
                schema: "faculty",
                table: "FacultyDepartmentAssignments",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyDepartmentAssignments_Tenant_Faculty",
                schema: "faculty",
                table: "FacultyDepartmentAssignments",
                columns: new[] { "TenantId", "FacultyMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyDocuments_FacultyMemberId",
                schema: "faculty",
                table: "FacultyDocuments",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyDocuments_Tenant_Faculty",
                schema: "faculty",
                table: "FacultyDocuments",
                columns: new[] { "TenantId", "FacultyMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyEmploymentHistories_FacultyMemberId",
                schema: "faculty",
                table: "FacultyEmploymentHistories",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyEmploymentHistories_Tenant_Faculty",
                schema: "faculty",
                table: "FacultyEmploymentHistories",
                columns: new[] { "TenantId", "FacultyMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyExamDuties_Tenant_Faculty_Date",
                schema: "faculty",
                table: "FacultyExamResponsibilities",
                columns: new[] { "TenantId", "FacultyMemberId", "ExamDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyExamResponsibilities_FacultyMemberId",
                schema: "faculty",
                table: "FacultyExamResponsibilities",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyLeaveRequests_FacultyMemberId",
                schema: "faculty",
                table: "FacultyLeaveRequests",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyLeaveRequests_RequestNumber",
                schema: "faculty",
                table: "FacultyLeaveRequests",
                column: "RequestNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacultyLeaveRequests_Tenant_Faculty_Status",
                schema: "faculty",
                table: "FacultyLeaveRequests",
                columns: new[] { "TenantId", "FacultyMemberId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_CampusId",
                schema: "faculty",
                table: "FacultyMembers",
                column: "CampusId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_PrimaryDepartmentId",
                schema: "faculty",
                table: "FacultyMembers",
                column: "PrimaryDepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_Tenant_Email",
                schema: "faculty",
                table: "FacultyMembers",
                columns: new[] { "TenantId", "Email" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_Tenant_EmployeeCode",
                schema: "faculty",
                table: "FacultyMembers",
                columns: new[] { "TenantId", "EmployeeCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_UserId",
                schema: "faculty",
                table: "FacultyMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyPerformance_Tenant_Faculty_Date",
                schema: "faculty",
                table: "FacultyPerformanceRecords",
                columns: new[] { "TenantId", "FacultyMemberId", "RecordedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyPerformanceRecords_FacultyMemberId",
                schema: "faculty",
                table: "FacultyPerformanceRecords",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyQualifications_FacultyMemberId",
                schema: "faculty",
                table: "FacultyQualifications",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyQualifications_Tenant_Faculty",
                schema: "faculty",
                table: "FacultyQualifications",
                columns: new[] { "TenantId", "FacultyMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultySubjectAlloc_Unique",
                schema: "faculty",
                table: "FacultySubjectAllocations",
                columns: new[] { "TenantId", "FacultyMemberId", "AcademicYearId", "SubjectId", "SectionId" },
                unique: true,
                filter: "[SectionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FacultySubjectAllocations_FacultyMemberId",
                schema: "faculty",
                table: "FacultySubjectAllocations",
                column: "FacultyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultySubjectAllocations_SubjectId",
                schema: "faculty",
                table: "FacultySubjectAllocations",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultySubstitutions_OriginalFacultyId",
                schema: "faculty",
                table: "FacultySubstitutions",
                column: "OriginalFacultyId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultySubstitutions_SubstituteFacultyId",
                schema: "faculty",
                table: "FacultySubstitutions",
                column: "SubstituteFacultyId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultySubstitutions_Tenant_Date",
                schema: "faculty",
                table: "FacultySubstitutions",
                columns: new[] { "TenantId", "SubstitutionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyTimetable_Tenant_Faculty_Day",
                schema: "faculty",
                table: "FacultyTimetableSlots",
                columns: new[] { "TenantId", "FacultyMemberId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_FacultyTimetableSlots_FacultyMemberId",
                schema: "faculty",
                table: "FacultyTimetableSlots",
                column: "FacultyMemberId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassAttendanceEntries",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyAnnouncements",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyAttendanceRecords",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyClassAllocations",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyDepartmentAssignments",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyDocuments",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyEmploymentHistories",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyExamResponsibilities",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyLeaveRequests",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyPerformanceRecords",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyQualifications",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultySubjectAllocations",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultySubstitutions",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyTimetableSlots",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "ClassAttendanceSessions",
                schema: "faculty");

            migrationBuilder.DropTable(
                name: "FacultyMembers",
                schema: "faculty");
        }
    }
}
