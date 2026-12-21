using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Lms;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Lms.Services;

internal static class LmsAccessHelper
{
    public static async Task<Guid?> ResolveCurrentStudentIdAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        string? email,
        CancellationToken cancellationToken)
    {
        var normalized = email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        return await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Email.ToLower() == normalized)
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public static async Task<LmsCourseEnrollment?> EnsureCourseReadableByLearnerAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        LmsCourse course,
        Guid? studentId,
        CancellationToken cancellationToken)
    {
        if (course.Status != LmsCourseStatus.Published)
        {
            throw new ForbiddenAccessException("This LMS course is not published for learner access yet.");
        }

        LmsCourseEnrollment? enrollment = null;
        if (studentId.HasValue)
        {
            enrollment = await dbContext.LmsCourseEnrollments.AsNoTracking()
                .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.LmsCourseId == course.Id && e.StudentId == studentId.Value, cancellationToken);
        }

        if (enrollment is { AccessRevoked: true })
        {
            throw new ForbiddenAccessException("Your access to this LMS course has been revoked by the instructor.");
        }

        if (course.AccessPolicy is ContentAccessPolicy.EnrolledStudentsOnly or ContentAccessPolicy.SequentialModules)
        {
            if (enrollment is null)
            {
                throw new ForbiddenAccessException("Enrollment is required to access materials for this LMS course.");
            }
        }
        else if (course.AccessPolicy == ContentAccessPolicy.CourseCohort && enrollment is null)
        {
            if (!studentId.HasValue)
            {
                throw new ForbiddenAccessException("Cohort student membership is required to access this course.");
            }

            var inCohort = await dbContext.Students.AsNoTracking()
                .AnyAsync(s => s.TenantId == tenantId && s.Id == studentId.Value && (!course.CourseId.HasValue || s.CourseId == course.CourseId.Value), cancellationToken);
            if (!inCohort)
            {
                throw new ForbiddenAccessException("This course is restricted to students enrolled in the mapped academic cohort.");
            }
        }

        return enrollment;
    }

    public static async Task<HashSet<Guid>> ComputeLockedModuleIdsAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        LmsCourse course,
        IReadOnlyList<LmsLearningModule> modules,
        IReadOnlyList<LmsLesson> lessons,
        Guid? studentId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var locked = new HashSet<Guid>();
        var ordered = modules.OrderBy(m => m.SequenceOrder).ToList();

        HashSet<Guid> completedLessonIds = [];
        if (studentId.HasValue)
        {
            completedLessonIds = (await dbContext.LmsLessonProgresses.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.LmsCourseId == course.Id && p.StudentId == studentId.Value && p.IsCompleted)
                .Select(p => p.LmsLessonId)
                .ToListAsync(cancellationToken))
                .ToHashSet();
        }

        var priorModulesCompleted = true;
        foreach (var mod in ordered)
        {
            var timeLocked = mod.UnlockAtUtc.HasValue && mod.UnlockAtUtc.Value > now;
            var sequentialLocked = (course.RequireSequentialProgress || course.AccessPolicy == ContentAccessPolicy.SequentialModules) && !priorModulesCompleted;

            if (timeLocked || sequentialLocked)
            {
                locked.Add(mod.Id);
            }

            var publishedModLessons = lessons.Where(l => l.LmsLearningModuleId == mod.Id && l.IsPublished).ToList();
            if (publishedModLessons.Count > 0 && publishedModLessons.Any(l => !completedLessonIds.Contains(l.Id)))
            {
                priorModulesCompleted = false;
            }
        }

        return locked;
    }

    public static async Task RecalculateEnrollmentMetricsAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        Guid lmsCourseId,
        Guid studentId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.LmsCourseEnrollments
            .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.LmsCourseId == lmsCourseId && e.StudentId == studentId, cancellationToken);
        if (enrollment is null) return;

        var publishedModuleIds = await dbContext.LmsLearningModules.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LmsCourseId == lmsCourseId && m.IsPublished)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        var totalPublishedLessons = await dbContext.LmsLessons.AsNoTracking()
            .CountAsync(l => l.TenantId == tenantId && l.LmsCourseId == lmsCourseId && l.IsPublished && publishedModuleIds.Contains(l.LmsLearningModuleId), cancellationToken);

        var completedCount = await dbContext.LmsLessonProgresses.AsNoTracking()
            .CountAsync(p => p.TenantId == tenantId && p.LmsCourseId == lmsCourseId && p.StudentId == studentId && p.IsCompleted, cancellationToken);

        enrollment.UpdateProgress(completedCount, totalPublishedLessons, now);

        // Compute assignment and quiz percentages cleanly in memory for SQLite & SQL Server parity
        var assignments = await dbContext.LmsAssignments.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LmsCourseId == lmsCourseId)
            .ToDictionaryAsync(a => a.Id, a => a.MaxScore, cancellationToken);

        var submissions = await dbContext.LmsAssignmentSubmissions.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.LmsCourseId == lmsCourseId && s.StudentId == studentId && s.FinalScore != null)
            .ToListAsync(cancellationToken);

        decimal avgAssignmentPct = 0m;
        if (submissions.Count > 0)
        {
            var pcts = submissions.Select(s =>
            {
                var max = assignments.TryGetValue(s.LmsAssignmentId, out var m) && m > 0m ? m : 100m;
                return Math.Clamp((s.FinalScore ?? 0m) / max * 100m, 0m, 100m);
            }).ToList();
            avgAssignmentPct = pcts.Average();
        }

        var quizAttempts = await dbContext.LmsQuizAttempts.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LmsCourseId == lmsCourseId && a.StudentId == studentId && a.Status == QuizAttemptStatus.Graded)
            .ToListAsync(cancellationToken);

        decimal avgQuizPct = 0m;
        if (quizAttempts.Count > 0)
        {
            avgQuizPct = quizAttempts.GroupBy(a => a.LmsQuizId).Select(g => g.Max(x => x.Percentage)).Average();
        }

        enrollment.UpdateAssessmentScores(avgAssignmentPct, avgQuizPct);
    }
}
