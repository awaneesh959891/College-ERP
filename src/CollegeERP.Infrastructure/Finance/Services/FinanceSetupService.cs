using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Finance.Abstractions;
using CollegeERP.Application.Finance.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Finance;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Finance.Services;

internal sealed class FinanceSetupService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IFinanceSetupService
{
    public async Task<IReadOnlyList<TaxConfigurationDto>> GetTaxesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.TaxConfigurations.AsNoTracking()
            .Where(t => t.TenantId == tenantId)
            .OrderByDescending(t => t.IsDefault)
            .ThenBy(t => t.Code)
            .Select(t => new TaxConfigurationDto(
                t.Id, t.Code, t.Name, t.RatePercent, t.CalculationMode,
                t.RegistrationNumber, t.IsDefault, t.IsActive, t.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<TaxConfigurationDto> UpsertTaxAsync(
        UpsertTaxConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (request.IsDefault)
        {
            var others = await dbContext.TaxConfigurations
                .Where(t => t.TenantId == tenantId && t.IsDefault && (!request.Id.HasValue || t.Id != request.Id.Value))
                .ToListAsync(cancellationToken);
            foreach (var o in others)
            {
                o.Update(o.Name, o.RatePercent, o.CalculationMode, o.RegistrationNumber, false, o.Description, o.IsActive);
            }
        }

        TaxConfiguration entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.TaxConfigurations
                .FirstOrDefaultAsync(t => t.Id == request.Id.Value && t.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(TaxConfiguration), request.Id.Value);

            entity.Update(
                request.Name,
                request.RatePercent,
                request.CalculationMode,
                request.RegistrationNumber,
                request.IsDefault,
                request.Description,
                request.IsActive);
        }
        else
        {
            if (await dbContext.TaxConfigurations.AnyAsync(t => t.TenantId == tenantId && t.Code == code, cancellationToken))
            {
                throw new ConflictException($"Tax rule code '{code}' already exists.");
            }

            entity = TaxConfiguration.Create(
                tenantId,
                code,
                request.Name,
                request.RatePercent,
                request.CalculationMode,
                request.RegistrationNumber,
                request.IsDefault,
                request.Description,
                request.IsActive);

            dbContext.TaxConfigurations.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.tax.upserted", nameof(TaxConfiguration), entity.Id.ToString(), new { entity.Code, entity.RatePercent }, tenantId, cancellationToken: cancellationToken);

        return new TaxConfigurationDto(
            entity.Id, entity.Code, entity.Name, entity.RatePercent, entity.CalculationMode,
            entity.RegistrationNumber, entity.IsDefault, entity.IsActive, entity.Description);
    }

    public async Task<IReadOnlyList<FeeStructureDto>> GetFeeStructuresAsync(
        Guid? collegeId,
        Guid? courseId,
        Guid? semesterId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FeeStructures.AsNoTracking().Where(f => f.TenantId == tenantId);
        if (courseId.HasValue) query = query.Where(f => f.CourseId == courseId.Value);
        if (semesterId.HasValue) query = query.Where(f => f.SemesterId == semesterId.Value);

        var structures = await query.OrderBy(f => f.Code).ToListAsync(cancellationToken);
        return await MapFeeStructuresAsync(tenantId, structures, cancellationToken);
    }

    public async Task<FeeStructureDto> UpsertFeeStructureAsync(
        UpsertFeeStructureRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (request.CourseId.HasValue && !await dbContext.Courses.AnyAsync(c => c.TenantId == tenantId && c.Id == request.CourseId.Value, cancellationToken))
        {
            throw new NotFoundException("Course", request.CourseId.Value);
        }

        if (request.SemesterId.HasValue && !await dbContext.Semesters.AnyAsync(s => s.TenantId == tenantId && s.Id == request.SemesterId.Value, cancellationToken))
        {
            throw new NotFoundException("Semester", request.SemesterId.Value);
        }

        var taxIds = request.Lines.Where(l => l.TaxConfigurationId.HasValue).Select(l => l.TaxConfigurationId!.Value).Distinct().ToArray();
        if (taxIds.Length > 0)
        {
            var validTaxCount = await dbContext.TaxConfigurations.CountAsync(t => t.TenantId == tenantId && taxIds.Contains(t.Id), cancellationToken);
            if (validTaxCount != taxIds.Length)
            {
                throw AttendanceHelper.RuleViolation("One or more referenced tax configurations were not found for this college.");
            }
        }

        var code = request.Code.Trim().ToUpperInvariant();
        FeeStructure structure;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            structure = await dbContext.FeeStructures.FirstOrDefaultAsync(f => f.Id == request.Id.Value && f.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(FeeStructure), request.Id.Value);

            structure.Update(
                request.Name, request.CourseId, request.BranchId, request.AcademicYearId, request.SemesterId,
                request.CurrencyCode, request.DueDaysAfterAssignment, request.LateFeeGraceDays,
                request.LateFeeRuleType, request.LateFeeValue, request.LateFeeMaxCap,
                request.Description, request.IsActive);

            var oldLines = await dbContext.FeeStructureLines
                .Where(l => l.TenantId == tenantId && l.FeeStructureId == structure.Id)
                .ToListAsync(cancellationToken);
            foreach (var ol in oldLines)
            {
                ol.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
            }
        }
        else
        {
            if (await dbContext.FeeStructures.AnyAsync(f => f.TenantId == tenantId && f.Code == code, cancellationToken))
            {
                throw new ConflictException($"Fee structure code '{code}' already exists.");
            }

            structure = FeeStructure.Create(
                tenantId, code, request.Name, request.CourseId, request.BranchId, request.AcademicYearId,
                request.SemesterId, request.CurrencyCode, request.DueDaysAfterAssignment,
                request.LateFeeGraceDays, request.LateFeeRuleType, request.LateFeeValue,
                request.LateFeeMaxCap, request.Description, request.IsActive);

            dbContext.FeeStructures.Add(structure);
        }

        foreach (var lineInput in request.Lines)
        {
            var line = FeeStructureLine.Create(
                tenantId,
                structure.Id,
                lineInput.ComponentCode,
                lineInput.ComponentName,
                lineInput.Category,
                lineInput.Amount,
                lineInput.TaxConfigurationId,
                lineInput.IsOptional,
                lineInput.DisplayOrder);

            dbContext.FeeStructureLines.Add(line);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.fee_structure.upserted", nameof(FeeStructure), structure.Id.ToString(), new { structure.Code, Lines = request.Lines.Count }, tenantId, cancellationToken: cancellationToken);

        var mapped = await MapFeeStructuresAsync(tenantId, [structure], cancellationToken);
        return mapped[0];
    }

    public async Task<IReadOnlyList<InstallmentPlanTemplateDto>> GetInstallmentPlansAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.InstallmentPlanTemplates.AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.IsDefault)
            .ThenBy(p => p.InstallmentCount)
            .Select(p => new InstallmentPlanTemplateDto(
                p.Id, p.Code, p.Name, p.InstallmentCount, p.IntervalDays,
                p.SplitPercentagesCsv, p.IsDefault, p.IsActive, p.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<InstallmentPlanTemplateDto> UpsertInstallmentPlanAsync(
        UpsertInstallmentPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (request.IsDefault)
        {
            var prev = await dbContext.InstallmentPlanTemplates
                .Where(p => p.TenantId == tenantId && p.IsDefault && (!request.Id.HasValue || p.Id != request.Id.Value))
                .ToListAsync(cancellationToken);
            foreach (var p in prev)
            {
                p.Update(p.Name, p.InstallmentCount, p.IntervalDays, p.SplitPercentagesCsv, false, p.Description, p.IsActive);
            }
        }

        InstallmentPlanTemplate entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.InstallmentPlanTemplates
                .FirstOrDefaultAsync(p => p.Id == request.Id.Value && p.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(InstallmentPlanTemplate), request.Id.Value);

            entity.Update(request.Name, request.InstallmentCount, request.IntervalDays, request.SplitPercentagesCsv, request.IsDefault, request.Description, request.IsActive);
        }
        else
        {
            if (await dbContext.InstallmentPlanTemplates.AnyAsync(p => p.TenantId == tenantId && p.Code == code, cancellationToken))
            {
                throw new ConflictException($"Installment plan code '{code}' already exists.");
            }

            entity = InstallmentPlanTemplate.Create(
                tenantId, code, request.Name, request.InstallmentCount, request.IntervalDays,
                request.SplitPercentagesCsv, request.IsDefault, request.Description, request.IsActive);
            dbContext.InstallmentPlanTemplates.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.installment_plan.upserted", nameof(InstallmentPlanTemplate), entity.Id.ToString(), new { entity.Code, entity.InstallmentCount }, tenantId, cancellationToken: cancellationToken);

        return new InstallmentPlanTemplateDto(
            entity.Id, entity.Code, entity.Name, entity.InstallmentCount, entity.IntervalDays,
            entity.SplitPercentagesCsv, entity.IsDefault, entity.IsActive, entity.Description);
    }

    public async Task<IReadOnlyList<ConcessionScholarshipSchemeDto>> GetConcessionSchemesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.ConcessionScholarshipSchemes.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderBy(s => s.Code)
            .Select(s => new ConcessionScholarshipSchemeDto(
                s.Id, s.Code, s.Name, s.Kind, s.DiscountType, s.DiscountValue,
                s.MaxCapAmount, s.SponsorName, s.RequiresApproval, s.IsActive, s.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<ConcessionScholarshipSchemeDto> UpsertConcessionSchemeAsync(
        UpsertConcessionSchemeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        ConcessionScholarshipScheme entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.ConcessionScholarshipSchemes
                .FirstOrDefaultAsync(s => s.Id == request.Id.Value && s.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(ConcessionScholarshipScheme), request.Id.Value);

            entity.Update(request.Name, request.Kind, request.DiscountType, request.DiscountValue, request.MaxCapAmount, request.SponsorName, request.RequiresApproval, request.Description, request.IsActive);
        }
        else
        {
            if (await dbContext.ConcessionScholarshipSchemes.AnyAsync(s => s.TenantId == tenantId && s.Code == code, cancellationToken))
            {
                throw new ConflictException($"Concession/scholarship scheme '{code}' already exists.");
            }

            entity = ConcessionScholarshipScheme.Create(
                tenantId, code, request.Name, request.Kind, request.DiscountType,
                request.DiscountValue, request.MaxCapAmount, request.SponsorName,
                request.RequiresApproval, request.Description, request.IsActive);
            dbContext.ConcessionScholarshipSchemes.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.concession_scheme.upserted", nameof(ConcessionScholarshipScheme), entity.Id.ToString(), new { entity.Code, entity.Kind }, tenantId, cancellationToken: cancellationToken);

        return new ConcessionScholarshipSchemeDto(
            entity.Id, entity.Code, entity.Name, entity.Kind, entity.DiscountType, entity.DiscountValue,
            entity.MaxCapAmount, entity.SponsorName, entity.RequiresApproval, entity.IsActive, entity.Description);
    }

    public async Task<IReadOnlyList<StudentFeeAssignmentDto>> GetStudentAssignmentsAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentFeeAssignments.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (studentId.HasValue) query = query.Where(a => a.StudentId == studentId.Value);

        var rows = await query.OrderByDescending(a => a.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapAssignmentsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<StudentFeeAssignmentDto> AssignFeeToStudentAsync(
        AssignStudentFeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        var structure = await dbContext.FeeStructures.FirstOrDefaultAsync(f => f.TenantId == tenantId && f.Id == request.FeeStructureId, cancellationToken)
            ?? throw new NotFoundException(nameof(FeeStructure), request.FeeStructureId);

        if (!structure.IsActive)
        {
            throw AttendanceHelper.RuleViolation("Selected fee structure is inactive.");
        }

        var existingActive = await dbContext.StudentFeeAssignments
            .AnyAsync(a => a.TenantId == tenantId && a.StudentId == student.Id && a.FeeStructureId == structure.Id, cancellationToken);
        if (existingActive)
        {
            throw new ConflictException($"Fee structure '{structure.Code}' is already assigned to student '{student.StudentIdNumber}'.");
        }

        ConcessionScholarshipScheme? scheme = null;
        if (request.ConcessionSchemeId.HasValue)
        {
            scheme = await dbContext.ConcessionScholarshipSchemes
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.ConcessionSchemeId.Value && s.IsActive, cancellationToken)
                ?? throw new NotFoundException(nameof(ConcessionScholarshipScheme), request.ConcessionSchemeId.Value);
        }

        var plan = request.InstallmentPlanTemplateId.HasValue
            ? await dbContext.InstallmentPlanTemplates.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == request.InstallmentPlanTemplateId.Value && p.IsActive, cancellationToken)
              ?? throw new NotFoundException(nameof(InstallmentPlanTemplate), request.InstallmentPlanTemplateId.Value)
            : await dbContext.InstallmentPlanTemplates.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IsDefault && p.IsActive, cancellationToken);

        var assignment = await CreateAssignmentInvoiceAndLedgerAsync(
            tenantId, student, structure, plan, scheme, request.DueDate, request.BillingAddress, request.Notes, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.fee.assigned", nameof(StudentFeeAssignment), assignment.Id.ToString(), new { student.StudentIdNumber, structure.Code, assignment.NetPayableAmount }, tenantId, cancellationToken: cancellationToken);

        var mapped = await MapAssignmentsAsync(tenantId, [assignment], cancellationToken);
        return mapped[0];
    }

    public async Task<BatchAssignResultDto> BatchAssignCourseFeeAsync(
        BatchAssignCourseFeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var structure = await dbContext.FeeStructures.FirstOrDefaultAsync(f => f.TenantId == tenantId && f.Id == request.FeeStructureId, cancellationToken)
            ?? throw new NotFoundException(nameof(FeeStructure), request.FeeStructureId);

        if (!structure.IsActive)
        {
            throw AttendanceHelper.RuleViolation("Fee structure is inactive.");
        }

        var plan = request.InstallmentPlanTemplateId.HasValue
            ? await dbContext.InstallmentPlanTemplates.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == request.InstallmentPlanTemplateId.Value && p.IsActive, cancellationToken)
            : await dbContext.InstallmentPlanTemplates.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IsDefault && p.IsActive, cancellationToken);

        var studentsQuery = dbContext.Students.Where(s => s.TenantId == tenantId && s.CourseId == request.CourseId && s.Status == StudentStatus.Active);
        if (request.SemesterId.HasValue)
        {
            studentsQuery = studentsQuery.Where(s => s.CurrentSemesterId == request.SemesterId.Value);
        }

        var students = await studentsQuery.OrderBy(s => s.StudentIdNumber).ToListAsync(cancellationToken);
        if (students.Count == 0)
        {
            throw AttendanceHelper.RuleViolation("No active students matched the selected course/semester filter.");
        }

        var alreadyAssignedIds = await dbContext.StudentFeeAssignments
            .Where(a => a.TenantId == tenantId && a.FeeStructureId == structure.Id)
            .Select(a => a.StudentId)
            .ToHashSetAsync(cancellationToken);

        var created = new List<StudentFeeAssignment>();
        var skipped = 0;

        foreach (var student in students)
        {
            if (alreadyAssignedIds.Contains(student.Id))
            {
                skipped++;
                continue;
            }

            var assignment = await CreateAssignmentInvoiceAndLedgerAsync(
                tenantId, student, structure, plan, null, request.DueDate, null, request.Notes, cancellationToken);
            created.Add(assignment);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.fee.batch_assigned", nameof(FeeStructure), structure.Id.ToString(), new { Created = created.Count, Skipped = skipped }, tenantId, cancellationToken: cancellationToken);

        var mapped = await MapAssignmentsAsync(tenantId, created, cancellationToken);
        return new BatchAssignResultDto(created.Count, skipped, mapped);
    }

    public async Task<StudentConcessionAwardDto> AwardConcessionAsync(
        Guid assignmentId,
        AwardConcessionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var assignment = await dbContext.StudentFeeAssignments
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == assignmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentFeeAssignment), assignmentId);

        var scheme = await dbContext.ConcessionScholarshipSchemes
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.SchemeId && s.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(ConcessionScholarshipScheme), request.SchemeId);

        var invoice = await dbContext.FeeInvoices
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.StudentFeeAssignmentId == assignment.Id && i.Status != InvoiceStatus.Voided, cancellationToken)
            ?? throw new NotFoundException("Active FeeInvoice for assignment", assignment.Id);

