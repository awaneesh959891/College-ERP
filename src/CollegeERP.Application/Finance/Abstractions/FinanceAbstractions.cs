using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Finance.Dtos;

namespace CollegeERP.Application.Finance.Abstractions;

public sealed record GatewayCheckoutRequest(
    Guid TenantId,
    string PaymentNumber,
    string IdempotencyKey,
    decimal Amount,
    string CurrencyCode,
    string StudentName,
    string? StudentEmail,
    string InvoiceNumber,
    string? ReturnUrl);

public sealed record GatewayCheckoutResponse(
    string ProviderName,
    string ProviderOrderId,
    string CheckoutUrl,
    DateTimeOffset ExpiresAtUtc);

public sealed record GatewayRefundRequest(
    string ProviderOrderId,
    string ProviderTransactionId,
    decimal Amount,
    string CurrencyCode,
    string Reason);

public sealed record GatewayRefundResponse(
    bool Succeeded,
    string ProviderRefundReference,
    string? ErrorMessage = null);

public sealed record GatewaySettlementInfo(
    string ProviderOrderId,
    string? ProviderTransactionId,
    string ProviderStatus,
    decimal SettledAmount,
    DateTimeOffset? SettledAtUtc);

/// <summary>
/// Replaceable payment provider abstraction ensuring zero raw card/CVV data enters ERP services.
/// </summary>
public interface IPaymentGatewayProvider
{
    string ProviderName { get; }

    Task<GatewayCheckoutResponse> CreateCheckoutSessionAsync(
        GatewayCheckoutRequest request,
        CancellationToken cancellationToken = default);

    bool VerifyWebhookSignature(
        string rawPayload,
        string? signatureHeader,
        string? timestampHeader);

    Task<GatewayRefundResponse> IssueRefundAsync(
        GatewayRefundRequest request,
        CancellationToken cancellationToken = default);

    Task<GatewaySettlementInfo> FetchSettlementStatusAsync(
        string providerOrderId,
        decimal expectedAmount,
        string expectedStatus,
        CancellationToken cancellationToken = default);
}

public interface IPaymentGatewayResolver
{
    IPaymentGatewayProvider Resolve(string? providerName = null);
}

public interface IFinanceSetupService
{
    Task<IReadOnlyList<TaxConfigurationDto>> GetTaxesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TaxConfigurationDto> UpsertTaxAsync(UpsertTaxConfigurationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FeeStructureDto>> GetFeeStructuresAsync(Guid? collegeId, Guid? courseId, Guid? semesterId, CancellationToken cancellationToken = default);
    Task<FeeStructureDto> UpsertFeeStructureAsync(UpsertFeeStructureRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InstallmentPlanTemplateDto>> GetInstallmentPlansAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<InstallmentPlanTemplateDto> UpsertInstallmentPlanAsync(UpsertInstallmentPlanRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConcessionScholarshipSchemeDto>> GetConcessionSchemesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ConcessionScholarshipSchemeDto> UpsertConcessionSchemeAsync(UpsertConcessionSchemeRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentFeeAssignmentDto>> GetStudentAssignmentsAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<StudentFeeAssignmentDto> AssignFeeToStudentAsync(AssignStudentFeeRequest request, CancellationToken cancellationToken = default);
    Task<BatchAssignResultDto> BatchAssignCourseFeeAsync(BatchAssignCourseFeeRequest request, CancellationToken cancellationToken = default);
    Task<StudentConcessionAwardDto> AwardConcessionAsync(Guid assignmentId, AwardConcessionRequest request, CancellationToken cancellationToken = default);
    Task<LateFeeApplicationResultDto> ApplyOverdueLateFeesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}

public interface IFinanceOperationsService
{
    Task<FinanceDashboardDto> GetDashboardAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<PagedResponse<FeeInvoiceListItemDto>> GetInvoicesAsync(InvoiceFilterRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<FeeInvoiceDetailDto> GetInvoiceDetailAsync(Guid invoiceId, Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);

    Task<PagedResponse<FinancePaymentDto>> GetPaymentsAsync(PaymentFilterRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<OnlineCheckoutSessionDto> InitiateOnlinePaymentAsync(InitiateOnlinePaymentRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<FinancePaymentDto> RecordOfflinePaymentAsync(RecordOfflinePaymentRequest request, CancellationToken cancellationToken = default);
    Task<FinancePaymentDto> VerifyOfflinePaymentAsync(Guid paymentId, VerifyOfflinePaymentRequest request, CancellationToken cancellationToken = default);
    Task<WebhookProcessingResultDto> ProcessWebhookAsync(string providerName, string rawBody, string? signatureHeader, string? timestampHeader, CancellationToken cancellationToken = default);
    Task<PaymentReceiptDto> GetPaymentReceiptAsync(Guid paymentId, Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentRefundDto>> GetRefundsAsync(Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<PaymentRefundDto> SubmitRefundRequestAsync(RefundRequestCommand request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<PaymentRefundDto> ReviewRefundRequestAsync(Guid refundId, ReviewRefundRequestCommand request, CancellationToken cancellationToken = default);

    Task<PagedResponse<OutstandingDueRowDto>> GetOutstandingDuesAsync(OutstandingDuesFilterRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeeReminderLogDto>> GetReminderLogsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeeReminderLogDto>> SendFeeRemindersAsync(SendFeeRemindersRequest request, CancellationToken cancellationToken = default);
    Task<PaymentReconciliationSummaryDto> RunReconciliationAsync(RunReconciliationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerAccountDto>> GetLedgerAccountsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TrialBalanceDto> GetTrialBalanceAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LedgerJournalEntryDto>> GetJournalEntriesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<LedgerJournalEntryDto> CreateManualJournalEntryAsync(CreateManualJournalEntryRequest request, CancellationToken cancellationToken = default);

    Task<ExcelExportFileDto> ExportAccountingAsync(Guid? collegeId, string format, CancellationToken cancellationToken = default);
}
