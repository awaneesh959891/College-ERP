using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Hr;

public sealed class HrDesignation : AuditableEntity<Guid>, ITenantEntity
{
    private HrDesignation() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string GradeLevel { get; private set; } = "L1";
    public decimal MinMonthlySalary { get; private set; }
    public decimal MaxMonthlySalary { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrDesignation Create(
        Guid tenantId,
        string code,
        string title,
        string gradeLevel,
        decimal minMonthlySalary,
        decimal maxMonthlySalary) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        GradeLevel = string.IsNullOrWhiteSpace(gradeLevel) ? "L1" : gradeLevel.Trim().ToUpperInvariant(),
        MinMonthlySalary = Math.Max(0m, Math.Round(minMonthlySalary, 2, MidpointRounding.AwayFromZero)),
        MaxMonthlySalary = Math.Max(Math.Max(0m, minMonthlySalary), Math.Round(maxMonthlySalary, 2, MidpointRounding.AwayFromZero)),
        IsActive = true
    };
}

public sealed class HrEmployee : AuditableEntity<Guid>, ITenantEntity
{
    private HrEmployee() { }

    public Guid TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public Guid? FacultyProfileId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? DesignationId { get; private set; }
    public Guid? ReportingManagerId { get; private set; }
    public Guid? SalaryStructureId { get; private set; }

