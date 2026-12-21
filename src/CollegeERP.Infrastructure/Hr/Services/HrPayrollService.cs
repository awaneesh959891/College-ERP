using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Hr.Abstractions;
using CollegeERP.Application.Hr.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Hr;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Hr.Services;

internal sealed class HrPayrollService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IHrPayrollService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<HrPayrollConfigurationDto> GetConfigurationAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var config = await dbContext.HrPayrollConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId, cancellationToken);

        return config is null
            ? new HrPayrollConfigurationDto(Guid.Empty, "INR", PayrollPayFrequency.Monthly, 30, 28, true, true)
            : new HrPayrollConfigurationDto(config.Id, config.CurrencyCode, config.PayFrequency, config.StandardWorkingDaysPerMonth, config.PayDayOfMonth, config.AutoDeductUnpaidLeave, config.IsActive);
    }

    public async Task<HrPayrollConfigurationDto> UpsertConfigurationAsync(
        UpsertHrPayrollConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var config = await dbContext.HrPayrollConfigurations.FirstOrDefaultAsync(c => c.TenantId == tenantId, cancellationToken);
        if (config is null)
        {
            config = HrPayrollConfiguration.Create(tenantId, request.CurrencyCode, request.PayFrequency, request.StandardWorkingDaysPerMonth, request.PayDayOfMonth, request.AutoDeductUnpaidLeave);
            dbContext.HrPayrollConfigurations.Add(config);
        }
        else
        {
            config.Update(request.CurrencyCode, request.PayFrequency, request.StandardWorkingDaysPerMonth, request.PayDayOfMonth, request.AutoDeductUnpaidLeave);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.payroll_config_updated", nameof(HrPayrollConfiguration), config.Id.ToString(), new { config.CurrencyCode, config.PayFrequency }, tenantId, cancellationToken: cancellationToken);

        return new HrPayrollConfigurationDto(config.Id, config.CurrencyCode, config.PayFrequency, config.StandardWorkingDaysPerMonth, config.PayDayOfMonth, config.AutoDeductUnpaidLeave, config.IsActive);
    }

    public async Task<IReadOnlyList<StatutoryRuleDto>> GetStatutoryRulesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.HrStatutoryRules.AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderBy(r => r.DisplayOrder).ThenBy(r => r.Code)
            .Select(r => new StatutoryRuleDto(
                r.Id, r.Code, r.Name, r.Category, r.CalculationMethod, r.AppliesTo,
                r.RatePercent, r.FlatAmount, r.WageCeiling, r.MinThreshold, r.ProgressiveSlabsJson, r.DisplayOrder, r.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<StatutoryRuleDto> CreateStatutoryRuleAsync(
        CreateStatutoryRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.HrStatutoryRules.AnyAsync(r => r.TenantId == tenantId && r.Code == code, cancellationToken))
        {
            throw new ConflictException($"Statutory rule code '{code}' already exists.");
        }

        var slabsJson = request.ProgressiveSlabs is { Count: > 0 }
            ? JsonSerializer.Serialize(request.ProgressiveSlabs.OrderBy(s => s.MinAnnualAmount).ToList(), JsonOptions)
            : null;

        var rule = HrStatutoryRule.Create(
            tenantId, code, request.Name, request.Category, request.CalculationMethod, request.AppliesTo,
            request.RatePercent, request.FlatAmount, request.WageCeiling, request.MinThreshold, slabsJson, request.DisplayOrder);

        dbContext.HrStatutoryRules.Add(rule);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.statutory_rule_created", nameof(HrStatutoryRule), rule.Id.ToString(), new { rule.Code, rule.CalculationMethod }, tenantId, cancellationToken: cancellationToken);

        return new StatutoryRuleDto(
            rule.Id, rule.Code, rule.Name, rule.Category, rule.CalculationMethod, rule.AppliesTo,
            rule.RatePercent, rule.FlatAmount, rule.WageCeiling, rule.MinThreshold, rule.ProgressiveSlabsJson, rule.DisplayOrder, rule.IsActive);
    }

    public async Task<StatutoryRuleDto> ToggleStatutoryRuleAsync(
        Guid ruleId,
        Guid? collegeId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rule = await dbContext.HrStatutoryRules.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == ruleId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrStatutoryRule), ruleId);

        rule.SetActive(isActive);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new StatutoryRuleDto(
            rule.Id, rule.Code, rule.Name, rule.Category, rule.CalculationMethod, rule.AppliesTo,
            rule.RatePercent, rule.FlatAmount, rule.WageCeiling, rule.MinThreshold, rule.ProgressiveSlabsJson, rule.DisplayOrder, rule.IsActive);
    }

    public async Task<IReadOnlyList<SalaryStructureDto>> GetSalaryStructuresAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var structures = await dbContext.HrSalaryStructures.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderBy(s => s.Code)
            .ToListAsync(cancellationToken);

        var comps = await dbContext.HrSalaryComponents.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(cancellationToken);

        return structures.Select(s => new SalaryStructureDto(
            s.Id,
            s.Code,
            s.Name,
            s.Description,
            s.IsActive,
            comps.Where(c => c.SalaryStructureId == s.Id)
                .Select(c => new SalaryComponentDto(c.Id, c.Name, c.Kind, c.ValueType, c.Value, c.IsTaxable, c.DisplayOrder))
                .ToList())).ToList();
    }

    public async Task<SalaryStructureDto> CreateSalaryStructureAsync(
        CreateSalaryStructureRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.HrSalaryStructures.AnyAsync(s => s.TenantId == tenantId && s.Code == code, cancellationToken))
        {
            throw new ConflictException($"Salary structure '{code}' already exists.");
        }

        var structure = HrSalaryStructure.Create(tenantId, code, request.Name, request.Description);
        dbContext.HrSalaryStructures.Add(structure);

        var addedComps = new List<HrSalaryComponent>();
        foreach (var compInput in request.Components.OrderBy(c => c.DisplayOrder))
        {
            var comp = HrSalaryComponent.Create(
                tenantId, structure.Id, compInput.Name, compInput.Kind, compInput.ValueType, compInput.Value, compInput.IsTaxable, compInput.DisplayOrder);
            addedComps.Add(comp);
            dbContext.HrSalaryComponents.Add(comp);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.salary_structure_created", nameof(HrSalaryStructure), structure.Id.ToString(), new { structure.Code, ComponentCount = addedComps.Count }, tenantId, cancellationToken: cancellationToken);

        return new SalaryStructureDto(
            structure.Id,
            structure.Code,
            structure.Name,
            structure.Description,
            structure.IsActive,
            addedComps.Select(c => new SalaryComponentDto(c.Id, c.Name, c.Kind, c.ValueType, c.Value, c.IsTaxable, c.DisplayOrder)).ToList());
    }

    public async Task<IReadOnlyList<HrPayrollRunDto>> GetPayrollRunsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.HrPayrollRuns.AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month)
            .Select(r => new HrPayrollRunDto(
                r.Id, r.RunNumber, r.Year, r.Month, r.CurrencyCode, r.Status, r.TotalEmployees,
                r.TotalGrossPay, r.TotalDeductions, r.TotalEmployerContributions, r.TotalNetPay,
                r.ProcessedAtUtc, r.ApprovedBy, r.ApprovedAtUtc, r.PaidAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<HrPayrollRunDto> ProcessPayrollRunAsync(
        ProcessPayrollRunRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (await dbContext.HrPayrollRuns.AnyAsync(r => r.TenantId == tenantId && r.Year == request.Year && r.Month == request.Month, cancellationToken))
        {
            throw new ConflictException($"Payroll run for {request.Year}-{request.Month:00} already exists.");
        }

        var config = await dbContext.HrPayrollConfigurations.AsNoTracking().FirstOrDefaultAsync(c => c.TenantId == tenantId, cancellationToken);
        var stdWorkingDays = config?.StandardWorkingDaysPerMonth ?? 30;
        var autoDeductLop = config?.AutoDeductUnpaidLeave ?? true;
        var periodsPerYear = config?.PayFrequency == PayrollPayFrequency.BiWeekly ? 26 : 12;
        var currency = config?.CurrencyCode ?? "INR";

        var employees = await dbContext.HrEmployees.AsNoTracking()
            .Where(e => e.TenantId == tenantId &&
                        (e.Status == HrEmploymentStatus.Active || e.Status == HrEmploymentStatus.Probation || e.Status == HrEmploymentStatus.OnNotice))
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync(cancellationToken);

        var monthStart = new DateOnly(request.Year, request.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var allAttendance = await dbContext.HrAttendanceRecords.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.AttendanceDate >= monthStart && a.AttendanceDate <= monthEnd)
            .ToListAsync(cancellationToken);

        var componentsByStructure = (await dbContext.HrSalaryComponents.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(cancellationToken))
            .GroupBy(c => c.SalaryStructureId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var activeStatutoryRules = await dbContext.HrStatutoryRules.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.IsActive)
            .OrderBy(r => r.DisplayOrder)
            .ToListAsync(cancellationToken);

        var approvedClaims = await dbContext.HrReimbursementClaims
            .Where(c => c.TenantId == tenantId && c.Status == ReimbursementStatus.Approved && c.PaidInPayrollRunId == null)
            .ToListAsync(cancellationToken);

        var runNumber = $"PR-{request.Year}{request.Month:00}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var now = dateTimeProvider.UtcNow;

        var totalGross = 0m;
        var totalDeduct = 0m;
        var totalEmployer = 0m;
        var totalNet = 0m;

        var payslips = new List<HrPayslip>();
        var provisionalRunId = Guid.NewGuid();

        foreach (var emp in employees)
        {
            var empAttendance = allAttendance.Where(a => a.EmployeeId == emp.Id).ToList();
            var absentDays = empAttendance.Count(a => a.Status == HrAttendanceStatus.Absent);
            var halfDays = empAttendance.Count(a => a.Status == HrAttendanceStatus.HalfDay) * 0.5m;
            var lopDays = autoDeductLop ? absentDays + halfDays : 0m;
            var payableDays = Math.Max(0m, stdWorkingDays - lopDays);
            var proration = stdWorkingDays > 0 ? Math.Max(0m, payableDays / stdWorkingDays) : 1m;

            var proratedBase = Math.Round(emp.BaseMonthlySalary * proration, 2, MidpointRounding.AwayFromZero);

            var earningsLines = new List<HrPayslipLineDto> { new("Basic Salary", proratedBase) };
            var deductionsLines = new List<HrPayslipLineDto>();
            var taxableComponentTotal = proratedBase;

            if (emp.SalaryStructureId.HasValue && componentsByStructure.TryGetValue(emp.SalaryStructureId.Value, out var comps))
            {
                // Evaluate earnings first so PercentageOfGross deductions know gross base
                foreach (var c in comps.Where(x => x.Kind == SalaryComponentKind.Earning))
                {
                    var amt = c.ValueType switch
                    {
                        SalaryComponentValueType.FixedAmount => Math.Round(c.Value * proration, 2, MidpointRounding.AwayFromZero),
                        SalaryComponentValueType.PercentageOfBase => Math.Round(proratedBase * (c.Value / 100m), 2, MidpointRounding.AwayFromZero),
                        _ => Math.Round(proratedBase * (c.Value / 100m), 2, MidpointRounding.AwayFromZero)
                    };
                    earningsLines.Add(new HrPayslipLineDto(c.Name, amt));
                    if (c.IsTaxable) taxableComponentTotal += amt;
                }

                var preDeductionGross = earningsLines.Sum(l => l.Amount);
                foreach (var c in comps.Where(x => x.Kind == SalaryComponentKind.Deduction))
                {
                    var amt = c.ValueType switch
                    {
                        SalaryComponentValueType.FixedAmount => Math.Round(c.Value, 2, MidpointRounding.AwayFromZero),
                        SalaryComponentValueType.PercentageOfBase => Math.Round(proratedBase * (c.Value / 100m), 2, MidpointRounding.AwayFromZero),
                        SalaryComponentValueType.PercentageOfGross => Math.Round(preDeductionGross * (c.Value / 100m), 2, MidpointRounding.AwayFromZero),
                        _ => 0m
                    };
                    deductionsLines.Add(new HrPayslipLineDto(c.Name, amt));
                }
            }

            var grossEarnings = earningsLines.Sum(l => l.Amount);
            var preTaxDeductions = deductionsLines.Sum(l => l.Amount);

            var empClaims = approvedClaims.Where(c => c.EmployeeId == emp.Id).ToList();
            var reimbAmount = empClaims.Sum(c => c.Amount);

            var taxableIncome = Math.Max(0m, taxableComponentTotal - preTaxDeductions);
            var evaluatedStatutes = new List<EvaluatedStatutoryRule>();
            foreach (var rule in activeStatutoryRules)
            {
                var amount = StatutoryPayrollRuleEngine.EvaluateRule(rule, proratedBase, grossEarnings, taxableIncome, periodsPerYear);
                evaluatedStatutes.Add(new EvaluatedStatutoryRule(rule.Code, rule.Name, rule.Category, rule.AppliesTo, amount));
            }

            var empStatutoryDed = evaluatedStatutes.Where(s => s.AppliesTo == StatutoryRuleParty.EmployeeDeduction).Sum(s => s.Amount);
            var empEmployerCont = evaluatedStatutes.Where(s => s.AppliesTo == StatutoryRuleParty.EmployerContribution).Sum(s => s.Amount);

            var netPay = Math.Max(0m, Math.Round(grossEarnings + reimbAmount - preTaxDeductions - empStatutoryDed, 2, MidpointRounding.AwayFromZero));

            totalGross += grossEarnings;
            totalDeduct += preTaxDeductions + empStatutoryDed;
            totalEmployer += empEmployerCont;
            totalNet += netPay;

            payslips.Add(HrPayslip.Create(
                tenantId,
                $"PS-{request.Year}{request.Month:00}-{emp.EmployeeCode}",
                provisionalRunId,
                emp.Id,
                payableDays,
                lopDays,
                proratedBase,
                grossEarnings,
                reimbAmount,
                preTaxDeductions,
                empStatutoryDed,
                empEmployerCont,
                netPay,
                JsonSerializer.Serialize(earningsLines, JsonOptions),
                JsonSerializer.Serialize(deductionsLines, JsonOptions),
                JsonSerializer.Serialize(evaluatedStatutes, JsonOptions)));
        }

        var run = HrPayrollRun.Create(
            tenantId, runNumber, request.Year, request.Month, currency,
            employees.Count, totalGross, totalDeduct, totalEmployer, totalNet, now);

        // Re-link payslips to the created run.Id cleanly
        var finalPayslips = payslips.Select(p => HrPayslip.Create(
            tenantId, p.PayslipNumber, run.Id, p.EmployeeId, p.PayableDays, p.LopDays,
            p.BaseSalary, p.GrossEarnings, p.ApprovedReimbursementsAmount, p.PreTaxDeductions,
            p.StatutoryDeductions, p.EmployerContributions, p.NetPay,
            p.EarningsBreakdownJson, p.DeductionsBreakdownJson, p.StatutoryBreakdownJson)).ToList();

        dbContext.HrPayrollRuns.Add(run);
        dbContext.HrPayslips.AddRange(finalPayslips);

        foreach (var claim in approvedClaims)
        {
            claim.MarkReimbursed(run.Id);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.payroll_processed", nameof(HrPayrollRun), run.Id.ToString(), new { run.RunNumber, run.TotalEmployees, run.TotalNetPay }, tenantId, cancellationToken: cancellationToken);

        return new HrPayrollRunDto(
            run.Id, run.RunNumber, run.Year, run.Month, run.CurrencyCode, run.Status,
            run.TotalEmployees, run.TotalGrossPay, run.TotalDeductions, run.TotalEmployerContributions, run.TotalNetPay,
            run.ProcessedAtUtc, run.ApprovedBy, run.ApprovedAtUtc, run.PaidAtUtc);
    }

    public async Task<HrPayrollRunDto> ApprovePayrollRunAsync(
        Guid runId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var run = await dbContext.HrPayrollRuns.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == runId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrPayrollRun), runId);

        run.Approve(currentUserService.Email ?? "Finance Approver", dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new HrPayrollRunDto(
            run.Id, run.RunNumber, run.Year, run.Month, run.CurrencyCode, run.Status,
            run.TotalEmployees, run.TotalGrossPay, run.TotalDeductions, run.TotalEmployerContributions, run.TotalNetPay,
            run.ProcessedAtUtc, run.ApprovedBy, run.ApprovedAtUtc, run.PaidAtUtc);
    }

    public async Task<HrPayrollRunDto> MarkPayrollRunPaidAsync(
        Guid runId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var run = await dbContext.HrPayrollRuns.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == runId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrPayrollRun), runId);

        run.MarkPaid(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new HrPayrollRunDto(
            run.Id, run.RunNumber, run.Year, run.Month, run.CurrencyCode, run.Status,
            run.TotalEmployees, run.TotalGrossPay, run.TotalDeductions, run.TotalEmployerContributions, run.TotalNetPay,
            run.ProcessedAtUtc, run.ApprovedBy, run.ApprovedAtUtc, run.PaidAtUtc);
    }

    public async Task<IReadOnlyList<HrPayslipDto>> GetPayslipsAsync(
        Guid? collegeId,
        Guid? payrollRunId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HrPayslips.AsNoTracking().Where(p => p.TenantId == tenantId);
        if (payrollRunId.HasValue)
        {
            query = query.Where(p => p.PayrollRunId == payrollRunId.Value);
        }

        if (enforceSelf)
        {
            var selfEmpId = await ResolveSelfEmployeeIdAsync(tenantId, cancellationToken);
            query = query.Where(p => p.EmployeeId == selfEmpId);
        }

        var slips = await query.OrderByDescending(p => p.CreatedAtUtc).ToListAsync(cancellationToken);
        var runs = await dbContext.HrPayrollRuns.AsNoTracking().Where(r => r.TenantId == tenantId).ToDictionaryAsync(r => r.Id, r => r, cancellationToken);
        var emps = await dbContext.HrEmployees.AsNoTracking().Where(e => e.TenantId == tenantId).ToDictionaryAsync(e => e.Id, e => e, cancellationToken);

        return slips.Select(p =>
        {
            runs.TryGetValue(p.PayrollRunId, out var run);
            emps.TryGetValue(p.EmployeeId, out var emp);
            var earn = JsonSerializer.Deserialize<List<HrPayslipLineDto>>(p.EarningsBreakdownJson, JsonOptions) ?? [];
            var ded = JsonSerializer.Deserialize<List<HrPayslipLineDto>>(p.DeductionsBreakdownJson, JsonOptions) ?? [];
            var stat = JsonSerializer.Deserialize<List<EvaluatedStatutoryRule>>(p.StatutoryBreakdownJson, JsonOptions) ?? [];
            return new HrPayslipDto(
                p.Id, p.PayslipNumber, p.PayrollRunId, run?.Year ?? 0, run?.Month ?? 0, run?.CurrencyCode ?? "INR",
                p.EmployeeId, emp?.EmployeeCode ?? "EMP", emp?.FullName ?? "Employee",
                p.PayableDays, p.LopDays, p.BaseSalary, p.GrossEarnings, p.ApprovedReimbursementsAmount,
                p.PreTaxDeductions, p.StatutoryDeductions, p.EmployerContributions, p.NetPay, earn, ded, stat);
        }).ToList();
    }

    public async Task<IReadOnlyList<HrReimbursementClaimDto>> GetReimbursementsAsync(
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HrReimbursementClaims.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (enforceSelf)
        {
            var selfEmpId = await ResolveSelfEmployeeIdAsync(tenantId, cancellationToken);
            query = query.Where(c => c.EmployeeId == selfEmpId);
        }

        var rows = await query.OrderByDescending(c => c.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapClaimsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<HrReimbursementClaimDto> CreateReimbursementAsync(
        CreateReimbursementClaimRequest request,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        Guid empId;
        if (enforceSelf || !request.EmployeeId.HasValue)
        {
            empId = await ResolveSelfEmployeeIdAsync(tenantId, cancellationToken);
        }
        else
        {
            empId = request.EmployeeId.Value;
        }

        var emp = await dbContext.HrEmployees.AsNoTracking().FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == empId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployee), empId);

        var claimNumber = $"RMB-{dateTimeProvider.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var claim = HrReimbursementClaim.Create(tenantId, claimNumber, emp.Id, request.Category, request.ExpenseDate, request.Amount, emp.CurrencyCode, request.Description);

        dbContext.HrReimbursementClaims.Add(claim);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.reimbursement_submitted", nameof(HrReimbursementClaim), claim.Id.ToString(), new { claim.ClaimNumber, claim.Amount }, tenantId, cancellationToken: cancellationToken);

        return (await MapClaimsAsync(tenantId, [claim], cancellationToken))[0];
    }

    public async Task<HrReimbursementClaimDto> ReviewReimbursementAsync(
        Guid claimId,
        ReviewReimbursementClaimRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var claim = await dbContext.HrReimbursementClaims.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == claimId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrReimbursementClaim), claimId);

        claim.Review(request.Approve, currentUserService.Email ?? "Finance Reviewer", dateTimeProvider.UtcNow, request.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapClaimsAsync(tenantId, [claim], cancellationToken))[0];
    }

    private async Task<IReadOnlyList<HrReimbursementClaimDto>> MapClaimsAsync(
        Guid tenantId,
        IReadOnlyList<HrReimbursementClaim> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var emps = await dbContext.HrEmployees.AsNoTracking().Where(e => e.TenantId == tenantId).ToDictionaryAsync(e => e.Id, e => e, cancellationToken);
        return rows.Select(c =>
        {
            emps.TryGetValue(c.EmployeeId, out var emp);
            return new HrReimbursementClaimDto(
                c.Id, c.ClaimNumber, c.EmployeeId, emp?.EmployeeCode ?? "EMP", emp?.FullName ?? "Employee",
                c.Category, c.ExpenseDate, c.Amount, c.CurrencyCode, c.Description, c.Status,
                c.ReviewedBy, c.ReviewedAtUtc, c.ReviewNotes, c.PaidInPayrollRunId);
        }).ToList();
    }

    private async Task<Guid> ResolveSelfEmployeeIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var hasUserId = Guid.TryParse(currentUserService.UserId, out var parsedUserId);
        var email = currentUserService.Email?.Trim().ToLowerInvariant();
        var selfEmp = await dbContext.HrEmployees.AsNoTracking().FirstOrDefaultAsync(
            e => e.TenantId == tenantId && ((hasUserId && e.UserId == parsedUserId) || (email != null && e.Email == email)),
            cancellationToken);

        return selfEmp?.Id ?? throw new ForbiddenAccessException("No HR employee profile is linked to your account.");
    }
}
