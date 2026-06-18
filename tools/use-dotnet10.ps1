# Prepend user-local .NET 10 SDK to PATH for this PowerShell session.
# Usage: . .\tools\use-dotnet10.ps1
$dotnetDir = Join-Path $env:USERPROFILE ".dotnet"
if (-not (Test-Path (Join-Path $dotnetDir "dotnet.exe"))) {
    $dotnetDir = Join-Path $env:LOCALAPPDATA "Microsoft\dotnet"
}
if (-not (Test-Path (Join-Path $dotnetDir "dotnet.exe"))) {
    throw ".NET 10 not found in user profile. Run: .\tools\ensure-user-dotnet.ps1"
}
$env:Path = ($env:Path -split ';' | Where-Object { $_ -and $_ -ne $dotnetDir }) -join ';'
$env:Path = "$dotnetDir;$env:Path"
Write-Host "Using dotnet: $(Join-Path $dotnetDir 'dotnet.exe')"
& (Join-Path $dotnetDir "dotnet.exe") --version
