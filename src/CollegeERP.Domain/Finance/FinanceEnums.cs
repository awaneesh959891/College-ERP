namespace CollegeERP.Domain.Finance;

public enum FeeComponentCategory
{
    Tuition = 1,
    Laboratory = 2,
    Library = 3,
    Examination = 4,
    Hostel = 5,
    Transport = 6,
    Development = 7,
    Registration = 8,
    Other = 9
}

public enum TaxCalculationMode
{
    Exclusive = 1,
    Inclusive = 2
}

public enum DiscountType
{
    Percentage = 1,
    FixedAmount = 2
}

public enum ConcessionOrScholarshipKind
{
    Concession = 1,
    Scholarship = 2,
    Grant = 3,
    Waiver = 4
}

public enum LateFeeRuleType
{
    None = 0,
    FlatOnce = 1,
    DailyFixed = 2,
    PercentageOfOverdue = 3
}

public enum InvoiceStatus
{
    Issued = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4,
    Voided = 5
}

public enum InstallmentStatus
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4
}

public enum PaymentChannel
{
    OnlineGateway = 1,
    Cash = 2,
    BankTransfer = 3,
    Cheque = 4,
    Upi = 5,
    DemandDraft = 6
}

public enum PaymentStatus
{
    Initiated = 1,
    PendingVerification = 2,
    Verified = 3,
    Captured = 4,
    Failed = 5,
    Refunded = 6,
    PartiallyRefunded = 7
}

public enum RefundStatus
{
    PendingApproval = 1,
    Approved = 2,
    Processed = 3,
    Rejected = 4
}

public enum LedgerAccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Revenue = 4,
    Expense = 5
}

public enum LedgerEntryDirection
{
    Debit = 1,
    Credit = 2
}

public enum ReconciliationStatus
{
    Unreconciled = 1,
    Matched = 2,
    Discrepancy = 3
}

public enum ReminderChannel
{
    Email = 1,
    PortalNotice = 2,
    Both = 3
}
