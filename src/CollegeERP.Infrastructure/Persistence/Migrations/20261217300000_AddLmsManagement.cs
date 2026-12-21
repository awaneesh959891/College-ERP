using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLmsManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "lms");

            migrationBuilder.CreateTable(
                name: "LmsCourses",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Subtitle = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SemesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InstructorFacultyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InstructorName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AccessPolicy = table.Column<int>(type: "int", nullable: false),
                    RequireSequentialProgress = table.Column<bool>(type: "bit", nullable: false),
                    MinimumCompletionPercentForCertificate = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MinimumPassScorePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CertificateEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CoverColorTheme = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsCourses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LmsQuestionBankItems",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Topic = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    QuestionText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    QuestionKind = table.Column<int>(type: "int", nullable: false),
                    OptionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CorrectAnswerKeysJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Explanation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DefaultMarks = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Difficulty = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsQuestionBankItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LmsCompletionCertificates",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    CompletionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    FinalScorePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IssuedBy = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    VerificationHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false),
                    RevokeReason = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsCompletionCertificates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsCompletionCertificates_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsCourseAnnouncements",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    PublishedBy = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    IsPinned = table.Column<bool>(type: "bit", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsCourseAnnouncements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsCourseAnnouncements_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsCourseEnrollments",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccessRevoked = table.Column<bool>(type: "bit", nullable: false),
                    CompletionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CompletedLessonsCount = table.Column<int>(type: "int", nullable: false),
                    AverageAssignmentPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    AverageQuizPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    EnrolledAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastAccessedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsCourseEnrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsCourseEnrollments_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsDiscussionThreads",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsLearningModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    AuthorEmail = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    IsInstructorPost = table.Column<bool>(type: "bit", nullable: false),
                    IsPinned = table.Column<bool>(type: "bit", nullable: false),
                    IsLocked = table.Column<bool>(type: "bit", nullable: false),
                    ReplyCount = table.Column<int>(type: "int", nullable: false),
                    LastActivityAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsDiscussionThreads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsDiscussionThreads_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsFacultyFeedbacks",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FeedbackCategory = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RatingOutOf5 = table.Column<int>(type: "int", nullable: true),
                    Comments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ProvidedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsFacultyFeedbacks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsFacultyFeedbacks_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsLearningModules",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SequenceOrder = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    UnlockAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsLearningModules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsLearningModules_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsQuizzes",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsLearningModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    AssessmentKind = table.Column<int>(type: "int", nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    PassingPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxAttempts = table.Column<int>(type: "int", nullable: false),
                    ShuffleQuestions = table.Column<bool>(type: "bit", nullable: false),
                    ShowExplanationsAfterSubmit = table.Column<bool>(type: "bit", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    AvailableFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AvailableUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsQuizzes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsQuizzes_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsDiscussionReplies",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsDiscussionThreadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    AuthorEmail = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    IsInstructorReply = table.Column<bool>(type: "bit", nullable: false),
                    IsInstructorEndorsed = table.Column<bool>(type: "bit", nullable: false),
                    PostedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsDiscussionReplies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsDiscussionReplies_LmsDiscussionThreads_LmsDiscussionThreadId",
                        column: x => x.LmsDiscussionThreadId,
                        principalSchema: "lms",
                        principalTable: "LmsDiscussionThreads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsAssignments",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsLearningModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaxScore = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    AllowLateSubmission = table.Column<bool>(type: "bit", nullable: false),
                    LatePenaltyPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsAssignments_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LmsAssignments_LmsLearningModules_LmsLearningModuleId",
                        column: x => x.LmsLearningModuleId,
                        principalSchema: "lms",
                        principalTable: "LmsLearningModules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsLessons",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsLearningModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    ContentType = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VideoUrl = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    LectureNotesMarkdown = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExternalResourceUrl = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    AttachmentFileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AttachmentContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    AttachmentStorageKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    AttachmentSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    SequenceOrder = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    IsPreviewAllowed = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsLessons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsLessons_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LmsLessons_LmsLearningModules_LmsLearningModuleId",
                        column: x => x.LmsLearningModuleId,
                        principalSchema: "lms",
                        principalTable: "LmsLearningModules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsQuizAttempts",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsQuizId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AnswersJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ScoreObtained = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    MaxScore = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Percentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    FacultyFeedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsQuizAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsQuizAttempts_LmsQuizzes_LmsQuizId",
                        column: x => x.LmsQuizId,
                        principalSchema: "lms",
                        principalTable: "LmsQuizzes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsQuizQuestions",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsQuizId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsQuestionBankItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MarksOverride = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsQuizQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsQuizQuestions_LmsQuestionBankItems_LmsQuestionBankItemId",
                        column: x => x.LmsQuestionBankItemId,
                        principalSchema: "lms",
                        principalTable: "LmsQuestionBankItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LmsQuizQuestions_LmsQuizzes_LmsQuizId",
                        column: x => x.LmsQuizId,
                        principalSchema: "lms",
                        principalTable: "LmsQuizzes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsAssignmentSubmissions",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionText = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    AttachmentFileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AttachmentContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    AttachmentStorageKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    AttachmentSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsLate = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RawScore = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    FinalScore = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    FeedbackNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    GradedBy = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    GradedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsAssignmentSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsAssignmentSubmissions_LmsAssignments_LmsAssignmentId",
                        column: x => x.LmsAssignmentId,
                        principalSchema: "lms",
                        principalTable: "LmsAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LmsLessonProgresses",
                schema: "lms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmsLessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WatchedSeconds = table.Column<int>(type: "int", nullable: false),
                    ProgressPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastViewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LmsLessonProgresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LmsLessonProgresses_LmsCourses_LmsCourseId",
                        column: x => x.LmsCourseId,
                        principalSchema: "lms",
                        principalTable: "LmsCourses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LmsLessonProgresses_LmsLessons_LmsLessonId",
                        column: x => x.LmsLessonId,
                        principalSchema: "lms",
                        principalTable: "LmsLessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LmsAssignments_LmsCourseId",
                schema: "lms",
                table: "LmsAssignments",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsAssignments_LmsLearningModuleId",
                schema: "lms",
                table: "LmsAssignments",
                column: "LmsLearningModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsAssignments_TenantId_LmsCourseId_DueAtUtc",
                schema: "lms",
                table: "LmsAssignments",
                columns: new[] { "TenantId", "LmsCourseId", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsAssignmentSubmissions_LmsAssignmentId",
                schema: "lms",
                table: "LmsAssignmentSubmissions",
                column: "LmsAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsAssignmentSubmissions_TenantId_LmsAssignmentId_StudentId",
                schema: "lms",
                table: "LmsAssignmentSubmissions",
                columns: new[] { "TenantId", "LmsAssignmentId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCompletionCertificates_LmsCourseId",
                schema: "lms",
                table: "LmsCompletionCertificates",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCompletionCertificates_TenantId_CertificateNumber",
                schema: "lms",
                table: "LmsCompletionCertificates",
                columns: new[] { "TenantId", "CertificateNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCompletionCertificates_TenantId_LmsCourseId_StudentId",
                schema: "lms",
                table: "LmsCompletionCertificates",
                columns: new[] { "TenantId", "LmsCourseId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCourseAnnouncements_LmsCourseId",
                schema: "lms",
                table: "LmsCourseAnnouncements",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCourseAnnouncements_TenantId_LmsCourseId_PublishedAtUtc",
                schema: "lms",
                table: "LmsCourseAnnouncements",
                columns: new[] { "TenantId", "LmsCourseId", "PublishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsCourseEnrollments_LmsCourseId",
                schema: "lms",
                table: "LmsCourseEnrollments",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCourseEnrollments_TenantId_LmsCourseId_StudentId",
                schema: "lms",
                table: "LmsCourseEnrollments",
                columns: new[] { "TenantId", "LmsCourseId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCourses_TenantId_Code",
                schema: "lms",
                table: "LmsCourses",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LmsCourses_TenantId_Status_SubjectId",
                schema: "lms",
                table: "LmsCourses",
                columns: new[] { "TenantId", "Status", "SubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsDiscussionReplies_LmsDiscussionThreadId",
                schema: "lms",
                table: "LmsDiscussionReplies",
                column: "LmsDiscussionThreadId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsDiscussionReplies_TenantId_LmsDiscussionThreadId_PostedAtUtc",
                schema: "lms",
                table: "LmsDiscussionReplies",
                columns: new[] { "TenantId", "LmsDiscussionThreadId", "PostedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsDiscussionThreads_LmsCourseId",
                schema: "lms",
                table: "LmsDiscussionThreads",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsDiscussionThreads_TenantId_LmsCourseId_LastActivityAtUtc",
                schema: "lms",
                table: "LmsDiscussionThreads",
                columns: new[] { "TenantId", "LmsCourseId", "LastActivityAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsFacultyFeedbacks_LmsCourseId",
                schema: "lms",
                table: "LmsFacultyFeedbacks",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsFacultyFeedbacks_TenantId_LmsCourseId_StudentId",
                schema: "lms",
                table: "LmsFacultyFeedbacks",
                columns: new[] { "TenantId", "LmsCourseId", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsLearningModules_LmsCourseId",
                schema: "lms",
                table: "LmsLearningModules",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsLearningModules_TenantId_LmsCourseId_SequenceOrder",
                schema: "lms",
                table: "LmsLearningModules",
                columns: new[] { "TenantId", "LmsCourseId", "SequenceOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsLessonProgresses_LmsCourseId",
                schema: "lms",
                table: "LmsLessonProgresses",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsLessonProgresses_LmsLessonId",
                schema: "lms",
                table: "LmsLessonProgresses",
                column: "LmsLessonId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsLessonProgresses_TenantId_LmsLessonId_StudentId",
                schema: "lms",
                table: "LmsLessonProgresses",
                columns: new[] { "TenantId", "LmsLessonId", "StudentId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LmsLessons_LmsCourseId",
                schema: "lms",
                table: "LmsLessons",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsLessons_LmsLearningModuleId",
                schema: "lms",
                table: "LmsLessons",
                column: "LmsLearningModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsLessons_TenantId_LmsLearningModuleId_SequenceOrder",
                schema: "lms",
                table: "LmsLessons",
                columns: new[] { "TenantId", "LmsLearningModuleId", "SequenceOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuestionBankItems_TenantId_LmsCourseId_SubjectId",
                schema: "lms",
                table: "LmsQuestionBankItems",
                columns: new[] { "TenantId", "LmsCourseId", "SubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuizAttempts_LmsQuizId",
                schema: "lms",
                table: "LmsQuizAttempts",
                column: "LmsQuizId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuizAttempts_TenantId_LmsQuizId_StudentId_AttemptNumber",
                schema: "lms",
                table: "LmsQuizAttempts",
                columns: new[] { "TenantId", "LmsQuizId", "StudentId", "AttemptNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuizQuestions_LmsQuestionBankItemId",
                schema: "lms",
                table: "LmsQuizQuestions",
                column: "LmsQuestionBankItemId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuizQuestions_LmsQuizId",
                schema: "lms",
                table: "LmsQuizQuestions",
                column: "LmsQuizId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuizQuestions_TenantId_LmsQuizId_LmsQuestionBankItemId",
                schema: "lms",
                table: "LmsQuizQuestions",
                columns: new[] { "TenantId", "LmsQuizId", "LmsQuestionBankItemId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuizzes_LmsCourseId",
                schema: "lms",
                table: "LmsQuizzes",
                column: "LmsCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LmsQuizzes_TenantId_LmsCourseId",
                schema: "lms",
                table: "LmsQuizzes",
                columns: new[] { "TenantId", "LmsCourseId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LmsAssignmentSubmissions",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsCompletionCertificates",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsCourseAnnouncements",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsCourseEnrollments",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsDiscussionReplies",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsFacultyFeedbacks",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsLessonProgresses",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsQuizAttempts",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsQuizQuestions",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsAssignments",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsDiscussionThreads",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsLessons",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsQuestionBankItems",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsQuizzes",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsLearningModules",
                schema: "lms");

            migrationBuilder.DropTable(
                name: "LmsCourses",
                schema: "lms");
        }
    }
}
