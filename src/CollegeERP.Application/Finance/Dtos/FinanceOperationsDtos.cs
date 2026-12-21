using CollegeERP.Domain.Finance;

namespace CollegeERP.Application.Finance.Dtos;

public sealed record InvoiceFilterRequest(
    Guid? CollegeId,
    Guid? StudentId,
    InvoiceStatus? Status,
    string? Search,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = "issueDate",
    bool SortDescending = true);

public sealed record FeeInvoiceLineDto(
    Guid Id,
    string ComponentCode,
    string Description,
    FeeComponentCategory Category,
    decimal BaseAmount,
    decimal TaxRatePercent,
    decimal TaxAmount,
    decimal LineTotal);

public sealed record FeeInstallmentDto(
    Guid Id,
    int SequenceNumber,
    string Title,
    DateOnly DueDate,
    decimal ScheduledAmount,
    decimal PaidAmount,
    decimal LateFeeAmount,
    decimal RemainingAmount,
    InstallmentStatus Status);

public sealed record FeeInvoiceListItemDto(
    Guid Id,
    string InvoiceNumber,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string? CourseName,
    string? SemesterName,
    string CurrencyCode,
    DateOnly IssueDate,
    DateOnly DueDate,
    decimal SubTotal,
    decimal TaxTotal,
    decimal DiscountTotal,
    decimal LateFeeTotal,
    decimal GrandTotal,
    decimal NetCollectedAmount,
    decimal BalanceAmount,
    InvoiceStatus Status);

public sealed record FeeInvoiceDetailDto(
    FeeInvoiceListItemDto Invoice,
    string CollegeName,
    string? StudentEmail,
    string? BillingAddress,
    string? Notes,
    IReadOnlyList<FeeInvoiceLineDto> Lines,
    IReadOnlyList<FeeInstallmentDto> Installments,
    IReadOnlyList<FinancePaymentDto> Payments,
    IReadOnlyList<StudentConcessionAwardDto> Concessions);

