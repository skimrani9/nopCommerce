<#
.SYNOPSIS
  Run CSM CLI or Host with the correct .NET 10 SDK (avoids system dotnet 9).

.EXAMPLE
  .\run-csm.ps1 host
  .\run-csm.ps1 cleanup --force
  .\run-csm.ps1 cli status --session-id 20260612-081856-1207fcf0
#>
param(
    [Parameter(Position = 0)]
    [ValidateSet("host", "cli")]
    [string]$Command = "host",
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Args
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "scripts\use-dotnet-for-csm.ps1")

$cli = Join-Path $PSScriptRoot "src\CoverageSessionManager.Cli\CoverageSessionManager.Cli.csproj"
$hostProj = Join-Path $PSScriptRoot "src\CoverageSessionManager.Host\CoverageSessionManager.Host.csproj"

switch ($Command) {
    "host" {
        dotnet run --project $hostProj -c Release @Args
    }
    "cli" {
        dotnet run --project $cli -c Release -- @Args
    }
}
