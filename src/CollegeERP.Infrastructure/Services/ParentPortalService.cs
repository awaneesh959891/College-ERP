using System.Security.Cryptography;
using System.Text;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Application.Services.Abstractions;
using CollegeERP.Application.Services.Dtos;
using CollegeERP.Domain.Finance;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Notifications;
using CollegeERP.Domain.Services;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Timetable;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Services;

internal sealed class ParentPortalService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    INotificationService notificationService,
    ISecurityAuditLogger auditLogger) : IParentPortalService
{
    public async Task<IReadOnlyList<ParentStudentLinkDto>> GetLinkedStudentsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue)
        {
            return [];
        }

        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var links = await ResolveAccessibleLinksAsync(tenantId, cancellationToken);
        return links;
    }

    public async Task<ParentStudentLinkDto> LinkParentToStudentAsync(
        LinkParentStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        var targetEmail = request.ParentEmail.Trim().ToLowerInvariant();
        Guid parentUserId;
        if (request.ParentUserId.HasValue && request.ParentUserId.Value != Guid.Empty)
        {
            parentUserId = request.ParentUserId.Value;
        }
        else
        {
            var user = await dbContext.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == targetEmail, cancellationToken);
            parentUserId = user?.Id ?? Guid.NewGuid();
        }

        var existing = await dbContext.ParentStudentLinks
            .FirstOrDefaultAsync(l => l.TenantId == tenantId && l.ParentUserId == parentUserId && l.StudentId == student.Id, cancellationToken);

        if (existing is null)
        {
            existing = ParentStudentLink.Create(
                tenantId, parentUserId, targetEmail, request.ParentName,
                student.Id, request.Relationship, request.CanViewAcademics, request.CanPayFees, request.CanRequestMeetings);
            dbContext.ParentStudentLinks.Add(existing);
        }
        else
        {
            existing.UpdatePermissions(request.Relationship, request.CanViewAcademics, request.CanPayFees, request.CanRequestMeetings, true);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync(
            "parent.student_linked",
            nameof(ParentStudentLink),
            existing.Id.ToString(),
            new { StudentId = student.Id, ParentEmail = targetEmail, existing.Relationship },
            tenantId,
            cancellationToken: cancellationToken);

        var courseName = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Id == student.CourseId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Academic Program";

        return new ParentStudentLinkDto(
            existing.Id, existing.ParentUserId, existing.ParentEmail, existing.ParentName,
            student.Id, student.StudentIdNumber, student.FullName, courseName,
            existing.Relationship, student.AttendancePercentage, student.CumulativeGpa,
            existing.CanViewAcademics, existing.CanPayFees, existing.CanRequestMeetings, existing.IsActive);
    }

    public async Task<ParentPortalDashboardDto> GetDashboardAsync(
        Guid? studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue)
        {
            return new ParentPortalDashboardDto(
                false,
                IsAdminOrFacultyManager()
                    ? "No college has been onboarded yet. Create your first college and link a parent to a student to preview the parent portal."
                    : "No student profiles are linked to your parent account yet. Contact your college administrator to link your ward.",
                "Platform Workspace",
                [],
                null,
                null,
                [],
                [],
                [],
                [],
                0m,
                [],
                [],
                [],
                [],
                [],
                []);
        }

        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        var linked = await ResolveAccessibleLinksAsync(tenantId, cancellationToken);
        if (linked.Count == 0)
        {
            return new ParentPortalDashboardDto(
                false,
                IsAdminOrFacultyManager()
                    ? "No parent-student links or students exist yet for this college. Link a parent to a student to inspect the parent portal."
                    : "No student profiles are linked to your parent account yet. Contact your college administrator to link your ward.",
                collegeName,
                [],
                null,
                null,
                [],
                [],
                [],
                [],
                0m,
                [],
                [],
                [],
                [],
                [],
                []);
        }

        var active = studentId.HasValue
            ? linked.FirstOrDefault(l => l.StudentId == studentId.Value)
                ?? throw new ForbiddenAccessException("You are not authorized to view this student's parent portal.")
            : linked[0];

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == active.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), active.StudentId);

        // Attendance breakdown
        var attRecords = await dbContext.AttendanceRegisterRecords.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StudentId == student.Id)
            .ToListAsync(cancellationToken);

        var presentCount = attRecords.Count(r => r.Status == Domain.Faculty.StudentSessionAttendanceStatus.Present);
        var lateCount = attRecords.Count(r => r.Status == Domain.Faculty.StudentSessionAttendanceStatus.Late);
        var absentCount = attRecords.Count(r => r.Status == Domain.Faculty.StudentSessionAttendanceStatus.Absent);
        var excusedCount = attRecords.Count(r => r.Status == Domain.Faculty.StudentSessionAttendanceStatus.Excused);

        var shortageCount = await dbContext.AttendanceShortageAlerts.AsNoTracking()
            .CountAsync(a => a.TenantId == tenantId && a.StudentId == student.Id, cancellationToken);

        var attendanceOverview = new ParentAttendanceOverviewDto(
            student.AttendancePercentage,
            attRecords.Count,
            presentCount,
            lateCount,
            absentCount,
            excusedCount,
            shortageCount);

        // Academic results (combine published ExamMarks + StudentCourseRegistrations + SemesterResults)
        var results = new List<ParentAcademicResultDto>();
        if (active.CanViewAcademics)
        {
            var subjects = await dbContext.Subjects.AsNoTracking()
                .Where(s => s.TenantId == tenantId)
                .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

            var examMarks = await dbContext.StudentExamMarks.AsNoTracking()
                .Where(m => m.TenantId == tenantId && m.StudentId == student.Id &&
                            m.Status == Domain.Exams.MarksEntryStatus.Published)
                .OrderByDescending(m => m.PublishedAtUtc)
                .ToListAsync(cancellationToken);

            foreach (var m in examMarks)
            {
                subjects.TryGetValue(m.SubjectId, out var subj);
                results.Add(new ParentAcademicResultDto(
                    subj?.Code ?? "EXAM",
                    subj?.Name ?? "Examination Subject",
                    subj?.Credits ?? 3m,
                    m.InternalMarks,
                    m.ExternalMarks,
                    m.TotalMarks,
                    m.LetterGrade,
                    m.GradePoints,
                    "ExamPublished"));
            }

            if (results.Count == 0)
            {
                var courseRegs = await dbContext.StudentCourseRegistrations.AsNoTracking()
                    .Where(r => r.TenantId == tenantId && r.StudentId == student.Id)
                    .ToListAsync(cancellationToken);

                foreach (var cr in courseRegs)
                {
                    subjects.TryGetValue(cr.SubjectId, out var subj);
                    results.Add(new ParentAcademicResultDto(
                        subj?.Code ?? "CRS",
                        subj?.Name ?? "Enrolled Course",
                        cr.Credits,
                        cr.InternalMarks,
                        cr.ExternalMarks,
                        cr.TotalMarks,
                        cr.LetterGrade ?? "In Progress",
                        cr.GradePoints,
                        "CourseRegistration"));
                }
            }
        }

        // Student Progress Trend across semesters
        var semesterDict = await dbContext.Semesters.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        var semResults = await dbContext.StudentSemesterResults.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StudentId == student.Id && r.IsLatestVersion)
            .OrderBy(r => r.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        var progressTrend = semResults.Select(r => new ParentSemesterProgressDto(
            semesterDict.GetValueOrDefault(r.SemesterId, r.GradeCardNumber),
            r.SemesterGpa,
            student.AttendancePercentage,
            r.TotalCreditsEarned)).ToList();

        if (progressTrend.Count == 0)
        {
            var semRegs = await dbContext.StudentSemesterRegistrations.AsNoTracking()
                .Where(r => r.TenantId == tenantId && r.StudentId == student.Id)
                .OrderBy(r => r.YearOfStudy)
                .ToListAsync(cancellationToken);

            progressTrend = semRegs.Select(r => new ParentSemesterProgressDto(
                semesterDict.GetValueOrDefault(r.SemesterId, $"Year {r.YearOfStudy}"),
                r.SemesterGpa ?? student.CumulativeGpa,
                r.AttendancePercentage ?? student.AttendancePercentage,
                r.TotalCredits)).ToList();
        }

        // Fee Dues & Payments from FinanceInvoices/FinancePayments + fallback StudentFeeItems/Payments
        var invoices = await dbContext.FeeInvoices.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.StudentId == student.Id && i.Status != InvoiceStatus.Voided)
            .OrderBy(i => i.DueDate)
            .ToListAsync(cancellationToken);

        var sisFeeItems = await dbContext.StudentFeeItems.AsNoTracking()
            .Where(f => f.TenantId == tenantId && f.StudentId == student.Id)
            .OrderBy(f => f.DueDate)
            .ToListAsync(cancellationToken);

        var dues = invoices.Select(i => new ParentFeeDueItemDto(
            i.Id, "Invoice", i.InvoiceNumber, i.CurrencyCode, i.DueDate,
            i.GrandTotal, i.NetCollectedAmount, i.BalanceAmount, i.Status.ToString())).ToList();

        dues.AddRange(sisFeeItems.Select(f => new ParentFeeDueItemDto(
            f.Id, "FeeItem", $"{f.FeeCode} — {f.Title}", f.CurrencyCode, f.DueDate,
            f.Amount, f.PaidAmount, f.BalanceAmount, f.Status.ToString())));

        var totalOutstanding = dues.Sum(d => d.BalanceAmount);

        var financePayments = await dbContext.FinancePayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.StudentId == student.Id)
            .OrderByDescending(p => p.PaidAtUtc ?? p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var sisPayments = await dbContext.StudentFeePayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.StudentId == student.Id)
            .OrderByDescending(p => p.PaidAtUtc)
            .ToListAsync(cancellationToken);

        var paymentHistory = financePayments.Select(p => new ParentFeePaymentHistoryDto(
            p.Id, p.PaymentNumber, p.ReceiptNumber ?? p.PaymentNumber, p.Amount, p.CurrencyCode,
            p.PaymentMethodSummary ?? p.Channel.ToString(), p.PaidAtUtc ?? p.CreatedAtUtc, p.Status.ToString())).ToList();

        paymentHistory.AddRange(sisPayments.Select(p => new ParentFeePaymentHistoryDto(
            p.Id, p.TransactionReference, p.ReceiptNumber, p.Amount, p.CurrencyCode,
            p.PaymentMethod, p.PaidAtUtc, "Verified")));

        // Timetable
        var facultyMap = await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.TenantId == tenantId && !f.IsDeleted)
            .ToDictionaryAsync(f => f.Id, f => f.FirstName + " " + f.LastName, cancellationToken);

        var publishedScheduleIds = await dbContext.TimetableSchedules.AsNoTracking()
            .Where(s => s.TenantId == tenantId &&
                        s.CourseId == student.CourseId &&
                        (s.SectionId == null || s.SectionId == student.SectionId))
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var publishedTimetableRaw = publishedScheduleIds.Count == 0
            ? []
            : await dbContext.TimetableEntries.AsNoTracking()
                .Where(t => t.TenantId == tenantId && publishedScheduleIds.Contains(t.TimetableScheduleId))
                .OrderBy(t => t.DayOfWeek)
                .ThenBy(t => t.StartTime)
                .Take(25)
                .ToListAsync(cancellationToken);

        var publishedTimetable = publishedTimetableRaw.Select(t => new ParentTimetableItemDto(
            t.DayOfWeek,
            t.StartTime.ToString("HH:mm"),
            t.EndTime.ToString("HH:mm"),
            t.SubjectName,
            t.FacultyMemberId.HasValue ? facultyMap.GetValueOrDefault(t.FacultyMemberId.Value, "Faculty") : "Faculty",
            t.RoomLabel ?? "TBD",
            t.SlotKind.ToString())).ToList();

        if (publishedTimetable.Count == 0)
        {
            publishedTimetable = await dbContext.StudentTimetableEntries.AsNoTracking()
                .Where(t => t.TenantId == tenantId && t.CourseId == student.CourseId &&
                            (t.SectionId == null || t.SectionId == student.SectionId))
                .OrderBy(t => t.DayOfWeek)
                .ThenBy(t => t.StartTime)
                .Select(t => new ParentTimetableItemDto(
                    t.DayOfWeek, t.StartTime.ToString("HH:mm"), t.EndTime.ToString("HH:mm"),
                    t.SubjectName, t.FacultyName, t.RoomLabel ?? "TBD", t.SessionType))
                .ToListAsync(cancellationToken);
        }

        // Announcements & Notifications
        var now = dateTimeProvider.UtcNow;
        var announcements = await dbContext.CollegeNotices.AsNoTracking()
            .Where(n => n.TenantId == tenantId && n.IsPublished &&
                        (n.ExpiresAtUtc == null || n.ExpiresAtUtc >= now))
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.PublishedAtUtc ?? n.CreatedAtUtc)
            .Take(15)
            .Select(n => new ParentAnnouncementDto(
                n.Id, n.Title, n.Content, n.Category.ToString(), n.IsPinned, n.PublishedAtUtc ?? n.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var currentUserGuid = ParseCurrentUserGuid();
        var notifications = await dbContext.NotificationMessages.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.Channel == NotificationChannel.InApp &&
                        ((currentUserGuid != null && m.RecipientUserId == currentUserGuid) ||
                         (student.UserId != null && m.RecipientUserId == student.UserId)))
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(15)
            .Select(m => new ParentNotificationItemDto(
                m.Id, m.Subject, m.Body, m.Channel.ToString(), m.CreatedAtUtc, m.ReadAtUtc != null))
            .ToListAsync(cancellationToken);

        var availableFaculty = await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.TenantId == tenantId && !f.IsDeleted)
            .OrderBy(f => f.FirstName)
            .Take(50)
            .Select(f => new ParentFacultyOptionDto(f.Id, f.FirstName + " " + f.LastName, f.Designation.ToString()))
            .ToListAsync(cancellationToken);

        var messages = await GetFacultyMessagesAsync(student.Id, tenantId, cancellationToken);
        var meetings = await GetMeetingsAsync(student.Id, tenantId, cancellationToken);

        return new ParentPortalDashboardDto(
            true,
            null,
            collegeName,
            linked,
            active,
            attendanceOverview,
            results,
            progressTrend,
            dues,
            paymentHistory.OrderByDescending(p => p.PaidAtUtc).ToList(),
            totalOutstanding,
            publishedTimetable,
            announcements,
            notifications,
            availableFaculty,
            messages,
            meetings);
    }

    public async Task<ParentFeePaymentReceiptDto> PayFeeAsync(
        ParentFeePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var link = await AssertStudentAccessAsync(tenantId, request.StudentId, requirePayPermission: true, cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var idemKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? $"PAR-PAY-{Guid.NewGuid():N}"
            : request.IdempotencyKey.Trim();

        if (request.FeeInvoiceId.HasValue)
        {
            var existingPay = await dbContext.FinancePayments.AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IdempotencyKey == idemKey, cancellationToken);
            if (existingPay is not null)
            {
                var invBalance = await dbContext.FeeInvoices.AsNoTracking()
                    .Where(i => i.TenantId == tenantId && i.Id == existingPay.FeeInvoiceId)
                    .Select(i => i.GrandTotal - (i.PaidAmount - i.RefundedAmount))
                    .FirstOrDefaultAsync(cancellationToken);
                return new ParentFeePaymentReceiptDto(
                    existingPay.Id, existingPay.StudentId, existingPay.PaymentNumber,
                    existingPay.ReceiptNumber ?? existingPay.PaymentNumber,
                    existingPay.Amount, existingPay.CurrencyCode,
                    existingPay.PaymentMethodSummary ?? "Online",
                    Math.Max(0m, invBalance),
                    existingPay.PaidAtUtc ?? existingPay.CreatedAtUtc);
            }

            var invoice = await dbContext.FeeInvoices
                .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == request.FeeInvoiceId.Value && i.StudentId == request.StudentId, cancellationToken)
                ?? throw new NotFoundException(nameof(FeeInvoice), request.FeeInvoiceId.Value);

            var payNumber = $"PPAY-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var receiptNo = $"PRCP-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var verifyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId:N}|{invoice.Id:N}|{receiptNo}|{request.Amount:0.00}")));

            invoice.ApplyPayment(request.Amount, today);

            var payment = FinancePayment.CreateOffline(
                tenantId,
                request.StudentId,
                invoice.Id,
                null,
                payNumber,
                idemKey,
                PaymentChannel.OnlineGateway,
                $"PAR-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
                request.PaymentMethodSummary,
                request.Amount,
                invoice.CurrencyCode,
                now,
                verifyImmediately: true,
                receiptNo,
                verifyHash,
                currentUserService.Email ?? link.ParentEmail,
                request.Remarks ?? "Parent portal fee payment");

            dbContext.FinancePayments.Add(payment);
            await dbContext.SaveChangesAsync(cancellationToken);

            await auditLogger.LogAsync("parent.fee_paid", nameof(FinancePayment), payment.Id.ToString(),
                new { request.StudentId, invoice.InvoiceNumber, request.Amount, receiptNo }, tenantId, cancellationToken: cancellationToken);

            return new ParentFeePaymentReceiptDto(
                payment.Id, request.StudentId, payment.PaymentNumber, receiptNo,
                payment.Amount, payment.CurrencyCode, payment.PaymentMethodSummary ?? request.PaymentMethodSummary,
                invoice.BalanceAmount, now);
        }

        if (request.StudentFeeItemId.HasValue)
        {
            var feeItem = await dbContext.StudentFeeItems
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.Id == request.StudentFeeItemId.Value && f.StudentId == request.StudentId, cancellationToken)
                ?? throw new NotFoundException(nameof(StudentFeeItem), request.StudentFeeItemId.Value);

            feeItem.RecordPayment(request.Amount);
            var receiptNo = $"PRCP-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var feePay = StudentFeePayment.Create(
                tenantId, request.StudentId, feeItem.Id, receiptNo, request.Amount,
                feeItem.CurrencyCode, request.PaymentMethodSummary, idemKey, now, request.Remarks ?? "Parent portal fee payment");

            dbContext.StudentFeePayments.Add(feePay);
            await dbContext.SaveChangesAsync(cancellationToken);

            await auditLogger.LogAsync("parent.fee_paid", nameof(StudentFeePayment), feePay.Id.ToString(),
                new { request.StudentId, feeItem.FeeCode, request.Amount, receiptNo }, tenantId, cancellationToken: cancellationToken);

            return new ParentFeePaymentReceiptDto(
                feePay.Id, request.StudentId, feePay.TransactionReference, receiptNo,
                feePay.Amount, feePay.CurrencyCode, feePay.PaymentMethod, feeItem.BalanceAmount, now);
        }

        throw new ValidationException(new Dictionary<string, string[]>
        {
            ["FeeTarget"] = ["Either FeeInvoiceId or StudentFeeItemId must be supplied."]
        });
    }

    public async Task<IReadOnlyList<ParentFacultyMessageDto>> GetFacultyMessagesAsync(
        Guid? studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var accessibleIds = (await ResolveAccessibleLinksAsync(tenantId, cancellationToken))
            .Select(l => l.StudentId)
            .ToHashSet();

        if (studentId.HasValue && !accessibleIds.Contains(studentId.Value) && !IsAdminOrFacultyManager())
        {
            throw new ForbiddenAccessException("Access denied for the requested student's parent communications.");
        }

        var query = dbContext.ParentFacultyMessages.AsNoTracking().Where(m => m.TenantId == tenantId);
        if (studentId.HasValue)
        {
            query = query.Where(m => m.StudentId == studentId.Value);
        }
        else if (!IsAdminOrFacultyManager())
        {
            query = query.Where(m => accessibleIds.Contains(m.StudentId));
        }

        var rows = await query.OrderByDescending(m => m.SentAtUtc).Take(100).ToListAsync(cancellationToken);
        var studentNames = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToDictionaryAsync(s => s.Id, s => s.FirstName + " " + s.LastName, cancellationToken);

        return rows.Select(m => new ParentFacultyMessageDto(
            m.Id, m.StudentId, studentNames.GetValueOrDefault(m.StudentId, "Student"),
            m.FacultyId, m.FacultyName, m.ParentName, m.Subject, m.MessageBody,
            m.FacultyReply, m.RepliedBy, m.RepliedAtUtc, m.Status, m.SentAtUtc)).ToList();
    }

    public async Task<ParentFacultyMessageDto> SendFacultyMessageAsync(
        CreateParentFacultyMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var link = await AssertStudentAccessAsync(tenantId, request.StudentId, requirePayPermission: false, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        var msg = ParentFacultyMessage.Create(
            tenantId, request.StudentId, ParseCurrentUserGuid() ?? link.ParentUserId,
            link.ParentName, request.FacultyId, request.FacultyName, request.Subject, request.MessageBody, now);

        dbContext.ParentFacultyMessages.Add(msg);
        await dbContext.SaveChangesAsync(cancellationToken);

        await notificationService.DispatchAsync(new DispatchNotificationRequest(
            tenantId, $"PAR-MSG-{msg.Id:N}", NotificationEventType.CollegeAnnouncement,
            NotificationChannel.InApp, NotificationPriority.Normal,
            null, currentUserService.Email ?? link.ParentEmail, request.FacultyName,
            null, $"Parent Message: {msg.Subject}", $"{msg.ParentName} sent a message regarding {link.StudentFullName}.",
            "/services/parent-portal", null, null, true), cancellationToken);

        return new ParentFacultyMessageDto(
            msg.Id, msg.StudentId, link.StudentFullName, msg.FacultyId, msg.FacultyName, msg.ParentName,
            msg.Subject, msg.MessageBody, msg.FacultyReply, msg.RepliedBy, msg.RepliedAtUtc, msg.Status, msg.SentAtUtc);
    }

    public async Task<ParentFacultyMessageDto> ReplyFacultyMessageAsync(
        Guid messageId,
        ReplyParentFacultyMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var msg = await dbContext.ParentFacultyMessages
            .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == messageId, cancellationToken)
            ?? throw new NotFoundException(nameof(ParentFacultyMessage), messageId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Faculty";
        msg.Reply(request.ReplyBody, actor, request.MarkResolved, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        var studentName = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Id == msg.StudentId)
            .Select(s => s.FirstName + " " + s.LastName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Student";

        return new ParentFacultyMessageDto(
            msg.Id, msg.StudentId, studentName, msg.FacultyId, msg.FacultyName, msg.ParentName,
            msg.Subject, msg.MessageBody, msg.FacultyReply, msg.RepliedBy, msg.RepliedAtUtc, msg.Status, msg.SentAtUtc);
    }

    public async Task<IReadOnlyList<ParentMeetingRequestDto>> GetMeetingsAsync(
        Guid? studentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var accessibleIds = (await ResolveAccessibleLinksAsync(tenantId, cancellationToken))
            .Select(l => l.StudentId)
            .ToHashSet();

        if (studentId.HasValue && !accessibleIds.Contains(studentId.Value) && !IsAdminOrFacultyManager())
        {
            throw new ForbiddenAccessException("Access denied for the requested student's parent meetings.");
        }

        var query = dbContext.ParentMeetingRequests.AsNoTracking().Where(m => m.TenantId == tenantId);
        if (studentId.HasValue)
        {
            query = query.Where(m => m.StudentId == studentId.Value);
        }
        else if (!IsAdminOrFacultyManager())
        {
            query = query.Where(m => accessibleIds.Contains(m.StudentId));
        }

        var rows = await query.OrderByDescending(m => m.PreferredDateTimeUtc).Take(100).ToListAsync(cancellationToken);
        var studentNames = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToDictionaryAsync(s => s.Id, s => s.FirstName + " " + s.LastName, cancellationToken);

        return rows.Select(m => new ParentMeetingRequestDto(
            m.Id, m.StudentId, studentNames.GetValueOrDefault(m.StudentId, "Student"),
            m.FacultyId, m.FacultyName, m.ParentName, m.Topic, m.Notes,
            m.PreferredDateTimeUtc, m.ConfirmedDateTimeUtc, m.MeetingMode, m.MeetingLocationOrLink,
            m.Status, m.ResponseNotes, m.RespondedBy, m.RespondedAtUtc)).ToList();
    }

    public async Task<ParentMeetingRequestDto> RequestMeetingAsync(
        CreateParentMeetingRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var link = await AssertStudentAccessAsync(tenantId, request.StudentId, requirePayPermission: false, cancellationToken);
        if (!link.CanRequestMeetings && !IsAdminOrFacultyManager())
        {
            throw new ForbiddenAccessException("Meeting requests are disabled for this parent link.");
        }

        var meeting = ParentMeetingRequest.Create(
            tenantId, request.StudentId, ParseCurrentUserGuid() ?? link.ParentUserId, link.ParentName,
            request.FacultyId, request.FacultyName, request.Topic, request.Notes, request.PreferredDateTimeUtc, request.MeetingMode);

        dbContext.ParentMeetingRequests.Add(meeting);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("parent.meeting_requested", nameof(ParentMeetingRequest), meeting.Id.ToString(),
            new { meeting.StudentId, meeting.FacultyName, meeting.Topic }, tenantId, cancellationToken: cancellationToken);

        return new ParentMeetingRequestDto(
            meeting.Id, meeting.StudentId, link.StudentFullName, meeting.FacultyId, meeting.FacultyName,
            meeting.ParentName, meeting.Topic, meeting.Notes, meeting.PreferredDateTimeUtc,
            meeting.ConfirmedDateTimeUtc, meeting.MeetingMode, meeting.MeetingLocationOrLink,
            meeting.Status, meeting.ResponseNotes, meeting.RespondedBy, meeting.RespondedAtUtc);
    }

    public async Task<ParentMeetingRequestDto> RespondToMeetingAsync(
        Guid meetingId,
        RespondParentMeetingRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var meeting = await dbContext.ParentMeetingRequests
            .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == meetingId, cancellationToken)
            ?? throw new NotFoundException(nameof(ParentMeetingRequest), meetingId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Faculty";
        meeting.Respond(request.Status, request.ConfirmedDateTimeUtc, request.MeetingLocationOrLink, request.ResponseNotes, actor, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        await notificationService.DispatchAsync(new DispatchNotificationRequest(
            tenantId, $"PAR-MTG-{meeting.Id:N}-{meeting.Status}", NotificationEventType.CollegeAnnouncement,
            NotificationChannel.InApp, NotificationPriority.Normal,
            meeting.ParentUserId, actor, meeting.ParentName,
            null, $"Parent Meeting {meeting.Status}", $"Your meeting request '{meeting.Topic}' is now {meeting.Status}.",
            "/services/parent-portal", null, null, true), cancellationToken);

        var studentName = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Id == meeting.StudentId)
            .Select(s => s.FirstName + " " + s.LastName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Student";

        return new ParentMeetingRequestDto(
            meeting.Id, meeting.StudentId, studentName, meeting.FacultyId, meeting.FacultyName,
            meeting.ParentName, meeting.Topic, meeting.Notes, meeting.PreferredDateTimeUtc,
            meeting.ConfirmedDateTimeUtc, meeting.MeetingMode, meeting.MeetingLocationOrLink,
            meeting.Status, meeting.ResponseNotes, meeting.RespondedBy, meeting.RespondedAtUtc);
    }

    private Guid? ParseCurrentUserGuid() =>
        Guid.TryParse(currentUserService.UserId, out var parsed) ? parsed : null;

    private bool IsAdminOrFacultyManager() =>
        currentUserService.HasPermission(Permissions.ParentPortal.Manage) ||
        currentUserService.HasPermission(Permissions.Students.Read);

    private async Task<List<ParentStudentLinkDto>> ResolveAccessibleLinksAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var courses = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var userId = ParseCurrentUserGuid();
        var email = currentUserService.Email?.Trim().ToLowerInvariant();
        var isManager = IsAdminOrFacultyManager();

        var explicitLinks = await dbContext.ParentStudentLinks.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.IsActive &&
                        (isManager || (userId != null && l.ParentUserId == userId) || (email != null && l.ParentEmail == email)))
            .ToListAsync(cancellationToken);

        var studentIds = explicitLinks.Select(l => l.StudentId).ToHashSet();
        var studentsMap = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && !s.IsDeleted)
            .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var results = new List<ParentStudentLinkDto>();
        foreach (var link in explicitLinks)
        {
            if (!studentsMap.TryGetValue(link.StudentId, out var s)) continue;
            results.Add(new ParentStudentLinkDto(
                link.Id, link.ParentUserId, link.ParentEmail, link.ParentName,
                s.Id, s.StudentIdNumber, s.FullName, courses.GetValueOrDefault(s.CourseId, "Program"),
                link.Relationship, s.AttendancePercentage, s.CumulativeGpa,
                link.CanViewAcademics, link.CanPayFees, link.CanRequestMeetings, link.IsActive));
        }

        // Also include guardian matches from SIS StudentGuardians for self-service parents
        if (email != null)
        {
            var guardianMatches = await dbContext.StudentGuardians.AsNoTracking()
                .Where(g => g.TenantId == tenantId && g.Email != null && g.Email.ToLower() == email)
                .ToListAsync(cancellationToken);

            foreach (var g in guardianMatches)
            {
                if (studentIds.Contains(g.StudentId) || !studentsMap.TryGetValue(g.StudentId, out var s)) continue;
                studentIds.Add(g.StudentId);
                results.Add(new ParentStudentLinkDto(
                    g.Id, userId ?? Guid.Empty, email, g.FullName,
                    s.Id, s.StudentIdNumber, s.FullName, courses.GetValueOrDefault(s.CourseId, "Program"),
                    g.Relationship.ToString(), s.AttendancePercentage, s.CumulativeGpa,
                    true, true, true, true));
            }
        }

        // For admin/faculty preview without explicit links, expose students so management UI is immediately usable
        if (results.Count == 0 && isManager)
        {
            foreach (var s in studentsMap.Values.Take(20))
            {
                results.Add(new ParentStudentLinkDto(
                    Guid.Empty, userId ?? Guid.Empty, email ?? "admin@college.edu", "Guardian Preview",
                    s.Id, s.StudentIdNumber, s.FullName, courses.GetValueOrDefault(s.CourseId, "Program"),
                    "Parent", s.AttendancePercentage, s.CumulativeGpa, true, true, true, true));
            }
        }

        return results;
    }

    private async Task<ParentStudentLinkDto> AssertStudentAccessAsync(
        Guid tenantId,
        Guid studentId,
        bool requirePayPermission,
        CancellationToken cancellationToken)
    {
        var links = await ResolveAccessibleLinksAsync(tenantId, cancellationToken);
        var match = links.FirstOrDefault(l => l.StudentId == studentId)
            ?? throw new ForbiddenAccessException("You do not have parent access to this student record.");

        if (requirePayPermission && !match.CanPayFees && !IsAdminOrFacultyManager())
        {
            throw new ForbiddenAccessException("Fee payment is disabled for this parent link.");
        }

        return match;
    }
}
