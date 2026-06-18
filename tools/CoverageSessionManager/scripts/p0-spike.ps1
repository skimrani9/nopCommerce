# Spike: validate dotnet-coverage collect + snapshot on Nop.Web
# Requires .NET 10 SDK for Nop.Web and an installed nopCommerce instance at http://localhost

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
$ToolsRoot = Join-Path $RepoRoot "tools\CoverageSessionManager"
$SessionId = "spike-" + (Get-Date -Format "yyyyMMdd-HHmmss")
$SpikeDir = Join-Path $RepoRoot "coverage-sessions\spike-$SessionId"
New-Item -ItemType Directory -Force -Path $SpikeDir | Out-Null

$DotNetCoverage = Join-Path $env:USERPROFILE ".dotnet\tools\dotnet-coverage.exe"
if (-not (Test-Path $DotNetCoverage)) {
    throw "dotnet-coverage not found. Run: dotnet tool install dotnet-coverage --global"
}

Write-Host "Building Nop.Web..."
Push-Location $RepoRoot
dotnet build src\NopCommerce.sln -c Debug
Pop-Location

$Output = Join-Path $SpikeDir "full-stack.cobertura.xml"
$WebProject = Join-Path $RepoRoot "src\Presentation\Nop.Web\Nop.Web.csproj"

Write-Host "Starting collect session $SessionId (manual: browse /admin, then press Enter)..."
$collect = Start-Process -FilePath $DotNetCoverage -ArgumentList @(
    "collect", "-id", $SessionId, "-o", $Output, "-f", "cobertura", "--",
    "dotnet", "run", "--project", $WebProject, "-c", "Debug", "--no-launch-profile"
) -WorkingDirectory $RepoRoot -PassThru -NoNewWindow

Start-Sleep -Seconds 15
Read-Host "Press Enter after exercising /admin to take START snapshot"

function Measure-SnapshotLatency {
    param([string]$Label, [string]$OutputPath)
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    & $DotNetCoverage snapshot $SessionId -o $OutputPath
    $sw.Stop()
    return $sw.ElapsedMilliseconds
}

$latencies = @()
$StartSnap = Join-Path $SpikeDir "start.cobertura.xml"
$latencies += Measure-SnapshotLatency -Label "start" -OutputPath $StartSnap

Read-Host "Press Enter after more activity to take END snapshot"

$EndSnap = Join-Path $SpikeDir "end.cobertura.xml"
$latencies += Measure-SnapshotLatency -Label "end" -OutputPath $EndSnap

# Take three extra samples for P50/P95 budgeting
for ($i = 1; $i -le 3; $i++) {
    $samplePath = Join-Path $SpikeDir "sample-$i.cobertura.xml"
    $latencies += Measure-SnapshotLatency -Label "sample-$i" -OutputPath $samplePath
}

$sorted = $latencies | Sort-Object
$p50 = $sorted[[int]([math]::Floor(($sorted.Count - 1) * 0.5))]
$p95 = $sorted[[int]([math]::Floor(($sorted.Count - 1) * 0.95))]
$latencyReport = @{
    sessionId = $SessionId
    samplesMs = $latencies
    p50Ms = $p50
    p95Ms = $p95
    recordedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
}
$latencyPath = Join-Path $SpikeDir "snapshot-latency.json"
$latencyReport | ConvertTo-Json -Depth 4 | Set-Content -Path $latencyPath
Write-Host "Snapshot latency P50=${p50}ms P95=${p95}ms (see $latencyPath)"

& $DotNetCoverage shutdown $SessionId
Stop-Process -Id $collect.Id -Force -ErrorAction SilentlyContinue

Write-Host "Spike artifacts:"
Write-Host "  $StartSnap"
Write-Host "  $EndSnap"