        var computed = scheme.CalculateDiscount(assignment.BalanceAmount);
        if (computed <= 0m)
        {
            throw AttendanceHelper.RuleViolation("No remaining balance available to apply this concession/scholarship.");
        }

        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var applied = assignment.ApplyConcession(computed);
        invoice.ApplyConcession(applied, today);

        var installments = await dbContext.FeeInstallments
            .Where(ins => ins.TenantId == tenantId && ins.FeeInvoiceId == invoice.Id)
            .OrderByDescending(ins => ins.SequenceNumber)
            .ToListAsync(cancellationToken);

        var remainingReduction = applied;
        foreach (var inst in installments)
        {
            if (remainingReduction <= 0m) break;
            var reducible = inst.RemainingAmount;
            if (reducible <= 0m) continue;
            var cut = Math.Min(reducible, remainingReduction);
            inst.AdjustScheduledAmount(inst.ScheduledAmount - cut, today);
            remainingReduction -= cut;
        }

        var actor = currentUserService.Email ?? "finance@collegeerp.local";
        var award = StudentConcessionAward.Create(
            tenantId, assignment.StudentId, assignment.Id, scheme.Id, scheme.Name,
            scheme.Kind, applied, actor, now, request.Justification);
        dbContext.StudentConcessionAwards.Add(award);

