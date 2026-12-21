[CmdletBinding()]
param(
    [switch]$UseAspire,
    [switch]$SkipInstall,
    [switch]$SkipMigrate
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$webRoot = Join-Path $repoRoot 'web\college-erp-web'
$apiProject = Join-Path $repoRoot 'src\CollegeERP.Api\CollegeERP.Api.csproj'
$workerProject = Join-Path $repoRoot 'src\CollegeERP.Worker\CollegeERP.Worker.csproj'
$infraProject = Join-Path $repoRoot 'src\CollegeERP.Infrastructure\CollegeERP.Infrastructure.csproj'
$appHostProject = Join-Path $repoRoot 'src\CollegeERP.AppHost\CollegeERP.AppHost.csproj'

function Write-Step([string]$message) {
    Write-Host "`n==> $message" -ForegroundColor Cyan
}

function Stop-ProcessTree([System.Diagnostics.Process]$process) {
    if ($null -eq $process) { return }
    try {
        if (-not $process.HasExited) {
            & taskkill /PID $process.Id /T /F 2>$null | Out-Null
        }
    } catch {
        # Best effort cleanup
    }
}

Push-Location $repoRoot
try {
    if (-not $SkipInstall) {
        Write-Step 'Restoring .NET solution packages...'
        & dotnet restore (Join-Path $repoRoot 'CollegeERP.sln')
        if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed.' }

        if (-not (Test-Path (Join-Path $webRoot 'node_modules'))) {
            Write-Step 'Installing Angular dependencies (npm install)...'
            Push-Location $webRoot
            try {
                & npm install
                if ($LASTEXITCODE -ne 0) { throw 'npm install failed.' }
            } finally {
                Pop-Location
            }
        }
    }

    if ($UseAspire) {
        $cDrive = Get-PSDrive -Name C -ErrorAction SilentlyContinue
        if ($cDrive -and $cDrive.Free -lt 1GB) {
            $freeMb = [math]::Round($cDrive.Free / 1MB, 0)
            Write-Warning "Drive C: only has $freeMb MB free. Low space on C: can cause NuGet restores (such as KubernetesClient.dll) or MSBuild temp files to fail. Consider freeing at least 1-2 GB."
        }

        $appHostAssets = Join-Path $repoRoot 'src\CollegeERP.AppHost\obj\project.assets.json'
        $nugetPkgRoot = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
        $kubeDll = Join-Path $nugetPkgRoot 'kubernetesclient\19.0.2\lib\net10.0\KubernetesClient.dll'
        $needsAppHostRestore = (-not $SkipInstall) -or (-not (Test-Path $appHostAssets)) -or (-not (Test-Path $kubeDll))

        if ($SkipInstall -and $needsAppHostRestore) {
            Write-Step 'Detected missing NuGet package or assets for CollegeERP.AppHost; restoring...'
            & dotnet restore $appHostProject
            if ($LASTEXITCODE -ne 0) { throw 'CollegeERP.AppHost restore failed.' }
        }

        Write-Step 'Launching full stack via .NET Aspire AppHost (local SQL Server APL-G7XWLM4)...'
        Write-Host 'Aspire Dashboard:  http://localhost:15080' -ForegroundColor Green
        Write-Host 'ERP Web App:       http://localhost:4200' -ForegroundColor Green
        Write-Host 'Public College Sites: http://localhost:4200/site' -ForegroundColor Green
        Write-Host 'API OpenAPI Docs:  http://localhost:5080/scalar/v1' -ForegroundColor Green
        if (-not $needsAppHostRestore) {
            & dotnet run --project $appHostProject --no-restore
        } else {
            & dotnet run --project $appHostProject
        }
        exit $LASTEXITCODE
    }

    Write-Step 'Building API and Worker...'
    & dotnet build $apiProject --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'API build failed.' }
    & dotnet build $workerProject --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Worker build failed.' }

    if (-not $SkipMigrate) {
        Write-Step 'Applying EF Core migrations to local SQL Server (APL-G7XWLM4)...'
        & dotnet tool restore
        if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

        & dotnet ef database update --project $infraProject --startup-project $apiProject --no-build
        if ($LASTEXITCODE -ne 0) {
            Write-Warning 'dotnet ef database update exited non-zero; API will also attempt AutoMigrateOnStartup.'
        }
    }

    $processes = @()
    try {
        Write-Step 'Starting CollegeERP.Api on http://localhost:5080 ...'
        $apiPsi = [System.Diagnostics.ProcessStartInfo]::new('dotnet', "run --project `"$apiProject`" --no-build --urls http://127.0.0.1:5080")
        $apiPsi.WorkingDirectory = $repoRoot
        $apiPsi.Environment['ASPNETCORE_ENVIRONMENT'] = 'Development'
        $apiPsi.Environment['Database__AutoMigrateOnStartup'] = 'true'
        $apiPsi.UseShellExecute = $false
        $apiProc = [System.Diagnostics.Process]::Start($apiPsi)
        $processes += $apiProc

        Write-Step 'Starting CollegeERP.Worker ...'
        $workerPsi = [System.Diagnostics.ProcessStartInfo]::new('dotnet', "run --project `"$workerProject`" --no-build")
        $workerPsi.WorkingDirectory = $repoRoot
        $workerPsi.Environment['DOTNET_ENVIRONMENT'] = 'Development'
        $workerPsi.UseShellExecute = $false
        $workerProc = [System.Diagnostics.Process]::Start($workerPsi)
        $processes += $workerProc

        Write-Step 'Starting Angular frontend on http://localhost:4200 ...'
        $npmCmd = if ($IsWindows -or $env:OS -eq 'Windows_NT') { 'cmd.exe' } else { 'npx' }
        $npmArgs = if ($npmCmd -eq 'cmd.exe') {
            '/c npx ng serve --host 127.0.0.1 --port 4200 --proxy-config proxy.conf.js'
        } else {
            'ng serve --host 127.0.0.1 --port 4200 --proxy-config proxy.conf.js'
        }
        $webPsi = [System.Diagnostics.ProcessStartInfo]::new($npmCmd, $npmArgs)
        $webPsi.WorkingDirectory = $webRoot
        $webPsi.Environment['NG_CLI_ANALYTICS'] = 'false'
        $webPsi.UseShellExecute = $false
        $webProc = [System.Diagnostics.Process]::Start($webPsi)
        $processes += $webProc

        Write-Step 'Waiting for API and Angular endpoints to become ready...'
        $apiReady = $false
        for ($i = 0; $i -lt 60; $i++) {
            if ($apiProc.HasExited) { throw "CollegeERP.Api exited unexpectedly with code $($apiProc.ExitCode)." }
            if ($workerProc.HasExited) { throw "CollegeERP.Worker exited unexpectedly with code $($workerProc.ExitCode)." }
            try {
                $resp = Invoke-WebRequest -Uri 'http://127.0.0.1:5080/api/v1/system/status' -UseBasicParsing -TimeoutSec 2
                if ($resp.StatusCode -eq 200) {
                    $apiReady = $true
                    break
                }
            } catch {
                Start-Sleep -Milliseconds 500
            }
        }
        if (-not $apiReady) { throw 'Timed out waiting for CollegeERP.Api on http://127.0.0.1:5080.' }

        $webReady = $false
        for ($i = 0; $i -lt 90; $i++) {
            if ($workerProc.HasExited) { throw "CollegeERP.Worker exited unexpectedly with code $($workerProc.ExitCode)." }
            if ($webProc.HasExited) { throw "Angular dev server exited unexpectedly with code $($webProc.ExitCode)." }
            try {
                $resp = Invoke-WebRequest -Uri 'http://127.0.0.1:4200/' -UseBasicParsing -TimeoutSec 2
                if ($resp.StatusCode -eq 200) {
                    $webReady = $true
                    break
                }
            } catch {
                Start-Sleep -Milliseconds 1000
            }
        }
        if (-not $webReady) { throw 'Timed out waiting for Angular frontend on http://127.0.0.1:4200.' }

        Write-Host "`n============================================================" -ForegroundColor Green
        Write-Host ' CollegeERP Stack is RUNNING' -ForegroundColor Green
        Write-Host '   Angular UI        : http://localhost:4200' -ForegroundColor White
        Write-Host '   Admission Portal  : http://localhost:4200/admissions/portal' -ForegroundColor White
        Write-Host '   API Status        : http://localhost:5080/api/v1/system/status' -ForegroundColor White
        Write-Host '   Scalar OpenAPI    : http://localhost:5080/scalar/v1' -ForegroundColor White
        Write-Host '   SQL Server        : APL-G7XWLM4 (CollegeErpDb, Windows Auth)' -ForegroundColor White
        Write-Host ' Press Ctrl+C to stop all services.' -ForegroundColor Yellow
        Write-Host '============================================================' -ForegroundColor Green

        while (-not $apiProc.HasExited -and -not $workerProc.HasExited -and -not $webProc.HasExited) {
            Start-Sleep -Seconds 1
        }
    } finally {
        Write-Step 'Stopping all running CollegeERP processes...'
        foreach ($p in $processes) {
            Stop-ProcessTree $p
        }
    }
} finally {
    Pop-Location
}
