param(
    [string]$Email,
    [string]$Password,
    [string]$FirstName = 'Awaneesh',
    [string]$LastName = 'Admin',
    [switch]$ResetDemoData,
    [string]$Server = 'APL-G7XWLM4',
    [string]$Database = 'CollegeErpDb'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $root 'src\CollegeERP.Api\CollegeERP.Api.csproj'

if ([string]::IsNullOrWhiteSpace($Email)) {
    $Email = Read-Host -Prompt 'Enter Platform Super Admin Email'
}

if ([string]::IsNullOrWhiteSpace($Password)) {
    $secure = Read-Host -Prompt 'Enter Platform Super Admin Password' -AsSecureString
    $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try {
        $Password = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
    }
    finally {
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
}

if ([string]::IsNullOrWhiteSpace($Email) -or [string]::IsNullOrWhiteSpace($Password)) {
    throw 'Both Email and Password are required to provision the Platform Super Admin.'
}

if ($ResetDemoData) {
    Write-Host "==> Clearing seeded demo/test records from SQL Server [$Server].[$Database] (preserving EF migrations)..." -ForegroundColor Yellow
    $connString = "Data Source=$Server;Initial Catalog=$Database;Integrated Security=True;Persist Security Info=False;Encrypt=True;TrustServerCertificate=True;Application Name=CollegeERP.InitProdAdmin;"
    $conn = New-Object System.Data.SqlClient.SqlConnection($connString)
    $conn.Open()
    try {
        $tx = $conn.BeginTransaction()
        try {
            $sql = @"
SET NOCOUNT ON;
DECLARE @disableSql nvarchar(max) = N'';
SELECT @disableSql += N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' NOCHECK CONSTRAINT ALL;' + CHAR(10)
FROM sys.tables t
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
  AND NOT (s.name = N'platform' AND t.name = N'__EFMigrationsHistory');
EXEC sp_executesql @disableSql;

DECLARE @deleteSql nvarchar(max) = N'';
SELECT @deleteSql += N'DELETE FROM ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N';' + CHAR(10)
FROM sys.tables t
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
  AND NOT (s.name = N'platform' AND t.name = N'__EFMigrationsHistory');
EXEC sp_executesql @deleteSql;

DECLARE @enableSql nvarchar(max) = N'';
SELECT @enableSql += N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' WITH CHECK CHECK CONSTRAINT ALL;' + CHAR(10)
FROM sys.tables t
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
  AND NOT (s.name = N'platform' AND t.name = N'__EFMigrationsHistory');
EXEC sp_executesql @enableSql;
"@
            $cmd = $conn.CreateCommand()
            $cmd.Transaction = $tx
            $cmd.CommandTimeout = 120
            $cmd.CommandText = $sql
            [void]$cmd.ExecuteNonQuery()
            $tx.Commit()
            Write-Host '    Database cleaned successfully. Roles, permissions, INR plans, and Super Admin will be seeded on next API startup.' -ForegroundColor Green
        }
        catch {
            $tx.Rollback()
            throw
        }
    }
    finally {
        $conn.Dispose()
    }
}

Write-Host '==> Saving BootstrapAdmin configuration securely in dotnet user-secrets (never committed to git)...' -ForegroundColor Cyan
& dotnet user-secrets set 'BootstrapAdmin:Email' $Email --project $apiProject | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Failed to set BootstrapAdmin:Email user-secret.' }

& dotnet user-secrets set 'BootstrapAdmin:Password' $Password --project $apiProject | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Failed to set BootstrapAdmin:Password user-secret.' }

& dotnet user-secrets set 'BootstrapAdmin:FirstName' $FirstName --project $apiProject | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Failed to set BootstrapAdmin:FirstName user-secret.' }

& dotnet user-secrets set 'BootstrapAdmin:LastName' $LastName --project $apiProject | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Failed to set BootstrapAdmin:LastName user-secret.' }

Write-Host ''
Write-Host "Production Super Admin configured cleanly for: $Email" -ForegroundColor Green
Write-Host 'Next step: start the full stack with:' -ForegroundColor White
Write-Host '  .\scripts\run-all.ps1 -UseAspire -SkipInstall' -ForegroundColor Cyan