        await FinanceLedgerHelper.PostBalancedEntryAsync(
            dbContext,
            tenantId,
            today,
            "ConcessionAward",
            award.Id,
            $"Scholarship/Concession '{scheme.Name}' applied to invoice {invoice.InvoiceNumber}",
            [
                (FinanceLedgerHelper.ConcessionExpenseCode, LedgerEntryDirection.Debit, applied, scheme.Name),
                (FinanceLedgerHelper.AccountsReceivableCode, LedgerEntryDirection.Credit, applied, invoice.InvoiceNumber)
            ],
            actor,
            now,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.concession.awarded", nameof(StudentConcessionAward), award.Id.ToString(), new { assignment.AssignmentCode, scheme.Code, applied }, tenantId, cancellationToken: cancellationToken);

        var student = await dbContext.Students.AsNoTracking().FirstAsync(s => s.TenantId == tenantId && s.Id == assignment.StudentId, cancellationToken);
        return new StudentConcessionAwardDto(
            award.Id, award.StudentId, student.StudentIdNumber, student.FullName,
            award.StudentFeeAssignmentId, award.SchemeId, award.SchemeName, award.Kind,
            award.DiscountAmount, award.AwardedBy, award.AwardedAtUtc, award.Justification);
    }

    public async Task<LateFeeApplicationResultDto> ApplyOverdueLateFeesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var actor = currentUserService.Email ?? "finance@collegeerp.local";