public sealed record PaymentFilterRequest(
    Guid? CollegeId,
    Guid? StudentId,
    Guid? FeeInvoiceId,
    PaymentStatus? Status,
    PaymentChannel? Channel,
    string? Search,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record FinancePaymentDto(
    Guid Id,
    string PaymentNumber,
    string IdempotencyKey,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid FeeInvoiceId,
    string InvoiceNumber,
    Guid? FeeInstallmentId,
    PaymentChannel Channel,
    string ProviderName,
    string? ProviderOrderId,
    string? ProviderTransactionId,
    string? PaymentMethodSummary,
    decimal Amount,
    decimal RefundedAmount,
    decimal RefundableAmount,
    string CurrencyCode,
    PaymentStatus Status,
    string? ReceiptNumber,
    string? VerificationHash,
    DateTimeOffset? PaidAtUtc,
    string? VerifiedBy,
    DateTimeOffset? VerifiedAtUtc,
    ReconciliationStatus ReconciliationStatus,
    DateTimeOffset? ReconciledAtUtc,
    string? Notes);

public sealed record InitiateOnlinePaymentRequest(
    Guid? CollegeId,
    Guid FeeInvoiceId,
    Guid? FeeInstallmentId,
    decimal Amount,
    string IdempotencyKey,
    string? ProviderName,
    string? ReturnUrl,
    string? Notes);

public sealed record OnlineCheckoutSessionDto(
    FinancePaymentDto Payment,
    string ProviderName,
    string ProviderOrderId,
    string CheckoutUrl,
    DateTimeOffset ExpiresAtUtc,
    bool ReturnedFromIdempotencyCache);

public sealed record RecordOfflinePaymentRequest(
    Guid? CollegeId,
    Guid FeeInvoiceId,
    Guid? FeeInstallmentId,
    PaymentChannel Channel,
    decimal Amount,
    string IdempotencyKey,
    string? ExternalReference,
    string? PaymentMethodSummary,
    DateTimeOffset? PaidAtUtc,
    bool VerifyImmediately,
    string? Notes);

public sealed record VerifyOfflinePaymentRequest(
    Guid? CollegeId,
    string? Remarks);

public sealed record PaymentReceiptDto(
    Guid PaymentId,
    string ReceiptNumber,
    string PaymentNumber,
    string InvoiceNumber,
    string CollegeName,
    string StudentIdNumber,
    string StudentName,
    string? CourseName,
    PaymentChannel Channel,
    string ProviderName,
    string? ProviderTransactionId,
    string? PaymentMethodSummary,
    decimal Amount,
    decimal RefundedAmount,
    string CurrencyCode,
    DateTimeOffset PaidAtUtc,
    string? VerifiedBy,
    string VerificationHash,
    IReadOnlyList<FeeInvoiceLineDto> InvoiceLines);

public sealed record PaymentWebhookPayloadDto(
    string EventId,
    string EventType,
    string ProviderOrderId,
    string ProviderTransactionId,
    decimal Amount,
    string CurrencyCode,
    string? MethodSummary,
    string? FailureReason);

public sealed record WebhookProcessingResultDto(
    string ProviderName,
    string ExternalEventId,
    string Status,
    bool DuplicateIgnored,
    Guid? PaymentId,
    string? ReceiptNumber);

public sealed record RefundRequestCommand(
    Guid? CollegeId,
    Guid FinancePaymentId,
    decimal Amount,
    string Reason);

public sealed record ReviewRefundRequestCommand(
    Guid? CollegeId,
    bool Approve,
    string? ReviewerNotes);

public sealed record PaymentRefundDto(
    Guid Id,
    string RefundNumber,
    Guid FinancePaymentId,
    string PaymentNumber,
    string InvoiceNumber,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    decimal Amount,
    string CurrencyCode,
    string Reason,
    RefundStatus Status,
    string RequestedBy,
    DateTimeOffset RequestedAtUtc,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc,
    string? ReviewerNotes,
    string? ProviderRefundReference,
    DateTimeOffset? ProcessedAtUtc);

public sealed record OutstandingDuesFilterRequest(
    Guid? CollegeId,
    bool OverdueOnly = false,
    string? Search = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record OutstandingDueRowDto(
    Guid InvoiceId,
    string InvoiceNumber,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string? Email,
    string? CourseName,
    DateOnly IssueDate,
    DateOnly DueDate,
    int DaysOverdue,
    decimal GrandTotal,
    decimal NetCollectedAmount,
    decimal BalanceAmount,
    string CurrencyCode,
    InvoiceStatus Status,
    DateTimeOffset? LastReminderSentAtUtc);

public sealed record SendFeeRemindersRequest(
    Guid? CollegeId,
    IReadOnlyList<Guid> InvoiceIds,
    ReminderChannel Channel,
    string? CustomSubject,
    string? CustomMessage);

public sealed record FeeReminderLogDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid FeeInvoiceId,
    string InvoiceNumber,
    ReminderChannel Channel,
    decimal DueAmount,
    string Subject,
    string SentBy,
    DateTimeOffset SentAtUtc,
    string DeliveryStatus);

public sealed record RunReconciliationRequest(
    Guid? CollegeId,
    string? ProviderName);

public sealed record ReconciliationItemDto(
    Guid PaymentId,
    string PaymentNumber,
    string? ProviderOrderId,
    string? ProviderTransactionId,
    decimal RecordedAmount,
    decimal ProviderReportedAmount,
    PaymentStatus RecordedStatus,
    string ProviderReportedStatus,
    ReconciliationStatus ReconciliationStatus,
    string Note);

public sealed record PaymentReconciliationSummaryDto(
    DateTimeOffset ExecutedAtUtc,
    int TotalChecked,
    int MatchedCount,
    int DiscrepancyCount,
    int PendingCount,
    IReadOnlyList<ReconciliationItemDto> Items);

public sealed record LedgerAccountDto(
    Guid Id,
    string AccountCode,
    string AccountName,
    LedgerAccountType AccountType,
    bool IsSystemAccount,
    bool IsActive,
    decimal DebitTotal,
    decimal CreditTotal,
    decimal NetBalance);

public sealed record TrialBalanceDto(
    string CollegeName,
    DateTimeOffset GeneratedAtUtc,
    decimal TotalDebit,
    decimal TotalCredit,
    bool IsBalanced,
    IReadOnlyList<LedgerAccountDto> Accounts);

public sealed record LedgerJournalLineDto(
    Guid Id,
    Guid LedgerAccountId,
    string AccountCode,
    string AccountName,
    LedgerEntryDirection Direction,
    decimal Amount,
    string? Narration);

public sealed record LedgerJournalEntryDto(
    Guid Id,
    string JournalNumber,
    DateOnly EntryDate,
    string ReferenceType,
    Guid? ReferenceId,
    string Description,
    decimal TotalDebit,
    decimal TotalCredit,
    string PostedBy,
    DateTimeOffset PostedAtUtc,
    IReadOnlyList<LedgerJournalLineDto> Lines);

public sealed record ManualJournalLineInput(
    Guid LedgerAccountId,
    LedgerEntryDirection Direction,
    decimal Amount,
    string? Narration);

public sealed record CreateManualJournalEntryRequest(
    Guid? CollegeId,
    DateOnly EntryDate,
    string Description,
    IReadOnlyList<ManualJournalLineInput> Lines);

public sealed record RevenueTrendPointDto(
    string PeriodLabel,
    decimal BilledAmount,
    decimal CollectedAmount,
    decimal RefundedAmount);

public sealed record ChannelBreakdownSliceDto(
    string ChannelName,
    int TransactionCount,
    decimal TotalAmount);

public sealed record FinanceDashboardDto(
    Guid CollegeId,
    string CollegeName,
    string CurrencyCode,
    decimal TotalBilledAmount,
    decimal TotalCollectedNet,
    decimal TotalOutstandingAmount,
    decimal TotalOverdueAmount,
    decimal TotalConcessionsAwarded,
    decimal TotalRefundedAmount,
    decimal CollectionRatePercent,
    int TotalInvoicesCount,
    int OverdueInvoicesCount,
    int PendingVerificationsCount,
    int PendingRefundsCount,
    IReadOnlyList<RevenueTrendPointDto> RevenueTrend,
    IReadOnlyList<ChannelBreakdownSliceDto> ChannelBreakdown,
    IReadOnlyList<FinancePaymentDto> RecentPayments);
