# Phase 1 smoke: create → start → wait → stop → validate via CLI
# Requires dotnet-coverage, .NET 10 SDK, and nopCommerce at http://localhost

param(
    [int]$DurationSeconds = 45,
    [int]$Runs = 1
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
$ToolsRoot = Join-Path $RepoRoot "tools\CoverageSessionManager"
$CliProject = Join-Path $ToolsRoot "src\CoverageSessionManager.Cli\CoverageSessionManager.Cli.csproj"

$dotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) {
    $dotnet = "dotnet"
}

& $dotnet build $CliProject -c Release | Out-Null
if ($LASTEXITCODE -ne 0) { throw "CLI build failed" }

$successCount = 0
for ($run = 1; $run -le $Runs; $run++) {
    Write-Host "Smoke run $run of $Runs ..."
    & $dotnet run --project $CliProject --no-build -c Release -- run --duration-seconds $DurationSeconds
    if ($LASTEXITCODE -eq 0) {
        $successCount++
    } else {
        Write-Warning "Smoke run $run failed with exit code $LASTEXITCODE"
    }
}

$successRate = [math]::Round(($successCount / $Runs) * 100, 1)
Write-Host "Smoke complete: $successCount/$Runs succeeded ($successRate%)"
if ($successRate -lt 90) {
    exit 2
}