        var openInvoices = await dbContext.FeeInvoices
            .Where(i => i.TenantId == tenantId && i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Voided && i.DueDate < today)
            .ToListAsync(cancellationToken);

        var assignmentIds = openInvoices.Select(i => i.StudentFeeAssignmentId).Distinct().ToArray();
        var assignments = await dbContext.StudentFeeAssignments
            .Where(a => a.TenantId == tenantId && assignmentIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => a, cancellationToken);

        var structureIds = assignments.Values.Select(a => a.FeeStructureId).Distinct().ToArray();
        var structures = await dbContext.FeeStructures
            .Where(f => f.TenantId == tenantId && structureIds.Contains(f.Id))
            .ToDictionaryAsync(f => f.Id, f => f, cancellationToken);

        var updatedCount = 0;
        decimal totalAssessed = 0m;

        foreach (var invoice in openInvoices)
        {
            if (invoice.BalanceAmount <= 0m) continue;
            if (!assignments.TryGetValue(invoice.StudentFeeAssignmentId, out var assignment)) continue;
            if (!structures.TryGetValue(assignment.FeeStructureId, out var structure)) continue;

            var overdueDays = today.DayNumber - invoice.DueDate.DayNumber;
            var targetLateFee = structure.CalculateLateFee(invoice.BalanceAmount, overdueDays);
            var delta = Math.Round(targetLateFee - invoice.LateFeeTotal, 2, MidpointRounding.AwayFromZero);

            invoice.RecalculateStatus(today);
            if (delta <= 0m) continue;

            assignment.ApplyLateFee(delta);
            invoice.ApplyLateFee(delta, today);

            var nextInstallment = await dbContext.FeeInstallments
                .Where(ins => ins.TenantId == tenantId && ins.FeeInvoiceId == invoice.Id && ins.Status != InstallmentStatus.Paid)
                .OrderBy(ins => ins.SequenceNumber)
                .FirstOrDefaultAsync(cancellationToken);
            nextInstallment?.AddLateFee(delta, today);

            await FinanceLedgerHelper.PostBalancedEntryAsync(
                dbContext,
                tenantId,
                today,
                "LateFeeAccrual",
                invoice.Id,
                $"Late fee surcharge assessed on overdue invoice {invoice.InvoiceNumber}",
                [
                    (FinanceLedgerHelper.AccountsReceivableCode, LedgerEntryDirection.Debit, delta, invoice.InvoiceNumber),
                    (FinanceLedgerHelper.LateFeeRevenueCode, LedgerEntryDirection.Credit, delta, $"Overdue {overdueDays}d")
                ],
                actor,
                now,
                cancellationToken);

            updatedCount++;
            totalAssessed += delta;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("finance.late_fees.applied", nameof(FeeInvoice), tenantId.ToString(), new { openInvoices.Count, updatedCount, totalAssessed }, tenantId, cancellationToken: cancellationToken);

        return new LateFeeApplicationResultDto(openInvoices.Count, updatedCount, totalAssessed, now);
    }

