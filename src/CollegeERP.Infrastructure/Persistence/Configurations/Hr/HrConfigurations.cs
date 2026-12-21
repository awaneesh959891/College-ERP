using CollegeERP.Domain.Hr;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Hr;

internal sealed class HrDesignationConfiguration : IEntityTypeConfiguration<HrDesignation>
{
    public void Configure(EntityTypeBuilder<HrDesignation> builder)
    {
        builder.ToTable("Designations", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(120).IsRequired();
        builder.Property(x => x.GradeLevel).HasMaxLength(24).IsRequired();
        builder.Property(x => x.MinMonthlySalary).HasPrecision(14, 2);
        builder.Property(x => x.MaxMonthlySalary).HasPrecision(14, 2);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HrEmployeeConfiguration : IEntityTypeConfiguration<HrEmployee>
{
    public void Configure(EntityTypeBuilder<HrEmployee> builder)
    {
        builder.ToTable("Employees", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EmployeeCode).HasMaxLength(32).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
        builder.Property(x => x.BaseMonthlySalary).HasPrecision(14, 2);
        builder.Property(x => x.AnnualCtc).HasPrecision(16, 2);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.BankName).HasMaxLength(120);
        builder.Property(x => x.BankAccountMasked).HasMaxLength(64);
        builder.Property(x => x.TaxIdentifier).HasMaxLength(64);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeCode }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Email }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<HrDesignation>().WithMany().HasForeignKey(x => x.DesignationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrSalaryStructure>().WithMany().HasForeignKey(x => x.SalaryStructureId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HrLeavePolicyConfiguration : IEntityTypeConfiguration<HrLeavePolicy>
{
    public void Configure(EntityTypeBuilder<HrLeavePolicy> builder)
    {
        builder.ToTable("LeavePolicies", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.AnnualAllocationDays).HasPrecision(6, 2);
        builder.Property(x => x.MaxCarryForwardDays).HasPrecision(6, 2);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HrLeaveRequestConfiguration : IEntityTypeConfiguration<HrLeaveRequest>
{
    public void Configure(EntityTypeBuilder<HrLeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TotalDays).HasPrecision(6, 2);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.ApprovalNotes).HasMaxLength(1000);
        builder.Property(x => x.ApprovedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.RequestNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<HrEmployee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrLeavePolicy>().WithMany().HasForeignKey(x => x.LeavePolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HrAttendanceRecordConfiguration : IEntityTypeConfiguration<HrAttendanceRecord>
{
    public void Configure(EntityTypeBuilder<HrAttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.WorkedHours).HasPrecision(6, 2);
        builder.Property(x => x.OvertimeHours).HasPrecision(6, 2);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.AttendanceDate }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<HrEmployee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HrPayrollConfigurationEntityConfig : IEntityTypeConfiguration<HrPayrollConfiguration>
{
    public void Configure(EntityTypeBuilder<HrPayrollConfiguration> builder)
    {
        builder.ToTable("PayrollConfigurations", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.HasIndex(x => x.TenantId).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HrStatutoryRuleConfiguration : IEntityTypeConfiguration<HrStatutoryRule>
{
    public void Configure(EntityTypeBuilder<HrStatutoryRule> builder)
    {
        builder.ToTable("StatutoryRules", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.RatePercent).HasPrecision(8, 4);
        builder.Property(x => x.FlatAmount).HasPrecision(14, 2);
        builder.Property(x => x.WageCeiling).HasPrecision(14, 2);
        builder.Property(x => x.MinThreshold).HasPrecision(14, 2);
        builder.Property(x => x.ProgressiveSlabsJson).HasMaxLength(4000);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HrSalaryStructureConfiguration : IEntityTypeConfiguration<HrSalaryStructure>
{
    public void Configure(EntityTypeBuilder<HrSalaryStructure> builder)
    {
        builder.ToTable("SalaryStructures", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HrSalaryComponentConfiguration : IEntityTypeConfiguration<HrSalaryComponent>
{
    public void Configure(EntityTypeBuilder<HrSalaryComponent> builder)
    {
        builder.ToTable("SalaryComponents", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Value).HasPrecision(14, 2);
        builder.HasOne<HrSalaryStructure>().WithMany().HasForeignKey(x => x.SalaryStructureId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HrPayrollRunConfiguration : IEntityTypeConfiguration<HrPayrollRun>
{
    public void Configure(EntityTypeBuilder<HrPayrollRun> builder)
    {
        builder.ToTable("PayrollRuns", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RunNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.TotalGrossPay).HasPrecision(16, 2);
        builder.Property(x => x.TotalDeductions).HasPrecision(16, 2);
        builder.Property(x => x.TotalEmployerContributions).HasPrecision(16, 2);
        builder.Property(x => x.TotalNetPay).HasPrecision(16, 2);
        builder.Property(x => x.ApprovedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.Year, x.Month }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HrPayslipConfiguration : IEntityTypeConfiguration<HrPayslip>
{
    public void Configure(EntityTypeBuilder<HrPayslip> builder)
    {
        builder.ToTable("Payslips", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PayslipNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.PayableDays).HasPrecision(6, 2);
        builder.Property(x => x.LopDays).HasPrecision(6, 2);
        builder.Property(x => x.BaseSalary).HasPrecision(14, 2);
        builder.Property(x => x.GrossEarnings).HasPrecision(14, 2);
        builder.Property(x => x.ApprovedReimbursementsAmount).HasPrecision(14, 2);
        builder.Property(x => x.PreTaxDeductions).HasPrecision(14, 2);
        builder.Property(x => x.StatutoryDeductions).HasPrecision(14, 2);
        builder.Property(x => x.EmployerContributions).HasPrecision(14, 2);
        builder.Property(x => x.NetPay).HasPrecision(14, 2);
        builder.Property(x => x.EarningsBreakdownJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.DeductionsBreakdownJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.StatutoryBreakdownJson).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.PayslipNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<HrPayrollRun>().WithMany().HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrEmployee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HrReimbursementClaimConfiguration : IEntityTypeConfiguration<HrReimbursementClaim>
{
    public void Configure(EntityTypeBuilder<HrReimbursementClaim> builder)
    {
        builder.ToTable("ReimbursementClaims", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ClaimNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(14, 2);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.ReviewedBy).HasMaxLength(256);
        builder.Property(x => x.ReviewNotes).HasMaxLength(500);
        builder.HasIndex(x => new { x.TenantId, x.ClaimNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<HrEmployee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HrEmployeeDocumentConfiguration : IEntityTypeConfiguration<HrEmployeeDocument>
{
    public void Configure(EntityTypeBuilder<HrEmployeeDocument> builder)
    {
        builder.ToTable("EmployeeDocuments", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocumentType).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.VerifiedBy).HasMaxLength(256);
        builder.HasOne<HrEmployee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HrExitRequestConfiguration : IEntityTypeConfiguration<HrExitRequest>
{
    public void Configure(EntityTypeBuilder<HrExitRequest> builder)
    {
        builder.ToTable("ExitRequests", "hr");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ExitNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1500).IsRequired();
        builder.Property(x => x.FullAndFinalAmount).HasPrecision(14, 2);
        builder.Property(x => x.SettlementNotes).HasMaxLength(1000);
        builder.Property(x => x.ApprovedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.ExitNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne<HrEmployee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}
