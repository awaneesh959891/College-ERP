using System.Text.RegularExpressions;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using Microsoft.Extensions.Hosting;

namespace CollegeERP.Infrastructure.Storage;

public sealed partial class LocalTenantFileStorageService(
    IHostEnvironment environment,
    ITenantAccessGuard tenantAccessGuard) : ITenantFileStorageService
{
    private readonly string _rootDirectory = Path.GetFullPath(
        Path.Combine(environment.ContentRootPath, "App_Data", "tenant-storage"));

    public async Task<StoredTenantFile> SaveAsync(
        Guid tenantId,
        string category,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);

        var safeCategory = SanitizeSegment(category);
        var safeFileName = SanitizeFileName(fileName);
        var key = $"tenants/{tenantId:N}/{safeCategory}/{Guid.NewGuid():N}-{safeFileName}";
        var physicalPath = ResolveAndValidatePhysicalPath(tenantId, key);

        var directory = Path.GetDirectoryName(physicalPath)!;
        Directory.CreateDirectory(directory);

        await using var fileStream = new FileStream(
            physicalPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, cancellationToken);
        await fileStream.FlushAsync(cancellationToken);

        return new StoredTenantFile(key, safeFileName, contentType, fileStream.Length);
    }

    public Task<TenantFileStreamResult> OpenReadAsync(
        Guid tenantId,
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);

        var physicalPath = ResolveAndValidatePhysicalPath(tenantId, storageKey);
        if (!File.Exists(physicalPath))
        {
            throw new NotFoundException("StoredFile", storageKey);
        }

        var info = new FileInfo(physicalPath);
        Stream stream = new FileStream(
            physicalPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            useAsync: true);

        return Task.FromResult(new TenantFileStreamResult(
            stream,
            info.Name,
            GuessContentType(info.Extension),
            info.Length));
    }

    public Task DeleteAsync(
        Guid tenantId,
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);

        var physicalPath = ResolveAndValidatePhysicalPath(tenantId, storageKey);
        if (File.Exists(physicalPath))
        {
            File.Delete(physicalPath);
        }

        return Task.CompletedTask;
    }

    public Task<long> GetTenantStorageUsageBytesAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);

        var tenantFolder = Path.GetFullPath(Path.Combine(_rootDirectory, "tenants", tenantId.ToString("N")));
        if (!Directory.Exists(tenantFolder))
        {
            return Task.FromResult(0L);
        }

        long total = 0;
        foreach (var file in Directory.EnumerateFiles(tenantFolder, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            total += new FileInfo(file).Length;
        }

        return Task.FromResult(total);
    }

    private string ResolveAndValidatePhysicalPath(Guid tenantId, string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            throw new TenantIsolationException("Storage key cannot be empty.");
        }

        var normalizedKey = storageKey.Replace('\\', '/').TrimStart('/');
        var requiredPrefix = $"tenants/{tenantId:N}/";
        if (!normalizedKey.StartsWith(requiredPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new TenantIsolationException(
                $"Storage key '{storageKey}' does not belong to tenant '{tenantId}'.");
        }

        if (normalizedKey.Contains("..", StringComparison.Ordinal))
        {
            throw new TenantIsolationException("Invalid storage key path traversal detected.");
        }

        var tenantRoot = Path.GetFullPath(Path.Combine(_rootDirectory, "tenants", tenantId.ToString("N")));
        var physicalPath = Path.GetFullPath(Path.Combine(_rootDirectory, normalizedKey.Replace('/', Path.DirectorySeparatorChar)));

        if (!physicalPath.StartsWith(tenantRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new TenantIsolationException("Resolved physical path escaped tenant storage root.");
        }

        return physicalPath;
    }

    private static string SanitizeSegment(string value)
    {
        var cleaned = InvalidSegmentRegex().Replace(value.Trim().ToLowerInvariant(), "-").Trim('-');
        return string.IsNullOrWhiteSpace(cleaned) ? "general" : cleaned;
    }

    private static string SanitizeFileName(string fileName)
    {
        var baseName = Path.GetFileName(fileName ?? "file.bin");
        var cleaned = InvalidFileRegex().Replace(baseName, "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "file.bin" : cleaned;
    }

    private static string GuessContentType(string ext) => ext.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        ".svg" => "image/svg+xml",
        ".zip" => "application/zip",
        ".json" => "application/json",
        ".csv" => "text/csv",
        ".txt" => "text/plain",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => "application/octet-stream"
    };

    [GeneratedRegex("[^a-z0-9_-]+")]
    private static partial Regex InvalidSegmentRegex();

    [GeneratedRegex("[^A-Za-z0-9._-]+")]
    private static partial Regex InvalidFileRegex();
}