    private async Task<StudentFeeAssignment> CreateAssignmentInvoiceAndLedgerAsync(
        Guid tenantId,
        Student student,
        FeeStructure structure,
        InstallmentPlanTemplate? plan,
        ConcessionScholarshipScheme? scheme,
        DateOnly? overrideDueDate,
        string? billingAddress,
        string? notes,
        CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var actor = currentUserService.Email ?? "finance@collegeerp.local";

        var lines = await dbContext.FeeStructureLines
            .Where(l => l.TenantId == tenantId && l.FeeStructureId == structure.Id)
            .OrderBy(l => l.DisplayOrder)
            .ToListAsync(cancellationToken);

        var taxes = await dbContext.TaxConfigurations
            .Where(t => t.TenantId == tenantId && t.IsActive)
            .ToDictionaryAsync(t => t.Id, t => t, cancellationToken);

        decimal subTotal = 0m;
        decimal taxTotal = 0m;
        var invoiceLinePayloads = new List<(FeeStructureLine Line, decimal NetBase, decimal Rate, decimal Tax, decimal Total)>();

        foreach (var line in lines)
        {
            TaxConfiguration? tax = line.TaxConfigurationId.HasValue && taxes.TryGetValue(line.TaxConfigurationId.Value, out var t) ? t : null;
            var (netBase, taxAmt, totalAmt) = tax is not null ? tax.ComputeTax(line.Amount) : (line.Amount, 0m, line.Amount);
            subTotal += netBase;
            taxTotal += taxAmt;
            invoiceLinePayloads.Add((line, netBase, tax?.RatePercent ?? 0m, taxAmt, totalAmt));
        }

        var grossPlusTax = subTotal + taxTotal;
        var initialConcession = scheme is not null ? scheme.CalculateDiscount(grossPlusTax) : 0m;
        var dueDate = overrideDueDate ?? today.AddDays(structure.DueDaysAfterAssignment);

        var assignSeq = await dbContext.StudentFeeAssignments.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId, cancellationToken) + 1;
        var invSeq = await dbContext.FeeInvoices.IgnoreQueryFilters().CountAsync(i => i.TenantId == tenantId, cancellationToken) + 1;
        var assignCode = $"ASG-{now:yyyyMM}-{assignSeq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var invoiceNo = $"INV-{now:yyyyMM}-{invSeq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        var netPayable = Math.Max(0m, subTotal + taxTotal - initialConcession);
        var syncedFeeItem = StudentFeeItem.Create(
            tenantId,
            student.Id,
            structure.AcademicYearId ?? student.AcademicYearId,
            structure.SemesterId ?? student.CurrentSemesterId,
            assignCode,
            structure.Name,
            "Tuition",
            netPayable,
            structure.CurrencyCode,
            dueDate);
        dbContext.StudentFeeItems.Add(syncedFeeItem);

        var assignment = StudentFeeAssignment.Create(
            tenantId,
            student.Id,
            structure.Id,
            plan?.Id,
            structure.AcademicYearId ?? student.AcademicYearId,
            structure.SemesterId ?? student.CurrentSemesterId,
            assignCode,
            structure.CurrencyCode,
            subTotal,
            taxTotal,
            initialConcession,
            today,
            dueDate,
            syncedFeeItem.Id,
            notes);
        dbContext.StudentFeeAssignments.Add(assignment);

        var invoice = FeeInvoice.Create(
            tenantId,
            student.Id,
            assignment.Id,
            invoiceNo,
            structure.CurrencyCode,
            today,
            dueDate,
            subTotal,
            taxTotal,
            initialConcession,
            billingAddress ?? student.AddressLine1,
            notes);
        dbContext.FeeInvoices.Add(invoice);

        foreach (var item in invoiceLinePayloads)
        {
            dbContext.FeeInvoiceLines.Add(FeeInvoiceLine.Create(
                tenantId,
                invoice.Id,
                item.Line.ComponentCode,
                item.Line.ComponentName,
                item.Line.Category,
                item.NetBase,
                item.Rate,
                item.Tax,
                item.Total));
        }

        if (scheme is not null && initialConcession > 0m)
        {
            dbContext.StudentConcessionAwards.Add(StudentConcessionAward.Create(
                tenantId, student.Id, assignment.Id, scheme.Id, scheme.Name,
                scheme.Kind, initialConcession, actor, now, "Initial assignment award"));
        }

        // Build installments
        var splits = plan?.ParseSplits() ?? [100m];
        var interval = plan?.IntervalDays ?? structure.DueDaysAfterAssignment;
        decimal allocatedSoFar = 0m;
        for (var idx = 0; idx < splits.Count; idx++)
        {
            var instAmount = idx == splits.Count - 1
                ? Math.Max(0m, netPayable - allocatedSoFar)
                : Math.Round(netPayable * (splits[idx] / 100m), 2, MidpointRounding.AwayFromZero);
            allocatedSoFar += instAmount;

            var instDueDate = idx == 0 && dueDate > today
                ? (splits.Count == 1 ? dueDate : today.AddDays(Math.Min(structure.DueDaysAfterAssignment, interval)))
                : today.AddDays(interval * (idx + 1));

            dbContext.FeeInstallments.Add(FeeInstallment.Create(
                tenantId,
                invoice.Id,
                student.Id,
                idx + 1,
                splits.Count == 1 ? "Full Payment" : $"Installment {idx + 1} of {splits.Count}",
                instDueDate,
                instAmount));
        }

        // Post balanced double-entry journal entry for billing
        var journalSpecs = new List<(string AccountCode, LedgerEntryDirection Direction, decimal Amount, string? Narration)>
        {
            (FinanceLedgerHelper.AccountsReceivableCode, LedgerEntryDirection.Debit, netPayable, $"Invoice {invoice.InvoiceNumber}")
        };
        if (initialConcession > 0m)
        {
            journalSpecs.Add((FinanceLedgerHelper.ConcessionExpenseCode, LedgerEntryDirection.Debit, initialConcession, scheme?.Name));
        }
        if (subTotal > 0m)
        {
            journalSpecs.Add((FinanceLedgerHelper.TuitionRevenueCode, LedgerEntryDirection.Credit, subTotal, structure.Name));
        }
        if (taxTotal > 0m)
        {
            journalSpecs.Add((FinanceLedgerHelper.TaxPayableCode, LedgerEntryDirection.Credit, taxTotal, "Applicable fee tax"));
        }

        if (journalSpecs.Sum(s => s.Direction == LedgerEntryDirection.Debit ? s.Amount : 0m) > 0m)
        {
            await FinanceLedgerHelper.PostBalancedEntryAsync(
                dbContext,
                tenantId,
                today,
                "FeeInvoice",
                invoice.Id,
                $"Fee invoice {invoice.InvoiceNumber} billed to {student.StudentIdNumber}",
                journalSpecs,
                actor,
                now,
                cancellationToken);
        }

        return assignment;
    }

