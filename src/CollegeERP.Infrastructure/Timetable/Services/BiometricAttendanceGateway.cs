using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Timetable.Abstractions;
using CollegeERP.Application.Timetable.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Timetable;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Timetable.Services;

internal sealed class BiometricAttendanceGateway(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IBiometricAttendanceGateway
{
    public async Task<IReadOnlyList<BiometricDeviceDto>> GetDevicesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var devices = await dbContext.BiometricDeviceIntegrations.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderBy(d => d.DeviceCode)
            .ToListAsync(cancellationToken);

        var rooms = await dbContext.Classrooms.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => $"{c.RoomNumber} · {c.Name}", cancellationToken);

        return devices.Select(d => new BiometricDeviceDto(
            d.Id,
            d.DeviceCode,
            d.DeviceName,
            d.ProviderType,
            d.LocationLabel,
            d.ClassroomId,
            d.ClassroomId.HasValue ? rooms.GetValueOrDefault(d.ClassroomId.Value) : null,
            d.EndpointUrl,
            d.Status,
            d.LastSyncAtUtc,
            d.LastSyncMessage,
            d.TotalPunchesProcessed)).ToList();
    }

    public async Task<BiometricDeviceDto> RegisterDeviceAsync(
        CreateBiometricDeviceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.DeviceCode.Trim().ToUpperInvariant();
        if (await dbContext.BiometricDeviceIntegrations.AnyAsync(d => d.TenantId == tenantId && d.DeviceCode == code, cancellationToken))
        {
            throw new ConflictException($"Biometric device code '{code}' already exists in this college.");
        }

        if (request.ClassroomId.HasValue && !await dbContext.Classrooms.AnyAsync(c => c.Id == request.ClassroomId.Value && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Classroom), request.ClassroomId.Value);
        }

        var apiKeyHash = string.IsNullOrWhiteSpace(request.ApiKey)
            ? null
            : AttendanceHelper.ComputeSha256(request.ApiKey.Trim());

        var device = BiometricDeviceIntegration.Create(
            tenantId,
            code,
            request.DeviceName,
            request.ProviderType,
            request.LocationLabel,
            request.ClassroomId,
            request.EndpointUrl,
            apiKeyHash);

        dbContext.BiometricDeviceIntegrations.Add(device);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("BIOMETRIC_DEVICE_REGISTERED", nameof(BiometricDeviceIntegration), device.Id.ToString(), new { device.DeviceCode, device.ProviderType }, tenantId, cancellationToken: cancellationToken);

        var roomName = device.ClassroomId.HasValue
            ? await dbContext.Classrooms.AsNoTracking().Where(c => c.Id == device.ClassroomId.Value && c.TenantId == tenantId).Select(c => $"{c.RoomNumber} · {c.Name}").FirstOrDefaultAsync(cancellationToken)
            : null;

        return new BiometricDeviceDto(
            device.Id, device.DeviceCode, device.DeviceName, device.ProviderType,
            device.LocationLabel, device.ClassroomId, roomName, device.EndpointUrl,
            device.Status, device.LastSyncAtUtc, device.LastSyncMessage, device.TotalPunchesProcessed);
    }

    public async Task<BiometricDeviceDto> UpdateDeviceStatusAsync(
        Guid deviceId,
        UpdateBiometricDeviceStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var device = await dbContext.BiometricDeviceIntegrations
            .FirstOrDefaultAsync(d => d.Id == deviceId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(BiometricDeviceIntegration), deviceId);

        device.UpdateStatus(request.Status, request.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);

        var roomName = device.ClassroomId.HasValue
            ? await dbContext.Classrooms.AsNoTracking().Where(c => c.Id == device.ClassroomId.Value && c.TenantId == tenantId).Select(c => $"{c.RoomNumber} · {c.Name}").FirstOrDefaultAsync(cancellationToken)
            : null;

        return new BiometricDeviceDto(
            device.Id, device.DeviceCode, device.DeviceName, device.ProviderType,
            device.LocationLabel, device.ClassroomId, roomName, device.EndpointUrl,
            device.Status, device.LastSyncAtUtc, device.LastSyncMessage, device.TotalPunchesProcessed);
    }

    public async Task<BiometricIngestionResultDto> IngestPunchesAsync(
        IngestBiometricPunchesRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var device = await dbContext.BiometricDeviceIntegrations
            .FirstOrDefaultAsync(d => d.Id == request.DeviceId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(BiometricDeviceIntegration), request.DeviceId);

        if (device.Status != BiometricSyncStatus.Active)
        {
            throw AttendanceHelper.RuleViolation($"Biometric device '{device.DeviceCode}' is currently '{device.Status}'.");
        }

        var now = dateTimeProvider.UtcNow;
        var actor = $"Biometric:{device.DeviceCode}";
        var existingPunchIds = (await dbContext.BiometricPunchLogs.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.DeviceId == device.Id)
            .Select(l => l.ExternalPunchId)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var newlyProcessed = 0;
        var duplicateSkipped = 0;
        var unmatched = 0;
        var createdLogs = new List<BiometricPunchLog>();
        var affectedSessions = new List<(AttendanceRegisterSession Session, List<Guid> StudentIds)>();

        foreach (var punch in request.Punches)
        {
            var extId = punch.ExternalPunchId.Trim();
            if (!existingPunchIds.Add(extId))
            {
                duplicateSkipped++;
                continue;
            }

            var pid = punch.PersonIdentifier.Trim();
            var student = students.FirstOrDefault(s =>
                string.Equals(s.StudentIdNumber, pid, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.RollNumber, pid, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Email, pid, StringComparison.OrdinalIgnoreCase));

            if (student is null)
            {
                unmatched++;
                var failLog = BiometricPunchLog.Create(tenantId, device.Id, extId, pid, null, null, punch.PunchedAtUtc, punch.Direction, false, "Unmatched student identifier");
                dbContext.BiometricPunchLogs.Add(failLog);
                createdLogs.Add(failLog);
                continue;
            }

            var punchDate = DateOnly.FromDateTime(punch.PunchedAtUtc.UtcDateTime);
            var punchTime = TimeOnly.FromDateTime(punch.PunchedAtUtc.UtcDateTime);

            var daySessions = await dbContext.AttendanceRegisterSessions
                .Where(s => s.TenantId == tenantId && s.SessionDate == punchDate && s.ApprovalStatus != AttendanceSessionApprovalStatus.Rejected)
                .OrderBy(s => s.StartTime)
                .ToListAsync(cancellationToken);

            var candidate = daySessions.FirstOrDefault(s =>
                (!device.ClassroomId.HasValue || s.ClassroomId == device.ClassroomId.Value) &&
                punchTime >= s.StartTime.AddMinutes(-30) && punchTime <= s.EndTime)
                ?? daySessions.FirstOrDefault(s => s.CourseId == student.CourseId && (!s.SectionId.HasValue || s.SectionId == student.SectionId));

            if (candidate is null)
            {
                unmatched++;
                var noSessLog = BiometricPunchLog.Create(tenantId, device.Id, extId, pid, student.Id, null, punch.PunchedAtUtc, punch.Direction, false, "No matching active session found for punch date/time");
                dbContext.BiometricPunchLogs.Add(noSessLog);
                createdLogs.Add(noSessLog);
                continue;
            }

            var alreadyMarked = await dbContext.AttendanceRegisterRecords.AnyAsync(r =>
                r.TenantId == tenantId && r.SessionId == candidate.Id && r.StudentId == student.Id, cancellationToken);

            if (alreadyMarked)
            {
                duplicateSkipped++;
                var dupLog = BiometricPunchLog.Create(tenantId, device.Id, extId, pid, student.Id, candidate.Id, punch.PunchedAtUtc, punch.Direction, false, "Duplicate attendance record skipped");
                dbContext.BiometricPunchLogs.Add(dupLog);
                createdLogs.Add(dupLog);
                continue;
            }

            var rule = await AttendanceHelper.ResolveRuleForCourseAsync(dbContext, tenantId, candidate.CourseId, cancellationToken);
            var lateMinutes = (int)Math.Floor((punchTime - candidate.StartTime).TotalMinutes);
            var status = lateMinutes > rule.LateGraceMinutes ? StudentSessionAttendanceStatus.Late : StudentSessionAttendanceStatus.Present;

            var regId = await dbContext.StudentCourseRegistrations.AsNoTracking()
                .Where(r => r.TenantId == tenantId && r.StudentId == student.Id && r.SubjectId == candidate.SubjectId && r.SemesterId == candidate.SemesterId)
                .Select(r => (Guid?)r.Id)
                .FirstOrDefaultAsync(cancellationToken);

            dbContext.AttendanceRegisterRecords.Add(AttendanceRegisterRecord.Create(
                tenantId, candidate.Id, student.Id, regId, status, AttendanceCaptureMethod.Biometric,
                punch.PunchedAtUtc, actor, lateMinutes > rule.LateGraceMinutes ? lateMinutes : null,
                device.Id, extId, $"Biometric punch via {device.DeviceCode}"));

            var log = BiometricPunchLog.Create(tenantId, device.Id, extId, pid, student.Id, candidate.Id, punch.PunchedAtUtc, punch.Direction, true, $"Marked {status}");
            dbContext.BiometricPunchLogs.Add(log);
            createdLogs.Add(log);
            newlyProcessed++;

            var tracked = affectedSessions.FirstOrDefault(x => x.Session.Id == candidate.Id);
            if (tracked.Session is null)
                affectedSessions.Add((candidate, [student.Id]));
            else
                tracked.StudentIds.Add(student.Id);
        }

        device.RecordSync(newlyProcessed, $"Synced batch: {newlyProcessed} marked, {duplicateSkipped} skipped, {unmatched} unmatched.", now);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var (session, stIds) in affectedSessions)
        {
            await AttendanceHelper.RecalculateSessionCountsAsync(dbContext, tenantId, session, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await AttendanceHelper.RecalculateStudentsAttendanceAsync(
                dbContext, tenantId, session.CourseId, session.SemesterId, session.SubjectId, stIds.Distinct().ToArray(), cancellationToken);
        }

        await auditLogger.LogAsync("BIOMETRIC_PUNCHES_INGESTED", nameof(BiometricDeviceIntegration), device.Id.ToString(), new { device.DeviceCode, newlyProcessed, duplicateSkipped, unmatched }, tenantId, cancellationToken: cancellationToken);

        var studentNames = students.ToDictionary(s => s.Id, s => s.FullName);
        var dtos = createdLogs.Select(l => new BiometricPunchLogDto(
            l.Id, l.DeviceId, device.DeviceCode, l.ExternalPunchId, l.PersonIdentifier,
            l.MatchedStudentId, l.MatchedStudentId.HasValue ? studentNames.GetValueOrDefault(l.MatchedStudentId.Value) : null,
            l.MatchedSessionId, l.PunchedAtUtc, l.Direction, l.Processed, l.ProcessingOutcome)).ToList();

        return new BiometricIngestionResultDto(device.Id, request.Punches.Count, newlyProcessed, duplicateSkipped, unmatched, dtos);
    }

    public async Task<IReadOnlyList<BiometricPunchLogDto>> GetPunchLogsAsync(
        Guid? collegeId,
        Guid? deviceId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.BiometricPunchLogs.AsNoTracking().Where(l => l.TenantId == tenantId);
        if (deviceId.HasValue) query = query.Where(l => l.DeviceId == deviceId.Value);

        var logs = await query.OrderByDescending(l => l.PunchedAtUtc).Take(100).ToListAsync(cancellationToken);
        var devices = await dbContext.BiometricDeviceIntegrations.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.DeviceCode, cancellationToken);
        var studentIds = logs.Where(l => l.MatchedStudentId.HasValue).Select(l => l.MatchedStudentId!.Value).Distinct().ToArray();
        var students = studentIds.Length == 0 ? [] : await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.FullName, cancellationToken);

        return logs.Select(l => new BiometricPunchLogDto(
            l.Id,
            l.DeviceId,
            devices.GetValueOrDefault(l.DeviceId, "DEV"),
            l.ExternalPunchId,
            l.PersonIdentifier,
            l.MatchedStudentId,
            l.MatchedStudentId.HasValue ? students.GetValueOrDefault(l.MatchedStudentId.Value) : null,
            l.MatchedSessionId,
            l.PunchedAtUtc,
            l.Direction,
            l.Processed,
            l.ProcessingOutcome)).ToList();
    }
}
