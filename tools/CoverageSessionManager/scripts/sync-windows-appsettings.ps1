<#
.SYNOPSIS
  Ensures Windows Nop.Web can use the same PostgreSQL DB as Docker nopcommerce (avoids /install page).
#>
param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..")).Path,
    [int]$PostgresPort = 5433
)

$ErrorActionPreference = "Stop"
$appData = Join-Path $RepoRoot "src\Presentation\Nop.Web\App_Data"
$target = Join-Path $appData "appsettings.json"
$example = Join-Path $appData "appsettings.json.example"

if (-not (Test-Path $appData)) {
    throw "App_Data not found: $appData"
}

$sourceJson = $null
try {
    $dockerOut = wsl bash -c "docker exec nopcommerce cat /app/App_Data/appsettings.json 2>/dev/null" 2>$null
    if ($dockerOut -and $dockerOut.Trim().Length -gt 0) {
        $sourceJson = $dockerOut | ConvertFrom-Json
        $conn = $sourceJson.ConnectionStrings.ConnectionString
        $conn = $conn -replace "Host=nopcommerce_database", "Host=localhost"
        $conn = $conn -replace "Host=nopcommerce_postgres_server", "Host=localhost"
        if ($conn -notmatch 'Port=') {
            $conn = $conn -replace 'Host=localhost;', "Host=localhost;Port=$PostgresPort;"
        }
        $sourceJson.ConnectionStrings.ConnectionString = $conn
        Write-Host "Synced appsettings from Docker nopcommerce (Host=localhost;Port=$PostgresPort)"
    }
} catch {
    Write-Host "Docker nopcommerce not available; using example template"
}

if (-not $sourceJson) {
    if (-not (Test-Path $example)) {
        throw "Missing $example - cannot configure database for Windows Nop.Web"
    }
    Copy-Item $example $target -Force
    Write-Host "Created $target from appsettings.json.example"
} else {
    $json = $sourceJson | ConvertTo-Json -Depth 20
    [System.IO.File]::WriteAllText($target, $json, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Wrote $target"
}

# Quick DB reachability check
$conn = if ($sourceJson) { $sourceJson.ConnectionStrings.ConnectionString } else { "" }
$db = "nopcommerce"
if ($conn -match 'Database=([^;]+)') { $db = $Matches[1] }
$tcp = New-Object System.Net.Sockets.TcpClient
try {
    $tcp.Connect("127.0.0.1", $PostgresPort)
    Write-Host "PostgreSQL reachable on localhost:$PostgresPort (database: $db)"
} catch {
    Write-Warning "Cannot reach PostgreSQL on localhost:$PostgresPort. Run ensure-postgres-for-coverage.ps1 first."
} finally {
    $tcp.Close()
}
