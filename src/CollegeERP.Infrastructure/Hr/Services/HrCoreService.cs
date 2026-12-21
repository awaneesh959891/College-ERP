using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Hr.Abstractions;
using CollegeERP.Application.Hr.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Hr;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Hr.Services;

internal sealed class HrCoreService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    ITenantFileStorageService fileStorage) : IHrCoreService
{
    public async Task<IReadOnlyList<HrDepartmentSummaryDto>> GetDepartmentsSummaryAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var departments = await dbContext.Departments.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        var employees = await dbContext.HrEmployees.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.Status != HrEmploymentStatus.Exited && e.Status != HrEmploymentStatus.Terminated)
            .Select(e => e.DepartmentId)
            .ToListAsync(cancellationToken);

        return departments
            .Select(d => new HrDepartmentSummaryDto(d.Id, d.Code, d.Name, employees.Count(eid => eid == d.Id)))
            .ToList();
    }

    public async Task<IReadOnlyList<HrDesignationDto>> GetDesignationsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.HrDesignations.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderBy(d => d.GradeLevel).ThenBy(d => d.Title)
            .Select(d => new HrDesignationDto(d.Id, d.Code, d.Title, d.GradeLevel, d.MinMonthlySalary, d.MaxMonthlySalary, d.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<HrDesignationDto> CreateDesignationAsync(
        CreateHrDesignationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.HrDesignations.AnyAsync(d => d.TenantId == tenantId && d.Code == code, cancellationToken))
        {
            throw new ConflictException($"Designation code '{code}' already exists.");
        }

        var desig = HrDesignation.Create(tenantId, code, request.Title, request.GradeLevel, request.MinMonthlySalary, request.MaxMonthlySalary);
        dbContext.HrDesignations.Add(desig);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("hr.designation_created", nameof(HrDesignation), desig.Id.ToString(), new { desig.Code, desig.Title }, tenantId, cancellationToken: cancellationToken);
        return new HrDesignationDto(desig.Id, desig.Code, desig.Title, desig.GradeLevel, desig.MinMonthlySalary, desig.MaxMonthlySalary, desig.IsActive);
    }

    public async Task<IReadOnlyList<HrEmployeeDto>> GetEmployeesAsync(
        Guid? collegeId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HrEmployees.AsNoTracking().Where(e => e.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.EmployeeCode.ToLower().Contains(term) ||
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                e.Email.ToLower().Contains(term));
        }

        var rows = await query.OrderBy(e => e.EmployeeCode).ToListAsync(cancellationToken);
        return await MapEmployeesAsync(tenantId, rows, cancellationToken);
    }

    public async Task<HrEmployeeDto> OnboardEmployeeAsync(
        OnboardEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var normCode = request.EmployeeCode.Trim().ToUpperInvariant();
        var normEmail = request.Email.Trim().ToLowerInvariant();
        if (await dbContext.HrEmployees.AnyAsync(e => e.TenantId == tenantId && (e.EmployeeCode == normCode || e.Email == normEmail), cancellationToken))
        {
            throw new ConflictException($"Employee with code '{normCode}' or email '{normEmail}' already exists.");
        }

        var emp = HrEmployee.Create(
            tenantId,
            normCode,
            request.FirstName,
            request.LastName,
            normEmail,
            request.PhoneNumber,
            request.DateOfJoining,
            request.EmploymentType,
            request.DepartmentId,
            request.DesignationId,
            request.ReportingManagerId,
            request.SalaryStructureId,
            request.BaseMonthlySalary,
            request.AnnualCtc,
            request.CurrencyCode,
            request.BankName,
            request.BankAccountMasked,
            request.TaxIdentifier,
            request.UserId,
            request.FacultyProfileId);

        if (request.MarkOnboardingCompleted)
        {
            emp.CompleteOnboarding(dateTimeProvider.UtcNow);
        }

        dbContext.HrEmployees.Add(emp);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.employee_onboarded", nameof(HrEmployee), emp.Id.ToString(), new { emp.EmployeeCode, emp.Email }, tenantId, cancellationToken: cancellationToken);

        return (await MapEmployeesAsync(tenantId, [emp], cancellationToken))[0];
    }

    public async Task<HrEmployeeDto> UpdateEmployeeAsync(
        Guid employeeId,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var emp = await dbContext.HrEmployees.FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployee), employeeId);

        emp.UpdateEmployment(
            request.DepartmentId,
            request.DesignationId,
            request.ReportingManagerId,
            request.SalaryStructureId,
            request.BaseMonthlySalary,
            request.AnnualCtc,
            request.Status,
            request.BankName,
            request.BankAccountMasked,
            request.TaxIdentifier);

        if (request.CompleteOnboardingNow && !emp.OnboardingChecklistCompleted)
        {
            emp.CompleteOnboarding(dateTimeProvider.UtcNow);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.employee_updated", nameof(HrEmployee), emp.Id.ToString(), new { emp.Status, emp.BaseMonthlySalary }, tenantId, cancellationToken: cancellationToken);

        return (await MapEmployeesAsync(tenantId, [emp], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<HrLeavePolicyDto>> GetLeavePoliciesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.HrLeavePolicies.AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderBy(p => p.Code)
            .Select(p => new HrLeavePolicyDto(p.Id, p.Code, p.Name, p.AnnualAllocationDays, p.MaxCarryForwardDays, p.IsPaidLeave, p.RequiredApprovalSteps, p.ApprovalWorkflowId, p.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<HrLeavePolicyDto> CreateLeavePolicyAsync(
        CreateHrLeavePolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.HrLeavePolicies.AnyAsync(p => p.TenantId == tenantId && p.Code == code, cancellationToken))
        {
            throw new ConflictException($"Leave policy code '{code}' already exists.");
        }

        var policy = HrLeavePolicy.Create(
            tenantId,
            code,
            request.Name,
            request.AnnualAllocationDays,
            request.MaxCarryForwardDays,
            request.IsPaidLeave,
            request.RequiredApprovalSteps,
            request.ApprovalWorkflowId);

        dbContext.HrLeavePolicies.Add(policy);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("hr.leave_policy_created", nameof(HrLeavePolicy), policy.Id.ToString(), new { policy.Code }, tenantId, cancellationToken: cancellationToken);
        return new HrLeavePolicyDto(policy.Id, policy.Code, policy.Name, policy.AnnualAllocationDays, policy.MaxCarryForwardDays, policy.IsPaidLeave, policy.RequiredApprovalSteps, policy.ApprovalWorkflowId, policy.IsActive);
    }

    public async Task<IReadOnlyList<HrLeaveRequestDto>> GetLeaveRequestsAsync(
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HrLeaveRequests.AsNoTracking().Where(l => l.TenantId == tenantId);
        if (enforceSelf)
        {
            var selfEmp = await ResolveSelfEmployeeAsync(tenantId, cancellationToken);
            query = query.Where(l => l.EmployeeId == selfEmp.Id);
        }

        var rows = await query.OrderByDescending(l => l.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapLeaveRequestsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<HrLeaveRequestDto> CreateLeaveRequestAsync(
        CreateHrLeaveRequest request,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var employeeId = enforceSelf || !request.EmployeeId.HasValue
            ? (await ResolveSelfEmployeeAsync(tenantId, cancellationToken)).Id
            : request.EmployeeId.Value;

        var emp = await dbContext.HrEmployees.AsNoTracking().FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployee), employeeId);

        var policy = await dbContext.HrLeavePolicies.AsNoTracking().FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == request.LeavePolicyId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(HrLeavePolicy), request.LeavePolicyId);

        var yearStart = new DateOnly(request.FromDate.Year, 1, 1);
        var yearEnd = new DateOnly(request.FromDate.Year, 12, 31);
        var usedDays = (await dbContext.HrLeaveRequests.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.EmployeeId == emp.Id && l.LeavePolicyId == policy.Id &&
                        l.Status != HrLeaveRequestStatus.Rejected && l.Status != HrLeaveRequestStatus.Cancelled &&
                        l.FromDate >= yearStart && l.FromDate <= yearEnd)
            .Select(l => l.TotalDays)
            .ToListAsync(cancellationToken)).Sum();

        var requestedDays = request.ToDate.DayNumber - request.FromDate.DayNumber + 1;
        if (usedDays + requestedDays > policy.AnnualAllocationDays + policy.MaxCarryForwardDays)
        {
            throw new ConflictException($"Leave request ({requestedDays} days) exceeds remaining allocation balance for policy '{policy.Name}'.");
        }

        var reqNum = $"LR-{dateTimeProvider.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var leaveReq = HrLeaveRequest.Create(tenantId, emp.Id, policy.Id, reqNum, request.FromDate, request.ToDate, request.Reason, policy.RequiredApprovalSteps);

        dbContext.HrLeaveRequests.Add(leaveReq);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.leave_requested", nameof(HrLeaveRequest), leaveReq.Id.ToString(), new { leaveReq.RequestNumber, leaveReq.TotalDays }, tenantId, cancellationToken: cancellationToken);

        return (await MapLeaveRequestsAsync(tenantId, [leaveReq], cancellationToken))[0];
    }

    public async Task<HrLeaveRequestDto> ReviewLeaveRequestAsync(
        Guid leaveRequestId,
        ReviewHrLeaveRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var leaveReq = await dbContext.HrLeaveRequests.FirstOrDefaultAsync(l => l.TenantId == tenantId && l.Id == leaveRequestId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrLeaveRequest), leaveRequestId);

        var actor = currentUserService.Email ?? "HR Approver";
        var now = dateTimeProvider.UtcNow;

        if (request.Approve)
        {
            leaveReq.ApproveStep(actor, now, request.Notes);
        }
        else
        {
            leaveReq.Reject(actor, now, request.Notes);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.leave_reviewed", nameof(HrLeaveRequest), leaveReq.Id.ToString(), new { leaveReq.Status, leaveReq.CurrentApprovalStep }, tenantId, cancellationToken: cancellationToken);

        return (await MapLeaveRequestsAsync(tenantId, [leaveReq], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<HrAttendanceRecordDto>> GetAttendanceAsync(
        Guid? collegeId,
        Guid? employeeId,
        int? year,
        int? month,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HrAttendanceRecords.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (enforceSelf)
        {
            var selfEmp = await ResolveSelfEmployeeAsync(tenantId, cancellationToken);
            query = query.Where(a => a.EmployeeId == selfEmp.Id);
        }
        else if (employeeId.HasValue)
        {
            query = query.Where(a => a.EmployeeId == employeeId.Value);
        }

        if (year.HasValue && month.HasValue)
        {
            var from = new DateOnly(year.Value, month.Value, 1);
            var to = from.AddMonths(1).AddDays(-1);
            query = query.Where(a => a.AttendanceDate >= from && a.AttendanceDate <= to);
        }

        var rows = await query.OrderByDescending(a => a.AttendanceDate).Take(200).ToListAsync(cancellationToken);
        var empIds = rows.Select(r => r.EmployeeId).Distinct().ToArray();
        var emps = await dbContext.HrEmployees.AsNoTracking().Where(e => e.TenantId == tenantId && empIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => e, cancellationToken);

        return rows.Select(a =>
        {
            emps.TryGetValue(a.EmployeeId, out var emp);
            return new HrAttendanceRecordDto(
                a.Id, a.EmployeeId, emp?.EmployeeCode ?? "EMP", emp?.FullName ?? "Employee",
                a.AttendanceDate, a.Status, a.CheckInAtUtc, a.CheckOutAtUtc, a.WorkedHours, a.OvertimeHours, a.Remarks);
        }).ToList();
    }

    public async Task<HrAttendanceRecordDto> RecordAttendanceAsync(
        RecordHrAttendanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var emp = await dbContext.HrEmployees.AsNoTracking().FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployee), request.EmployeeId);

        var existing = await dbContext.HrAttendanceRecords.FirstOrDefaultAsync(
            a => a.TenantId == tenantId && a.EmployeeId == emp.Id && a.AttendanceDate == request.AttendanceDate, cancellationToken);

        if (existing is null)
        {
            existing = HrAttendanceRecord.Create(
                tenantId, emp.Id, request.AttendanceDate, request.Status,
                request.CheckInAtUtc, request.CheckOutAtUtc, request.WorkedHours, request.OvertimeHours, request.Remarks);
            dbContext.HrAttendanceRecords.Add(existing);
        }
        else
        {
            existing.Update(request.Status, request.CheckInAtUtc, request.CheckOutAtUtc, request.WorkedHours, request.OvertimeHours, request.Remarks);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.attendance_recorded", nameof(HrAttendanceRecord), existing.Id.ToString(), new { emp.EmployeeCode, request.AttendanceDate, request.Status }, tenantId, cancellationToken: cancellationToken);

        return new HrAttendanceRecordDto(
            existing.Id, existing.EmployeeId, emp.EmployeeCode, emp.FullName,
            existing.AttendanceDate, existing.Status, existing.CheckInAtUtc, existing.CheckOutAtUtc,
            existing.WorkedHours, existing.OvertimeHours, existing.Remarks);
    }

    public async Task<IReadOnlyList<HrEmployeeDocumentDto>> GetEmployeeDocumentsAsync(
        Guid employeeId,
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (enforceSelf)
        {
            var selfEmp = await ResolveSelfEmployeeAsync(tenantId, cancellationToken);
            if (selfEmp.Id != employeeId)
            {
                throw new ForbiddenAccessException("Employees may only inspect their own documents.");
            }
        }

        var emp = await dbContext.HrEmployees.AsNoTracking().FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployee), employeeId);

        return await dbContext.HrEmployeeDocuments.AsNoTracking()
            .Where(d => d.TenantId == tenantId && d.EmployeeId == employeeId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => new HrEmployeeDocumentDto(d.Id, d.EmployeeId, emp.FullName, d.DocumentType, d.Title, d.FileName, d.ContentType, d.SizeBytes, d.IsVerified, d.VerifiedBy, d.ExpiryDate))
            .ToListAsync(cancellationToken);
    }

    public async Task<HrEmployeeDocumentDto> UploadEmployeeDocumentAsync(
        Guid employeeId,
        Guid? collegeId,
        string documentType,
        string title,
        DateOnly? expiryDate,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var emp = await dbContext.HrEmployees.AsNoTracking().FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployee), employeeId);

        var stored = await fileStorage.SaveAsync(tenantId, "hr-documents", fileName, contentType, content, cancellationToken);
        var doc = HrEmployeeDocument.Create(tenantId, emp.Id, documentType, title, stored.FileName, stored.ContentType, stored.SizeBytes, stored.StorageKey, expiryDate);

        dbContext.HrEmployeeDocuments.Add(doc);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.document_uploaded", nameof(HrEmployeeDocument), doc.Id.ToString(), new { emp.EmployeeCode, doc.DocumentType, doc.FileName }, tenantId, cancellationToken: cancellationToken);

        return new HrEmployeeDocumentDto(doc.Id, doc.EmployeeId, emp.FullName, doc.DocumentType, doc.Title, doc.FileName, doc.ContentType, doc.SizeBytes, doc.IsVerified, doc.VerifiedBy, doc.ExpiryDate);
    }

    public async Task<TenantFileStreamResult> DownloadEmployeeDocumentAsync(
        Guid documentId,
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.HrEmployeeDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == documentId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployeeDocument), documentId);

        if (enforceSelf)
        {
            var selfEmp = await ResolveSelfEmployeeAsync(tenantId, cancellationToken);
            if (selfEmp.Id != doc.EmployeeId)
            {
                throw new ForbiddenAccessException("Employees may only download their own HR documents.");
            }
        }

        return await fileStorage.OpenReadAsync(tenantId, doc.StorageKey, cancellationToken);
    }

    public async Task<HrEmployeeDocumentDto> VerifyEmployeeDocumentAsync(
        Guid documentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.HrEmployeeDocuments.FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == documentId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployeeDocument), documentId);

        doc.Verify(currentUserService.Email ?? "HR Admin");
        await dbContext.SaveChangesAsync(cancellationToken);
        var emp = await dbContext.HrEmployees.AsNoTracking().FirstAsync(e => e.Id == doc.EmployeeId, cancellationToken);
        return new HrEmployeeDocumentDto(doc.Id, doc.EmployeeId, emp.FullName, doc.DocumentType, doc.Title, doc.FileName, doc.ContentType, doc.SizeBytes, doc.IsVerified, doc.VerifiedBy, doc.ExpiryDate);
    }

    public async Task<IReadOnlyList<HrExitRequestDto>> GetExitRequestsAsync(
        Guid? collegeId,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HrExitRequests.AsNoTracking().Where(x => x.TenantId == tenantId);
        if (enforceSelf)
        {
            var selfEmp = await ResolveSelfEmployeeAsync(tenantId, cancellationToken);
            query = query.Where(x => x.EmployeeId == selfEmp.Id);
        }

        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapExitsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<HrExitRequestDto> CreateExitRequestAsync(
        CreateHrExitRequest request,
        bool enforceSelf,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var empId = enforceSelf || !request.EmployeeId.HasValue
            ? (await ResolveSelfEmployeeAsync(tenantId, cancellationToken)).Id
            : request.EmployeeId.Value;

        var emp = await dbContext.HrEmployees.FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == empId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrEmployee), empId);

        var exitNumber = $"EX-{dateTimeProvider.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var exit = HrExitRequest.Create(tenantId, exitNumber, emp.Id, request.ResignationDate, request.RequestedLastWorkingDate, request.ExitType, request.Reason);
        emp.TransitionToNotice();

        dbContext.HrExitRequests.Add(exit);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.exit_submitted", nameof(HrExitRequest), exit.Id.ToString(), new { exit.ExitNumber, emp.EmployeeCode }, tenantId, cancellationToken: cancellationToken);

        return (await MapExitsAsync(tenantId, [exit], cancellationToken))[0];
    }

    public async Task<HrExitRequestDto> ApproveExitRequestAsync(
        Guid exitRequestId,
        ApproveHrExitRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var exit = await dbContext.HrExitRequests.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == exitRequestId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrExitRequest), exitRequestId);

        exit.Approve(currentUserService.Email ?? "HR Approver", request.ApprovedLastWorkingDate, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapExitsAsync(tenantId, [exit], cancellationToken))[0];
    }

    public async Task<HrExitRequestDto> UpdateExitClearanceAsync(
        Guid exitRequestId,
        UpdateHrExitClearanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var exit = await dbContext.HrExitRequests.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == exitRequestId, cancellationToken)
            ?? throw new NotFoundException(nameof(HrExitRequest), exitRequestId);

        exit.UpdateClearance(
            request.ItClearanceDone,
            request.FinanceClearanceDone,
            request.LibraryClearanceDone,
            request.HrExitInterviewDone,
            request.FullAndFinalAmount,
            request.SettlementNotes,
            request.MarkCompleted);

        if (request.MarkCompleted)
        {
            var emp = await dbContext.HrEmployees.FirstOrDefaultAsync(e => e.TenantId == tenantId && e.Id == exit.EmployeeId, cancellationToken);
            var exitDate = exit.ApprovedLastWorkingDate ?? exit.RequestedLastWorkingDate;
            emp?.CompleteExit(exitDate, exit.ExitType);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("hr.exit_clearance_updated", nameof(HrExitRequest), exit.Id.ToString(), new { exit.Status, request.MarkCompleted }, tenantId, cancellationToken: cancellationToken);

        return (await MapExitsAsync(tenantId, [exit], cancellationToken))[0];
    }

    public async Task<HrReportDto> GetReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var employees = await GetEmployeesAsync(collegeId, null, cancellationToken);
        var byDept = await GetDepartmentsSummaryAsync(collegeId, cancellationToken);
        var pendingLeaves = await dbContext.HrLeaveRequests.AsNoTracking()
            .CountAsync(l => l.TenantId == tenantId && (l.Status == HrLeaveRequestStatus.Pending || l.Status == HrLeaveRequestStatus.ManagerApproved), cancellationToken);
        var openExits = await dbContext.HrExitRequests.AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.Status != HrExitStatus.Completed && x.Status != HrExitStatus.Withdrawn, cancellationToken);
        var pendingReimb = await dbContext.HrReimbursementClaims.AsNoTracking()
            .CountAsync(r => r.TenantId == tenantId && r.Status == ReimbursementStatus.Submitted, cancellationToken);

        var latestRun = await dbContext.HrPayrollRuns.AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month)
            .FirstOrDefaultAsync(cancellationToken);

        return new HrReportDto(
            college?.Name ?? "CollegeERP HR",
            employees.Count,
            employees.Count(e => e.Status == HrEmploymentStatus.Active || e.Status == HrEmploymentStatus.Probation),
            employees.Count(e => e.Status == HrEmploymentStatus.Onboarding),
            employees.Count(e => e.Status == HrEmploymentStatus.OnNotice || e.Status == HrEmploymentStatus.Exited || e.Status == HrEmploymentStatus.Terminated),
            pendingLeaves,
            openExits,
            pendingReimb,
            latestRun?.TotalNetPay ?? 0m,
            byDept,
            employees);
    }

    public async Task<ExcelExportFileDto> ExportReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var report = await GetReportAsync(collegeId, cancellationToken);
        var headers = new[] { "Emp Code", "Name", "Email", "Department", "Designation", "Type", "Status", "Base Monthly", "Annual CTC", "Currency" };
        var rows = report.Employees.Select(e => (IReadOnlyList<object?>)
        [
            e.EmployeeCode, e.FullName, e.Email, e.DepartmentName ?? "-", e.DesignationTitle ?? "-",
            e.EmploymentType.ToString(), e.Status.ToString(), e.BaseMonthlySalary, e.AnnualCtc, e.CurrencyCode
        ]).ToList();

        return XlsxWorkbookBuilder.Build("hr-workforce-report.xlsx", "Employees", headers, rows);
    }

    private async Task<HrEmployee> ResolveSelfEmployeeAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var hasUserId = Guid.TryParse(currentUserService.UserId, out var parsedUserId);
        var email = currentUserService.Email?.Trim().ToLowerInvariant();
        var emp = await dbContext.HrEmployees.AsNoTracking().FirstOrDefaultAsync(
            e => e.TenantId == tenantId && ((hasUserId && e.UserId == parsedUserId) || (email != null && e.Email == email)),
            cancellationToken);

        return emp ?? throw new ForbiddenAccessException("No HR employee profile is linked to your account.");
    }

    private async Task<IReadOnlyList<HrEmployeeDto>> MapEmployeesAsync(
        Guid tenantId,
        IReadOnlyList<HrEmployee> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var depts = await dbContext.Departments.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var desigs = await dbContext.HrDesignations.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Title, cancellationToken);
        var structs = await dbContext.HrSalaryStructures.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var mgrNames = await dbContext.HrEmployees.AsNoTracking().Where(e => e.TenantId == tenantId).ToDictionaryAsync(e => e.Id, e => e.FirstName + " " + e.LastName, cancellationToken);

        return rows.Select(e => new HrEmployeeDto(
            e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.FullName, e.Email, e.PhoneNumber, e.UserId,
            e.DepartmentId, e.DepartmentId.HasValue && depts.TryGetValue(e.DepartmentId.Value, out var dn) ? dn : null,
            e.DesignationId, e.DesignationId.HasValue && desigs.TryGetValue(e.DesignationId.Value, out var dg) ? dg : null,
            e.ReportingManagerId, e.ReportingManagerId.HasValue && mgrNames.TryGetValue(e.ReportingManagerId.Value, out var mn) ? mn : null,
            e.SalaryStructureId, e.SalaryStructureId.HasValue && structs.TryGetValue(e.SalaryStructureId.Value, out var sn) ? sn : null,
            e.DateOfJoining, e.EmploymentType, e.Status, e.BaseMonthlySalary, e.AnnualCtc, e.CurrencyCode,
            e.BankName, e.BankAccountMasked, e.TaxIdentifier, e.OnboardingChecklistCompleted, e.OnboardedAtUtc, e.ExitDate)).ToList();
    }

    private async Task<IReadOnlyList<HrLeaveRequestDto>> MapLeaveRequestsAsync(
        Guid tenantId,
        IReadOnlyList<HrLeaveRequest> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var emps = await dbContext.HrEmployees.AsNoTracking().Where(e => e.TenantId == tenantId).ToDictionaryAsync(e => e.Id, e => e, cancellationToken);
        var pols = await dbContext.HrLeavePolicies.AsNoTracking().Where(p => p.TenantId == tenantId).ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        return rows.Select(l =>
        {
            emps.TryGetValue(l.EmployeeId, out var emp);
            pols.TryGetValue(l.LeavePolicyId, out var pName);
            return new HrLeaveRequestDto(
                l.Id, l.RequestNumber, l.EmployeeId, emp?.EmployeeCode ?? "EMP", emp?.FullName ?? "Employee",
                l.LeavePolicyId, pName ?? "Leave Policy", l.FromDate, l.ToDate, l.TotalDays, l.Reason,
                l.CurrentApprovalStep, l.TotalApprovalSteps, l.Status, l.ApprovalNotes, l.ApprovedBy, l.ApprovedAtUtc);
        }).ToList();
    }

    private async Task<IReadOnlyList<HrExitRequestDto>> MapExitsAsync(
        Guid tenantId,
        IReadOnlyList<HrExitRequest> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var emps = await dbContext.HrEmployees.AsNoTracking().Where(e => e.TenantId == tenantId).ToDictionaryAsync(e => e.Id, e => e, cancellationToken);
        return rows.Select(x =>
        {
            emps.TryGetValue(x.EmployeeId, out var emp);
            return new HrExitRequestDto(
                x.Id, x.ExitNumber, x.EmployeeId, emp?.EmployeeCode ?? "EMP", emp?.FullName ?? "Employee",
                x.ResignationDate, x.RequestedLastWorkingDate, x.ApprovedLastWorkingDate, x.ExitType, x.Reason, x.Status,
                x.ItClearanceDone, x.FinanceClearanceDone, x.LibraryClearanceDone, x.HrExitInterviewDone,
                x.FullAndFinalAmount, x.SettlementNotes, x.ApprovedBy, x.ApprovedAtUtc);
        }).ToList();
    }
}
