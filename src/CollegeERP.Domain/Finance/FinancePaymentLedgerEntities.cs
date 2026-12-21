using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Finance;

/// <summary>
/// Tracks fee payments without ever storing card numbers, PAN, expiry, or CVV codes.
/// </summary>
public sealed class FinancePayment : AuditableEntity<Guid>, ITenantEntity
{
    private FinancePayment() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid FeeInvoiceId { get; private set; }
    public Guid? FeeInstallmentId { get; private set; }
    public string PaymentNumber { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public PaymentChannel Channel { get; private set; } = PaymentChannel.OnlineGateway;
    public string ProviderName { get; private set; } = "Offline";
    public string? ProviderOrderId { get; private set; }
    public string? ProviderTransactionId { get; private set; }
    /// <summary>Non-sensitive summary such as "UPI", "NEFT Ref", or "Hosted Checkout" (never card PAN/CVV).</summary>
    public string? PaymentMethodSummary { get; private set; }
    public decimal Amount { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public PaymentStatus Status { get; private set; } = PaymentStatus.Initiated;
    public string? ReceiptNumber { get; private set; }
    public string? VerificationHash { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public ReconciliationStatus ReconciliationStatus { get; private set; } = ReconciliationStatus.Unreconciled;
    public DateTimeOffset? ReconciledAtUtc { get; private set; }
    public string? Notes { get; private set; }

    public decimal RefundableAmount => Math.Max(0m, Amount - RefundedAmount);

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FinancePayment InitiateOnline(
        Guid tenantId,
        Guid studentId,
        Guid feeInvoiceId,
        Guid? feeInstallmentId,
        string paymentNumber,
        string idempotencyKey,
        string providerName,
        string providerOrderId,
        decimal amount,
        string currencyCode,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        FeeInvoiceId = feeInvoiceId,
        FeeInstallmentId = feeInstallmentId,
        PaymentNumber = paymentNumber.Trim().ToUpperInvariant(),
        IdempotencyKey = idempotencyKey.Trim(),
        Channel = PaymentChannel.OnlineGateway,
        ProviderName = providerName.Trim(),
        ProviderOrderId = providerOrderId.Trim(),
        PaymentMethodSummary = "Hosted Payment Gateway",
        Amount = Math.Max(0.01m, Math.Round(amount, 2, MidpointRounding.AwayFromZero)),
        RefundedAmount = 0m,
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        Status = PaymentStatus.Initiated,
        ReconciliationStatus = ReconciliationStatus.Unreconciled,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public static FinancePayment CreateOffline(
        Guid tenantId,
        Guid studentId,
        Guid feeInvoiceId,
        Guid? feeInstallmentId,
        string paymentNumber,
        string idempotencyKey,
        PaymentChannel channel,
        string? externalReference,
        string? methodSummary,
        decimal amount,
        string currencyCode,
        DateTimeOffset paidAtUtc,
        bool verifyImmediately,
        string? receiptNumber,
        string? verificationHash,
        string? verifiedBy,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        FeeInvoiceId = feeInvoiceId,
        FeeInstallmentId = feeInstallmentId,
        PaymentNumber = paymentNumber.Trim().ToUpperInvariant(),
        IdempotencyKey = idempotencyKey.Trim(),
        Channel = channel,
        ProviderName = "OfflineDesk",
        ProviderTransactionId = string.IsNullOrWhiteSpace(externalReference) ? null : externalReference.Trim(),
        PaymentMethodSummary = string.IsNullOrWhiteSpace(methodSummary) ? channel.ToString() : methodSummary.Trim(),
        Amount = Math.Max(0.01m, Math.Round(amount, 2, MidpointRounding.AwayFromZero)),
        RefundedAmount = 0m,
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        Status = verifyImmediately ? PaymentStatus.Verified : PaymentStatus.PendingVerification,
        ReceiptNumber = verifyImmediately ? receiptNumber?.Trim().ToUpperInvariant() : null,
        VerificationHash = verifyImmediately ? verificationHash : null,
        PaidAtUtc = paidAtUtc,
        VerifiedBy = verifyImmediately ? verifiedBy : null,
        VerifiedAtUtc = verifyImmediately ? paidAtUtc : null,
        ReconciliationStatus = verifyImmediately ? ReconciliationStatus.Matched : ReconciliationStatus.Unreconciled,
        ReconciledAtUtc = verifyImmediately ? paidAtUtc : null,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void MarkVerified(string receiptNumber, string verificationHash, string verifiedBy, DateTimeOffset now, string? remarks)
    {
        if (Status != PaymentStatus.PendingVerification && Status != PaymentStatus.Initiated)
        {
            throw new InvalidOperationException($"Payment '{PaymentNumber}' cannot be verified from status '{Status}'.");
        }

        Status = PaymentStatus.Verified;
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        VerificationHash = verificationHash;
        VerifiedBy = verifiedBy;
        VerifiedAtUtc = now;
        PaidAtUtc ??= now;
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            Notes = remarks.Trim();
        }
    }

    public void MarkCaptured(string providerTransactionId, string methodSummary, string receiptNumber, string verificationHash, DateTimeOffset capturedAtUtc)
    {
        if (Status == PaymentStatus.Captured || Status == PaymentStatus.Verified)
        {
            return;
        }

        if (Status != PaymentStatus.Initiated && Status != PaymentStatus.PendingVerification)
        {
            throw new InvalidOperationException($"Cannot capture payment in status '{Status}'.");
        }

        Status = PaymentStatus.Captured;
        ProviderTransactionId = providerTransactionId.Trim();
        PaymentMethodSummary = string.IsNullOrWhiteSpace(methodSummary) ? "Hosted Checkout" : methodSummary.Trim();
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        VerificationHash = verificationHash;
        PaidAtUtc = capturedAtUtc;
        VerifiedBy = $"Webhook:{ProviderName}";
        VerifiedAtUtc = capturedAtUtc;
    }

    public void MarkFailed(string? reason)
    {
        if (Status == PaymentStatus.Captured || Status == PaymentStatus.Verified || Status == PaymentStatus.Refunded)
        {
            throw new InvalidOperationException("Cannot mark a settled payment as failed.");
        }

        Status = PaymentStatus.Failed;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Notes = reason.Trim();
        }
    }

    public void ApplyRefund(decimal refundAmount)
    {
        if (refundAmount <= 0m) throw new InvalidOperationException("Refund amount must be positive.");
        if (Status != PaymentStatus.Captured && Status != PaymentStatus.Verified && Status != PaymentStatus.PartiallyRefunded)
        {
            throw new InvalidOperationException("Only verified or captured payments can be refunded.");
        }

        if (refundAmount > RefundableAmount + 0.01m)
        {
            throw new InvalidOperationException($"Refund exceeds refundable balance ({RefundableAmount:0.00}).");
        }

        RefundedAmount = Math.Round(RefundedAmount + refundAmount, 2, MidpointRounding.AwayFromZero);
        Status = RefundableAmount <= 0m ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
    }

    public void SetReconciliationStatus(ReconciliationStatus status, DateTimeOffset now, string? note = null)
    {
        ReconciliationStatus = status;
        ReconciledAtUtc = now;
        if (!string.IsNullOrWhiteSpace(note))
        {
            Notes = note.Trim();
        }
    }
}

public sealed class PaymentWebhookEvent : AuditableEntity<Guid>, ITenantEntity
{
    private PaymentWebhookEvent() { }

    public Guid TenantId { get; private set; }
    public string ProviderName { get; private set; } = string.Empty;
    public string ExternalEventId { get; private set; } = string.Empty;
    public string EventType { get; private set; } = string.Empty;
    public bool SignatureVerified { get; private set; }
    public string PayloadHash { get; private set; } = string.Empty;
    public string ProcessingStatus { get; private set; } = "Processed";
    public Guid? RelatedPaymentId { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset ReceivedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PaymentWebhookEvent Create(
        Guid tenantId,
        string providerName,
        string externalEventId,
        string eventType,
        bool signatureVerified,
        string payloadHash,
        string processingStatus,
        Guid? relatedPaymentId,
        string? errorMessage,
        DateTimeOffset receivedAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ProviderName = providerName.Trim(),
        ExternalEventId = externalEventId.Trim(),
        EventType = eventType.Trim(),
        SignatureVerified = signatureVerified,
        PayloadHash = payloadHash,
        ProcessingStatus = processingStatus,
        RelatedPaymentId = relatedPaymentId,
        ErrorMessage = string.IsNullOrWhiteSpace(errorMessage) ? null : errorMessage.Trim(),
        ReceivedAtUtc = receivedAtUtc
    };
}

public sealed class PaymentRefund : AuditableEntity<Guid>, ITenantEntity
{
    private PaymentRefund() { }

    public Guid TenantId { get; private set; }
    public Guid FinancePaymentId { get; private set; }
    public Guid StudentId { get; private set; }
    public string RefundNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public RefundStatus Status { get; private set; } = RefundStatus.PendingApproval;
    public string RequestedBy { get; private set; } = string.Empty;
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public string? ReviewerNotes { get; private set; }
    public string? ProviderRefundReference { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PaymentRefund Create(
        Guid tenantId,
        Guid paymentId,
        Guid studentId,
        string refundNumber,
        decimal amount,
        string reason,
        string requestedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FinancePaymentId = paymentId,
        StudentId = studentId,
        RefundNumber = refundNumber.Trim().ToUpperInvariant(),
        Amount = Math.Max(0.01m, Math.Round(amount, 2, MidpointRounding.AwayFromZero)),
        Reason = reason.Trim(),
        Status = RefundStatus.PendingApproval,
        RequestedBy = requestedBy,
        RequestedAtUtc = now
    };

    public void ApproveAndProcess(string reviewedBy, DateTimeOffset now, string? reviewerNotes, string? providerRefundReference)
    {
        if (Status != RefundStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only pending refund requests can be approved.");
        }

        ReviewedBy = reviewedBy;
        ReviewedAtUtc = now;
        ReviewerNotes = string.IsNullOrWhiteSpace(reviewerNotes) ? null : reviewerNotes.Trim();
        ProviderRefundReference = string.IsNullOrWhiteSpace(providerRefundReference) ? null : providerRefundReference.Trim();
        ProcessedAtUtc = now;
        Status = RefundStatus.Processed;
    }

    public void Reject(string reviewedBy, DateTimeOffset now, string? reviewerNotes)
    {
        if (Status != RefundStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only pending refund requests can be rejected.");
        }

        ReviewedBy = reviewedBy;
        ReviewedAtUtc = now;
        ReviewerNotes = string.IsNullOrWhiteSpace(reviewerNotes) ? null : reviewerNotes.Trim();
        Status = RefundStatus.Rejected;
    }
}

public sealed class LedgerAccount : AuditableEntity<Guid>, ITenantEntity
{
    private LedgerAccount() { }

    public Guid TenantId { get; private set; }
    public string AccountCode { get; private set; } = string.Empty;
    public string AccountName { get; private set; } = string.Empty;
    public LedgerAccountType AccountType { get; private set; }
    public bool IsSystemAccount { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LedgerAccount Create(
        Guid tenantId,
        string accountCode,
        string accountName,
        LedgerAccountType accountType,
        bool isSystemAccount,
        string? description = null) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AccountCode = accountCode.Trim().ToUpperInvariant(),
        AccountName = accountName.Trim(),
        AccountType = accountType,
        IsSystemAccount = isSystemAccount,
        IsActive = true,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
    };
}

public sealed class LedgerJournalEntry : AuditableEntity<Guid>, ITenantEntity
{
    private LedgerJournalEntry() { }

    public Guid TenantId { get; private set; }
    public string JournalNumber { get; private set; } = string.Empty;
    public DateOnly EntryDate { get; private set; }
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid? ReferenceId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal TotalDebit { get; private set; }
    public decimal TotalCredit { get; private set; }
    public string PostedBy { get; private set; } = string.Empty;
    public DateTimeOffset PostedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static (LedgerJournalEntry Entry, List<LedgerJournalLine> Lines) CreateBalanced(
        Guid tenantId,
        string journalNumber,
        DateOnly entryDate,
        string referenceType,
        Guid? referenceId,
        string description,
        IReadOnlyList<(Guid AccountId, LedgerEntryDirection Direction, decimal Amount, string? Narration)> lineSpecs,
        string postedBy,
        DateTimeOffset now)
    {
        if (lineSpecs.Count < 2)
        {
            throw new InvalidOperationException("A balanced journal entry requires at least two lines.");
        }

        var totalDebit = Math.Round(lineSpecs.Where(l => l.Direction == LedgerEntryDirection.Debit).Sum(l => l.Amount), 2, MidpointRounding.AwayFromZero);
        var totalCredit = Math.Round(lineSpecs.Where(l => l.Direction == LedgerEntryDirection.Credit).Sum(l => l.Amount), 2, MidpointRounding.AwayFromZero);

        if (totalDebit <= 0m || totalDebit != totalCredit)
        {
            throw new InvalidOperationException($"Unbalanced ledger entry: total debit ({totalDebit:0.00}) must equal total credit ({totalCredit:0.00}) and be positive.");
        }

        var entry = new LedgerJournalEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            JournalNumber = journalNumber.Trim().ToUpperInvariant(),
            EntryDate = entryDate,
            ReferenceType = referenceType.Trim(),
            ReferenceId = referenceId,
            Description = description.Trim(),
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            PostedBy = postedBy,
            PostedAtUtc = now
        };

        var lines = lineSpecs.Select((spec, idx) =>
            LedgerJournalLine.Create(tenantId, entry.Id, spec.AccountId, spec.Direction, spec.Amount, spec.Narration, idx + 1)).ToList();

        return (entry, lines);
    }
}

public sealed class LedgerJournalLine : AuditableEntity<Guid>, ITenantEntity
{
    private LedgerJournalLine() { }

    public Guid TenantId { get; private set; }
    public Guid LedgerJournalEntryId { get; private set; }
    public Guid LedgerAccountId { get; private set; }
    public LedgerEntryDirection Direction { get; private set; }
    public decimal Amount { get; private set; }
    public string? Narration { get; private set; }
    public int LineOrder { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LedgerJournalLine Create(
        Guid tenantId,
        Guid journalEntryId,
        Guid accountId,
        LedgerEntryDirection direction,
        decimal amount,
        string? narration,
        int lineOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LedgerJournalEntryId = journalEntryId,
        LedgerAccountId = accountId,
        Direction = direction,
        Amount = Math.Max(0.01m, Math.Round(amount, 2, MidpointRounding.AwayFromZero)),
        Narration = string.IsNullOrWhiteSpace(narration) ? null : narration.Trim(),
        LineOrder = Math.Max(1, lineOrder)
    };
}

public sealed class FeeReminderLog : AuditableEntity<Guid>, ITenantEntity
{
    private FeeReminderLog() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid FeeInvoiceId { get; private set; }
    public ReminderChannel Channel { get; private set; } = ReminderChannel.Both;
    public decimal DueAmount { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string SentBy { get; private set; } = string.Empty;
    public DateTimeOffset SentAtUtc { get; private set; }
    public string DeliveryStatus { get; private set; } = "Dispatched";

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FeeReminderLog Create(
        Guid tenantId,
        Guid studentId,
        Guid invoiceId,
        ReminderChannel channel,
        decimal dueAmount,
        string subject,
        string message,
        string sentBy,
        DateTimeOffset sentAtUtc,
        string deliveryStatus = "Dispatched") => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        FeeInvoiceId = invoiceId,
        Channel = channel,
        DueAmount = Math.Max(0m, Math.Round(dueAmount, 2, MidpointRounding.AwayFromZero)),
        Subject = subject.Trim(),
        Message = message.Trim(),
        SentBy = sentBy,
        SentAtUtc = sentAtUtc,
        DeliveryStatus = deliveryStatus
    };
}