    private async Task<IReadOnlyList<FeeStructureDto>> MapFeeStructuresAsync(
        Guid tenantId,
        IReadOnlyList<FeeStructure> structures,
        CancellationToken cancellationToken)
    {
        if (structures.Count == 0) return [];

        var ids = structures.Select(s => s.Id).ToArray();
        var lines = await dbContext.FeeStructureLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && ids.Contains(l.FeeStructureId))
            .OrderBy(l => l.DisplayOrder)
            .ToListAsync(cancellationToken);

        var taxes = await dbContext.TaxConfigurations.AsNoTracking()
            .Where(t => t.TenantId == tenantId)
            .ToDictionaryAsync(t => t.Id, t => t, cancellationToken);

        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var semesters = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        return structures.Select(s =>
        {
            var sLines = lines.Where(l => l.FeeStructureId == s.Id).Select(l =>
            {
                var tax = l.TaxConfigurationId.HasValue && taxes.TryGetValue(l.TaxConfigurationId.Value, out var t) ? t : null;
                return new FeeStructureLineDto(
                    l.Id, l.ComponentCode, l.ComponentName, l.Category, l.Amount,
                    l.TaxConfigurationId, tax?.Code, tax?.RatePercent, l.IsOptional, l.DisplayOrder);
            }).ToList();

            decimal baseTotal = 0m;
            decimal taxTotal = 0m;
            foreach (var l in lines.Where(x => x.FeeStructureId == s.Id))
            {
                if (l.TaxConfigurationId.HasValue && taxes.TryGetValue(l.TaxConfigurationId.Value, out var tax))
                {
                    var (netBase, taxAmt, _) = tax.ComputeTax(l.Amount);
                    baseTotal += netBase;
                    taxTotal += taxAmt;
                }
                else
                {
                    baseTotal += l.Amount;
                }
            }

            return new FeeStructureDto(
                s.Id, s.Code, s.Name,
                s.CourseId, s.CourseId.HasValue ? courses.GetValueOrDefault(s.CourseId.Value) : null,
                s.BranchId, s.BranchId.HasValue ? branches.GetValueOrDefault(s.BranchId.Value) : null,
                s.AcademicYearId, s.AcademicYearId.HasValue ? years.GetValueOrDefault(s.AcademicYearId.Value) : null,
                s.SemesterId, s.SemesterId.HasValue ? semesters.GetValueOrDefault(s.SemesterId.Value) : null,
                s.CurrencyCode, s.DueDaysAfterAssignment, s.LateFeeGraceDays, s.LateFeeRuleType,
                s.LateFeeValue, s.LateFeeMaxCap, baseTotal, taxTotal, baseTotal + taxTotal,
                s.IsActive, s.Description, sLines);
        }).ToList();
    }

    private async Task<IReadOnlyList<StudentFeeAssignmentDto>> MapAssignmentsAsync(
        Guid tenantId,
        IReadOnlyList<StudentFeeAssignment> assignments,
        CancellationToken cancellationToken)
    {
        if (assignments.Count == 0) return [];

        var stuIds = assignments.Select(a => a.StudentId).Distinct().ToArray();
        var assignIds = assignments.Select(a => a.Id).ToArray();

        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var structures = await dbContext.FeeStructures.AsNoTracking().Where(f => f.TenantId == tenantId).ToDictionaryAsync(f => f.Id, f => f, cancellationToken);
        var plans = await dbContext.InstallmentPlanTemplates.AsNoTracking().Where(p => p.TenantId == tenantId).ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);
        var years = await dbContext.AcademicYears.AsNoTracking().Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var semesters = await dbContext.Semesters.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var invoices = await dbContext.FeeInvoices.AsNoTracking().Where(i => i.TenantId == tenantId && assignIds.Contains(i.StudentFeeAssignmentId)).ToListAsync(cancellationToken);
        var invoiceByAssignment = invoices.GroupBy(i => i.StudentFeeAssignmentId).ToDictionary(g => g.Key, g => g.First());

        return assignments.Select(a =>
        {
            students.TryGetValue(a.StudentId, out var st);
            structures.TryGetValue(a.FeeStructureId, out var fs);
            invoiceByAssignment.TryGetValue(a.Id, out var inv);

            return new StudentFeeAssignmentDto(
                a.Id, a.AssignmentCode, a.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                a.FeeStructureId, fs?.Code ?? "FEE", fs?.Name ?? "Fee Structure",
                a.InstallmentPlanTemplateId, a.InstallmentPlanTemplateId.HasValue ? plans.GetValueOrDefault(a.InstallmentPlanTemplateId.Value) : null,
                a.AcademicYearId, a.AcademicYearId.HasValue ? years.GetValueOrDefault(a.AcademicYearId.Value) : null,
                a.SemesterId, a.SemesterId.HasValue ? semesters.GetValueOrDefault(a.SemesterId.Value) : null,
                inv?.Id, inv?.InvoiceNumber, a.CurrencyCode,
                a.GrossAmount, a.TaxAmount, a.ConcessionAmount, a.LateFeeAmount,
                a.NetPayableAmount, a.NetCollectedAmount, a.BalanceAmount,
                a.AssignedDate, a.DueDate, a.Notes);
        }).ToList();
    }
}
