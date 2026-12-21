using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Finance;

public sealed class StudentFeeAssignment : AuditableEntity<Guid>, ITenantEntity
{
    private StudentFeeAssignment() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid FeeStructureId { get; private set; }
    public Guid? InstallmentPlanTemplateId { get; private set; }
    public Guid? AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public string AssignmentCode { get; private set; } = string.Empty;
    public string CurrencyCode { get; private set; } = "INR";
    public decimal GrossAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal ConcessionAmount { get; private set; }
    public decimal LateFeeAmount { get; private set; }
    public decimal NetPayableAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public DateOnly AssignedDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public Guid? SyncedStudentFeeItemId { get; private set; }
    public string? Notes { get; private set; }

    public decimal NetCollectedAmount => Math.Max(0m, PaidAmount - RefundedAmount);
    public decimal BalanceAmount => Math.Max(0m, NetPayableAmount - NetCollectedAmount);

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentFeeAssignment Create(
        Guid tenantId,
        Guid studentId,
        Guid feeStructureId,
        Guid? installmentPlanTemplateId,
        Guid? academicYearId,
        Guid? semesterId,
        string assignmentCode,
        string currencyCode,
        decimal grossAmount,
        decimal taxAmount,
        decimal concessionAmount,
        DateOnly assignedDate,
        DateOnly dueDate,
        Guid? syncedStudentFeeItemId,
        string? notes)
    {
        var gross = Math.Max(0m, Math.Round(grossAmount, 2, MidpointRounding.AwayFromZero));
        var tax = Math.Max(0m, Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero));
        var concession = Math.Clamp(Math.Round(concessionAmount, 2, MidpointRounding.AwayFromZero), 0m, gross + tax);

        return new StudentFeeAssignment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            StudentId = studentId,
            FeeStructureId = feeStructureId,
            InstallmentPlanTemplateId = installmentPlanTemplateId,
            AcademicYearId = academicYearId,
            SemesterId = semesterId,
            AssignmentCode = assignmentCode.Trim().ToUpperInvariant(),
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
            GrossAmount = gross,
            TaxAmount = tax,
            ConcessionAmount = concession,
            LateFeeAmount = 0m,
            NetPayableAmount = Math.Max(0m, gross + tax - concession),
            PaidAmount = 0m,
            RefundedAmount = 0m,
            AssignedDate = assignedDate,
            DueDate = dueDate,
            SyncedStudentFeeItemId = syncedStudentFeeItemId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };
    }

    public void LinkSyncedFeeItem(Guid studentFeeItemId) => SyncedStudentFeeItemId = studentFeeItemId;

    public decimal ApplyConcession(decimal amount)
    {
        if (amount <= 0m) return 0m;

        var maxAllowed = Math.Max(0m, BalanceAmount);
        var applied = Math.Min(Math.Round(amount, 2, MidpointRounding.AwayFromZero), maxAllowed);
        ConcessionAmount += applied;
        RecalculateNetPayable();
        return applied;
    }

    public decimal ApplyLateFee(decimal amount)
    {
        if (amount <= 0m) return 0m;

        var added = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        LateFeeAmount += added;
        RecalculateNetPayable();
        return added;
    }

    public void ApplyPayment(decimal amount)
    {
        if (amount <= 0m) throw new InvalidOperationException("Payment amount must be greater than zero.");
        if (amount > BalanceAmount + 0.01m)
        {
            throw new InvalidOperationException($"Payment exceeds remaining fee assignment balance ({BalanceAmount:0.00}).");
        }

        PaidAmount = Math.Round(PaidAmount + amount, 2, MidpointRounding.AwayFromZero);
    }

    public void ApplyRefund(decimal amount)
    {
        if (amount <= 0m) throw new InvalidOperationException("Refund amount must be greater than zero.");
        if (amount > NetCollectedAmount + 0.01m)
        {
            throw new InvalidOperationException($"Refund exceeds net collected amount ({NetCollectedAmount:0.00}).");
        }

        RefundedAmount = Math.Round(RefundedAmount + amount, 2, MidpointRounding.AwayFromZero);
    }

    private void RecalculateNetPayable()
    {
        NetPayableAmount = Math.Max(0m, Math.Round(GrossAmount + TaxAmount + LateFeeAmount - ConcessionAmount, 2, MidpointRounding.AwayFromZero));
    }
}

