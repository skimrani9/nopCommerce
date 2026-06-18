<#
.SYNOPSIS
  Publishes Docker nopcommerce Postgres on localhost:5433 for Windows Nop.Web coverage runs.
#>
param(
    [int]$HostPort = 5433,
    [string]$ContainerName = "nopcommerce_postgres_server"
)

$ErrorActionPreference = "Stop"

function Invoke-Docker {
    param([string[]]$DockerArgs)
    $out = wsl docker @DockerArgs 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { throw "docker $($DockerArgs -join ' ') failed: $out" }
    return $out.Trim()
}

function Wait-PostgresPort {
    param([int]$Port, [int]$TimeoutSeconds = 45)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $tcp = New-Object System.Net.Sockets.TcpClient
        try {
            $tcp.Connect("127.0.0.1", $Port)
            return $true
        } catch {
            Start-Sleep -Seconds 2
        } finally {
            $tcp.Close()
        }
    }
    return $false
}

function Test-PostgresContainerRunning {
    param([string]$Name)
    $status = (wsl docker inspect -f "{{.State.Running}}" $Name 2>&1 | Out-String).Trim()
    return $status -eq "true"
}

function Start-PostgresContainer {
    param([string]$Name)
    if (-not (Test-PostgresContainerRunning -Name $Name)) {
        Write-Host "Starting stopped Postgres container '$Name'..."
        Invoke-Docker @("start", $Name) | Out-Null
        Start-Sleep -Seconds 3
    }
}

$exists = wsl docker ps -a --filter "name=^${ContainerName}$" --format "{{.Names}}" 2>&1 | Out-String
if ($exists.Trim() -ne $ContainerName) {
    throw "Container '$ContainerName' not found."
}

$bindings = (cmd /c "wsl docker port $ContainerName 5432 2>nul" | Out-String).Trim()
$mappedToHostPort = $bindings -match "0\.0\.0\.0:$HostPort"

if ($mappedToHostPort) {
    Start-PostgresContainer -Name $ContainerName
    if (Wait-PostgresPort -Port $HostPort) {
        Write-Host "Postgres reachable on localhost:$HostPort"
        return
    }
    Write-Host "Postgres mapped to localhost:$HostPort but not accepting connections; recreating container..."
}
elseif ($bindings -match "0\.0\.0\.0:(\d+)") {
    Write-Host "Postgres published on localhost:$($Matches[1]); expected $HostPort - recreating container..."
}

Write-Host "Publishing Docker Postgres on localhost:$HostPort (recreates container, keeps data volume)..."

$metaJson = Invoke-Docker @("inspect", $ContainerName)
$meta = $metaJson | ConvertFrom-Json
$item = if ($meta -is [array]) { $meta[0] } else { $meta }

$image = $item.Config.Image
$password = ($item.Config.Env | Where-Object { $_ -like "POSTGRES_PASSWORD=*" }) -replace "^POSTGRES_PASSWORD=", ""
if (-not $password) { $password = "nopCommerce_db_password" }

$volume = ($item.Mounts | Where-Object { $_.Type -eq "volume" } | Select-Object -First 1).Name
if (-not $volume) { throw "No Docker volume found on $ContainerName" }

$network = ($item.NetworkSettings.Networks.PSObject.Properties | Select-Object -First 1).Name
if (-not $network) { $network = "bridge" }

Invoke-Docker @("stop", $ContainerName) | Out-Null
Invoke-Docker @("rm", $ContainerName) | Out-Null

Invoke-Docker @(
    "run", "-d",
    "--name", $ContainerName,
    "--network", $network,
    "-e", "POSTGRES_PASSWORD=$password",
    "-p", "${HostPort}:5432",
    "-v", "${volume}:/var/lib/postgresql",
    $image
) | Out-Null

if (-not (Wait-PostgresPort -Port $HostPort)) {
    throw "Postgres not reachable on localhost:$HostPort after container recreate."
}
Write-Host "Postgres reachable on localhost:$HostPort"
