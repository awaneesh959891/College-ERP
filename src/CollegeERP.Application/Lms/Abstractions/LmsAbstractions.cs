using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Lms.Dtos;

namespace CollegeERP.Application.Lms.Abstractions;

public interface ILmsCourseService
{
    Task<PagedResponse<LmsCourseListItemDto>> GetCoursesAsync(LmsCourseFilterRequest request, bool enforceLearnerVisibility, CancellationToken cancellationToken = default);
    Task<LmsCourseDetailDto> GetCourseDetailAsync(Guid courseId, Guid? collegeId, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsCourseDetailDto> UpsertCourseAsync(UpsertLmsCourseRequest request, CancellationToken cancellationToken = default);
    Task<LmsCourseListItemDto> PublishCourseAsync(Guid courseId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsCourseEnrollmentDto>> GetEnrollmentsAsync(Guid courseId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<LmsCourseEnrollmentDto> EnrollStudentAsync(Guid courseId, EnrollLmsStudentRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<int> EnrollCourseCohortAsync(Guid courseId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<LmsCourseEnrollmentDto> SetEnrollmentAccessAsync(Guid courseId, Guid enrollmentId, SetEnrollmentAccessRequest request, CancellationToken cancellationToken = default);

    Task<LmsLearningModuleDto> UpsertModuleAsync(Guid courseId, UpsertLmsModuleRequest request, CancellationToken cancellationToken = default);
    Task<LmsLessonDto> UpsertLessonAsync(Guid moduleId, UpsertLmsLessonRequest request, CancellationToken cancellationToken = default);
    Task<LmsLessonDto> UploadLessonAttachmentAsync(Guid lessonId, Guid? collegeId, string fileName, string contentType, Stream content, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadLessonAttachmentAsync(Guid lessonId, Guid? collegeId, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsLessonProgressResultDto> RecordLessonProgressAsync(Guid lessonId, RecordLessonProgressRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsCourseAnnouncementDto>> GetAnnouncementsAsync(Guid courseId, Guid? collegeId, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsCourseAnnouncementDto> CreateAnnouncementAsync(Guid courseId, CreateLmsAnnouncementRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsDiscussionThreadDto>> GetDiscussionsAsync(Guid courseId, Guid? collegeId, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsDiscussionThreadDto> CreateDiscussionThreadAsync(Guid courseId, CreateDiscussionThreadRequest request, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsDiscussionReplyDto> AddDiscussionReplyAsync(Guid threadId, CreateDiscussionReplyRequest request, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsDiscussionReplyDto> EndorseDiscussionReplyAsync(Guid replyId, Guid? collegeId, bool endorsed, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsFacultyFeedbackDto>> GetFacultyFeedbackAsync(Guid courseId, Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LmsFacultyFeedbackDto> CreateFacultyFeedbackAsync(Guid courseId, CreateLmsFacultyFeedbackRequest request, CancellationToken cancellationToken = default);
}

public interface ILmsAssessmentService
{
    Task<IReadOnlyList<LmsAssignmentDto>> GetAssignmentsAsync(Guid courseId, Guid? collegeId, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsAssignmentDto> UpsertAssignmentAsync(Guid courseId, UpsertLmsAssignmentRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsAssignmentSubmissionDto>> GetAssignmentSubmissionsAsync(Guid assignmentId, Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LmsAssignmentSubmissionDto> SubmitAssignmentAsync(Guid assignmentId, SubmitLmsAssignmentRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LmsAssignmentSubmissionDto> SubmitAssignmentWithFileAsync(Guid assignmentId, Guid? collegeId, string submissionText, string fileName, string contentType, Stream content, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadSubmissionAttachmentAsync(Guid submissionId, Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LmsAssignmentSubmissionDto> GradeSubmissionAsync(Guid submissionId, GradeLmsSubmissionRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsQuestionBankItemDto>> GetQuestionBankAsync(Guid? collegeId, Guid? courseId, Guid? subjectId, CancellationToken cancellationToken = default);
    Task<LmsQuestionBankItemDto> CreateQuestionBankItemAsync(CreateLmsQuestionBankItemRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsQuizDto>> GetQuizzesAsync(Guid courseId, Guid? collegeId, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsQuizDto> UpsertQuizAsync(Guid courseId, UpsertLmsQuizRequest request, CancellationToken cancellationToken = default);

    Task<StartQuizAttemptResponseDto> StartQuizAttemptAsync(Guid quizId, Guid? collegeId, bool enforceLearnerAccess, CancellationToken cancellationToken = default);
    Task<LmsQuizAttemptDto> SubmitQuizAttemptAsync(Guid attemptId, SubmitQuizAttemptRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LmsQuizAttemptDto>> GetQuizAttemptsAsync(Guid quizId, Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LmsCompletionCertificateDto>> GetCertificatesAsync(Guid? collegeId, Guid? courseId, Guid? studentId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LmsCompletionCertificateDto> IssueCompletionCertificateAsync(Guid courseId, EnrollLmsStudentRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LmsCompletionCertificateDto> VerifyCertificateAsync(string certificateNumber, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<LmsAnalyticsDto> GetAnalyticsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportAnalyticsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}