public sealed class StudentConcessionAward : AuditableEntity<Guid>, ITenantEntity
{
    private StudentConcessionAward() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid StudentFeeAssignmentId { get; private set; }
    public Guid SchemeId { get; private set; }
    public string SchemeName { get; private set; } = string.Empty;
    public ConcessionOrScholarshipKind Kind { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public string AwardedBy { get; private set; } = string.Empty;
    public DateTimeOffset AwardedAtUtc { get; private set; }
    public string? Justification { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentConcessionAward Create(
        Guid tenantId,
        Guid studentId,
        Guid assignmentId,
        Guid schemeId,
        string schemeName,
        ConcessionOrScholarshipKind kind,
        decimal discountAmount,
        string awardedBy,
        DateTimeOffset awardedAtUtc,
        string? justification) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        StudentFeeAssignmentId = assignmentId,
        SchemeId = schemeId,
        SchemeName = schemeName.Trim(),
        Kind = kind,
        DiscountAmount = Math.Max(0m, Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero)),
        AwardedBy = awardedBy,
        AwardedAtUtc = awardedAtUtc,
        Justification = string.IsNullOrWhiteSpace(justification) ? null : justification.Trim()
    };
}

public sealed class FeeInvoice : AuditableEntity<Guid>, ITenantEntity
{
    private FeeInvoice() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid StudentFeeAssignmentId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public string CurrencyCode { get; private set; } = "INR";
    public DateOnly IssueDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal LateFeeTotal { get; private set; }
    public decimal GrandTotal { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Issued;
    public string? BillingAddress { get; private set; }
    public string? Notes { get; private set; }

    public decimal NetCollectedAmount => Math.Max(0m, PaidAmount - RefundedAmount);
    public decimal BalanceAmount => Math.Max(0m, GrandTotal - NetCollectedAmount);

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FeeInvoice Create(
        Guid tenantId,
        Guid studentId,
        Guid assignmentId,
        string invoiceNumber,
        string currencyCode,
        DateOnly issueDate,
        DateOnly dueDate,
        decimal subTotal,
        decimal taxTotal,
        decimal discountTotal,
        string? billingAddress,
        string? notes)
    {
        var sub = Math.Max(0m, Math.Round(subTotal, 2, MidpointRounding.AwayFromZero));
        var tax = Math.Max(0m, Math.Round(taxTotal, 2, MidpointRounding.AwayFromZero));
        var disc = Math.Clamp(Math.Round(discountTotal, 2, MidpointRounding.AwayFromZero), 0m, sub + tax);
        var grand = Math.Max(0m, sub + tax - disc);

        return new FeeInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            StudentId = studentId,
            StudentFeeAssignmentId = assignmentId,
            InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant(),
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
            IssueDate = issueDate,
            DueDate = dueDate,
            SubTotal = sub,
            TaxTotal = tax,
            DiscountTotal = disc,
            LateFeeTotal = 0m,
            GrandTotal = grand,
            PaidAmount = 0m,
            RefundedAmount = 0m,
            Status = grand == 0m ? InvoiceStatus.Paid : InvoiceStatus.Issued,
            BillingAddress = string.IsNullOrWhiteSpace(billingAddress) ? null : billingAddress.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };
    }

    public void ApplyConcession(decimal amount, DateOnly today)
    {
        if (Status == InvoiceStatus.Voided || amount <= 0m) return;
        DiscountTotal = Math.Round(DiscountTotal + amount, 2, MidpointRounding.AwayFromZero);
        GrandTotal = Math.Max(0m, Math.Round(SubTotal + TaxTotal + LateFeeTotal - DiscountTotal, 2, MidpointRounding.AwayFromZero));
        RecalculateStatus(today);
    }

    public void ApplyLateFee(decimal amount, DateOnly today)
    {
        if (Status == InvoiceStatus.Voided || amount <= 0m) return;
        LateFeeTotal = Math.Round(LateFeeTotal + amount, 2, MidpointRounding.AwayFromZero);
        GrandTotal = Math.Max(0m, Math.Round(SubTotal + TaxTotal + LateFeeTotal - DiscountTotal, 2, MidpointRounding.AwayFromZero));
        RecalculateStatus(today);
    }

    public void ApplyPayment(decimal amount, DateOnly today)
    {
        if (Status == InvoiceStatus.Voided) throw new InvalidOperationException("Cannot collect payment against a voided invoice.");
        if (amount <= 0m) throw new InvalidOperationException("Payment amount must be greater than zero.");
        if (amount > BalanceAmount + 0.01m) throw new InvalidOperationException($"Payment exceeds invoice balance ({BalanceAmount:0.00}).");

        PaidAmount = Math.Round(PaidAmount + amount, 2, MidpointRounding.AwayFromZero);
        RecalculateStatus(today);
    }

    public void ApplyRefund(decimal amount, DateOnly today)
    {
        if (amount <= 0m) throw new InvalidOperationException("Refund amount must be greater than zero.");
        if (amount > NetCollectedAmount + 0.01m) throw new InvalidOperationException("Refund exceeds net collected amount on invoice.");

        RefundedAmount = Math.Round(RefundedAmount + amount, 2, MidpointRounding.AwayFromZero);
        RecalculateStatus(today);
    }

