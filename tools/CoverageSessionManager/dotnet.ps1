# Run dotnet with the user-local .NET 10 SDK (not system dotnet 9).
# Usage: .\dotnet.ps1 run --project src\CoverageSessionManager.Cli -- create
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "scripts\use-dotnet-for-csm.ps1")
& dotnet @args
exit $LASTEXITCODE
