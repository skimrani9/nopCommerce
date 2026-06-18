# Install .NET 10 SDK to the user profile and prefer it over system dotnet in PowerShell.
# Usage: .\tools\ensure-user-dotnet.ps1
$ErrorActionPreference = "Stop"

function Get-UserDotnetDir {
    $candidates = @(
        (Join-Path $env:USERPROFILE ".dotnet"),
        (Join-Path $env:LOCALAPPDATA "Microsoft\dotnet")
    )
    foreach ($dir in $candidates) {
        if (Test-Path (Join-Path $dir "dotnet.exe")) {
            return $dir
        }
    }
    return $null
}

function Install-UserDotnet10 {
    Write-Host "Installing .NET 10 SDK to user profile..."
    $installScript = Join-Path $env:TEMP "dotnet-install.ps1"
    Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile $installScript -UseBasicParsing
    & $installScript -Channel 10.0 -Quality ga
}

function Set-UserDotnetPathPreference {
    param([string]$DotnetDir)

    $dotnetTools = Join-Path $env:USERPROFILE ".dotnet\tools"
    $systemDotnet = "C:\Program Files\dotnet"

    $userPathSegments = [Environment]::GetEnvironmentVariable("Path", "User") -split ';' |
        Where-Object {
            $_ -and
            $_ -ne $DotnetDir -and
            $_ -ne $dotnetTools -and
            $_ -notlike "*\Microsoft\dotnet" -and
            $_ -notlike "*\.dotnet"
        }

    $newUserPath = @($DotnetDir, $dotnetTools) + $userPathSegments
    [Environment]::SetEnvironmentVariable("Path", (($newUserPath | Where-Object { $_ }) -join ';'), "User")

    $env:Path = ($env:Path -split ';' |
        Where-Object {
            $_ -and
            $_ -ne $DotnetDir -and
            $_ -ne $dotnetTools -and
            $_ -notlike "*\Microsoft\dotnet" -and
            $_ -notlike "*\.dotnet" -and
            $_ -ne $systemDotnet
        }) -join ';'
    $env:Path = "$DotnetDir;$dotnetTools;$env:Path"
}

function Install-PowerShellProfileHook {
    param([string]$DotnetDir)

    $profilePath = $PROFILE.CurrentUserAllHosts
    $profileDir = Split-Path $profilePath -Parent
    if (-not (Test-Path $profileDir)) {
        New-Item -ItemType Directory -Path $profileDir -Force | Out-Null
    }

    $marker = "# >>> user-local-dotnet >>>"
    $endMarker = "# <<< user-local-dotnet <<<"
    $hook = @"
$marker
`$__userDotnet = "$DotnetDir"
if (Test-Path (Join-Path `$__userDotnet "dotnet.exe")) {
    `$__dotnetTools = Join-Path `$env:USERPROFILE ".dotnet\tools"
    `$env:Path = (`$env:Path -split ';' | Where-Object {
        `$_ -and `$_ -ne `$__userDotnet -and `$_ -ne `$__dotnetTools -and `$_ -ne "C:\Program Files\dotnet"
    }) -join ';'
    `$env:Path = "`$__userDotnet;`$__dotnetTools;`$env:Path"
}
$endMarker
"@

    $existing = if (Test-Path $profilePath) { Get-Content $profilePath -Raw } else { "" }
    if ($existing -match [regex]::Escape($marker)) {
        $existing = [regex]::Replace(
            $existing,
            [regex]::Escape($marker) + ".*?" + [regex]::Escape($endMarker),
            $hook,
            [System.Text.RegularExpressions.RegexOptions]::Singleline)
    }
    else {
        $existing = if ($existing -and -not $existing.EndsWith("`n")) { "$existing`n" } else { $existing }
        $existing += $hook
    }

    Set-Content -Path $profilePath -Value $existing.TrimEnd() -Encoding utf8
    Write-Host "Updated PowerShell profile: $profilePath"
}

$dotnetDir = Get-UserDotnetDir
if (-not $dotnetDir) {
    Install-UserDotnet10
    $dotnetDir = Get-UserDotnetDir
    if (-not $dotnetDir) {
        throw "dotnet-install finished but no user-local dotnet.exe was found."
    }
}

Set-UserDotnetPathPreference -DotnetDir $dotnetDir
Install-PowerShellProfileHook -DotnetDir $dotnetDir

Write-Host ""
Write-Host "User-local .NET SDK:"
& (Join-Path $dotnetDir "dotnet.exe") --list-sdks
Write-Host ""
Write-Host "Done. Open a new PowerShell terminal, then verify with: dotnet --list-sdks"
