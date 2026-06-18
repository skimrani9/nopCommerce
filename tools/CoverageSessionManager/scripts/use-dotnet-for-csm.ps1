# Dot-source from CoverageSessionManager scripts to put .NET 10 SDK first on PATH.
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
$useDotnet10 = Join-Path $repoRoot "tools\use-dotnet10.ps1"
if (-not (Test-Path $useDotnet10)) {
    throw "Missing $useDotnet10 - install .NET 10 SDK to %USERPROFILE%\.dotnet"
}
. $useDotnet10
