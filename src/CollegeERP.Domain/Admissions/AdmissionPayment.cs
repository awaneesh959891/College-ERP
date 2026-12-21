using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionPayment : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionPayment() { }

    public Guid TenantId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public PaymentPurpose Purpose { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public string PaymentMethod { get; private set; } = string.Empty;
    public string TransactionReference { get; private set; } = string.Empty;
    public string ReceiptNumber { get; private set; } = string.Empty;
    public AdmissionPaymentStatus Status { get; private set; } = AdmissionPaymentStatus.Paid;
    public DateTimeOffset PaidAtUtc { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionPayment Create(
        Guid tenantId,
        Guid applicationId,
        PaymentPurpose purpose,
        decimal amount,
        string currencyCode,
        string paymentMethod,
        string transactionReference,
        string receiptNumber,
        DateTimeOffset paidAtUtc,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ApplicationId = applicationId,
        Purpose = purpose,
        Amount = Math.Max(0m, amount),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        PaymentMethod = paymentMethod.Trim(),
        TransactionReference = transactionReference.Trim(),
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant(),
        Status = AdmissionPaymentStatus.Paid,
        PaidAtUtc = paidAtUtc,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };
}