    public void RecalculateStatus(DateOnly today)
    {
        if (Status == InvoiceStatus.Voided) return;

        if (BalanceAmount <= 0m && GrandTotal >= 0m)
        {
            Status = InvoiceStatus.Paid;
        }
        else if (NetCollectedAmount > 0m)
        {
            Status = InvoiceStatus.PartiallyPaid;
        }
        else
        {
            Status = today > DueDate ? InvoiceStatus.Overdue : InvoiceStatus.Issued;
        }
    }

    public void Void()
    {
        if (NetCollectedAmount > 0m) throw new InvalidOperationException("Refund collected payments before voiding an invoice.");
        Status = InvoiceStatus.Voided;
    }
}

public sealed class FeeInvoiceLine : AuditableEntity<Guid>, ITenantEntity
{
    private FeeInvoiceLine() { }

    public Guid TenantId { get; private set; }
    public Guid FeeInvoiceId { get; private set; }
    public string ComponentCode { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public FeeComponentCategory Category { get; private set; }
    public decimal BaseAmount { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal LineTotal { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FeeInvoiceLine Create(
        Guid tenantId,
        Guid feeInvoiceId,
        string componentCode,
        string description,
        FeeComponentCategory category,
        decimal baseAmount,
        decimal taxRatePercent,
        decimal taxAmount,
        decimal lineTotal) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FeeInvoiceId = feeInvoiceId,
        ComponentCode = componentCode.Trim().ToUpperInvariant(),
        Description = description.Trim(),
        Category = category,
        BaseAmount = Math.Round(baseAmount, 2, MidpointRounding.AwayFromZero),
        TaxRatePercent = Math.Round(taxRatePercent, 2, MidpointRounding.AwayFromZero),
        TaxAmount = Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
        LineTotal = Math.Round(lineTotal, 2, MidpointRounding.AwayFromZero)
    };
}

public sealed class FeeInstallment : AuditableEntity<Guid>, ITenantEntity
{
    private FeeInstallment() { }

    public Guid TenantId { get; private set; }
    public Guid FeeInvoiceId { get; private set; }
    public Guid StudentId { get; private set; }
    public int SequenceNumber { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public DateOnly DueDate { get; private set; }
    public decimal ScheduledAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal LateFeeAmount { get; private set; }
    public InstallmentStatus Status { get; private set; } = InstallmentStatus.Pending;

    public decimal RemainingAmount => Math.Max(0m, ScheduledAmount + LateFeeAmount - PaidAmount);

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FeeInstallment Create(
        Guid tenantId,
        Guid feeInvoiceId,
        Guid studentId,
        int sequenceNumber,
        string title,
        DateOnly dueDate,
        decimal scheduledAmount) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FeeInvoiceId = feeInvoiceId,
        StudentId = studentId,
        SequenceNumber = Math.Max(1, sequenceNumber),
        Title = title.Trim(),
        DueDate = dueDate,
        ScheduledAmount = Math.Max(0m, Math.Round(scheduledAmount, 2, MidpointRounding.AwayFromZero)),
        PaidAmount = 0m,
        LateFeeAmount = 0m,
        Status = scheduledAmount == 0m ? InstallmentStatus.Paid : InstallmentStatus.Pending
    };

    public decimal ApplyPayment(decimal availablePayment, DateOnly today)
    {
        if (availablePayment <= 0m || RemainingAmount <= 0m) return 0m;

        var allocated = Math.Min(Math.Round(availablePayment, 2, MidpointRounding.AwayFromZero), RemainingAmount);
        PaidAmount = Math.Round(PaidAmount + allocated, 2, MidpointRounding.AwayFromZero);
        RefreshStatus(today);
        return allocated;
    }

    public void AdjustScheduledAmount(decimal newScheduledAmount, DateOnly today)
    {
        ScheduledAmount = Math.Max(0m, Math.Round(newScheduledAmount, 2, MidpointRounding.AwayFromZero));
        RefreshStatus(today);
    }

    public void AddLateFee(decimal lateFee, DateOnly today)
    {
        if (lateFee <= 0m) return;
        LateFeeAmount = Math.Round(LateFeeAmount + lateFee, 2, MidpointRounding.AwayFromZero);
        RefreshStatus(today);
    }

    public void RefreshStatus(DateOnly today)
    {
        if (RemainingAmount <= 0m)
        {
            Status = InstallmentStatus.Paid;
        }
        else if (PaidAmount > 0m)
        {
            Status = InstallmentStatus.PartiallyPaid;
        }
        else
        {
            Status = today > DueDate ? InstallmentStatus.Overdue : InstallmentStatus.Pending;
        }
    }
}
