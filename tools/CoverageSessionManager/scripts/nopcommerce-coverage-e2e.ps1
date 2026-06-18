# Delegates to ui-automation/run-admin-coverage.ps1 (all admin features + coverage).
$script = Join-Path $PSScriptRoot "..\..\..\ui-automation\run-admin-coverage.ps1"
& $script @PSBoundParameters
