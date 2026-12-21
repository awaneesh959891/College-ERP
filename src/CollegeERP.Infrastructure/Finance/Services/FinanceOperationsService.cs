using System.Globalization;
using System.Text;
using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Finance.Abstractions;
using CollegeERP.Application.Finance.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Finance;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Finance.Services;

internal sealed class FinanceOperationsService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    IEmailSenderService emailSender,
    IPaymentGatewayResolver gatewayResolver,
    ITenantExecutionScope tenantExecutionScope) : IFinanceOperationsService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<FinanceDashboardDto> GetDashboardAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);

        var invoices = await dbContext.FeeInvoices.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.Status != InvoiceStatus.Voided)
            .ToListAsync(cancellationToken);

        var payments = await dbContext.FinancePayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.PaidAtUtc ?? p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var pendingRefunds = await dbContext.PaymentRefunds.AsNoTracking()
            .CountAsync(r => r.TenantId == tenantId && r.Status == RefundStatus.PendingApproval, cancellationToken);

        var totalBilled = invoices.Sum(i => i.GrandTotal);
        var totalCollectedNet = invoices.Sum(i => i.NetCollectedAmount);
        var totalOutstanding = invoices.Sum(i => i.BalanceAmount);
        var overdueInvoices = invoices.Where(i => i.BalanceAmount > 0m && i.DueDate < today).ToList();
        var totalOverdue = overdueInvoices.Sum(i => i.BalanceAmount);
        var totalConcessions = invoices.Sum(i => i.DiscountTotal);
        var totalRefunded = invoices.Sum(i => i.RefundedAmount);
        var collectionRate = totalBilled > 0m ? Math.Round(totalCollectedNet / totalBilled * 100m, 1) : 100m;

        var settledPayments = payments
            .Where(p => p.Status is PaymentStatus.Verified or PaymentStatus.Captured or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded)
            .ToList();

        var trendMonths = Enumerable.Range(-5, 6)
            .Select(offset =>
            {
                var dt = new DateOnly(today.Year, today.Month, 1).AddMonths(offset);
                var billed = invoices.Where(i => i.IssueDate.Year == dt.Year && i.IssueDate.Month == dt.Month).Sum(i => i.GrandTotal);
                var collected = settledPayments.Where(p => p.PaidAtUtc.HasValue && p.PaidAtUtc.Value.Year == dt.Year && p.PaidAtUtc.Value.Month == dt.Month).Sum(p => p.Amount);
                var refunded = settledPayments.Where(p => p.PaidAtUtc.HasValue && p.PaidAtUtc.Value.Year == dt.Year && p.PaidAtUtc.Value.Month == dt.Month).Sum(p => p.RefundedAmount);
                return new RevenueTrendPointDto(dt.ToString("MMM yyyy", CultureInfo.InvariantCulture), billed, collected, refunded);
            })
            .ToList();

        var channelBreakdown = settledPayments
            .GroupBy(p => p.Channel.ToString())
            .Select(g => new ChannelBreakdownSliceDto(g.Key, g.Count(), g.Sum(x => x.Amount - x.RefundedAmount)))
            .OrderByDescending(c => c.TotalAmount)
            .ToList();

        var recentMapped = await MapPaymentsAsync(tenantId, payments.Take(10).ToList(), cancellationToken);
        var currency = invoices.FirstOrDefault()?.CurrencyCode ?? "INR";

        return new FinanceDashboardDto(
            tenantId,
            college?.Name ?? "College Tenant",
            currency,
            totalBilled,
            totalCollectedNet,
            totalOutstanding,
            totalOverdue,
            totalConcessions,
            totalRefunded,
            collectionRate,
            invoices.Count,
            overdueInvoices.Count,
            payments.Count(p => p.Status == PaymentStatus.PendingVerification),
            pendingRefunds,
            trendMonths,
            channelBreakdown,
            recentMapped);
    }

    public async Task<PagedResponse<FeeInvoiceListItemDto>> GetInvoicesAsync(
        InvoiceFilterRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var selfStudentId = enforceSelfStudentScope ? await ResolveCurrentStudentIdAsync(tenantId, cancellationToken) : null;
        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);

        var query = dbContext.FeeInvoices.AsNoTracking().Where(i => i.TenantId == tenantId);
        if (selfStudentId.HasValue)
        {
            query = query.Where(i => i.StudentId == selfStudentId.Value);
        }
        else if (enforceSelfStudentScope)
        {
            return new PagedResponse<FeeInvoiceListItemDto>([], 0, request.PageNumber, request.PageSize);
        }
        else if (request.StudentId.HasValue)
        {
            query = query.Where(i => i.StudentId == request.StudentId.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(i => i.Status == request.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            var matchingStudentIds = await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId &&
                            (s.StudentIdNumber.ToLower().Contains(term) || s.FullName.ToLower().Contains(term)))
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);

            query = query.Where(i => i.InvoiceNumber.ToLower().Contains(term) || matchingStudentIds.Contains(i.StudentId));
        }

        query = (request.SortBy?.ToLowerInvariant(), request.SortDescending) switch
        {
            ("duedate", true) => query.OrderByDescending(i => i.DueDate),
            ("duedate", false) => query.OrderBy(i => i.DueDate),
            ("amount", true) => query.OrderByDescending(i => i.GrandTotal),
            ("amount", false) => query.OrderBy(i => i.GrandTotal),
            (_, false) => query.OrderBy(i => i.IssueDate).ThenBy(i => i.InvoiceNumber),
            _ => query.OrderByDescending(i => i.IssueDate).ThenByDescending(i => i.CreatedAtUtc)
        };

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        var mapped = await MapInvoicesAsync(tenantId, items, today, cancellationToken);
        return new PagedResponse<FeeInvoiceListItemDto>(mapped, total, page, size);
    }

    public async Task<FeeInvoiceDetailDto> GetInvoiceDetailAsync(
        Guid invoiceId,
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var invoice = await dbContext.FeeInvoices.AsNoTracking()
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(FeeInvoice), invoiceId);

        if (enforceSelfStudentScope)
        {
            var selfStudentId = await ResolveCurrentStudentIdAsync(tenantId, cancellationToken);
            if (!selfStudentId.HasValue || invoice.StudentId != selfStudentId.Value)
            {
                throw new ForbiddenAccessException("You can only view your own student fee invoices.");
            }
        }

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var header = (await MapInvoicesAsync(tenantId, [invoice], today, cancellationToken))[0];
        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var student = await dbContext.Students.AsNoTracking().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == invoice.StudentId, cancellationToken);

        var lines = await dbContext.FeeInvoiceLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.FeeInvoiceId == invoice.Id)
            .Select(l => new FeeInvoiceLineDto(l.Id, l.ComponentCode, l.Description, l.Category, l.BaseAmount, l.TaxRatePercent, l.TaxAmount, l.LineTotal))
            .ToListAsync(cancellationToken);

        var installments = await dbContext.FeeInstallments.AsNoTracking()
            .Where(ins => ins.TenantId == tenantId && ins.FeeInvoiceId == invoice.Id)
            .OrderBy(ins => ins.SequenceNumber)
            .Select(ins => new FeeInstallmentDto(
                ins.Id, ins.SequenceNumber, ins.Title, ins.DueDate,
                ins.ScheduledAmount, ins.PaidAmount, ins.LateFeeAmount, ins.RemainingAmount, ins.Status))
            .ToListAsync(cancellationToken);

        var paymentRows = await dbContext.FinancePayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.FeeInvoiceId == invoice.Id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var payments = await MapPaymentsAsync(tenantId, paymentRows, cancellationToken);

        var concessionRows = await dbContext.StudentConcessionAwards.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.StudentFeeAssignmentId == invoice.StudentFeeAssignmentId)
            .OrderByDescending(a => a.AwardedAtUtc)
            .ToListAsync(cancellationToken);
        var concessions = concessionRows.Select(a => new StudentConcessionAwardDto(
            a.Id, a.StudentId, student?.StudentIdNumber ?? "STU", student?.FullName ?? "Student",
            a.StudentFeeAssignmentId, a.SchemeId, a.SchemeName, a.Kind, a.DiscountAmount,
            a.AwardedBy, a.AwardedAtUtc, a.Justification)).ToList();

        return new FeeInvoiceDetailDto(
            header,
            college?.Name ?? "CollegeERP Institution",
            student?.Email,
            invoice.BillingAddress,
            invoice.Notes,
            lines,
            installments,
            payments,
            concessions);
    }

    public async Task<PagedResponse<FinancePaymentDto>> GetPaymentsAsync(
        PaymentFilterRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var selfStudentId = enforceSelfStudentScope ? await ResolveCurrentStudentIdAsync(tenantId, cancellationToken) : null;
        var query = dbContext.FinancePayments.AsNoTracking().Where(p => p.TenantId == tenantId);

        if (selfStudentId.HasValue)
        {
            query = query.Where(p => p.StudentId == selfStudentId.Value);
        }
        else if (enforceSelfStudentScope)
        {
            return new PagedResponse<FinancePaymentDto>([], 0, request.PageNumber, request.PageSize);
        }
        else if (request.StudentId.HasValue)
        {
            query = query.Where(p => p.StudentId == request.StudentId.Value);
        }

        if (request.FeeInvoiceId.HasValue) query = query.Where(p => p.FeeInvoiceId == request.FeeInvoiceId.Value);
        if (request.Status.HasValue) query = query.Where(p => p.Status == request.Status.Value);
        if (request.Channel.HasValue) query = query.Where(p => p.Channel == request.Channel.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.PaymentNumber.ToLower().Contains(term) ||
                (p.ReceiptNumber != null && p.ReceiptNumber.ToLower().Contains(term)) ||
                (p.ProviderTransactionId != null && p.ProviderTransactionId.ToLower().Contains(term)));
        }

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(p => p.CreatedAtUtc).Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        var mapped = await MapPaymentsAsync(tenantId, rows, cancellationToken);
        return new PagedResponse<FinancePaymentDto>(mapped, total, page, size);
    }

    public async Task<OnlineCheckoutSessionDto> InitiateOnlinePaymentAsync(
        InitiateOnlinePaymentRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var idempotencyKey = request.IdempotencyKey.Trim();
        var existing = await dbContext.FinancePayments.AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            var mappedExisting = (await MapPaymentsAsync(tenantId, [existing], cancellationToken))[0];
            var providerExisting = gatewayResolver.Resolve(existing.ProviderName);
            var existingOrderId = existing.ProviderOrderId ?? existing.PaymentNumber;
            return new OnlineCheckoutSessionDto(
                mappedExisting,
                providerExisting.ProviderName,
                existingOrderId,
                $"/finance/operations?checkoutOrder={Uri.EscapeDataString(existingOrderId)}&payment={Uri.EscapeDataString(existing.PaymentNumber)}",
                dateTimeProvider.UtcNow.AddMinutes(30),
                ReturnedFromIdempotencyCache: true);
        }

        var invoice = await dbContext.FeeInvoices
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == request.FeeInvoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(FeeInvoice), request.FeeInvoiceId);

        if (enforceSelfStudentScope)
        {
            var selfStudentId = await ResolveCurrentStudentIdAsync(tenantId, cancellationToken);
            if (!selfStudentId.HasValue || invoice.StudentId != selfStudentId.Value)
            {
                throw new ForbiddenAccessException("You can only pay your own student fee invoices.");
            }
        }

        if (invoice.Status == InvoiceStatus.Voided)
        {
            throw AttendanceHelper.RuleViolation("Cannot initiate payment for a voided invoice.");
        }

        if (request.Amount > invoice.BalanceAmount + 0.01m)
        {
            throw AttendanceHelper.RuleViolation($"Payment amount ({request.Amount:0.00}) exceeds remaining invoice balance ({invoice.BalanceAmount:0.00}).");
        }

        var student = await dbContext.Students.AsNoTracking().FirstAsync(s => s.TenantId == tenantId && s.Id == invoice.StudentId, cancellationToken);
        var provider = gatewayResolver.Resolve(request.ProviderName);
        var now = dateTimeProvider.UtcNow;
        var paySeq = await dbContext.FinancePayments.IgnoreQueryFilters().CountAsync(p => p.TenantId == tenantId, cancellationToken) + 1;
        var paymentNumber = $"PAY-{now:yyyyMM}-{paySeq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        var session = await provider.CreateCheckoutSessionAsync(
            new GatewayCheckoutRequest(
                tenantId,
                paymentNumber,
                idempotencyKey,
                request.Amount,
                invoice.CurrencyCode,
                student.FullName,
                student.Email,
                invoice.InvoiceNumber,
                request.ReturnUrl),
            cancellationToken);

        var payment = FinancePayment.InitiateOnline(
            tenantId,
            invoice.StudentId,
            invoice.Id,
            request.FeeInstallmentId,
            paymentNumber,
            idempotencyKey,
            session.ProviderName,
            session.ProviderOrderId,
            request.Amount,
            invoice.CurrencyCode,
            request.Notes);

        dbContext.FinancePayments.Add(payment);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.payment.online_initiated", nameof(FinancePayment), payment.Id.ToString(), new { payment.PaymentNumber, session.ProviderOrderId, payment.Amount }, tenantId, cancellationToken: cancellationToken);

        var mapped = (await MapPaymentsAsync(tenantId, [payment], cancellationToken))[0];
        return new OnlineCheckoutSessionDto(
            mapped,
            session.ProviderName,
            session.ProviderOrderId,
            session.CheckoutUrl,
            session.ExpiresAtUtc,
            ReturnedFromIdempotencyCache: false);
    }

    public async Task<FinancePaymentDto> RecordOfflinePaymentAsync(
        RecordOfflinePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var idempotencyKey = request.IdempotencyKey.Trim();
        var existing = await dbContext.FinancePayments.AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return (await MapPaymentsAsync(tenantId, [existing], cancellationToken))[0];
        }

        var invoice = await dbContext.FeeInvoices
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == request.FeeInvoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(FeeInvoice), request.FeeInvoiceId);

        if (invoice.Status == InvoiceStatus.Voided)
        {
            throw AttendanceHelper.RuleViolation("Cannot record payment for a voided invoice.");
        }

        if (request.Amount > invoice.BalanceAmount + 0.01m)
        {
            throw AttendanceHelper.RuleViolation($"Payment amount ({request.Amount:0.00}) exceeds remaining invoice balance ({invoice.BalanceAmount:0.00}).");
        }

        var now = dateTimeProvider.UtcNow;
        var paidAt = request.PaidAtUtc ?? now;
        var actor = currentUserService.Email ?? "accountant@collegeerp.local";
        var paySeq = await dbContext.FinancePayments.IgnoreQueryFilters().CountAsync(p => p.TenantId == tenantId, cancellationToken) + 1;
        var paymentNumber = $"PAY-{now:yyyyMM}-{paySeq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        string? receiptNo = null;
        string? verificationHash = null;
        if (request.VerifyImmediately)
        {
            var rctSeq = await dbContext.FinancePayments.IgnoreQueryFilters().CountAsync(p => p.TenantId == tenantId && p.ReceiptNumber != null, cancellationToken) + 1;
            receiptNo = $"RCT-{now:yyyyMM}-{rctSeq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
            verificationHash = AttendanceHelper.ComputeSha256($"{tenantId}|{invoice.InvoiceNumber}|{paymentNumber}|{receiptNo}|{request.Amount:0.00}|{paidAt:O}");
        }

        var payment = FinancePayment.CreateOffline(
            tenantId,
            invoice.StudentId,
            invoice.Id,
            request.FeeInstallmentId,
            paymentNumber,
            idempotencyKey,
            request.Channel,
            request.ExternalReference,
            request.PaymentMethodSummary,
            request.Amount,
            invoice.CurrencyCode,
            paidAt,
            request.VerifyImmediately,
            receiptNo,
            verificationHash,
            actor,
            request.Notes);

        dbContext.FinancePayments.Add(payment);

        if (request.VerifyImmediately)
        {
            await ApplySettledPaymentSideEffectsAsync(tenantId, payment, invoice, FinanceLedgerHelper.CashBankAccountCode, actor, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.payment.offline_recorded", nameof(FinancePayment), payment.Id.ToString(), new { payment.PaymentNumber, payment.Status, payment.Amount }, tenantId, cancellationToken: cancellationToken);

        return (await MapPaymentsAsync(tenantId, [payment], cancellationToken))[0];
    }

    public async Task<FinancePaymentDto> VerifyOfflinePaymentAsync(
        Guid paymentId,
        VerifyOfflinePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var payment = await dbContext.FinancePayments
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancePayment), paymentId);

        var invoice = await dbContext.FeeInvoices
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == payment.FeeInvoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(FeeInvoice), payment.FeeInvoiceId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "accountant@collegeerp.local";
        var rctSeq = await dbContext.FinancePayments.IgnoreQueryFilters().CountAsync(p => p.TenantId == tenantId && p.ReceiptNumber != null, cancellationToken) + 1;
        var receiptNo = $"RCT-{now:yyyyMM}-{rctSeq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var hash = AttendanceHelper.ComputeSha256($"{tenantId}|{invoice.InvoiceNumber}|{payment.PaymentNumber}|{receiptNo}|{payment.Amount:0.00}|{now:O}");

        payment.MarkVerified(receiptNo, hash, actor, now, request.Remarks);
        await ApplySettledPaymentSideEffectsAsync(tenantId, payment, invoice, FinanceLedgerHelper.CashBankAccountCode, actor, now, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.payment.verified", nameof(FinancePayment), payment.Id.ToString(), new { payment.PaymentNumber, receiptNo }, tenantId, cancellationToken: cancellationToken);

        return (await MapPaymentsAsync(tenantId, [payment], cancellationToken))[0];
    }

    public async Task<WebhookProcessingResultDto> ProcessWebhookAsync(
        string providerName,
        string rawBody,
        string? signatureHeader,
        string? timestampHeader,
        CancellationToken cancellationToken = default)
    {
        var provider = gatewayResolver.Resolve(providerName);
        if (!provider.VerifyWebhookSignature(rawBody, signatureHeader, timestampHeader))
        {
            await auditLogger.LogAsync("finance.webhook.signature_rejected", nameof(PaymentWebhookEvent), provider.ProviderName, new { providerName, reason = "Invalid HMAC signature or stale timestamp" }, cancellationToken: cancellationToken);
            throw new ForbiddenAccessException("Invalid or expired payment webhook signature.");
        }

        PaymentWebhookPayloadDto? payload;
        try
        {
            payload = JsonSerializer.Deserialize<PaymentWebhookPayloadDto>(rawBody, JsonOptions);
        }
        catch (JsonException)
        {
            throw AttendanceHelper.RuleViolation("Malformed payment webhook JSON payload.");
        }

        if (payload is null || string.IsNullOrWhiteSpace(payload.EventId) || string.IsNullOrWhiteSpace(payload.ProviderOrderId))
        {
            throw AttendanceHelper.RuleViolation("Webhook payload requires eventId and providerOrderId.");
        }

        using var _ = tenantExecutionScope.BeginPlatformScope();

        var existingEvent = await dbContext.PaymentWebhookEvents.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(e => e.ProviderName == provider.ProviderName && e.ExternalEventId == payload.EventId && !e.IsDeleted, cancellationToken);
        if (existingEvent is not null)
        {
            string? existingReceipt = null;
            if (existingEvent.RelatedPaymentId.HasValue)
            {
                existingReceipt = await dbContext.FinancePayments.IgnoreQueryFilters().AsNoTracking()
                    .Where(p => p.Id == existingEvent.RelatedPaymentId.Value)
                    .Select(p => p.ReceiptNumber)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            return new WebhookProcessingResultDto(
                provider.ProviderName,
                payload.EventId,
                existingEvent.ProcessingStatus,
                DuplicateIgnored: true,
                existingEvent.RelatedPaymentId,
                existingReceipt);
        }

        var payment = await dbContext.FinancePayments.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.ProviderName == provider.ProviderName && p.ProviderOrderId == payload.ProviderOrderId && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException($"Payment with provider order '{payload.ProviderOrderId}'", payload.ProviderOrderId);

        var now = dateTimeProvider.UtcNow;
        var payloadHash = AttendanceHelper.ComputeSha256(rawBody);
        var eventType = payload.EventType.Trim().ToLowerInvariant();

        if (eventType is "payment.captured" or "payment.succeeded" or "charge.succeeded")
        {
            if (Math.Abs(payload.Amount - payment.Amount) > 0.01m)
            {
                dbContext.PaymentWebhookEvents.Add(PaymentWebhookEvent.Create(
                    payment.TenantId, provider.ProviderName, payload.EventId, payload.EventType, true,
                    payloadHash, "AmountMismatch", payment.Id,
                    $"Webhook amount {payload.Amount:0.00} mismatched expected {payment.Amount:0.00}.", now));
                await dbContext.SaveChangesAsync(cancellationToken);
                throw AttendanceHelper.RuleViolation("Webhook settled amount does not match payment record.");
            }

            var invoice = await dbContext.FeeInvoices.IgnoreQueryFilters()
                .FirstOrDefaultAsync(i => i.TenantId == payment.TenantId && i.Id == payment.FeeInvoiceId && !i.IsDeleted, cancellationToken)
                ?? throw new NotFoundException(nameof(FeeInvoice), payment.FeeInvoiceId);

            if (payment.Status is PaymentStatus.Initiated or PaymentStatus.PendingVerification)
            {
                var rctSeq = await dbContext.FinancePayments.IgnoreQueryFilters().CountAsync(p => p.TenantId == payment.TenantId && p.ReceiptNumber != null, cancellationToken) + 1;
                var receiptNo = $"RCT-{now:yyyyMM}-{rctSeq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
                var hash = AttendanceHelper.ComputeSha256($"{payment.TenantId}|{invoice.InvoiceNumber}|{payment.PaymentNumber}|{receiptNo}|{payment.Amount:0.00}|{now:O}");

                payment.MarkCaptured(payload.ProviderTransactionId, payload.MethodSummary ?? "Hosted Checkout", receiptNo, hash, now);
                payment.SetReconciliationStatus(ReconciliationStatus.Matched, now);

                await ApplySettledPaymentSideEffectsAsync(
                    payment.TenantId, payment, invoice, FinanceLedgerHelper.GatewayClearingAccountCode, $"Webhook:{provider.ProviderName}", now, cancellationToken);
            }

            dbContext.PaymentWebhookEvents.Add(PaymentWebhookEvent.Create(
                payment.TenantId, provider.ProviderName, payload.EventId, payload.EventType, true,
                payloadHash, "Captured", payment.Id, null, now));
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogger.LogAsync("finance.webhook.payment_captured", nameof(FinancePayment), payment.Id.ToString(), new { payload.EventId, payload.ProviderTransactionId, payment.ReceiptNumber }, payment.TenantId, actorOverride: $"Webhook:{provider.ProviderName}", cancellationToken: cancellationToken);

            return new WebhookProcessingResultDto(provider.ProviderName, payload.EventId, "Captured", false, payment.Id, payment.ReceiptNumber);
        }

        payment.MarkFailed(payload.FailureReason);
        dbContext.PaymentWebhookEvents.Add(PaymentWebhookEvent.Create(
            payment.TenantId, provider.ProviderName, payload.EventId, payload.EventType, true,
            payloadHash, "Failed", payment.Id, payload.FailureReason, now));
        await dbContext.SaveChangesAsync(cancellationToken);

        return new WebhookProcessingResultDto(provider.ProviderName, payload.EventId, "Failed", false, payment.Id, null);
    }

    public async Task<PaymentReceiptDto> GetPaymentReceiptAsync(
        Guid paymentId,
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var payment = await dbContext.FinancePayments.AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancePayment), paymentId);

        if (enforceSelfStudentScope)
        {
            var selfStudentId = await ResolveCurrentStudentIdAsync(tenantId, cancellationToken);
            if (!selfStudentId.HasValue || payment.StudentId != selfStudentId.Value)
            {
                throw new ForbiddenAccessException("You can only view your own payment receipts.");
            }
        }

        if (string.IsNullOrWhiteSpace(payment.ReceiptNumber))
        {
            throw AttendanceHelper.RuleViolation("Receipt is available only after payment verification or capture.");
        }

        var invoice = await dbContext.FeeInvoices.AsNoTracking().FirstAsync(i => i.TenantId == tenantId && i.Id == payment.FeeInvoiceId, cancellationToken);
        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var student = await dbContext.Students.AsNoTracking().FirstAsync(s => s.TenantId == tenantId && s.Id == payment.StudentId, cancellationToken);
        var courseName = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId && c.Id == student.CourseId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken);
        var lines = await dbContext.FeeInvoiceLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.FeeInvoiceId == invoice.Id)
            .Select(l => new FeeInvoiceLineDto(l.Id, l.ComponentCode, l.Description, l.Category, l.BaseAmount, l.TaxRatePercent, l.TaxAmount, l.LineTotal))
            .ToListAsync(cancellationToken);

        return new PaymentReceiptDto(
            payment.Id,
            payment.ReceiptNumber,
            payment.PaymentNumber,
            invoice.InvoiceNumber,
            college?.Name ?? "CollegeERP Institution",
            student.StudentIdNumber,
            student.FullName,
            courseName,
            payment.Channel,
            payment.ProviderName,
            payment.ProviderTransactionId,
            payment.PaymentMethodSummary,
            payment.Amount,
            payment.RefundedAmount,
            payment.CurrencyCode,
            payment.PaidAtUtc ?? payment.VerifiedAtUtc ?? payment.CreatedAtUtc,
            payment.VerifiedBy,
            payment.VerificationHash ?? string.Empty,
            lines);
    }

    public async Task<IReadOnlyList<PaymentRefundDto>> GetRefundsAsync(
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.PaymentRefunds.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (enforceSelfStudentScope)
        {
            var selfStudentId = await ResolveCurrentStudentIdAsync(tenantId, cancellationToken);
            if (!selfStudentId.HasValue) return [];
            query = query.Where(r => r.StudentId == selfStudentId.Value);
        }

        var rows = await query.OrderByDescending(r => r.RequestedAtUtc).ToListAsync(cancellationToken);
        return await MapRefundsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<PaymentRefundDto> SubmitRefundRequestAsync(
        RefundRequestCommand request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var payment = await dbContext.FinancePayments
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == request.FinancePaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancePayment), request.FinancePaymentId);

        if (enforceSelfStudentScope)
        {
            var selfStudentId = await ResolveCurrentStudentIdAsync(tenantId, cancellationToken);
            if (!selfStudentId.HasValue || payment.StudentId != selfStudentId.Value)
            {
                throw new ForbiddenAccessException("You can only submit refund requests for your own payments.");
            }
        }

        if (payment.Status is not (PaymentStatus.Captured or PaymentStatus.Verified or PaymentStatus.PartiallyRefunded))
        {
            throw AttendanceHelper.RuleViolation("Only verified or captured payments are eligible for refunds.");
        }

        var pendingAmounts = await dbContext.PaymentRefunds
            .Where(r => r.TenantId == tenantId && r.FinancePaymentId == payment.Id && r.Status == RefundStatus.PendingApproval)
            .Select(r => r.Amount)
            .ToListAsync(cancellationToken);
        var pendingExisting = pendingAmounts.Sum();

        if (request.Amount > payment.RefundableAmount - pendingExisting + 0.01m)
        {
            throw AttendanceHelper.RuleViolation($"Requested refund exceeds remaining refundable balance ({payment.RefundableAmount - pendingExisting:0.00}).");
        }

        var now = dateTimeProvider.UtcNow;
        var seq = await dbContext.PaymentRefunds.IgnoreQueryFilters().CountAsync(r => r.TenantId == tenantId, cancellationToken) + 1;
        var refundNo = $"RFD-{now:yyyyMM}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        var refund = PaymentRefund.Create(
            tenantId,
            payment.Id,
            payment.StudentId,
            refundNo,
            request.Amount,
            request.Reason,
            currentUserService.Email ?? "student@collegeerp.local",
            now);

        dbContext.PaymentRefunds.Add(refund);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.refund.requested", nameof(PaymentRefund), refund.Id.ToString(), new { refundNo, payment.PaymentNumber, refund.Amount }, tenantId, cancellationToken: cancellationToken);

        return (await MapRefundsAsync(tenantId, [refund], cancellationToken))[0];
    }

    public async Task<PaymentRefundDto> ReviewRefundRequestAsync(
        Guid refundId,
        ReviewRefundRequestCommand request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var refund = await dbContext.PaymentRefunds
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == refundId, cancellationToken)
            ?? throw new NotFoundException(nameof(PaymentRefund), refundId);

        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var actor = currentUserService.Email ?? "finance.approver@collegeerp.local";

        if (!request.Approve)
        {
            refund.Reject(actor, now, request.ReviewerNotes);
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogger.LogAsync("finance.refund.rejected", nameof(PaymentRefund), refund.Id.ToString(), new { refund.RefundNumber }, tenantId, cancellationToken: cancellationToken);
            return (await MapRefundsAsync(tenantId, [refund], cancellationToken))[0];
        }

        var payment = await dbContext.FinancePayments
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == refund.FinancePaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancePayment), refund.FinancePaymentId);

        var invoice = await dbContext.FeeInvoices
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == payment.FeeInvoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(FeeInvoice), payment.FeeInvoiceId);

        var assignment = await dbContext.StudentFeeAssignments
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == invoice.StudentFeeAssignmentId, cancellationToken);

        string providerRefundRef;
        if (payment.Channel == PaymentChannel.OnlineGateway)
        {
            var provider = gatewayResolver.Resolve(payment.ProviderName);
            var gwRes = await provider.IssueRefundAsync(
                new GatewayRefundRequest(
                    payment.ProviderOrderId ?? payment.PaymentNumber,
                    payment.ProviderTransactionId ?? payment.PaymentNumber,
                    refund.Amount,
                    payment.CurrencyCode,
                    refund.Reason),
                cancellationToken);
            if (!gwRes.Succeeded)
            {
                throw AttendanceHelper.RuleViolation(gwRes.ErrorMessage ?? "Payment gateway declined refund issuance.");
            }
            providerRefundRef = gwRes.ProviderRefundReference;
        }
        else
        {
            providerRefundRef = $"OFFLINE-RFD-{refund.RefundNumber}";
        }

        refund.ApproveAndProcess(actor, now, request.ReviewerNotes, providerRefundRef);
        payment.ApplyRefund(refund.Amount);
        invoice.ApplyRefund(refund.Amount, today);
        assignment?.ApplyRefund(refund.Amount);

        var creditAccountCode = payment.Channel == PaymentChannel.OnlineGateway
            ? FinanceLedgerHelper.GatewayClearingAccountCode
            : FinanceLedgerHelper.CashBankAccountCode;

        await FinanceLedgerHelper.PostBalancedEntryAsync(
            dbContext,
            tenantId,
            today,
            "PaymentRefund",
            refund.Id,
            $"Approved refund {refund.RefundNumber} against payment {payment.PaymentNumber}",
            [
                (FinanceLedgerHelper.AccountsReceivableCode, LedgerEntryDirection.Debit, refund.Amount, $"Reversal for {invoice.InvoiceNumber}"),
                (creditAccountCode, LedgerEntryDirection.Credit, refund.Amount, providerRefundRef)
            ],
            actor,
            now,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.refund.processed", nameof(PaymentRefund), refund.Id.ToString(), new { refund.RefundNumber, providerRefundRef, refund.Amount }, tenantId, cancellationToken: cancellationToken);

        return (await MapRefundsAsync(tenantId, [refund], cancellationToken))[0];
    }

    public async Task<PagedResponse<OutstandingDueRowDto>> GetOutstandingDuesAsync(
        OutstandingDuesFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var query = dbContext.FeeInvoices.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Voided);

        if (request.OverdueOnly)
        {
            query = query.Where(i => i.DueDate < today);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            var matchingStuIds = await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && (s.StudentIdNumber.ToLower().Contains(term) || s.FullName.ToLower().Contains(term)))
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);

            query = query.Where(i => i.InvoiceNumber.ToLower().Contains(term) || matchingStuIds.Contains(i.StudentId));
        }

        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var matchingCandidates = await query.OrderBy(i => i.DueDate).ToListAsync(cancellationToken);
        var unpaidRows = matchingCandidates.Where(i => i.BalanceAmount > 0m).ToList();
        var total = unpaidRows.Count;
        var rows = unpaidRows.Skip((page - 1) * size).Take(size).ToList();

        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var invIds = rows.Select(r => r.Id).ToArray();
        var lastReminders = await dbContext.FeeReminderLogs.AsNoTracking()
            .Where(l => l.TenantId == tenantId && invIds.Contains(l.FeeInvoiceId))
            .GroupBy(l => l.FeeInvoiceId)
            .Select(g => new { InvoiceId = g.Key, LastSent = g.Max(x => x.SentAtUtc) })
            .ToDictionaryAsync(x => x.InvoiceId, x => (DateTimeOffset?)x.LastSent, cancellationToken);

        var mapped = rows.Select(i =>
        {
            students.TryGetValue(i.StudentId, out var st);
            var daysOverdue = i.DueDate < today ? today.DayNumber - i.DueDate.DayNumber : 0;
            return new OutstandingDueRowDto(
                i.Id, i.InvoiceNumber, i.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                st?.Email,
                st is not null ? courses.GetValueOrDefault(st.CourseId) : null,
                i.IssueDate, i.DueDate, daysOverdue,
                i.GrandTotal, i.NetCollectedAmount, i.BalanceAmount, i.CurrencyCode,
                daysOverdue > 0 ? InvoiceStatus.Overdue : i.Status,
                lastReminders.GetValueOrDefault(i.Id));
        }).ToList();

        return new PagedResponse<OutstandingDueRowDto>(mapped, total, page, size);
    }

    public async Task<IReadOnlyList<FeeReminderLogDto>> GetReminderLogsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await dbContext.FeeReminderLogs.AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.SentAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        return await MapReminderLogsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<IReadOnlyList<FeeReminderLogDto>> SendFeeRemindersAsync(
        SendFeeRemindersRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "finance@collegeerp.local";
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        var invoicesQuery = dbContext.FeeInvoices
            .Where(i => i.TenantId == tenantId && i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Voided);

        if (request.InvoiceIds is { Count: > 0 })
        {
            invoicesQuery = invoicesQuery.Where(i => request.InvoiceIds.Contains(i.Id));
        }
        else
        {
            invoicesQuery = invoicesQuery.Where(i => i.DueDate <= today.AddDays(7));
        }

        var invoices = (await invoicesQuery.ToListAsync(cancellationToken))
            .Where(i => i.BalanceAmount > 0m)
            .ToList();
        var stuIds = invoices.Select(i => i.StudentId).Distinct().ToArray();
        var students = await dbContext.Students.Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var createdLogs = new List<FeeReminderLog>();
        foreach (var inv in invoices)
        {
            if (!students.TryGetValue(inv.StudentId, out var st)) continue;

            var subject = string.IsNullOrWhiteSpace(request.CustomSubject)
                ? $"Fee Payment Reminder: Invoice {inv.InvoiceNumber}"
                : request.CustomSubject.Trim();
            var message = string.IsNullOrWhiteSpace(request.CustomMessage)
                ? $"Dear {st.FullName}, an amount of {inv.CurrencyCode} {inv.BalanceAmount:0.00} for invoice {inv.InvoiceNumber} is due on {inv.DueDate:yyyy-MM-dd}."
                : request.CustomMessage.Trim();

            var email = st.Email;
            if (request.Channel is ReminderChannel.Email or ReminderChannel.Both && !string.IsNullOrWhiteSpace(email))
            {
                await emailSender.SendEmailAsync(email, subject, $"<p>{message}</p>", message, cancellationToken);
            }

            if (request.Channel is ReminderChannel.PortalNotice or ReminderChannel.Both)
            {
                dbContext.StudentCommunications.Add(StudentCommunication.Create(
                    tenantId, st.Id, CommunicationChannel.PortalNotification,
                    subject, message, email ?? st.StudentIdNumber, actor, now));
            }

            var log = FeeReminderLog.Create(tenantId, st.Id, inv.Id, request.Channel, inv.BalanceAmount, subject, message, actor, now);
            dbContext.FeeReminderLogs.Add(log);
            createdLogs.Add(log);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.reminders.sent", nameof(FeeReminderLog), tenantId.ToString(), new { Count = createdLogs.Count, request.Channel }, tenantId, cancellationToken: cancellationToken);

        return await MapReminderLogsAsync(tenantId, createdLogs, cancellationToken);
    }

    public async Task<PaymentReconciliationSummaryDto> RunReconciliationAsync(
        RunReconciliationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var paymentsQuery = dbContext.FinancePayments.Where(p => p.TenantId == tenantId && p.Channel == PaymentChannel.OnlineGateway);
        if (!string.IsNullOrWhiteSpace(request.ProviderName))
        {
            var pn = request.ProviderName.Trim();
            paymentsQuery = paymentsQuery.Where(p => p.ProviderName == pn);
        }

        var payments = await paymentsQuery.OrderByDescending(p => p.CreatedAtUtc).ToListAsync(cancellationToken);
        var items = new List<ReconciliationItemDto>();

        foreach (var payment in payments)
        {
            var provider = gatewayResolver.Resolve(payment.ProviderName);
            var expectedStatus = payment.Status switch
            {
                PaymentStatus.Captured or PaymentStatus.Verified => "Captured",
                PaymentStatus.Failed => "Failed",
                PaymentStatus.Refunded or PaymentStatus.PartiallyRefunded => "Refunded",
                _ => "Pending"
            };

            var settlement = await provider.FetchSettlementStatusAsync(
                payment.ProviderOrderId ?? payment.PaymentNumber,
                payment.Amount,
                expectedStatus,
                cancellationToken);

            ReconciliationStatus reconStatus;
            string note;

            if (payment.Status == PaymentStatus.Initiated)
            {
                reconStatus = ReconciliationStatus.Unreconciled;
                note = "Awaiting gateway checkout completion webhook.";
            }
            else if (Math.Abs(settlement.SettledAmount - payment.Amount) <= 0.01m)
            {
                reconStatus = ReconciliationStatus.Matched;
                note = "Settled amount matches gateway report.";
            }
            else
            {
                reconStatus = ReconciliationStatus.Discrepancy;
                note = $"Amount mismatch: ERP {payment.Amount:0.00} vs Gateway {settlement.SettledAmount:0.00}.";
            }

            payment.SetReconciliationStatus(reconStatus, now);
            items.Add(new ReconciliationItemDto(
                payment.Id, payment.PaymentNumber, payment.ProviderOrderId, payment.ProviderTransactionId ?? settlement.ProviderTransactionId,
                payment.Amount, settlement.SettledAmount, payment.Status, settlement.ProviderStatus, reconStatus, note));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.reconciliation.executed", nameof(FinancePayment), tenantId.ToString(), new { Checked = items.Count }, tenantId, cancellationToken: cancellationToken);

        return new PaymentReconciliationSummaryDto(
            now,
            items.Count,
            items.Count(i => i.ReconciliationStatus == ReconciliationStatus.Matched),
            items.Count(i => i.ReconciliationStatus == ReconciliationStatus.Discrepancy),
            items.Count(i => i.ReconciliationStatus == ReconciliationStatus.Unreconciled),
            items);
    }

    public async Task<IReadOnlyList<LedgerAccountDto>> GetLedgerAccountsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var trial = await GetTrialBalanceAsync(collegeId, cancellationToken);
        return trial.Accounts;
    }

    public async Task<TrialBalanceDto> GetTrialBalanceAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await FinanceLedgerHelper.EnsureStandardAccountsAsync(dbContext, tenantId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var accounts = await dbContext.LedgerAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .OrderBy(a => a.AccountCode)
            .ToListAsync(cancellationToken);

        var lines = await dbContext.LedgerJournalLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var mappedAccounts = accounts.Select(a =>
        {
            var accLines = lines.Where(l => l.LedgerAccountId == a.Id).ToList();
            var debits = accLines.Where(l => l.Direction == LedgerEntryDirection.Debit).Sum(l => l.Amount);
            var credits = accLines.Where(l => l.Direction == LedgerEntryDirection.Credit).Sum(l => l.Amount);
            var net = a.AccountType is LedgerAccountType.Asset or LedgerAccountType.Expense ? debits - credits : credits - debits;
            return new LedgerAccountDto(a.Id, a.AccountCode, a.AccountName, a.AccountType, a.IsSystemAccount, a.IsActive, debits, credits, net);
        }).ToList();

        var totalDebit = mappedAccounts.Sum(a => a.DebitTotal);
        var totalCredit = mappedAccounts.Sum(a => a.CreditTotal);

        return new TrialBalanceDto(
            college?.Name ?? "CollegeERP Institution",
            dateTimeProvider.UtcNow,
            totalDebit,
            totalCredit,
            totalDebit == totalCredit,
            mappedAccounts);
    }

    public async Task<IReadOnlyList<LedgerJournalEntryDto>> GetJournalEntriesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entries = await dbContext.LedgerJournalEntries.AsNoTracking()
            .Where(e => e.TenantId == tenantId)
            .OrderByDescending(e => e.PostedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        if (entries.Count == 0) return [];

        var entryIds = entries.Select(e => e.Id).ToArray();
        var lines = await dbContext.LedgerJournalLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && entryIds.Contains(l.LedgerJournalEntryId))
            .OrderBy(l => l.LineOrder)
            .ToListAsync(cancellationToken);

        var accounts = await dbContext.LedgerAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .ToDictionaryAsync(a => a.Id, a => a, cancellationToken);

        return entries.Select(e => new LedgerJournalEntryDto(
            e.Id,
            e.JournalNumber,
            e.EntryDate,
            e.ReferenceType,
            e.ReferenceId,
            e.Description,
            e.TotalDebit,
            e.TotalCredit,
            e.PostedBy,
            e.PostedAtUtc,
            lines.Where(l => l.LedgerJournalEntryId == e.Id)
                .Select(l =>
                {
                    accounts.TryGetValue(l.LedgerAccountId, out var acc);
                    return new LedgerJournalLineDto(
                        l.Id,
                        l.LedgerAccountId,
                        acc?.AccountCode ?? "ACC",
                        acc?.AccountName ?? "Account",
                        l.Direction,
                        l.Amount,
                        l.Narration);
                }).ToList())).ToList();
    }

    public async Task<LedgerJournalEntryDto> CreateManualJournalEntryAsync(
        CreateManualJournalEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var accIds = request.Lines.Select(l => l.LedgerAccountId).Distinct().ToArray();
        var accounts = await dbContext.LedgerAccounts
            .Where(a => a.TenantId == tenantId && accIds.Contains(a.Id) && a.IsActive)
            .ToDictionaryAsync(a => a.Id, a => a, cancellationToken);

        if (accounts.Count != accIds.Length)
        {
            throw AttendanceHelper.RuleViolation("One or more ledger accounts were not found or are inactive.");
        }

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "accountant@collegeerp.local";
        var seq = await dbContext.LedgerJournalEntries.IgnoreQueryFilters().CountAsync(e => e.TenantId == tenantId, cancellationToken) + 1;
        var journalNo = $"MJR-{now:yyyyMMdd}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        var lineSpecs = request.Lines
            .Select(l => (l.LedgerAccountId, l.Direction, l.Amount, l.Narration))
            .ToList();

        var (entry, lines) = LedgerJournalEntry.CreateBalanced(
            tenantId,
            journalNo,
            request.EntryDate,
            "ManualJournal",
            null,
            request.Description,
            lineSpecs,
            actor,
            now);

        dbContext.LedgerJournalEntries.Add(entry);
        dbContext.LedgerJournalLines.AddRange(lines);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("finance.ledger.manual_entry_posted", nameof(LedgerJournalEntry), entry.Id.ToString(), new { entry.JournalNumber, entry.TotalDebit }, tenantId, cancellationToken: cancellationToken);

        return new LedgerJournalEntryDto(
            entry.Id,
            entry.JournalNumber,
            entry.EntryDate,
            entry.ReferenceType,
            entry.ReferenceId,
            entry.Description,
            entry.TotalDebit,
            entry.TotalCredit,
            entry.PostedBy,
            entry.PostedAtUtc,
            lines.Select(l =>
            {
                var acc = accounts[l.LedgerAccountId];
                return new LedgerJournalLineDto(l.Id, l.LedgerAccountId, acc.AccountCode, acc.AccountName, l.Direction, l.Amount, l.Narration);
            }).ToList());
    }

    public async Task<ExcelExportFileDto> ExportAccountingAsync(
        Guid? collegeId,
        string format,
        CancellationToken cancellationToken = default)
    {
        var entries = await GetJournalEntriesAsync(collegeId, cancellationToken);
        var normalizedFormat = string.IsNullOrWhiteSpace(format) ? "xlsx" : format.Trim().ToLowerInvariant();
        var headers = new[] { "Journal #", "Entry Date", "Reference Type", "Account Code", "Account Name", "Direction", "Amount", "Description", "Narration", "Posted By" };

        var rows = entries
            .SelectMany(e => e.Lines.Select(l => (IReadOnlyList<object?>)
            [
                e.JournalNumber,
                e.EntryDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                e.ReferenceType,
                l.AccountCode,
                l.AccountName,
                l.Direction.ToString(),
                l.Amount,
                e.Description,
                l.Narration ?? string.Empty,
                e.PostedBy
            ]))
            .ToList();

        if (normalizedFormat == "csv")
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", headers.Select(EscapeCsv)));
            foreach (var row in rows)
            {
                sb.AppendLine(string.Join(",", row.Select(v => EscapeCsv(Convert.ToString(v, CultureInfo.InvariantCulture) ?? string.Empty))));
            }

            return new ExcelExportFileDto("finance-accounting-ledger.csv", "text/csv; charset=utf-8", Encoding.UTF8.GetBytes(sb.ToString()));
        }

        return XlsxWorkbookBuilder.Build("finance-accounting-ledger.xlsx", "GeneralLedger", headers, rows);
    }

    private async Task ApplySettledPaymentSideEffectsAsync(
        Guid tenantId,
        FinancePayment payment,
        FeeInvoice invoice,
        string cashOrClearingAccountCode,
        string actor,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        invoice.ApplyPayment(payment.Amount, today);

        var assignment = await dbContext.StudentFeeAssignments
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == invoice.StudentFeeAssignmentId, cancellationToken);
        assignment?.ApplyPayment(payment.Amount);

        // Allocate payment to target installment or oldest open installments
        var installments = await dbContext.FeeInstallments
            .Where(ins => ins.TenantId == tenantId && ins.FeeInvoiceId == invoice.Id)
            .OrderBy(ins => ins.SequenceNumber)
            .ToListAsync(cancellationToken);

        var remaining = payment.Amount;
        if (payment.FeeInstallmentId.HasValue)
        {
            var targetInst = installments.FirstOrDefault(i => i.Id == payment.FeeInstallmentId.Value);
            if (targetInst is not null)
            {
                remaining -= targetInst.ApplyPayment(remaining, today);
            }
        }

        foreach (var inst in installments)
        {
            if (remaining <= 0m) break;
            if (inst.RemainingAmount <= 0m) continue;
            remaining -= inst.ApplyPayment(remaining, today);
        }

        // Sync back into SIS StudentFeeItem & StudentFeePayment
        if (assignment?.SyncedStudentFeeItemId is Guid feeItemId)
        {
            var sisItem = await dbContext.StudentFeeItems
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.Id == feeItemId, cancellationToken);
            if (sisItem is not null && sisItem.BalanceAmount >= payment.Amount - 0.01m && !string.IsNullOrWhiteSpace(payment.ReceiptNumber))
            {
                var applyAmt = Math.Min(payment.Amount, sisItem.BalanceAmount);
                if (applyAmt > 0m)
                {
                    sisItem.RecordPayment(applyAmt);
                    dbContext.StudentFeePayments.Add(StudentFeePayment.Create(
                        tenantId,
                        payment.StudentId,
                        sisItem.Id,
                        payment.ReceiptNumber,
                        applyAmt,
                        payment.CurrencyCode,
                        payment.Channel.ToString(),
                        payment.ProviderTransactionId ?? payment.PaymentNumber,
                        payment.PaidAtUtc ?? now,
                        payment.Notes));
                }
            }
        }

        await FinanceLedgerHelper.PostBalancedEntryAsync(
            dbContext,
            tenantId,
            today,
            "FeePayment",
            payment.Id,
            $"Payment {payment.PaymentNumber} (Receipt {payment.ReceiptNumber}) for invoice {invoice.InvoiceNumber}",
            [
                (cashOrClearingAccountCode, LedgerEntryDirection.Debit, payment.Amount, payment.PaymentMethodSummary ?? payment.Channel.ToString()),
                (FinanceLedgerHelper.AccountsReceivableCode, LedgerEntryDirection.Credit, payment.Amount, invoice.InvoiceNumber)
            ],
            actor,
            now,
            cancellationToken);
    }

    private async Task<Guid?> ResolveCurrentStudentIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var email = currentUserService.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        return await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Email.ToLower() == email)
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<FeeInvoiceListItemDto>> MapInvoicesAsync(
        Guid tenantId,
        IReadOnlyList<FeeInvoice> invoices,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        if (invoices.Count == 0) return [];

        var stuIds = invoices.Select(i => i.StudentId).Distinct().ToArray();
        var assignIds = invoices.Select(i => i.StudentFeeAssignmentId).Distinct().ToArray();

        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var assignments = await dbContext.StudentFeeAssignments.AsNoTracking().Where(a => a.TenantId == tenantId && assignIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var semesters = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return invoices.Select(i =>
        {
            students.TryGetValue(i.StudentId, out var st);
            assignments.TryGetValue(i.StudentFeeAssignmentId, out var asg);
            var effectiveStatus = i.Status != InvoiceStatus.Voided && i.Status != InvoiceStatus.Paid && i.BalanceAmount > 0m && i.NetCollectedAmount == 0m && today > i.DueDate
                ? InvoiceStatus.Overdue
                : i.Status;

            return new FeeInvoiceListItemDto(
                i.Id, i.InvoiceNumber, i.StudentId,
                st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                st is not null ? courses.GetValueOrDefault(st.CourseId) : null,
                asg?.SemesterId.HasValue == true ? semesters.GetValueOrDefault(asg.SemesterId.Value) : null,
                i.CurrencyCode, i.IssueDate, i.DueDate,
                i.SubTotal, i.TaxTotal, i.DiscountTotal, i.LateFeeTotal,
                i.GrandTotal, i.NetCollectedAmount, i.BalanceAmount, effectiveStatus);
        }).ToList();
    }

    private async Task<IReadOnlyList<FinancePaymentDto>> MapPaymentsAsync(
        Guid tenantId,
        IReadOnlyList<FinancePayment> payments,
        CancellationToken cancellationToken)
    {
        if (payments.Count == 0) return [];

        var stuIds = payments.Select(p => p.StudentId).Distinct().ToArray();
        var invIds = payments.Select(p => p.FeeInvoiceId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var invoices = await dbContext.FeeInvoices.AsNoTracking().Where(i => i.TenantId == tenantId && invIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.InvoiceNumber, cancellationToken);

        return payments.Select(p =>
        {
            students.TryGetValue(p.StudentId, out var st);
            return new FinancePaymentDto(
                p.Id, p.PaymentNumber, p.IdempotencyKey, p.StudentId,
                st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                p.FeeInvoiceId, invoices.GetValueOrDefault(p.FeeInvoiceId, "INV"), p.FeeInstallmentId,
                p.Channel, p.ProviderName, p.ProviderOrderId, p.ProviderTransactionId, p.PaymentMethodSummary,
                p.Amount, p.RefundedAmount, p.RefundableAmount, p.CurrencyCode, p.Status,
                p.ReceiptNumber, p.VerificationHash, p.PaidAtUtc, p.VerifiedBy, p.VerifiedAtUtc,
                p.ReconciliationStatus, p.ReconciledAtUtc, p.Notes);
        }).ToList();
    }

    private async Task<IReadOnlyList<PaymentRefundDto>> MapRefundsAsync(
        Guid tenantId,
        IReadOnlyList<PaymentRefund> refunds,
        CancellationToken cancellationToken)
    {
        if (refunds.Count == 0) return [];

        var stuIds = refunds.Select(r => r.StudentId).Distinct().ToArray();
        var payIds = refunds.Select(r => r.FinancePaymentId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var payments = await dbContext.FinancePayments.AsNoTracking().Where(p => p.TenantId == tenantId && payIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p, cancellationToken);
        var invIds = payments.Values.Select(p => p.FeeInvoiceId).Distinct().ToArray();
        var invoices = await dbContext.FeeInvoices.AsNoTracking().Where(i => i.TenantId == tenantId && invIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.InvoiceNumber, cancellationToken);

        return refunds.Select(r =>
        {
            students.TryGetValue(r.StudentId, out var st);
            payments.TryGetValue(r.FinancePaymentId, out var pay);
            return new PaymentRefundDto(
                r.Id, r.RefundNumber, r.FinancePaymentId, pay?.PaymentNumber ?? "PAY",
                pay is not null ? invoices.GetValueOrDefault(pay.FeeInvoiceId, "INV") : "INV",
                r.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                r.Amount, pay?.CurrencyCode ?? "INR", r.Reason, r.Status,
                r.RequestedBy, r.RequestedAtUtc, r.ReviewedBy, r.ReviewedAtUtc,
                r.ReviewerNotes, r.ProviderRefundReference, r.ProcessedAtUtc);
        }).ToList();
    }

    private async Task<IReadOnlyList<FeeReminderLogDto>> MapReminderLogsAsync(
        Guid tenantId,
        IReadOnlyList<FeeReminderLog> logs,
        CancellationToken cancellationToken)
    {
        if (logs.Count == 0) return [];

        var stuIds = logs.Select(l => l.StudentId).Distinct().ToArray();
        var invIds = logs.Select(l => l.FeeInvoiceId).Distinct().ToArray();
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var invoices = await dbContext.FeeInvoices.AsNoTracking().Where(i => i.TenantId == tenantId && invIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.InvoiceNumber, cancellationToken);

        return logs.Select(l =>
        {
            students.TryGetValue(l.StudentId, out var st);
            return new FeeReminderLogDto(
                l.Id, l.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                l.FeeInvoiceId, invoices.GetValueOrDefault(l.FeeInvoiceId, "INV"),
                l.Channel, l.DueAmount, l.Subject, l.SentBy, l.SentAtUtc, l.DeliveryStatus);
        }).ToList();
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
