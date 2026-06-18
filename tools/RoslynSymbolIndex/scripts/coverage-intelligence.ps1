param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..")).Path,
    [string]$SessionId = "",
    [switch]$SkipIndex
)

$ErrorActionPreference = "Stop"
$ToolsRoot = Join-Path $RepoRoot "tools\RoslynSymbolIndex"
$CliProject = Join-Path $ToolsRoot "src\RoslynSymbolIndex.Cli\RoslynSymbolIndex.Cli.csproj"
$SymbolIndex = Join-Path $RepoRoot "Data\symbol-index\symbol-index.json"

$dotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

& $dotnet build $CliProject -c Release | Out-Null
$CliDll = Join-Path $ToolsRoot "src\RoslynSymbolIndex.Cli\bin\Release\net10.0\RoslynSymbolIndex.Cli.dll"

if (-not $SkipIndex) {
    Write-Host "Building symbol index..."
    & $dotnet $CliDll index `
        --repo-root $RepoRoot `
        --solution src/NopCommerce.sln `
        --out $SymbolIndex
}

if (-not $SessionId) {
    $sessionsDir = Join-Path $RepoRoot "coverage-sessions"
    if (Test-Path $sessionsDir) {
        $latest = Get-ChildItem $sessionsDir -Directory |
            Where-Object { $_.Name -notlike "spike-*" } |
            Sort-Object LastWriteTime -Descending |
            Select-Object -First 1
        if ($latest) { $SessionId = $latest.Name }
    }
}

if (-not $SessionId) {
    throw "No session id provided and no coverage-sessions folder found."
}

$SessionDir = Join-Path $RepoRoot "coverage-sessions\$SessionId"
if (-not (Test-Path $SessionDir)) {
    throw "Session directory not found: $SessionDir"
}

Write-Host "Mapping session $SessionId..."
& $dotnet $CliDll map `
    --repo-root $RepoRoot `
    --symbol-index $SymbolIndex `
    --session $SessionDir

Write-Host "Done:"
Write-Host "  $(Join-Path $SessionDir 'coverage_intelligence_map.json')"
Write-Host "  $(Join-Path $RepoRoot "Data\coverage-runs\$SessionId\method-coverage-matrix.json")"
