namespace CollegeERP.Domain.Hr;

public enum HrEmploymentType
{
    FullTime = 1,
    PartTime = 2,
    Contract = 3,
    Visiting = 4,
    Intern = 5
}

public enum HrEmploymentStatus
{
    Onboarding = 1,
    Active = 2,
    Probation = 3,
    OnNotice = 4,
    Exited = 5,
    Terminated = 6
}

public enum HrLeaveRequestStatus
{
    Pending = 1,
    ManagerApproved = 2,
    Approved = 3,
    Rejected = 4,
    Cancelled = 5
}

public enum HrAttendanceStatus
{
    Present = 1,
    Absent = 2,
    HalfDay = 3,
    OnLeave = 4,
    WorkFromHome = 5,
    Holiday = 6
}

public enum PayrollPayFrequency
{
    Monthly = 1,
    BiWeekly = 2
}

public enum SalaryComponentKind
{
    Earning = 1,
    Deduction = 2
}

public enum SalaryComponentValueType
{
    FixedAmount = 1,
    PercentageOfBase = 2,
    PercentageOfGross = 3
}

public enum StatutoryRuleCategory
{
    IncomeTaxSlab = 1,
    SocialSecurity = 2,
    HealthInsurance = 3,
    Pension = 4,
    ProfessionalTax = 5,
    OtherStatutory = 6
}

public enum StatutoryCalculationMethod
{
    FlatAmount = 1,
    PercentageOfBase = 2,
    PercentageOfGross = 3,
    ProgressiveSlab = 4
}

public enum StatutoryRuleParty
{
    EmployeeDeduction = 1,
    EmployerContribution = 2
}

public enum PayrollRunStatus
{
    Draft = 1,
    Processed = 2,
    Approved = 3,
    Paid = 4
}

public enum ReimbursementStatus
{
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Reimbursed = 4
}

public enum HrExitType
{
    Resignation = 1,
    Retirement = 2,
    Termination = 3,
    ContractEnd = 4
}

public enum HrExitStatus
{
    Submitted = 1,
    Approved = 2,
    ClearanceInProgress = 3,
    Completed = 4,
    Withdrawn = 5
}
