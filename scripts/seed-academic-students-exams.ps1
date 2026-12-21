param(
    [string]$Server = 'APL-G7XWLM4',
    [string]$Database = 'CollegeErpDb',
    [string]$CollegeSlug = 'gitm'
)

$ErrorActionPreference = 'Stop'

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$sqlFile = Join-Path $scriptDir 'seed-academic-students-exams.sql'

if (-not (Test-Path $sqlFile)) {
    throw "SQL seed file not found: $sqlFile"
}

Write-Host "==> Reading seed script: $sqlFile" -ForegroundColor Cyan
$sql = Get-Content -Path $sqlFile -Raw -Encoding UTF8

$escapedSlug = $CollegeSlug.Replace("'", "''")
$sql = $sql.Replace("DECLARE @TargetCollegeSlug nvarchar(64) = N'gitm';", "DECLARE @TargetCollegeSlug nvarchar(64) = N'$escapedSlug';")

$connString = "Data Source=$Server;Initial Catalog=$Database;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;Application Name=""CollegeERP Seed Script"";"

Write-Host "==> Connecting to SQL Server '$Server' (database '$Database')..." -ForegroundColor Cyan

$connection = New-Object System.Data.SqlClient.SqlConnection($connString)
try {
    $connection.Open()

    $command = $connection.CreateCommand()
    $command.CommandText = $sql
    $command.CommandTimeout = 120

    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter($command)
    $dataSet = New-Object System.Data.DataSet
    [void]$adapter.Fill($dataSet)

    Write-Host "==> Academic, 4 Students, and Examination data seeded successfully!" -ForegroundColor Green

    if ($dataSet.Tables.Count -gt 0 -and $dataSet.Tables[0].Rows.Count -gt 0) {
        Write-Host "`n==> Current Tenant Seed Summary:" -ForegroundColor Cyan
        $row = $dataSet.Tables[0].Rows[0]
        $summary = [pscustomobject]@{
            CollegeName         = $row['CollegeName']
            CollegeSlug         = $row['CollegeSlug']
            Departments         = $row['Departments']
            Programs            = $row['Programs']
            Courses             = $row['Courses']
            Branches            = $row['Branches']
            AcademicYears       = $row['AcademicYears']
            Semesters           = $row['Semesters']
            Sections            = $row['Sections']
            Subjects            = $row['Subjects']
            Classrooms          = $row['Classrooms']
            Students            = $row['Students']
            CourseRegistrations = $row['CourseRegistrations']
            IdCards             = $row['IdCards']
            ExamCycles          = $row['ExamCycles']
            ExamSlots           = $row['ExamSlots']
            HallTickets         = $row['HallTickets']
            PublishedMarks      = $row['PublishedMarks']
            SemesterResults     = $row['SemesterResults']
        }
        $summary | Format-List
    }
}
catch {
    Write-Host "==> Seed failed: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.Exception.InnerException) {
        Write-Host "    Inner: $($_.Exception.InnerException.Message)" -ForegroundColor Red
    }
    exit 1
}
finally {
    if ($connection.State -ne [System.Data.ConnectionState]::Closed) {
        $connection.Close()
    }
    $connection.Dispose()
}
