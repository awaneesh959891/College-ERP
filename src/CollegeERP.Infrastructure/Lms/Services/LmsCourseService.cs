using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Lms.Abstractions;
using CollegeERP.Application.Lms.Dtos;
using CollegeERP.Domain.Lms;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Lms.Services;

internal sealed class LmsCourseService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    ITenantFileStorageService fileStorage) : ILmsCourseService
{
    public async Task<PagedResponse<LmsCourseListItemDto>> GetCoursesAsync(
        LmsCourseFilterRequest request,
        bool enforceLearnerVisibility,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var studentId = enforceLearnerVisibility
            ? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
            : null;

        var query = dbContext.LmsCourses.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (enforceLearnerVisibility)
        {
            query = query.Where(c => c.Status == LmsCourseStatus.Published);
        }
        else if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }

        if (request.SubjectId.HasValue) query = query.Where(c => c.SubjectId == request.SubjectId.Value);
        if (request.CourseId.HasValue) query = query.Where(c => c.CourseId == request.CourseId.Value);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            query = query.Where(c => c.Code.ToLower().Contains(term) || c.Title.ToLower().Contains(term) || c.InstructorName.ToLower().Contains(term));
        }

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var courses = await query.OrderByDescending(c => c.PublishedAtUtc ?? c.CreatedAtUtc).Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        var mapped = await MapCourseListAsync(tenantId, courses, studentId, cancellationToken);
        return new PagedResponse<LmsCourseListItemDto>(mapped, total, page, size);
    }

    public async Task<LmsCourseDetailDto> GetCourseDetailAsync(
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
            if (course.Status != LmsCourseStatus.Published)
            {
                throw new ForbiddenAccessException("This LMS course is not published.");
            }
        }

        return await BuildCourseDetailDtoAsync(tenantId, course, studentId, enforceLearnerAccess, cancellationToken);
    }

    public async Task<LmsCourseDetailDto> UpsertCourseAsync(
        UpsertLmsCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var instructorName = request.InstructorName;
        if (request.InstructorFacultyId.HasValue)
        {
            var fac = await dbContext.FacultyMembers.AsNoTracking()
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.Id == request.InstructorFacultyId.Value, cancellationToken)
                ?? throw new NotFoundException("FacultyMember", request.InstructorFacultyId.Value);
            if (string.IsNullOrWhiteSpace(instructorName))
            {
                instructorName = fac.FullName;
            }
        }
        instructorName ??= currentUserService.Email ?? "Faculty Instructor";

        var code = request.Code.Trim().ToUpperInvariant();
        LmsCourse entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.LmsCourses.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == request.Id.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(LmsCourse), request.Id.Value);
            entity.Update(
                request.Title, request.Subtitle, request.Description, request.AcademicYearId, request.SemesterId,
                request.CourseId, request.SubjectId, request.InstructorFacultyId, instructorName,
                request.AccessPolicy, request.RequireSequentialProgress, request.MinimumCompletionPercentForCertificate,
                request.MinimumPassScorePercent, request.CertificateEnabled, request.CoverColorTheme);
        }
        else
        {
            if (await dbContext.LmsCourses.AnyAsync(c => c.TenantId == tenantId && c.Code == code, cancellationToken))
            {
                throw new ConflictException($"LMS course code '{code}' already exists.");
            }

            entity = LmsCourse.Create(
                tenantId, code, request.Title, request.Subtitle, request.Description,
                request.AcademicYearId, request.SemesterId, request.CourseId, request.SubjectId,
                request.InstructorFacultyId, instructorName, request.AccessPolicy,
                request.RequireSequentialProgress, request.MinimumCompletionPercentForCertificate,
                request.MinimumPassScorePercent, request.CertificateEnabled, request.CoverColorTheme);
            dbContext.LmsCourses.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("lms.course.upserted", nameof(LmsCourse), entity.Id.ToString(), new { entity.Code, entity.Title }, tenantId, cancellationToken: cancellationToken);

        return await BuildCourseDetailDtoAsync(tenantId, entity, null, false, cancellationToken);
    }

    public async Task<LmsCourseListItemDto> PublishCourseAsync(
        Guid courseId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var course = await dbContext.LmsCourses.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourse), courseId);

        course.Publish(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("lms.course.published", nameof(LmsCourse), course.Id.ToString(), new { course.Code }, tenantId, cancellationToken: cancellationToken);

        return (await MapCourseListAsync(tenantId, [course], null, cancellationToken))[0];
    }

    public async Task<IReadOnlyList<LmsCourseEnrollmentDto>> GetEnrollmentsAsync(
        Guid courseId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await dbContext.LmsCourseEnrollments.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.LmsCourseId == courseId)
            .OrderByDescending(e => e.CompletionPercent)
            .ToListAsync(cancellationToken);

        return await MapEnrollmentsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<LmsCourseEnrollmentDto> EnrollStudentAsync(
        Guid courseId,
        EnrollLmsStudentRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var course = await dbContext.LmsCourses.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourse), courseId);

        Guid studentId;
        if (enforceSelfStudentScope)
        {
            studentId = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
                ?? throw new ForbiddenAccessException("No active student profile matched your account for LMS self-enrollment.");
            if (course.Status != LmsCourseStatus.Published)
            {
                throw new ForbiddenAccessException("Cannot self-enroll in an unpublished LMS course.");
            }
        }
        else
        {
            studentId = request.StudentId ?? throw AttendanceHelper.RuleViolation("StudentId is required when enrolling via staff.");
            if (!await dbContext.Students.AnyAsync(s => s.TenantId == tenantId && s.Id == studentId, cancellationToken))
            {
                throw new NotFoundException(nameof(Student), studentId);
            }
        }

        var existing = await dbContext.LmsCourseEnrollments
            .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.LmsCourseId == courseId && e.StudentId == studentId, cancellationToken);
        if (existing is not null)
        {
            if (existing.AccessRevoked && !enforceSelfStudentScope)
            {
                existing.SetAccessRevoked(false);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            return (await MapEnrollmentsAsync(tenantId, [existing], cancellationToken))[0];
        }

        var enrollment = LmsCourseEnrollment.Create(tenantId, courseId, studentId, dateTimeProvider.UtcNow);
        dbContext.LmsCourseEnrollments.Add(enrollment);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("lms.enrollment.created", nameof(LmsCourseEnrollment), enrollment.Id.ToString(), new { course.Code, studentId }, tenantId, cancellationToken: cancellationToken);
        return (await MapEnrollmentsAsync(tenantId, [enrollment], cancellationToken))[0];
    }

    public async Task<int> EnrollCourseCohortAsync(
        Guid courseId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var course = await dbContext.LmsCourses.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourse), courseId);

        var candidateIds = new List<Guid>();
        if (course.SubjectId.HasValue)
        {
            candidateIds = await dbContext.StudentCourseRegistrations.AsNoTracking()
                .Where(r => r.TenantId == tenantId && r.SubjectId == course.SubjectId.Value && r.Status != RegistrationStatus.Dropped)
                .Select(r => r.StudentId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        if (candidateIds.Count == 0 && course.CourseId.HasValue)
        {
            candidateIds = await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.CourseId == course.CourseId.Value && s.Status == StudentStatus.Active)
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);
        }

        var alreadyIds = (await dbContext.LmsCourseEnrollments.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.LmsCourseId == courseId)
            .Select(e => e.StudentId)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var now = dateTimeProvider.UtcNow;
        var added = 0;
        foreach (var sid in candidateIds)
        {
            if (alreadyIds.Contains(sid)) continue;
            dbContext.LmsCourseEnrollments.Add(LmsCourseEnrollment.Create(tenantId, courseId, sid, now));
            added++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return added;
    }

    public async Task<LmsCourseEnrollmentDto> SetEnrollmentAccessAsync(
        Guid courseId,
        Guid enrollmentId,
        SetEnrollmentAccessRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var enrollment = await dbContext.LmsCourseEnrollments
            .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.LmsCourseId == courseId && e.Id == enrollmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourseEnrollment), enrollmentId);

        enrollment.SetAccessRevoked(request.Revoked);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("lms.enrollment.access_updated", nameof(LmsCourseEnrollment), enrollment.Id.ToString(), new { request.Revoked }, tenantId, cancellationToken: cancellationToken);

        return (await MapEnrollmentsAsync(tenantId, [enrollment], cancellationToken))[0];
    }

    public async Task<LmsLearningModuleDto> UpsertModuleAsync(
        Guid courseId,
        UpsertLmsModuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.LmsCourses.AnyAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken))
        {
            throw new NotFoundException(nameof(LmsCourse), courseId);
        }

        LmsLearningModule entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.LmsLearningModules
                .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.LmsCourseId == courseId && m.Id == request.Id.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(LmsLearningModule), request.Id.Value);
            entity.Update(request.Title, request.Description, request.SequenceOrder, request.IsPublished, request.UnlockAtUtc);
        }
        else
        {
            entity = LmsLearningModule.Create(tenantId, courseId, request.Title, request.Description, request.SequenceOrder, request.IsPublished, request.UnlockAtUtc);
            dbContext.LmsLearningModules.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new LmsLearningModuleDto(entity.Id, entity.LmsCourseId, entity.Title, entity.Description, entity.SequenceOrder, entity.IsPublished, entity.UnlockAtUtc, false, 0, 0, []);
    }

    public async Task<LmsLessonDto> UpsertLessonAsync(
        Guid moduleId,
        UpsertLmsLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var module = await dbContext.LmsLearningModules.FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == moduleId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsLearningModule), moduleId);

        LmsLesson entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.LmsLessons
                .FirstOrDefaultAsync(l => l.TenantId == tenantId && l.LmsLearningModuleId == moduleId && l.Id == request.Id.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(LmsLesson), request.Id.Value);
            entity.Update(request.Title, request.ContentType, request.Summary, request.VideoUrl, request.LectureNotesMarkdown, request.ExternalResourceUrl, request.DurationMinutes, request.SequenceOrder, request.IsPublished, request.IsPreviewAllowed);
        }
        else
        {
            entity = LmsLesson.Create(tenantId, module.LmsCourseId, moduleId, request.Title, request.ContentType, request.Summary, request.VideoUrl, request.LectureNotesMarkdown, request.ExternalResourceUrl, request.DurationMinutes, request.SequenceOrder, request.IsPublished, request.IsPreviewAllowed);
            dbContext.LmsLessons.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapLessonDto(entity, null, false);
    }

    public async Task<LmsLessonDto> UploadLessonAttachmentAsync(
        Guid lessonId,
        Guid? collegeId,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var lesson = await dbContext.LmsLessons.FirstOrDefaultAsync(l => l.TenantId == tenantId && l.Id == lessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsLesson), lessonId);

        var stored = await fileStorage.SaveAsync(tenantId, "lms-materials", fileName, contentType, content, cancellationToken);
        lesson.SetAttachment(fileName, contentType, stored.StorageKey, stored.SizeBytes);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("lms.lesson.material_uploaded", nameof(LmsLesson), lesson.Id.ToString(), new { fileName, stored.SizeBytes }, tenantId, cancellationToken: cancellationToken);

        return MapLessonDto(lesson, null, false);
    }

    public async Task<TenantFileStreamResult> DownloadLessonAttachmentAsync(
        Guid lessonId,
        Guid? collegeId,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var lesson = await dbContext.LmsLessons.AsNoTracking().FirstOrDefaultAsync(l => l.TenantId == tenantId && l.Id == lessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsLesson), lessonId);

        if (enforceLearnerAccess)
        {
            var course = await dbContext.LmsCourses.AsNoTracking().FirstAsync(c => c.TenantId == tenantId && c.Id == lesson.LmsCourseId, cancellationToken);
            var studentId = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!lesson.IsPreviewAllowed)
            {
                await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, studentId, cancellationToken);
            }
        }

        if (string.IsNullOrWhiteSpace(lesson.AttachmentStorageKey) || string.IsNullOrWhiteSpace(lesson.AttachmentFileName))
        {
            throw new NotFoundException("LessonAttachment", lessonId);
        }

        return await fileStorage.OpenReadAsync(tenantId, lesson.AttachmentStorageKey, cancellationToken);
    }

    public async Task<LmsLessonProgressResultDto> RecordLessonProgressAsync(
        Guid lessonId,
        RecordLessonProgressRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var lesson = await dbContext.LmsLessons.FirstOrDefaultAsync(l => l.TenantId == tenantId && l.Id == lessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsLesson), lessonId);

        var course = await dbContext.LmsCourses.FirstAsync(c => c.TenantId == tenantId && c.Id == lesson.LmsCourseId, cancellationToken);
        var studentId = enforceSelfStudentScope
            ? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
              ?? throw new ForbiddenAccessException("Student profile not found for signed-in user.")
            : request.StudentId
              ?? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
              ?? throw AttendanceHelper.RuleViolation("StudentId is required when tracking progress via staff.");

        if (enforceSelfStudentScope)
        {
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, studentId, cancellationToken);
        }

        var now = dateTimeProvider.UtcNow;
        var modules = await dbContext.LmsLearningModules.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.LmsCourseId == course.Id && m.IsPublished)
            .ToListAsync(cancellationToken);
        var lessons = await dbContext.LmsLessons.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LmsCourseId == course.Id && l.IsPublished)
            .ToListAsync(cancellationToken);

        var lockedModules = await LmsAccessHelper.ComputeLockedModuleIdsAsync(dbContext, tenantId, course, modules, lessons, studentId, now, cancellationToken);
        if (lockedModules.Contains(lesson.LmsLearningModuleId) && enforceSelfStudentScope)
        {
            throw new ForbiddenAccessException("Complete prerequisite learning modules before unlocking this lesson.");
        }

        var progress = await dbContext.LmsLessonProgresses
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.LmsLessonId == lessonId && p.StudentId == studentId, cancellationToken);
        if (progress is null)
        {
            progress = LmsLessonProgress.Create(tenantId, course.Id, lessonId, studentId, now);
            dbContext.LmsLessonProgresses.Add(progress);
        }

        progress.RecordView(request.WatchedSeconds, request.ProgressPercent, request.MarkCompleted, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        await LmsAccessHelper.RecalculateEnrollmentMetricsAsync(dbContext, tenantId, course.Id, studentId, now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var enrollment = await dbContext.LmsCourseEnrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.LmsCourseId == course.Id && e.StudentId == studentId, cancellationToken);

        return new LmsLessonProgressResultDto(
            lessonId,
            studentId,
            progress.IsCompleted,
            progress.ProgressPercent,
            enrollment?.CompletionPercent ?? progress.ProgressPercent,
            enrollment?.CompletedLessonsCount ?? (progress.IsCompleted ? 1 : 0),
            lessons.Count);
    }

    public async Task<IReadOnlyList<LmsCourseAnnouncementDto>> GetAnnouncementsAsync(
        Guid courseId,
        Guid? collegeId,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (enforceLearnerAccess)
        {
            var course = await dbContext.LmsCourses.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
                ?? throw new NotFoundException(nameof(LmsCourse), courseId);
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, sid, cancellationToken);
        }

        return await dbContext.LmsCourseAnnouncements.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.LmsCourseId == courseId)
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAtUtc)
            .Select(a => new LmsCourseAnnouncementDto(a.Id, a.LmsCourseId, a.Title, a.Message, a.PublishedBy, a.IsPinned, a.PublishedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<LmsCourseAnnouncementDto> CreateAnnouncementAsync(
        Guid courseId,
        CreateLmsAnnouncementRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.LmsCourses.AnyAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken))
        {
            throw new NotFoundException(nameof(LmsCourse), courseId);
        }

        var entity = LmsCourseAnnouncement.Create(
            tenantId, courseId, request.Title, request.Message,
            currentUserService.Email ?? "instructor@collegeerp.local", request.IsPinned, dateTimeProvider.UtcNow);
        dbContext.LmsCourseAnnouncements.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new LmsCourseAnnouncementDto(entity.Id, entity.LmsCourseId, entity.Title, entity.Message, entity.PublishedBy, entity.IsPinned, entity.PublishedAtUtc);
    }

    public async Task<IReadOnlyList<LmsDiscussionThreadDto>> GetDiscussionsAsync(
        Guid courseId,
        Guid? collegeId,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (enforceLearnerAccess)
        {
            var course = await dbContext.LmsCourses.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
                ?? throw new NotFoundException(nameof(LmsCourse), courseId);
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, sid, cancellationToken);
        }

        var threads = await dbContext.LmsDiscussionThreads.AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.LmsCourseId == courseId)
            .OrderByDescending(t => t.IsPinned)
            .ThenByDescending(t => t.LastActivityAtUtc)
            .ToListAsync(cancellationToken);

        if (threads.Count == 0) return [];
        var tIds = threads.Select(t => t.Id).ToArray();
        var replies = await dbContext.LmsDiscussionReplies.AsNoTracking()
            .Where(r => r.TenantId == tenantId && tIds.Contains(r.LmsDiscussionThreadId))
            .OrderBy(r => r.PostedAtUtc)
            .ToListAsync(cancellationToken);

        return threads.Select(t => new LmsDiscussionThreadDto(
            t.Id, t.LmsCourseId, t.LmsLearningModuleId, t.Title, t.Body, t.AuthorName, t.AuthorEmail,
            t.IsInstructorPost, t.IsPinned, t.IsLocked, t.ReplyCount, t.LastActivityAtUtc,
            replies.Where(r => r.LmsDiscussionThreadId == t.Id)
                .Select(r => new LmsDiscussionReplyDto(r.Id, r.LmsDiscussionThreadId, r.Body, r.AuthorName, r.AuthorEmail, r.IsInstructorReply, r.IsInstructorEndorsed, r.PostedAtUtc))
                .ToList())).ToList();
    }

    public async Task<LmsDiscussionThreadDto> CreateDiscussionThreadAsync(
        Guid courseId,
        CreateDiscussionThreadRequest request,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var course = await dbContext.LmsCourses.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsCourse), courseId);

        if (enforceLearnerAccess)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, sid, cancellationToken);
        }

        var email = currentUserService.Email ?? "member@collegeerp.local";
        var isInstructor = !enforceLearnerAccess;
        var thread = LmsDiscussionThread.Create(
            tenantId, courseId, request.LmsLearningModuleId, request.Title, request.Body,
            email.Split('@')[0], email, isInstructor, isInstructor && request.IsPinned, dateTimeProvider.UtcNow);
        dbContext.LmsDiscussionThreads.Add(thread);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new LmsDiscussionThreadDto(
            thread.Id, thread.LmsCourseId, thread.LmsLearningModuleId, thread.Title, thread.Body,
            thread.AuthorName, thread.AuthorEmail, thread.IsInstructorPost, thread.IsPinned,
            thread.IsLocked, thread.ReplyCount, thread.LastActivityAtUtc, []);
    }

    public async Task<LmsDiscussionReplyDto> AddDiscussionReplyAsync(
        Guid threadId,
        CreateDiscussionReplyRequest request,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var thread = await dbContext.LmsDiscussionThreads.FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Id == threadId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsDiscussionThread), threadId);

        if (thread.IsLocked)
        {
            throw AttendanceHelper.RuleViolation("This discussion thread is locked.");
        }

        if (enforceLearnerAccess)
        {
            var course = await dbContext.LmsCourses.AsNoTracking().FirstAsync(c => c.TenantId == tenantId && c.Id == thread.LmsCourseId, cancellationToken);
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            await LmsAccessHelper.EnsureCourseReadableByLearnerAsync(dbContext, tenantId, course, sid, cancellationToken);
        }

        var email = currentUserService.Email ?? "member@collegeerp.local";
        var now = dateTimeProvider.UtcNow;
        var reply = LmsDiscussionReply.Create(tenantId, threadId, request.Body, email.Split('@')[0], email, !enforceLearnerAccess, now);
        dbContext.LmsDiscussionReplies.Add(reply);
        thread.RecordReply(now);

        await dbContext.SaveChangesAsync(cancellationToken);
        return new LmsDiscussionReplyDto(reply.Id, reply.LmsDiscussionThreadId, reply.Body, reply.AuthorName, reply.AuthorEmail, reply.IsInstructorReply, reply.IsInstructorEndorsed, reply.PostedAtUtc);
    }

    public async Task<LmsDiscussionReplyDto> EndorseDiscussionReplyAsync(
        Guid replyId,
        Guid? collegeId,
        bool endorsed,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var reply = await dbContext.LmsDiscussionReplies.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == replyId, cancellationToken)
            ?? throw new NotFoundException(nameof(LmsDiscussionReply), replyId);

        reply.SetEndorsed(endorsed);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new LmsDiscussionReplyDto(reply.Id, reply.LmsDiscussionThreadId, reply.Body, reply.AuthorName, reply.AuthorEmail, reply.IsInstructorReply, reply.IsInstructorEndorsed, reply.PostedAtUtc);
    }

    public async Task<IReadOnlyList<LmsFacultyFeedbackDto>> GetFacultyFeedbackAsync(
        Guid courseId,
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.LmsFacultyFeedbacks.AsNoTracking().Where(f => f.TenantId == tenantId && f.LmsCourseId == courseId);
        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(f => f.StudentId == sid.Value);
        }

        var rows = await query.OrderByDescending(f => f.ProvidedAtUtc).ToListAsync(cancellationToken);
        if (rows.Count == 0) return [];

        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(r =>
        {
            students.TryGetValue(r.StudentId, out var st);
            return new LmsFacultyFeedbackDto(
                r.Id, r.LmsCourseId, r.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                r.FeedbackCategory, r.RatingOutOf5, r.Comments, r.AuthorName, r.ProvidedAtUtc);
        }).ToList();
    }

    public async Task<LmsFacultyFeedbackDto> CreateFacultyFeedbackAsync(
        Guid courseId,
        CreateLmsFacultyFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.LmsCourses.AnyAsync(c => c.TenantId == tenantId && c.Id == courseId, cancellationToken))
        {
            throw new NotFoundException(nameof(LmsCourse), courseId);
        }

        var student = await dbContext.Students.AsNoTracking().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        var entity = LmsFacultyFeedback.Create(
            tenantId, courseId, request.StudentId, request.FeedbackCategory, request.RatingOutOf5,
            request.Comments, currentUserService.Email ?? "faculty@collegeerp.local", dateTimeProvider.UtcNow);
        dbContext.LmsFacultyFeedbacks.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new LmsFacultyFeedbackDto(
            entity.Id, entity.LmsCourseId, entity.StudentId, student.StudentIdNumber, student.FullName,
            entity.FeedbackCategory, entity.RatingOutOf5, entity.Comments, entity.AuthorName, entity.ProvidedAtUtc);
    }

    private async Task<IReadOnlyList<LmsCourseListItemDto>> MapCourseListAsync(
        Guid tenantId,
        IReadOnlyList<LmsCourse> courses,
        Guid? currentStudentId,
        CancellationToken cancellationToken)
    {
        if (courses.Count == 0) return [];
        var cIds = courses.Select(c => c.Id).ToArray();

        var modules = await dbContext.LmsLearningModules.AsNoTracking().Where(m => m.TenantId == tenantId && cIds.Contains(m.LmsCourseId)).ToListAsync(cancellationToken);
        var lessons = await dbContext.LmsLessons.AsNoTracking().Where(l => l.TenantId == tenantId && cIds.Contains(l.LmsCourseId)).ToListAsync(cancellationToken);
        var enrollments = await dbContext.LmsCourseEnrollments.AsNoTracking().Where(e => e.TenantId == tenantId && cIds.Contains(e.LmsCourseId)).ToListAsync(cancellationToken);

        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var semesters = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var academicCourses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return courses.Select(c =>
        {
            var myEnrollment = currentStudentId.HasValue
                ? enrollments.FirstOrDefault(e => e.LmsCourseId == c.Id && e.StudentId == currentStudentId.Value && !e.AccessRevoked)
                : null;

            return new LmsCourseListItemDto(
                c.Id, c.Code, c.Title, c.Subtitle,
                c.AcademicYearId, c.AcademicYearId.HasValue ? years.GetValueOrDefault(c.AcademicYearId.Value) : null,
                c.SemesterId, c.SemesterId.HasValue ? semesters.GetValueOrDefault(c.SemesterId.Value) : null,
                c.CourseId, c.CourseId.HasValue ? academicCourses.GetValueOrDefault(c.CourseId.Value) : null,
                c.SubjectId, c.SubjectId.HasValue ? subjects.GetValueOrDefault(c.SubjectId.Value) : null,
                c.InstructorFacultyId, c.InstructorName, c.Status, c.AccessPolicy,
                c.RequireSequentialProgress, c.CertificateEnabled, c.CoverColorTheme,
                modules.Count(m => m.LmsCourseId == c.Id),
                lessons.Count(l => l.LmsCourseId == c.Id),
                enrollments.Count(e => e.LmsCourseId == c.Id && !e.AccessRevoked),
                myEnrollment is not null,
                myEnrollment?.CompletionPercent,
                c.PublishedAtUtc);
        }).ToList();
    }

    private async Task<LmsCourseDetailDto> BuildCourseDetailDtoAsync(
        Guid tenantId,
        LmsCourse course,
        Guid? currentStudentId,
        bool enforceLearnerAccess,
        CancellationToken cancellationToken)
    {
        var listHeader = (await MapCourseListAsync(tenantId, [course], currentStudentId, cancellationToken))[0];

        var modulesQuery = dbContext.LmsLearningModules.AsNoTracking().Where(m => m.TenantId == tenantId && m.LmsCourseId == course.Id);
        var lessonsQuery = dbContext.LmsLessons.AsNoTracking().Where(l => l.TenantId == tenantId && l.LmsCourseId == course.Id);
        if (enforceLearnerAccess)
        {
            modulesQuery = modulesQuery.Where(m => m.IsPublished);
            lessonsQuery = lessonsQuery.Where(l => l.IsPublished);
        }

        var modules = await modulesQuery.OrderBy(m => m.SequenceOrder).ToListAsync(cancellationToken);
        var lessons = await lessonsQuery.OrderBy(l => l.SequenceOrder).ToListAsync(cancellationToken);

        LmsCourseEnrollment? enrollment = null;
        if (currentStudentId.HasValue)
        {
            enrollment = await dbContext.LmsCourseEnrollments.AsNoTracking()
                .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.LmsCourseId == course.Id && e.StudentId == currentStudentId.Value, cancellationToken);
        }

        var hasCourseAccess = !enforceLearnerAccess || (enrollment is not null && !enrollment.AccessRevoked) ||
                              course.AccessPolicy == ContentAccessPolicy.OpenTenant ||
                              course.AccessPolicy == ContentAccessPolicy.CourseCohort;

        var progressByLesson = currentStudentId.HasValue
            ? await dbContext.LmsLessonProgresses.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.LmsCourseId == course.Id && p.StudentId == currentStudentId.Value)
                .ToDictionaryAsync(p => p.LmsLessonId, p => p, cancellationToken)
            : new Dictionary<Guid, LmsLessonProgress>();

        var lockedModules = enforceLearnerAccess
            ? await LmsAccessHelper.ComputeLockedModuleIdsAsync(dbContext, tenantId, course, modules, lessons, currentStudentId, dateTimeProvider.UtcNow, cancellationToken)
            : new HashSet<Guid>();

        var moduleDtos = modules.Select(m =>
        {
            var isModuleLocked = enforceLearnerAccess && (!hasCourseAccess || lockedModules.Contains(m.Id));
            var modLessons = lessons.Where(l => l.LmsLearningModuleId == m.Id).Select(l =>
            {
                progressByLesson.TryGetValue(l.Id, out var prog);
                var lessonLocked = enforceLearnerAccess && !l.IsPreviewAllowed && isModuleLocked;
                return MapLessonDto(l, prog, lessonLocked);
            }).ToList();

            return new LmsLearningModuleDto(
                m.Id, m.LmsCourseId, m.Title, m.Description, m.SequenceOrder, m.IsPublished, m.UnlockAtUtc,
                isModuleLocked, modLessons.Count(x => x.IsCompletedByCurrentStudent), modLessons.Count, modLessons);
        }).ToList();

        LmsCourseEnrollmentDto? currentEnrollmentDto = null;
        if (enrollment is not null)
        {
            currentEnrollmentDto = (await MapEnrollmentsAsync(tenantId, [enrollment], cancellationToken))[0];
        }

        return new LmsCourseDetailDto(
            listHeader,
            course.Description,
            course.MinimumCompletionPercentForCertificate,
            course.MinimumPassScorePercent,
            moduleDtos,
            currentEnrollmentDto);
    }

    private async Task<IReadOnlyList<LmsCourseEnrollmentDto>> MapEnrollmentsAsync(
        Guid tenantId,
        IReadOnlyList<LmsCourseEnrollment> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(e =>
        {
            students.TryGetValue(e.StudentId, out var st);
            return new LmsCourseEnrollmentDto(
                e.Id, e.LmsCourseId, e.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                e.AccessRevoked, e.CompletionPercent, e.CompletedLessonsCount, e.AverageAssignmentPercent,
                e.AverageQuizPercent, e.EnrolledAtUtc, e.LastAccessedAtUtc, e.CompletedAtUtc);
        }).ToList();
    }

    private static LmsLessonDto MapLessonDto(LmsLesson l, LmsLessonProgress? prog, bool isLocked) => new(
        l.Id, l.LmsLearningModuleId, l.Title, l.ContentType, l.Summary,
        isLocked ? null : l.VideoUrl,
        isLocked ? null : l.LectureNotesMarkdown,
        isLocked ? null : l.ExternalResourceUrl,
        l.AttachmentFileName, l.AttachmentContentType, l.AttachmentSizeBytes,
        l.DurationMinutes, l.SequenceOrder, l.IsPublished, l.IsPreviewAllowed,
        prog?.IsCompleted ?? false, prog?.ProgressPercent ?? 0m, isLocked);
}
