using CollegeERP.Domain.Lms;

namespace CollegeERP.Application.Lms.Dtos;

public sealed record LmsCourseFilterRequest(
    Guid? CollegeId,
    Guid? SubjectId,
    Guid? CourseId,
    LmsCourseStatus? Status,
    string? Search,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record LmsCourseListItemDto(
    Guid Id,
    string Code,
    string Title,
    string? Subtitle,
    Guid? AcademicYearId,
    string? AcademicYearName,
    Guid? SemesterId,
    string? SemesterName,
    Guid? CourseId,
    string? CourseName,
    Guid? SubjectId,
    string? SubjectName,
    Guid? InstructorFacultyId,
    string InstructorName,
    LmsCourseStatus Status,
    ContentAccessPolicy AccessPolicy,
    bool RequireSequentialProgress,
    bool CertificateEnabled,
    string? CoverColorTheme,
    int ModulesCount,
    int LessonsCount,
    int EnrolledCount,
    bool IsEnrolledByCurrentStudent,
    decimal? CurrentStudentCompletionPercent,
    DateTimeOffset? PublishedAtUtc);

public sealed record LmsLessonDto(
    Guid Id,
    Guid LmsLearningModuleId,
    string Title,
    LessonContentType ContentType,
    string? Summary,
    string? VideoUrl,
    string? LectureNotesMarkdown,
    string? ExternalResourceUrl,
    string? AttachmentFileName,
    string? AttachmentContentType,
    long? AttachmentSizeBytes,
    int DurationMinutes,
    int SequenceOrder,
    bool IsPublished,
    bool IsPreviewAllowed,
    bool IsCompletedByCurrentStudent,
    decimal ProgressPercentByCurrentStudent,
    bool IsLockedForCurrentStudent);

public sealed record LmsLearningModuleDto(
    Guid Id,
    Guid LmsCourseId,
    string Title,
    string? Description,
    int SequenceOrder,
    bool IsPublished,
    DateTimeOffset? UnlockAtUtc,
    bool IsLockedForCurrentStudent,
    int CompletedLessonsCount,
    int TotalLessonsCount,
    IReadOnlyList<LmsLessonDto> Lessons);

public sealed record LmsCourseEnrollmentDto(
    Guid Id,
    Guid LmsCourseId,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    bool AccessRevoked,
    decimal CompletionPercent,
    int CompletedLessonsCount,
    decimal AverageAssignmentPercent,
    decimal AverageQuizPercent,
    DateTimeOffset EnrolledAtUtc,
    DateTimeOffset? LastAccessedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public sealed record LmsCourseDetailDto(
    LmsCourseListItemDto Course,
    string Description,
    decimal MinimumCompletionPercentForCertificate,
    decimal MinimumPassScorePercent,
    IReadOnlyList<LmsLearningModuleDto> Modules,
    LmsCourseEnrollmentDto? CurrentEnrollment);

public sealed record UpsertLmsCourseRequest(
    Guid? CollegeId,
    Guid? Id,
    string Code,
    string Title,
    string? Subtitle,
    string Description,
    Guid? AcademicYearId,
    Guid? SemesterId,
    Guid? CourseId,
    Guid? SubjectId,
    Guid? InstructorFacultyId,
    string? InstructorName,
    ContentAccessPolicy AccessPolicy,
    bool RequireSequentialProgress,
    decimal MinimumCompletionPercentForCertificate,
    decimal MinimumPassScorePercent,
    bool CertificateEnabled,
    string? CoverColorTheme);

public sealed record UpsertLmsModuleRequest(
    Guid? CollegeId,
    Guid? Id,
    string Title,
    string? Description,
    int SequenceOrder,
    bool IsPublished,
    DateTimeOffset? UnlockAtUtc);

public sealed record UpsertLmsLessonRequest(
    Guid? CollegeId,
    Guid? Id,
    string Title,
    LessonContentType ContentType,
    string? Summary,
    string? VideoUrl,
    string? LectureNotesMarkdown,
    string? ExternalResourceUrl,
    int DurationMinutes,
    int SequenceOrder,
    bool IsPublished,
    bool IsPreviewAllowed);

public sealed record RecordLessonProgressRequest(
    Guid? CollegeId,
    Guid? StudentId,
    int WatchedSeconds,
    decimal ProgressPercent,
    bool MarkCompleted);

public sealed record LmsLessonProgressResultDto(
    Guid LessonId,
    Guid StudentId,
    bool IsCompleted,
    decimal LessonProgressPercent,
    decimal CourseCompletionPercent,
    int CompletedLessonsCount,
    int TotalPublishedLessons);

public sealed record EnrollLmsStudentRequest(
    Guid? CollegeId,
    Guid? StudentId);

public sealed record SetEnrollmentAccessRequest(
    Guid? CollegeId,
    bool Revoked);
