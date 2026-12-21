using System.Text;
using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Finance.Abstractions;
using CollegeERP.Application.Finance.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/finance")]
[Produces("application/json", "application/problem+json")]
public sealed class FinanceOperationsController(IFinanceOperationsService operationsService) : ControllerBase
{
    [HttpGet("dashboard")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<FinanceDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FinanceDashboardDto>> GetDashboard(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetDashboardAsync(collegeId, cancellationToken));

    [HttpGet("invoices")]
    [ProducesResponseType<PagedResponse<FeeInvoiceListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<FeeInvoiceListItemDto>>> GetInvoices(
        [FromQuery] InvoiceFilterRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveReadOrSelfScope(Permissions.Finance.Read);
        return Ok(await operationsService.GetInvoicesAsync(request, enforceSelf, cancellationToken));
    }

    [HttpGet("invoices/{invoiceId:guid}")]
    [ProducesResponseType<FeeInvoiceDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FeeInvoiceDetailDto>> GetInvoiceDetail(
        Guid invoiceId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveReadOrSelfScope(Permissions.Finance.Read);
        return Ok(await operationsService.GetInvoiceDetailAsync(invoiceId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpGet("payments")]
    [ProducesResponseType<PagedResponse<FinancePaymentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<FinancePaymentDto>>> GetPayments(
        [FromQuery] PaymentFilterRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveReadOrSelfScope(Permissions.Finance.Read);
        return Ok(await operationsService.GetPaymentsAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("payments/online/initiate")]
    [ProducesResponseType<OnlineCheckoutSessionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OnlineCheckoutSessionDto>> InitiateOnlinePayment(
        [FromBody] InitiateOnlinePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveReadOrSelfScope(Permissions.Finance.Collect);
        var headerKey = Request.Headers["X-Idempotency-Key"].FirstOrDefault();
        var effectiveRequest = string.IsNullOrWhiteSpace(request.IdempotencyKey) && !string.IsNullOrWhiteSpace(headerKey)
            ? request with { IdempotencyKey = headerKey.Trim() }
            : request;

        return Ok(await operationsService.InitiateOnlinePaymentAsync(effectiveRequest, enforceSelf, cancellationToken));
    }

    [HttpPost("payments/offline")]
    [HasPermission(Permissions.Finance.Collect)]
    [ProducesResponseType<FinancePaymentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FinancePaymentDto>> RecordOfflinePayment(
        [FromBody] RecordOfflinePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var headerKey = Request.Headers["X-Idempotency-Key"].FirstOrDefault();
        var effectiveRequest = string.IsNullOrWhiteSpace(request.IdempotencyKey) && !string.IsNullOrWhiteSpace(headerKey)
            ? request with { IdempotencyKey = headerKey.Trim() }
            : request;

        return Created(string.Empty, await operationsService.RecordOfflinePaymentAsync(effectiveRequest, cancellationToken));
    }

    [HttpPost("payments/{paymentId:guid}/verify")]
    [HasPermission(Permissions.Finance.Approve)]
    [ProducesResponseType<FinancePaymentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FinancePaymentDto>> VerifyOfflinePayment(
        Guid paymentId,
        [FromBody] VerifyOfflinePaymentRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.VerifyOfflinePaymentAsync(paymentId, request, cancellationToken));

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [HttpPost("webhooks/{provider}")]
    [ProducesResponseType<WebhookProcessingResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebhookProcessingResultDto>> ProcessWebhook(
        string provider,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var rawBody = await reader.ReadToEndAsync(cancellationToken);
        var signature = Request.Headers["X-Payment-Signature"].FirstOrDefault();
        var timestamp = Request.Headers["X-Payment-Timestamp"].FirstOrDefault();

        return Ok(await operationsService.ProcessWebhookAsync(provider, rawBody, signature, timestamp, cancellationToken));
    }

    [HttpGet("payments/{paymentId:guid}/receipt")]
    [ProducesResponseType<PaymentReceiptDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentReceiptDto>> GetPaymentReceipt(
        Guid paymentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveReadOrSelfScope(Permissions.Finance.Read);
        return Ok(await operationsService.GetPaymentReceiptAsync(paymentId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpGet("refunds")]
    [ProducesResponseType<IReadOnlyList<PaymentRefundDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PaymentRefundDto>>> GetRefunds(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveReadOrSelfScope(Permissions.Finance.Read);
        return Ok(await operationsService.GetRefundsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("refunds")]
    [ProducesResponseType<PaymentRefundDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentRefundDto>> SubmitRefund(
        [FromBody] RefundRequestCommand request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveReadOrSelfScope(Permissions.Finance.Collect);
        return Created(string.Empty, await operationsService.SubmitRefundRequestAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("refunds/{refundId:guid}/review")]
    [HasPermission(Permissions.Finance.Approve)]
    [ProducesResponseType<PaymentRefundDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentRefundDto>> ReviewRefund(
        Guid refundId,
        [FromBody] ReviewRefundRequestCommand request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.ReviewRefundRequestAsync(refundId, request, cancellationToken));

    [HttpGet("dues")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<PagedResponse<OutstandingDueRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<OutstandingDueRowDto>>> GetOutstandingDues(
        [FromQuery] OutstandingDuesFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetOutstandingDuesAsync(request, cancellationToken));

    [HttpGet("reminders")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<FeeReminderLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FeeReminderLogDto>>> GetReminders(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetReminderLogsAsync(collegeId, cancellationToken));

    [HttpPost("reminders/send")]
    [HasPermission(Permissions.Finance.Collect)]
    [ProducesResponseType<IReadOnlyList<FeeReminderLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FeeReminderLogDto>>> SendReminders(
        [FromBody] SendFeeRemindersRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.SendFeeRemindersAsync(request, cancellationToken));

    [HttpPost("reconciliation/run")]
    [HasPermission(Permissions.Finance.Collect)]
    [ProducesResponseType<PaymentReconciliationSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentReconciliationSummaryDto>> RunReconciliation(
        [FromBody] RunReconciliationRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.RunReconciliationAsync(request, cancellationToken));

    [HttpGet("ledger/accounts")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<LedgerAccountDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LedgerAccountDto>>> GetLedgerAccounts(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetLedgerAccountsAsync(collegeId, cancellationToken));

    [HttpGet("ledger/trial-balance")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<TrialBalanceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TrialBalanceDto>> GetTrialBalance(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetTrialBalanceAsync(collegeId, cancellationToken));

    [HttpGet("ledger/entries")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<LedgerJournalEntryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LedgerJournalEntryDto>>> GetJournalEntries(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetJournalEntriesAsync(collegeId, cancellationToken));

    [HttpPost("ledger/entries")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<LedgerJournalEntryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LedgerJournalEntryDto>> CreateManualJournalEntry(
        [FromBody] CreateManualJournalEntryRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateManualJournalEntryAsync(request, cancellationToken));

    [HttpGet("exports/accounting")]
    [HasPermission(Permissions.Finance.Read)]
    public async Task<IActionResult> ExportAccounting(
        [FromQuery] Guid? collegeId,
        [FromQuery] string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var file = await operationsService.ExportAccountingAsync(collegeId, format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private bool ResolveReadOrSelfScope(string staffPermission)
    {
        if (User.HasClaim("perm", staffPermission))
        {
            return false;
        }

        if (User.HasClaim("perm", Permissions.Finance.Self))
        {
            return true;
        }

        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{Permissions.Finance.Self}'.");
    }
}
