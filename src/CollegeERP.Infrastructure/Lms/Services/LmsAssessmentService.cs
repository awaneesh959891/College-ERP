using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Lms.Abstractions;
using CollegeERP.Application.Lms.Dtos;
using CollegeERP.Domain.Lms;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Lms.Services;

internal sealed class LmsAssessmentService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    ITenantFileStorageService fileStorage) : ILmsAssessmentService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<LmsAssignmentDto>> GetAssignmentsAsync(
        Guid courseId,
        Guid? collegeId,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var course = await dbContext.LmsCourses.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourse), courseId);

        var studentId = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
        if (enforceLearnerAccess)
        {
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, studentId, cancellationToken);
        }

        var query = dbContext.LmsAssignments.AsNoTracking().Where(a => a.TenantId == tenantId && a.LmsCourseId == courseId);
        if (enforceLearnerAccess) query = query.Where(a => a.Status != LmsAssignmentStatus.Draft);

        var assignments = await query.OrderBy(a => a.DueAtUtc).ToListAsync(cancellationToken);
        var aIds = assignments.Select(a => a.Id).ToArray();
        var submissions = aIds.Length == 0
            ? []
            : await dbContext.LmsAssignmentSubmissions.AsNoTracking().Where(s => s.TenantId == tenantId && aIds.Contains(s.LmsAssignmentId)).ToListAsync(cancellationToken);

        return assignments.Select(a =>
        {
            var aSubs = submissions.Where(s => s.LmsAssignmentId == a.Id).ToList();
            var mine = studentId.HasValue ? aSubs.FirstOrDefault(s => s.StudentId == studentId.Value) : null;
            return new LmsAssignmentDto(
                a.Id, a.LmsCourseId, a.LmsLearningModuleId, a.Title, a.Instructions,
                a.DueAtUtc, a.MaxScore, a.AllowLateSubmission, a.LatePenaltyPercent, a.Status,
                aSubs.Count, aSubs.Count(s => s.Status == LmsSubmissionStatus.Graded),
                mine?.Status, mine?.FinalScore);
        }).ToList();
    }

    public async Task<LmsAssignmentDto> UpsertAssignmentAsync(
        Guid courseId,
        UpsertLmsAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.LmsCourses.AnyAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken))
        {
            throw new NotFoundException(nameof(LmsCourse), courseId);
        }

        LmsAssignment entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.LmsAssignments.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.LmsCourseId == courseId && a.Id == request.Id.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(LmsAssignment), request.Id.Value);
            entity.Update(request.Title, request.Instructions, request.DueAtUtc, request.MaxScore, request.AllowLateSubmission, request.LatePenaltyPercent, request.Status);
        }
        else
        {
            entity = LmsAssignment.Create(tenantId, courseId, request.LmsLearningModuleId, request.Title, request.Instructions, request.DueAtUtc, request.MaxScore, request.AllowLateSubmission, request.LatePenaltyPercent, request.Status);
            dbContext.LmsAssignments.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new LmsAssignmentDto(entity.Id, entity.LmsCourseId, entity.LmsLearningModuleId, entity.Title, entity.Instructions, entity.DueAtUtc, entity.MaxScore, entity.AllowLateSubmission, entity.LatePenaltyPercent, entity.Status, 0, 0, null, null);
    }

    public async Task<IReadOnlyList<LmsAssignmentSubmissionDto>> GetAssignmentSubmissionsAsync(
        Guid assignmentId,
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var assignment = await dbContext.LmsAssignments.AsNoTracking().FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == assignmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsAssignment), assignmentId);

        var query = dbContext.LmsAssignmentSubmissions.AsNoTracking().Where(s => s.TenantId == tenantId && s.LmsAssignmentId == assignmentId);
        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(s => s.StudentId == sid.Value);
        }

        var rows = await query.OrderByDescending(s => s.SubmittedAtUtc).ToListAsync(cancellationToken);
        return await MapSubmissionsAsync(tenantId, assignment, rows, cancellationToken);
    }

    public async Task<LmsAssignmentSubmissionDto> SubmitAssignmentAsync(
        Guid assignmentId,
        SubmitLmsAssignmentRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var assignment = await dbContext.LmsAssignments.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == assignmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsAssignment), assignmentId);
        var course = await dbContext.LmsCourses.FirstAsync(c => c.TenantId == tenantId && c.Id == assignment.LmsCourseId, cancellationToken);

        var studentId = enforceSelfStudentScope
            ? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
              ?? throw new ForbiddenAccessException("Student profile not found for signed-in user.")
            : request.StudentId
              ?? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
              ?? throw AttendanceHelper.RuleViolation("StudentId is required.");

        if (enforceSelfStudentScope)
        {
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, studentId, cancellationToken);
        }

        if (assignment.Status == LmsAssignmentStatus.Closed)
        {
            throw AttendanceHelper.RuleViolation("This assignment is closed and no longer accepts submissions.");
        }

        var now = dateTimeProvider.UtcNow;
        if (now > assignment.DueAtUtc && !assignment.AllowLateSubmission)
        {
            throw AttendanceHelper.RuleViolation("Assignment deadline has passed and late submissions are disabled.");
        }

        var sub = await dbContext.LmsAssignmentSubmissions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.LmsAssignmentId == assignmentId && s.StudentId == studentId, cancellationToken);

        if (sub is null)
        {
            sub = LmsAssignmentSubmission.Create(tenantId, assignmentId, course.Id, studentId, request.SubmissionText, assignment.DueAtUtc, now);
            dbContext.LmsAssignmentSubmissions.Add(sub);
        }
        else
        {
            sub.Resubmit(request.SubmissionText, assignment.DueAtUtc, now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapSubmissionsAsync(tenantId, assignment, [sub], cancellationToken))[0];
    }

    public async Task<LmsAssignmentSubmissionDto> SubmitAssignmentWithFileAsync(
        Guid assignmentId,
        Guid? collegeId,
        string submissionText,
        string fileName,
        string contentType,
        Stream content,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var assignment = await dbContext.LmsAssignments.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == assignmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsAssignment), assignmentId);

        var dto = await SubmitAssignmentAsync(
            assignmentId,
            new SubmitLmsAssignmentRequest(collegeId, null, string.IsNullOrWhiteSpace(submissionText) ? $"File uploaded: {fileName}" : submissionText),
            enforceSelfStudentScope,
            cancellationToken);

        var sub = await dbContext.LmsAssignmentSubmissions.FirstAsync(s => s.TenantId == tenantId && s.Id == dto.Id, cancellationToken);
        var stored = await fileStorage.SaveAsync(tenantId, "lms-submissions", fileName, contentType, content, cancellationToken);
        sub.SetAttachment(fileName, contentType, stored.StorageKey, stored.SizeBytes);

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapSubmissionsAsync(tenantId, assignment, [sub], cancellationToken))[0];
    }

    public async Task<TenantFileStreamResult> DownloadSubmissionAttachmentAsync(
        Guid submissionId,
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sub = await dbContext.LmsAssignmentSubmissions.AsNoTracking().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == submissionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsAssignmentSubmission), submissionId);

        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue || sub.StudentId != sid.Value)
            {
                throw new ForbiddenAccessException("You can only download your own assignment submission attachment.");
            }
        }

        if (string.IsNullOrWhiteSpace(sub.AttachmentStorageKey) || string.IsNullOrWhiteSpace(sub.AttachmentFileName))
        {
            throw new NotFoundException("SubmissionAttachment", submissionId);
        }

        return await fileStorage.OpenReadAsync(tenantId, sub.AttachmentStorageKey, cancellationToken);
    }

    public async Task<LmsAssignmentSubmissionDto> GradeSubmissionAsync(
        Guid submissionId,
        GradeLmsSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sub = await dbContext.LmsAssignmentSubmissions.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == submissionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsAssignmentSubmission), submissionId);
        var assignment = await dbContext.LmsAssignments.FirstAsync(a => a.TenantId == tenantId && a.Id == sub.LmsAssignmentId, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "faculty@collegeerp.local";
        sub.Grade(request.RawScore, assignment.MaxScore, assignment.LatePenaltyPercent, request.FeedbackNotes, request.ReturnForRevision, actor, now);

        await dbContext.SaveChangesAsync(cancellationToken);
        await LmsAccessHelper.RecalculateEnrollmentMetricsAsync(dbContext, tenantId, sub.LmsCourseId, sub.StudentId, now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("lms.assignment.graded", nameof(LmsAssignmentSubmission), sub.Id.ToString(), new { sub.FinalScore, assignment.Title }, tenantId, cancellationToken: cancellationToken);
        return (await MapSubmissionsAsync(tenantId, assignment, [sub], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<LmsQuestionBankItemDto>> GetQuestionBankAsync(
        Guid? collegeId,
        Guid? courseId,
        Guid? subjectId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.LmsQuestionBankItems.AsNoTracking().Where(q => q.TenantId == tenantId && q.IsActive);
        if (courseId.HasValue) query = query.Where(q => q.LmsCourseId == courseId.Value);
        if (subjectId.HasValue) query = query.Where(q => q.SubjectId == subjectId.Value);

        var items = await query.OrderByDescending(q => q.CreatedAtUtc).ToListAsync(cancellationToken);
        return items.Select(MapQuestionBankDto).ToList();
    }

    public async Task<LmsQuestionBankItemDto> CreateQuestionBankItemAsync(
        CreateLmsQuestionBankItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = LmsQuestionBankItem.Create(
            tenantId,
            request.SubjectId,
            request.LmsCourseId,
            request.Topic,
            request.QuestionText,
            request.QuestionKind,
            JsonSerializer.Serialize(request.Options ?? [], JsonOptions),
            JsonSerializer.Serialize(request.CorrectAnswerKeys, JsonOptions),
            request.Explanation,
            request.DefaultMarks,
            request.Difficulty);

        dbContext.LmsQuestionBankItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapQuestionBankDto(entity);
    }

    public async Task<IReadOnlyList<LmsQuizDto>> GetQuizzesAsync(
        Guid courseId,
        Guid? collegeId,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var course = await dbContext.LmsCourses.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourse), courseId);

        var studentId = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
        if (enforceLearnerAccess)
        {
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, studentId, cancellationToken);
        }

        var query = dbContext.LmsQuizzes.AsNoTracking().Where(q => q.TenantId == tenantId && q.LmsCourseId == courseId);
        if (enforceLearnerAccess) query = query.Where(q => q.IsPublished);

        var quizzes = await query.OrderBy(q => q.CreatedAtUtc).ToListAsync(cancellationToken);
        var qIds = quizzes.Select(q => q.Id).ToArray();
        var links = qIds.Length == 0 ? [] : await dbContext.LmsQuizQuestions.AsNoTracking().Where(l => l.TenantId == tenantId && qIds.Contains(l.LmsQuizId)).ToListAsync(cancellationToken);
        var attempts = studentId.HasValue && qIds.Length > 0
            ? await dbContext.LmsQuizAttempts.AsNoTracking().Where(a => a.TenantId == tenantId && qIds.Contains(a.LmsQuizId) && a.StudentId == studentId.Value).ToListAsync(cancellationToken)
            : [];

        return quizzes.Select(q =>
        {
            var qLinks = links.Where(l => l.LmsQuizId == q.Id).ToList();
            var myAttempts = attempts.Where(a => a.LmsQuizId == q.Id).ToList();
            var graded = myAttempts.Where(a => a.Status == QuizAttemptStatus.Graded).ToList();
            return new LmsQuizDto(
                q.Id, q.LmsCourseId, q.LmsLearningModuleId, q.Title, q.AssessmentKind, q.Instructions,
                q.DurationMinutes, q.PassingPercent, q.MaxAttempts, q.ShuffleQuestions,
                q.ShowExplanationsAfterSubmit, q.IsPublished, q.AvailableFromUtc, q.AvailableUntilUtc,
                qLinks.Count, qLinks.Sum(x => x.MarksOverride), myAttempts.Count,
                graded.Count > 0 ? graded.Max(a => a.Percentage) : null);
        }).ToList();
    }

    public async Task<LmsQuizDto> UpsertQuizAsync(
        Guid courseId,
        UpsertLmsQuizRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.LmsCourses.AnyAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken))
        {
            throw new NotFoundException(nameof(LmsCourse), courseId);
        }

        var qbIds = request.Questions.Select(q => q.QuestionBankItemId).Distinct().ToArray();
        var validQbCount = await dbContext.LmsQuestionBankItems.CountAsync(q => q.TenantId == tenantId && qbIds.Contains(q.Id), cancellationToken);
        if (validQbCount != qbIds.Length)
        {
            throw AttendanceHelper.RuleViolation("One or more referenced question bank items were not found in this tenant.");
        }

        var quiz = LmsQuiz.Create(
            tenantId, courseId, request.LmsLearningModuleId, request.Title, request.AssessmentKind,
            request.Instructions, request.DurationMinutes, request.PassingPercent, request.MaxAttempts,
            request.ShuffleQuestions, request.ShowExplanationsAfterSubmit, request.IsPublished,
            request.AvailableFromUtc, request.AvailableUntilUtc);
        dbContext.LmsQuizzes.Add(quiz);

        foreach (var qInput in request.Questions)
        {
            dbContext.LmsQuizQuestions.Add(LmsQuizQuestion.Create(tenantId, quiz.Id, qInput.QuestionBankItemId, qInput.MarksOverride, qInput.DisplayOrder));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new LmsQuizDto(
            quiz.Id, quiz.LmsCourseId, quiz.LmsLearningModuleId, quiz.Title, quiz.AssessmentKind,
            quiz.Instructions, quiz.DurationMinutes, quiz.PassingPercent, quiz.MaxAttempts,
            quiz.ShuffleQuestions, quiz.ShowExplanationsAfterSubmit, quiz.IsPublished,
            quiz.AvailableFromUtc, quiz.AvailableUntilUtc,
            request.Questions.Count, request.Questions.Sum(q => q.MarksOverride), 0, null);
    }

    public async Task<StartQuizAttemptResponseDto> StartQuizAttemptAsync(
        Guid quizId,
        Guid? collegeId,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var quiz = await dbContext.LmsQuizzes.AsNoTracking().FirstOrDefaultAsync(q => q.TenantId == tenantId && q.Id == quizId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsQuiz), quizId);
        var course = await dbContext.LmsCourses.AsNoTracking().FirstAsync(c => c.TenantId == tenantId && c.Id == quiz.LmsCourseId, cancellationToken);

        var studentId = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
        if (!studentId.HasValue)
        {
            if (enforceLearnerAccess) throw new ForbiddenAccessException("Student profile required to attempt LMS quizzes.");
            var firstEnrolled = await dbContext.LmsCourseEnrollments.AsNoTracking().Where(e => e.TenantId == tenantId && e.LmsCourseId == course.Id && !e.AccessRevoked).Select(e => (Guid?)e.StudentId).FirstOrDefaultAsync(cancellationToken);
            studentId = firstEnrolled ?? throw AttendanceHelper.RuleViolation("No enrolled student available for previewing quiz attempt.");
        }

        if (enforceLearnerAccess)
        {
            if (!quiz.IsPublished) throw new ForbiddenAccessException("This quiz is not published.");
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, studentId, cancellationToken);
        }

        var now = dateTimeProvider.UtcNow;
        if (quiz.AvailableFromUtc.HasValue && now < quiz.AvailableFromUtc.Value)
        {
            throw AttendanceHelper.RuleViolation("This quiz has not opened yet.");
        }
        if (quiz.AvailableUntilUtc.HasValue && now > quiz.AvailableUntilUtc.Value)
        {
            throw AttendanceHelper.RuleViolation("The assessment window has closed.");
        }

        var existingAttempts = await dbContext.LmsQuizAttempts
            .Where(a => a.TenantId == tenantId && a.LmsQuizId == quizId && a.StudentId == studentId.Value)
            .OrderByDescending(a => a.AttemptNumber)
            .ToListAsync(cancellationToken);

        var qLinks = await dbContext.LmsQuizQuestions.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LmsQuizId == quizId)
            .OrderBy(l => l.DisplayOrder)
            .ToListAsync(cancellationToken);
        var qbIds = qLinks.Select(l => l.LmsQuestionBankItemId).ToArray();
        var qbMap = await dbContext.LmsQuestionBankItems.AsNoTracking()
            .Where(q => q.TenantId == tenantId && qbIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, q => q, cancellationToken);

        var activeQuestions = qLinks
            .Select(l =>
            {
                var qb = qbMap[l.LmsQuestionBankItemId];
                var options = JsonSerializer.Deserialize<List<QuizOptionDto>>(qb.OptionsJson, JsonOptions) ?? [];
                // Never include CorrectAnswerKeys or Explanation in active attempt payload!
                return new ActiveQuizQuestionDto(qb.Id, qb.QuestionText, qb.QuestionKind, options, l.MarksOverride, l.DisplayOrder);
            })
            .ToList();

        var inProgress = existingAttempts.FirstOrDefault(a => a.Status == QuizAttemptStatus.InProgress);
        if (inProgress is not null)
        {
            return new StartQuizAttemptResponseDto(
                inProgress.Id, quiz.Id, quiz.Title, inProgress.AttemptNumber, quiz.DurationMinutes, inProgress.MaxScore, inProgress.StartedAtUtc, activeQuestions);
        }

        if (existingAttempts.Count >= quiz.MaxAttempts)
        {
            throw AttendanceHelper.RuleViolation($"Maximum allowed attempts ({quiz.MaxAttempts}) reached for this quiz.");
        }

        var maxScore = Math.Max(1m, qLinks.Sum(l => l.MarksOverride));
        var attempt = LmsQuizAttempt.Start(tenantId, quizId, course.Id, studentId.Value, existingAttempts.Count + 1, maxScore, now);
        dbContext.LmsQuizAttempts.Add(attempt);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StartQuizAttemptResponseDto(
            attempt.Id, quiz.Id, quiz.Title, attempt.AttemptNumber, quiz.DurationMinutes, attempt.MaxScore, attempt.StartedAtUtc, activeQuestions);
    }

    public async Task<LmsQuizAttemptDto> SubmitQuizAttemptAsync(
        Guid attemptId,
        SubmitQuizAttemptRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var attempt = await dbContext.LmsQuizAttempts.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == attemptId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsQuizAttempt), attemptId);

        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue || attempt.StudentId != sid.Value)
            {
                throw new ForbiddenAccessException("You can only submit your own quiz attempt.");
            }
        }

        var quiz = await dbContext.LmsQuizzes.AsNoTracking().FirstAsync(q => q.TenantId == tenantId && q.Id == attempt.LmsQuizId, cancellationToken);
        var qLinks = await dbContext.LmsQuizQuestions.AsNoTracking().Where(l => l.TenantId == tenantId && l.LmsQuizId == quiz.Id).OrderBy(l => l.DisplayOrder).ToListAsync(cancellationToken);
        var qbIds = qLinks.Select(l => l.LmsQuestionBankItemId).ToArray();
        var qbMap = await dbContext.LmsQuestionBankItems.AsNoTracking().Where(q => q.TenantId == tenantId && qbIds.Contains(q.Id)).ToDictionaryAsync(q => q.Id, q => q, cancellationToken);

        var answerMap = request.Answers.ToDictionary(a => a.QuestionBankItemId, a => a);
        decimal score = 0m;
        decimal maxScore = 0m;
        var breakdown = new List<GradedQuizQuestionFeedbackDto>();

        foreach (var link in qLinks)
        {
            var qb = qbMap[link.LmsQuestionBankItemId];
            maxScore += link.MarksOverride;
            var expectedKeys = (JsonSerializer.Deserialize<List<string>>(qb.CorrectAnswerKeysJson, JsonOptions) ?? [])
                .Select(k => k.Trim())
                .Where(k => !string.IsNullOrEmpty(k))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            answerMap.TryGetValue(qb.Id, out var given);
            bool isCorrect;
            if (qb.QuestionKind == LmsQuestionKind.ShortAnswer)
            {
                var text = given?.ShortAnswerText?.Trim() ?? string.Empty;
                isCorrect = expectedKeys.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                var givenKeys = (given?.SelectedKeys ?? [])
                    .Select(k => k.Trim())
                    .Where(k => !string.IsNullOrEmpty(k))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                isCorrect = expectedKeys.Count > 0 && givenKeys.SetEquals(expectedKeys);
            }

            var earned = isCorrect ? link.MarksOverride : 0m;
            score += earned;
            breakdown.Add(new GradedQuizQuestionFeedbackDto(
                qb.Id,
                qb.QuestionText,
                earned,
                link.MarksOverride,
                isCorrect,
                quiz.ShowExplanationsAfterSubmit ? expectedKeys.ToList() : [],
                quiz.ShowExplanationsAfterSubmit ? qb.Explanation : null));
        }

        var now = dateTimeProvider.UtcNow;
        attempt.SubmitAndGrade(JsonSerializer.Serialize(request.Answers, JsonOptions), score, maxScore, quiz.PassingPercent, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        await LmsAccessHelper.RecalculateEnrollmentMetricsAsync(dbContext, tenantId, attempt.LmsCourseId, attempt.StudentId, now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("lms.quiz.submitted", nameof(LmsQuizAttempt), attempt.Id.ToString(), new { quiz.Title, attempt.Percentage, attempt.Passed }, tenantId, cancellationToken: cancellationToken);

        var student = await dbContext.Students.AsNoTracking().FirstAsync(s => s.TenantId == tenantId && s.Id == attempt.StudentId, cancellationToken);
        return new LmsQuizAttemptDto(
            attempt.Id, attempt.LmsQuizId, quiz.Title, attempt.StudentId, student.StudentIdNumber, student.FullName,
            attempt.AttemptNumber, attempt.Status, attempt.StartedAtUtc, attempt.SubmittedAtUtc,
            attempt.ScoreObtained, attempt.MaxScore, attempt.Percentage, attempt.Passed, attempt.FacultyFeedback, breakdown);
    }

    public async Task<IReadOnlyList<LmsQuizAttemptDto>> GetQuizAttemptsAsync(
        Guid quizId,
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var quiz = await dbContext.LmsQuizzes.AsNoTracking().FirstOrDefaultAsync(q => q.TenantId == tenantId && q.Id == quizId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsQuiz), quizId);

        var query = dbContext.LmsQuizAttempts.AsNoTracking().Where(a => a.TenantId == tenantId && a.LmsQuizId == quizId);
        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(a => a.StudentId == sid.Value);
        }

        var attempts = await query.OrderByDescending(a => a.AttemptNumber).ToListAsync(cancellationToken);
        if (attempts.Count == 0) return [];
        var stuIds = attempts.Select(a => a.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return attempts.Select(a =>
        {
            students.TryGetValue(a.StudentId, out var st);
            return new LmsQuizAttemptDto(
                a.Id, a.LmsQuizId, quiz.Title, a.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                a.AttemptNumber, a.Status, a.StartedAtUtc, a.SubmittedAtUtc, a.ScoreObtained, a.MaxScore,
                a.Percentage, a.Passed, a.FacultyFeedback, []);
        }).ToList();
    }

    public async Task<IReadOnlyList<LmsCompletionCertificateDto>> GetCertificatesAsync(
        Guid? collegeId,
        Guid? courseId,
        Guid? studentId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.LmsCompletionCertificates.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (courseId.HasValue) query = query.Where(c => c.LmsCourseId == courseId.Value);

        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(c => c.StudentId == sid.Value);
        }
        else if (studentId.HasValue)
        {
            query = query.Where(c => c.StudentId == studentId.Value);
        }

        var rows = await query.OrderByDescending(c => c.IssuedAtUtc).ToListAsync(cancellationToken);
        return await MapCertificatesAsync(tenantId, rows, cancellationToken);
    }

    public async Task<LmsCompletionCertificateDto> IssueCompletionCertificateAsync(
        Guid courseId,
        EnrollLmsStudentRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var course = await dbContext.LmsCourses.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourse), courseId);

        if (!course.CertificateEnabled)
        {
            throw AttendanceHelper.RuleViolation("Completion certificates are not enabled for this LMS course.");
        }

        var studentId = enforceSelfStudentScope
            ? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
              ?? throw new ForbiddenAccessException("Student profile required to claim a certificate.")
            : request.StudentId ?? throw AttendanceHelper.RuleViolation("StudentId is required when issuing a certificate.");

        var now = dateTimeProvider.UtcNow;
        await LmsAccessHelper.RecalculateEnrollmentMetricsAsync(dbContext, tenantId, courseId, studentId, now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var enrollment = await dbContext.LmsCourseEnrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.LmsCourseId == courseId && e.StudentId == studentId && !e.AccessRevoked, cancellationToken)
            ?? throw new ForbiddenAccessException("Student must have an active course enrollment to earn a certificate.");

        if (enrollment.CompletionPercent < course.MinimumCompletionPercentForCertificate)
        {
            throw AttendanceHelper.RuleViolation($"Course completion ({enrollment.CompletionPercent:0.0}%) has not reached the required threshold ({course.MinimumCompletionPercentForCertificate:0.0}%).");
        }

        var existing = await dbContext.LmsCompletionCertificates.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.LmsCourseId == courseId && c.StudentId == studentId, cancellationToken);
        if (existing is not null)
        {
            return (await MapCertificatesAsync(tenantId, [existing], cancellationToken))[0];
        }

        var scoreComponents = new List<decimal>();
        if (enrollment.AverageAssignmentPercent > 0m) scoreComponents.Add(enrollment.AverageAssignmentPercent);
        if (enrollment.AverageQuizPercent > 0m) scoreComponents.Add(enrollment.AverageQuizPercent);
        var finalScore = scoreComponents.Count > 0 ? Math.Round(scoreComponents.Average(), 2, MidpointRounding.AwayFromZero) : enrollment.CompletionPercent;

        var seq = await dbContext.LmsCompletionCertificates.IgnoreQueryFilters().CountAsync(c => c.TenantId == tenantId, cancellationToken) + 1;
        var certNo = $"LMS-CERT-{now:yyyyMM}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var hash = AttendanceHelper.ComputeSha256($"{tenantId}|{course.Code}|{studentId}|{certNo}|{enrollment.CompletionPercent:0.0}|{finalScore:0.00}|{now:O}");
        var actor = currentUserService.Email ?? course.InstructorName;

        var cert = LmsCompletionCertificate.Create(tenantId, courseId, studentId, certNo, enrollment.CompletionPercent, finalScore, actor, hash, now);
        dbContext.LmsCompletionCertificates.Add(cert);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("lms.certificate.issued", nameof(LmsCompletionCertificate), cert.Id.ToString(), new { certNo, course.Code, studentId }, tenantId, cancellationToken: cancellationToken);
        return (await MapCertificatesAsync(tenantId, [cert], cancellationToken))[0];
    }

    public async Task<LmsCompletionCertificateDto> VerifyCertificateAsync(
        string certificateNumber,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var normalized = certificateNumber.Trim().ToUpperInvariant();
        var cert = await dbContext.LmsCompletionCertificates.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.CertificateNumber == normalized, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCompletionCertificate), normalized);

        return (await MapCertificatesAsync(tenantId, [cert], cancellationToken))[0];
    }

    public async Task<LmsAnalyticsDto> GetAnalyticsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var courses = await dbContext.LmsCourses.AsNoTracking().Where(c => c.TenantId == tenantId).ToListAsync(cancellationToken);
        var enrollments = await dbContext.LmsCourseEnrollments.AsNoTracking().Where(e => e.TenantId == tenantId && !e.AccessRevoked).ToListAsync(cancellationToken);
        var assignments = await dbContext.LmsAssignments.AsNoTracking().Where(a => a.TenantId == tenantId).ToListAsync(cancellationToken);
        var submissions = await dbContext.LmsAssignmentSubmissions.AsNoTracking().Where(s => s.TenantId == tenantId).ToListAsync(cancellationToken);
        var attempts = await dbContext.LmsQuizAttempts.AsNoTracking().Where(a => a.TenantId == tenantId && a.Status == QuizAttemptStatus.Graded).ToListAsync(cancellationToken);
        var discussionsCount = await dbContext.LmsDiscussionThreads.AsNoTracking().CountAsync(d => d.TenantId == tenantId, cancellationToken);
        var certs = await dbContext.LmsCompletionCertificates.AsNoTracking().Where(c => c.TenantId == tenantId && !c.IsRevoked).ToListAsync(cancellationToken);

        var avgCompletion = enrollments.Count > 0 ? Math.Round(enrollments.Average(e => e.CompletionPercent), 1) : 0m;
        var quizPassRate = attempts.Count > 0 ? Math.Round((decimal)attempts.Count(a => a.Passed) / attempts.Count * 100m, 1) : 100m;
        var pendingGrading = submissions.Count(s => s.Status is LmsSubmissionStatus.Submitted or LmsSubmissionStatus.LateSubmitted);

        var byCourse = courses.Select(c =>
        {
            var ce = enrollments.Where(e => e.LmsCourseId == c.Id).ToList();
            var avgComp = ce.Count > 0 ? Math.Round(ce.Average(e => e.CompletionPercent), 1) : 0m;
            var avgScore = ce.Count > 0
                ? Math.Round(ce.Average(e => Math.Max(e.AverageAssignmentPercent, e.AverageQuizPercent)), 1)
                : 0m;
            return new CourseEngagementMetricDto(
                c.Id,
                c.Code,
                c.Title,
                ce.Count,
                ce.Count(e => e.CompletionPercent >= c.MinimumCompletionPercentForCertificate),
                avgComp,
                avgScore,
                certs.Count(ct => ct.LmsCourseId == c.Id));
        }).ToList();

        var topEnrollmentRows = enrollments.OrderByDescending(e => e.CompletionPercent).Take(10).ToList();
        var stuIds = topEnrollmentRows.Select(r => r.StudentId).Distinct().ToArray();
        var students = stuIds.Length == 0
            ? new Dictionary<Guid, Student>()
            : await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var topLearners = topEnrollmentRows.Select(e =>
        {
            students.TryGetValue(e.StudentId, out var st);
            return new LmsCourseEnrollmentDto(
                e.Id, e.LmsCourseId, e.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                e.AccessRevoked, e.CompletionPercent, e.CompletedLessonsCount,
                e.AverageAssignmentPercent, e.AverageQuizPercent, e.EnrolledAtUtc, e.LastAccessedAtUtc, e.CompletedAtUtc);
        }).ToList();

        return new LmsAnalyticsDto(
            tenantId,
            college?.Name ?? "CollegeERP Institution",
            courses.Count,
            courses.Count(c => c.Status == LmsCourseStatus.Published),
            enrollments.Count,
            avgCompletion,
            assignments.Count,
            pendingGrading,
            attempts.Count,
            quizPassRate,
            discussionsCount,
            certs.Count,
            byCourse,
            topLearners);
    }

    public async Task<ExcelExportFileDto> ExportAnalyticsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var analytics = await GetAnalyticsAsync(collegeId, cancellationToken);
        var headers = new[] { "Course Code", "Course Title", "Enrolled", "Completed", "Avg Completion %", "Avg Assessment %", "Certificates" };
        var rows = analytics.ByCourse.Select(c => (IReadOnlyList<object?>)
        [
            c.CourseCode, c.CourseTitle, c.EnrolledCount, c.CompletedCount, c.AverageCompletionPercent, c.AverageAssessmentPercent, c.CertificatesIssuedCount
        ]).ToList();

        return XlsxWorkbookBuilder.Build("lms-learning-analytics.xlsx", "LmsEngagement", headers, rows);
    }

    private async Task<IReadOnlyList<LmsAssignmentSubmissionDto>> MapSubmissionsAsync(
        Guid tenantId,
        LmsAssignment assignment,
        IReadOnlyList<LmsAssignmentSubmission> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(s =>
        {
            students.TryGetValue(s.StudentId, out var st);
            return new LmsAssignmentSubmissionDto(
                s.Id, s.LmsAssignmentId, assignment.Title, s.StudentId,
                st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                s.SubmissionText, s.AttachmentFileName, s.AttachmentSizeBytes,
                s.SubmittedAtUtc, s.IsLate, s.Status, s.RawScore, s.FinalScore,
                assignment.MaxScore, s.FeedbackNotes, s.GradedBy, s.GradedAtUtc);
        }).ToList();
    }

    private async Task<IReadOnlyList<LmsCompletionCertificateDto>> MapCertificatesAsync(
        Guid tenantId,
        IReadOnlyList<LmsCompletionCertificate> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var courseIds = rows.Select(r => r.LmsCourseId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var courses = await dbContext.LmsCourses.AsNoTracking().Where(c => c.TenantId == tenantId && courseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c, cancellationToken);

        return rows.Select(c =>
        {
            students.TryGetValue(c.StudentId, out var st);
            courses.TryGetValue(c.LmsCourseId, out var cr);
            return new LmsCompletionCertificateDto(
                c.Id, c.LmsCourseId, cr?.Code ?? "LMS", cr?.Title ?? "Course",
                college?.Name ?? "CollegeERP Institution", cr?.InstructorName ?? "Instructor",
                c.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                c.CertificateNumber, c.CompletionPercent, c.FinalScorePercent,
                c.IssuedAtUtc, c.IssuedBy, c.VerificationHash, c.IsRevoked);
        }).ToList();
    }

    private static LmsQuestionBankItemDto MapQuestionBankDto(LmsQuestionBankItem qb)
    {
        var options = JsonSerializer.Deserialize<List<QuizOptionDto>>(qb.OptionsJson, JsonOptions) ?? [];
        var correct = JsonSerializer.Deserialize<List<string>>(qb.CorrectAnswerKeysJson, JsonOptions) ?? [];
        return new LmsQuestionBankItemDto(
            qb.Id, qb.SubjectId, qb.LmsCourseId, qb.Topic, qb.QuestionText, qb.QuestionKind,
            options, correct, qb.Explanation, qb.DefaultMarks, qb.Difficulty, qb.IsActive);
    }
}