    public string EmployeeCode { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public DateOnly DateOfJoining { get; private set; }
    public HrEmploymentType EmploymentType { get; private set; } = HrEmploymentType.FullTime;
    public HrEmploymentStatus Status { get; private set; } = HrEmploymentStatus.Onboarding;

    public decimal BaseMonthlySalary { get; private set; }
    public decimal AnnualCtc { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public string? BankName { get; private set; }
    public string? BankAccountMasked { get; private set; }
    public string? TaxIdentifier { get; private set; }
    public bool OnboardingChecklistCompleted { get; private set; }
    public DateTimeOffset? OnboardedAtUtc { get; private set; }
    public DateOnly? ExitDate { get; private set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrEmployee Create(
        Guid tenantId,
        string employeeCode,
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        DateOnly dateOfJoining,
        HrEmploymentType employmentType,
        Guid? departmentId,
        Guid? designationId,
        Guid? reportingManagerId,
        Guid? salaryStructureId,
        decimal baseMonthlySalary,
        decimal annualCtc,
        string currencyCode,
        string? bankName,
        string? bankAccountMasked,
        string? taxIdentifier,
        Guid? userId = null,
        Guid? facultyProfileId = null) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        UserId = userId,
        FacultyProfileId = facultyProfileId,
        DepartmentId = departmentId,
        DesignationId = designationId,
        ReportingManagerId = reportingManagerId,
        SalaryStructureId = salaryStructureId,
        EmployeeCode = employeeCode.Trim().ToUpperInvariant(),
        FirstName = firstName.Trim(),
        LastName = lastName.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PhoneNumber = phoneNumber.Trim(),
        DateOfJoining = dateOfJoining,
        EmploymentType = employmentType,
        Status = HrEmploymentStatus.Onboarding,
        BaseMonthlySalary = Math.Max(0m, Math.Round(baseMonthlySalary, 2, MidpointRounding.AwayFromZero)),
        AnnualCtc = Math.Max(0m, Math.Round(annualCtc, 2, MidpointRounding.AwayFromZero)),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        BankName = string.IsNullOrWhiteSpace(bankName) ? null : bankName.Trim(),
        BankAccountMasked = string.IsNullOrWhiteSpace(bankAccountMasked) ? null : bankAccountMasked.Trim(),
        TaxIdentifier = string.IsNullOrWhiteSpace(taxIdentifier) ? null : taxIdentifier.Trim(),
        OnboardingChecklistCompleted = false
    };

    public void UpdateEmployment(
        Guid? departmentId,
        Guid? designationId,
        Guid? reportingManagerId,
        Guid? salaryStructureId,
        decimal baseMonthlySalary,
        decimal annualCtc,
        HrEmploymentStatus status,
        string? bankName,
        string? bankAccountMasked,
        string? taxIdentifier)
    {
        DepartmentId = departmentId;
        DesignationId = designationId;
        ReportingManagerId = reportingManagerId;
        SalaryStructureId = salaryStructureId;
        BaseMonthlySalary = Math.Max(0m, Math.Round(baseMonthlySalary, 2, MidpointRounding.AwayFromZero));
        AnnualCtc = Math.Max(0m, Math.Round(annualCtc, 2, MidpointRounding.AwayFromZero));
        Status = status;
        BankName = string.IsNullOrWhiteSpace(bankName) ? BankName : bankName.Trim();
        BankAccountMasked = string.IsNullOrWhiteSpace(bankAccountMasked) ? BankAccountMasked : bankAccountMasked.Trim();
        TaxIdentifier = string.IsNullOrWhiteSpace(taxIdentifier) ? TaxIdentifier : taxIdentifier.Trim();
    }

    public void CompleteOnboarding(DateTimeOffset now)
    {
        OnboardingChecklistCompleted = true;
        OnboardedAtUtc = now;
        if (Status == HrEmploymentStatus.Onboarding)
        {
            Status = HrEmploymentStatus.Active;
        }
    }

    public void TransitionToNotice()
    {
        if (Status is HrEmploymentStatus.Exited or HrEmploymentStatus.Terminated)
        {
            throw new InvalidOperationException("Exited or terminated employees cannot enter notice period.");
        }

        Status = HrEmploymentStatus.OnNotice;
    }

    public void CompleteExit(DateOnly exitDate, HrExitType exitType)
    {
        ExitDate = exitDate;
        Status = exitType == HrExitType.Termination ? HrEmploymentStatus.Terminated : HrEmploymentStatus.Exited;
    }
}

public sealed class HrLeavePolicy : AuditableEntity<Guid>, ITenantEntity
{
    private HrLeavePolicy() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal AnnualAllocationDays { get; private set; }
    public decimal MaxCarryForwardDays { get; private set; }
    public bool IsPaidLeave { get; private set; } = true;
    public int RequiredApprovalSteps { get; private set; } = 1;
    public Guid? ApprovalWorkflowId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrLeavePolicy Create(
        Guid tenantId,
        string code,
        string name,
        decimal annualAllocationDays,
        decimal maxCarryForwardDays,
        bool isPaidLeave,
        int requiredApprovalSteps,
        Guid? approvalWorkflowId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        AnnualAllocationDays = Math.Max(0m, Math.Round(annualAllocationDays, 2, MidpointRounding.AwayFromZero)),
        MaxCarryForwardDays = Math.Max(0m, Math.Round(maxCarryForwardDays, 2, MidpointRounding.AwayFromZero)),
        IsPaidLeave = isPaidLeave,
        RequiredApprovalSteps = Math.Clamp(requiredApprovalSteps, 1, 5),
        ApprovalWorkflowId = approvalWorkflowId,
        IsActive = true
    };
}

public sealed class HrLeaveRequest : AuditableEntity<Guid>, ITenantEntity
{
    private HrLeaveRequest() { }

    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid LeavePolicyId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public DateOnly FromDate { get; private set; }
    public DateOnly ToDate { get; private set; }
    public decimal TotalDays { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public int CurrentApprovalStep { get; private set; }
    public int TotalApprovalSteps { get; private set; } = 1;
    public HrLeaveRequestStatus Status { get; private set; } = HrLeaveRequestStatus.Pending;
    public string? ApprovalNotes { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrLeaveRequest Create(
        Guid tenantId,
        Guid employeeId,
        Guid leavePolicyId,
        string requestNumber,
        DateOnly fromDate,
        DateOnly toDate,
        string reason,
        int totalApprovalSteps)
    {
        if (toDate < fromDate)
        {
            throw new InvalidOperationException("End date cannot precede start date.");
        }

        var days = toDate.DayNumber - fromDate.DayNumber + 1;
        return new HrLeaveRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            LeavePolicyId = leavePolicyId,
            RequestNumber = requestNumber.Trim().ToUpperInvariant(),
            FromDate = fromDate,
            ToDate = toDate,
            TotalDays = days,
            Reason = reason.Trim(),
            CurrentApprovalStep = 0,
            TotalApprovalSteps = Math.Clamp(totalApprovalSteps, 1, 5),
            Status = HrLeaveRequestStatus.Pending
        };
    }

    public void ApproveStep(string actor, DateTimeOffset now, string? notes)
    {
        if (Status is HrLeaveRequestStatus.Approved or HrLeaveRequestStatus.Rejected or HrLeaveRequestStatus.Cancelled)
        {
            throw new InvalidOperationException($"Leave request in '{Status}' status cannot be approved.");
        }

        CurrentApprovalStep++;
        ApprovalNotes = string.IsNullOrWhiteSpace(notes) ? ApprovalNotes : notes.Trim();
        ApprovedBy = actor.Trim();
        ApprovedAtUtc = now;

        Status = CurrentApprovalStep >= TotalApprovalSteps
            ? HrLeaveRequestStatus.Approved
            : HrLeaveRequestStatus.ManagerApproved;
    }

    public void Reject(string actor, DateTimeOffset now, string? notes)
    {
        if (Status is HrLeaveRequestStatus.Approved or HrLeaveRequestStatus.Cancelled)
        {
            throw new InvalidOperationException($"Leave request in '{Status}' status cannot be rejected.");
        }

        Status = HrLeaveRequestStatus.Rejected;
        ApprovedBy = actor.Trim();
        ApprovedAtUtc = now;
        ApprovalNotes = string.IsNullOrWhiteSpace(notes) ? "Rejected" : notes.Trim();
    }
}

public sealed class HrAttendanceRecord : AuditableEntity<Guid>, ITenantEntity
{
    private HrAttendanceRecord() { }

    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateOnly AttendanceDate { get; private set; }
    public HrAttendanceStatus Status { get; private set; } = HrAttendanceStatus.Present;
    public DateTimeOffset? CheckInAtUtc { get; private set; }
    public DateTimeOffset? CheckOutAtUtc { get; private set; }
    public decimal WorkedHours { get; private set; }
    public decimal OvertimeHours { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrAttendanceRecord Create(
        Guid tenantId,
        Guid employeeId,
        DateOnly attendanceDate,
        HrAttendanceStatus status,
        DateTimeOffset? checkInAtUtc,
        DateTimeOffset? checkOutAtUtc,
        decimal workedHours,
        decimal overtimeHours,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        EmployeeId = employeeId,
        AttendanceDate = attendanceDate,
        Status = status,
        CheckInAtUtc = checkInAtUtc,
        CheckOutAtUtc = checkOutAtUtc,
        WorkedHours = Math.Clamp(Math.Round(workedHours, 2, MidpointRounding.AwayFromZero), 0m, 24m),
        OvertimeHours = Math.Clamp(Math.Round(overtimeHours, 2, MidpointRounding.AwayFromZero), 0m, 16m),
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void Update(
        HrAttendanceStatus status,
        DateTimeOffset? checkInAtUtc,
        DateTimeOffset? checkOutAtUtc,
        decimal workedHours,
        decimal overtimeHours,
        string? remarks)
    {
        Status = status;
        CheckInAtUtc = checkInAtUtc;
        CheckOutAtUtc = checkOutAtUtc;
        WorkedHours = Math.Clamp(Math.Round(workedHours, 2, MidpointRounding.AwayFromZero), 0m, 24m);
        OvertimeHours = Math.Clamp(Math.Round(overtimeHours, 2, MidpointRounding.AwayFromZero), 0m, 16m);
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
    }
}

public sealed class HrPayrollConfiguration : AuditableEntity<Guid>, ITenantEntity
{
    private HrPayrollConfiguration() { }

    public Guid TenantId { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public PayrollPayFrequency PayFrequency { get; private set; } = PayrollPayFrequency.Monthly;
    public int StandardWorkingDaysPerMonth { get; private set; } = 30;
    public int PayDayOfMonth { get; private set; } = 28;
    public bool AutoDeductUnpaidLeave { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrPayrollConfiguration Create(
        Guid tenantId,
        string currencyCode,
        PayrollPayFrequency payFrequency,
        int standardWorkingDaysPerMonth,
        int payDayOfMonth,
        bool autoDeductUnpaidLeave) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        PayFrequency = payFrequency,
        StandardWorkingDaysPerMonth = Math.Clamp(standardWorkingDaysPerMonth, 15, 31),
        PayDayOfMonth = Math.Clamp(payDayOfMonth, 1, 28),
        AutoDeductUnpaidLeave = autoDeductUnpaidLeave,
        IsActive = true
    };

    public void Update(
        string currencyCode,
        PayrollPayFrequency payFrequency,
        int standardWorkingDaysPerMonth,
        int payDayOfMonth,
        bool autoDeductUnpaidLeave)
    {
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant();
        PayFrequency = payFrequency;
        StandardWorkingDaysPerMonth = Math.Clamp(standardWorkingDaysPerMonth, 15, 31);
        PayDayOfMonth = Math.Clamp(payDayOfMonth, 1, 28);
        AutoDeductUnpaidLeave = autoDeductUnpaidLeave;
    }
}

public sealed class HrStatutoryRule : AuditableEntity<Guid>, ITenantEntity
{
    private HrStatutoryRule() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public StatutoryRuleCategory Category { get; private set; }
    public StatutoryCalculationMethod CalculationMethod { get; private set; }
    public StatutoryRuleParty AppliesTo { get; private set; }
    public decimal RatePercent { get; private set; }
    public decimal FlatAmount { get; private set; }
    public decimal? WageCeiling { get; private set; }
    public decimal? MinThreshold { get; private set; }
    public string? ProgressiveSlabsJson { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrStatutoryRule Create(
        Guid tenantId,
        string code,
        string name,
        StatutoryRuleCategory category,
        StatutoryCalculationMethod calculationMethod,
        StatutoryRuleParty appliesTo,
        decimal ratePercent,
        decimal flatAmount,
        decimal? wageCeiling,
        decimal? minThreshold,
        string? progressiveSlabsJson,
        int displayOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Category = category,
        CalculationMethod = calculationMethod,
        AppliesTo = appliesTo,
        RatePercent = Math.Max(0m, Math.Round(ratePercent, 4, MidpointRounding.AwayFromZero)),
        FlatAmount = Math.Max(0m, Math.Round(flatAmount, 2, MidpointRounding.AwayFromZero)),
        WageCeiling = wageCeiling.HasValue ? Math.Max(0m, Math.Round(wageCeiling.Value, 2, MidpointRounding.AwayFromZero)) : null,
        MinThreshold = minThreshold.HasValue ? Math.Max(0m, Math.Round(minThreshold.Value, 2, MidpointRounding.AwayFromZero)) : null,
        ProgressiveSlabsJson = string.IsNullOrWhiteSpace(progressiveSlabsJson) ? null : progressiveSlabsJson.Trim(),
        DisplayOrder = displayOrder,
        IsActive = true
    };

    public void SetActive(bool active) => IsActive = active;
}

public sealed class HrSalaryStructure : AuditableEntity<Guid>, ITenantEntity
{
    private HrSalaryStructure() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrSalaryStructure Create(Guid tenantId, string code, string name, string? description) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = true
    };
}

public sealed class HrSalaryComponent : AuditableEntity<Guid>, ITenantEntity
{
    private HrSalaryComponent() { }

    public Guid TenantId { get; private set; }
    public Guid SalaryStructureId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public SalaryComponentKind Kind { get; private set; }
    public SalaryComponentValueType ValueType { get; private set; }
    public decimal Value { get; private set; }
    public bool IsTaxable { get; private set; } = true;
    public int DisplayOrder { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrSalaryComponent Create(
        Guid tenantId,
        Guid salaryStructureId,
        string name,
        SalaryComponentKind kind,
        SalaryComponentValueType valueType,
        decimal value,
        bool isTaxable,
        int displayOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        SalaryStructureId = salaryStructureId,
        Name = name.Trim(),
        Kind = kind,
        ValueType = valueType,
        Value = Math.Max(0m, Math.Round(value, 2, MidpointRounding.AwayFromZero)),
        IsTaxable = isTaxable,
        DisplayOrder = displayOrder
    };
}

public sealed class HrPayrollRun : AuditableEntity<Guid>, ITenantEntity
{
    private HrPayrollRun() { }

    public Guid TenantId { get; private set; }
    public string RunNumber { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public PayrollRunStatus Status { get; private set; } = PayrollRunStatus.Processed;
    public int TotalEmployees { get; private set; }
    public decimal TotalGrossPay { get; private set; }
    public decimal TotalDeductions { get; private set; }
    public decimal TotalEmployerContributions { get; private set; }
    public decimal TotalNetPay { get; private set; }
    public DateTimeOffset ProcessedAtUtc { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrPayrollRun Create(
        Guid tenantId,
        string runNumber,
        int year,
        int month,
        string currencyCode,
        int totalEmployees,
        decimal totalGrossPay,
        decimal totalDeductions,
        decimal totalEmployerContributions,
        decimal totalNetPay,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        RunNumber = runNumber.Trim().ToUpperInvariant(),
        Year = year,
        Month = month,
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        Status = PayrollRunStatus.Processed,
        TotalEmployees = totalEmployees,
        TotalGrossPay = Math.Round(totalGrossPay, 2, MidpointRounding.AwayFromZero),
        TotalDeductions = Math.Round(totalDeductions, 2, MidpointRounding.AwayFromZero),
        TotalEmployerContributions = Math.Round(totalEmployerContributions, 2, MidpointRounding.AwayFromZero),
        TotalNetPay = Math.Round(totalNetPay, 2, MidpointRounding.AwayFromZero),
        ProcessedAtUtc = now
    };

    public void Approve(string actor, DateTimeOffset now)
    {
        if (Status != PayrollRunStatus.Processed)
        {
            throw new InvalidOperationException("Only processed payroll runs can be approved.");
        }

        Status = PayrollRunStatus.Approved;
        ApprovedBy = actor.Trim();
        ApprovedAtUtc = now;
    }

    public void MarkPaid(DateTimeOffset now)
    {
        if (Status != PayrollRunStatus.Approved)
        {
            throw new InvalidOperationException("Payroll run must be approved before marking as paid.");
        }

        Status = PayrollRunStatus.Paid;
        PaidAtUtc = now;
    }
}

public sealed class HrPayslip : AuditableEntity<Guid>, ITenantEntity
{
    private HrPayslip() { }

    public Guid TenantId { get; private set; }
    public string PayslipNumber { get; private set; } = string.Empty;
    public Guid PayrollRunId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public decimal PayableDays { get; private set; }
    public decimal LopDays { get; private set; }
    public decimal BaseSalary { get; private set; }
    public decimal GrossEarnings { get; private set; }
    public decimal ApprovedReimbursementsAmount { get; private set; }
    public decimal PreTaxDeductions { get; private set; }
    public decimal StatutoryDeductions { get; private set; }
    public decimal EmployerContributions { get; private set; }
    public decimal NetPay { get; private set; }
    public string EarningsBreakdownJson { get; private set; } = "[]";
    public string DeductionsBreakdownJson { get; private set; } = "[]";
    public string StatutoryBreakdownJson { get; private set; } = "[]";

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrPayslip Create(
        Guid tenantId,
        string payslipNumber,
        Guid payrollRunId,
        Guid employeeId,
        decimal payableDays,
        decimal lopDays,
        decimal baseSalary,
        decimal grossEarnings,
        decimal approvedReimbursementsAmount,
        decimal preTaxDeductions,
        decimal statutoryDeductions,
        decimal employerContributions,
        decimal netPay,
        string earningsBreakdownJson,
        string deductionsBreakdownJson,
        string statutoryBreakdownJson) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        PayslipNumber = payslipNumber.Trim().ToUpperInvariant(),
        PayrollRunId = payrollRunId,
        EmployeeId = employeeId,
        PayableDays = Math.Round(payableDays, 2, MidpointRounding.AwayFromZero),
        LopDays = Math.Round(lopDays, 2, MidpointRounding.AwayFromZero),
        BaseSalary = Math.Round(baseSalary, 2, MidpointRounding.AwayFromZero),
        GrossEarnings = Math.Round(grossEarnings, 2, MidpointRounding.AwayFromZero),
        ApprovedReimbursementsAmount = Math.Round(approvedReimbursementsAmount, 2, MidpointRounding.AwayFromZero),
        PreTaxDeductions = Math.Round(preTaxDeductions, 2, MidpointRounding.AwayFromZero),
        StatutoryDeductions = Math.Round(statutoryDeductions, 2, MidpointRounding.AwayFromZero),
        EmployerContributions = Math.Round(employerContributions, 2, MidpointRounding.AwayFromZero),
        NetPay = Math.Round(netPay, 2, MidpointRounding.AwayFromZero),
        EarningsBreakdownJson = string.IsNullOrWhiteSpace(earningsBreakdownJson) ? "[]" : earningsBreakdownJson,
        DeductionsBreakdownJson = string.IsNullOrWhiteSpace(deductionsBreakdownJson) ? "[]" : deductionsBreakdownJson,
        StatutoryBreakdownJson = string.IsNullOrWhiteSpace(statutoryBreakdownJson) ? "[]" : statutoryBreakdownJson
    };
}

public sealed class HrReimbursementClaim : AuditableEntity<Guid>, ITenantEntity
{
    private HrReimbursementClaim() { }

    public Guid TenantId { get; private set; }
    public string ClaimNumber { get; private set; } = string.Empty;
    public Guid EmployeeId { get; private set; }
    public string Category { get; private set; } = "Travel";
    public DateOnly ExpenseDate { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public string Description { get; private set; } = string.Empty;
    public ReimbursementStatus Status { get; private set; } = ReimbursementStatus.Submitted;
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public string? ReviewNotes { get; private set; }
    public Guid? PaidInPayrollRunId { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrReimbursementClaim Create(
        Guid tenantId,
        string claimNumber,
        Guid employeeId,
        string category,
        DateOnly expenseDate,
        decimal amount,
        string currencyCode,
        string description) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ClaimNumber = claimNumber.Trim().ToUpperInvariant(),
        EmployeeId = employeeId,
        Category = string.IsNullOrWhiteSpace(category) ? "Travel" : category.Trim(),
        ExpenseDate = expenseDate,
        Amount = Math.Max(0.01m, Math.Round(amount, 2, MidpointRounding.AwayFromZero)),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        Description = description.Trim(),
        Status = ReimbursementStatus.Submitted
    };

    public void Review(bool approve, string actor, DateTimeOffset now, string? notes)
    {
        if (Status != ReimbursementStatus.Submitted)
        {
            throw new InvalidOperationException("Only submitted reimbursement claims can be reviewed.");
        }

        Status = approve ? ReimbursementStatus.Approved : ReimbursementStatus.Rejected;
        ReviewedBy = actor.Trim();
        ReviewedAtUtc = now;
        ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void MarkReimbursed(Guid payrollRunId)
    {
        if (Status != ReimbursementStatus.Approved)
        {
            throw new InvalidOperationException("Only approved reimbursement claims can be marked reimbursed.");
        }

        Status = ReimbursementStatus.Reimbursed;
        PaidInPayrollRunId = payrollRunId;
    }
}

public sealed class HrEmployeeDocument : AuditableEntity<Guid>, ITenantEntity
{
    private HrEmployeeDocument() { }

    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string DocumentType { get; private set; } = "Contract";
    public string Title { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = "application/pdf";
    public long SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public bool IsVerified { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrEmployeeDocument Create(
        Guid tenantId,
        Guid employeeId,
        string documentType,
        string title,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        DateOnly? expiryDate) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        EmployeeId = employeeId,
        DocumentType = string.IsNullOrWhiteSpace(documentType) ? "General" : documentType.Trim(),
        Title = title.Trim(),
        FileName = fileName.Trim(),
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
        SizeBytes = Math.Max(0, sizeBytes),
        StorageKey = storageKey,
        IsVerified = false,
        ExpiryDate = expiryDate
    };

    public void Verify(string actor)
    {
        IsVerified = true;
        VerifiedBy = actor.Trim();
    }
}

public sealed class HrExitRequest : AuditableEntity<Guid>, ITenantEntity
{
    private HrExitRequest() { }

    public Guid TenantId { get; private set; }
    public string ExitNumber { get; private set; } = string.Empty;
    public Guid EmployeeId { get; private set; }
    public DateOnly ResignationDate { get; private set; }
    public DateOnly RequestedLastWorkingDate { get; private set; }
    public DateOnly? ApprovedLastWorkingDate { get; private set; }
    public HrExitType ExitType { get; private set; } = HrExitType.Resignation;
    public string Reason { get; private set; } = string.Empty;
    public HrExitStatus Status { get; private set; } = HrExitStatus.Submitted;
    public bool ItClearanceDone { get; private set; }
    public bool FinanceClearanceDone { get; private set; }
    public bool LibraryClearanceDone { get; private set; }
    public bool HrExitInterviewDone { get; private set; }
    public decimal FullAndFinalAmount { get; private set; }
    public string? SettlementNotes { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HrExitRequest Create(
        Guid tenantId,
        string exitNumber,
        Guid employeeId,
        DateOnly resignationDate,
        DateOnly requestedLastWorkingDate,
        HrExitType exitType,
        string reason) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExitNumber = exitNumber.Trim().ToUpperInvariant(),
        EmployeeId = employeeId,
        ResignationDate = resignationDate,
        RequestedLastWorkingDate = requestedLastWorkingDate,
        ExitType = exitType,
        Reason = reason.Trim(),
        Status = HrExitStatus.Submitted
    };

    public void Approve(string actor, DateOnly approvedLastWorkingDate, DateTimeOffset now)
    {
        if (Status != HrExitStatus.Submitted)
        {
            throw new InvalidOperationException("Only submitted exit requests can be approved.");
        }

        ApprovedBy = actor.Trim();
        ApprovedLastWorkingDate = approvedLastWorkingDate;
        ApprovedAtUtc = now;
        Status = HrExitStatus.ClearanceInProgress;
    }

    public void UpdateClearance(
        bool itClearanceDone,
        bool financeClearanceDone,
        bool libraryClearanceDone,
        bool hrExitInterviewDone,
        decimal fullAndFinalAmount,
        string? settlementNotes,
        bool markCompleted)
    {
        if (Status == HrExitStatus.Completed || Status == HrExitStatus.Withdrawn)
        {
            throw new InvalidOperationException($"Exit request in '{Status}' status cannot be modified.");
        }

        ItClearanceDone = itClearanceDone;
        FinanceClearanceDone = financeClearanceDone;
        LibraryClearanceDone = libraryClearanceDone;
        HrExitInterviewDone = hrExitInterviewDone;
        FullAndFinalAmount = Math.Round(fullAndFinalAmount, 2, MidpointRounding.AwayFromZero);
        SettlementNotes = string.IsNullOrWhiteSpace(settlementNotes) ? SettlementNotes : settlementNotes.Trim();

        if (markCompleted)
        {
            if (!(ItClearanceDone && FinanceClearanceDone && LibraryClearanceDone && HrExitInterviewDone))
            {
                throw new InvalidOperationException("All department clearances (IT, Finance, Library, HR) must be completed before finalizing exit.");
            }
            Status = HrExitStatus.Completed;
        }
        else if (Status == HrExitStatus.Submitted)
        {
            Status = HrExitStatus.ClearanceInProgress;
        }
    }
}
