<#
.SYNOPSIS
    Breaks one part of the local cluster on purpose, then measures how long it takes until the alert
    email arrives, and how long until the "resolved" email arrives after the part is started again.

.EXAMPLE
    .\drills\Invoke-Drill.ps1 -Drill api
    Drills: api (SupplyGrid's API), database (SupplyGrid's SQL Server), watchtower (WatchTower itself).

.NOTES
    Needs the cluster from up.ps1. Works only on the kubectl context kind-watchtower. Reads alerts from
    Prometheus (http://localhost:9090) and emails from Mailpit (http://localhost:8025).
#>
param(
    [Parameter(Mandatory)]
    [ValidateSet('api', 'database', 'watchtower')]
    [string] $Drill,

    # Give up if an email has not arrived after this many seconds.
    [int] $TimeoutSeconds = 600
)

$ErrorActionPreference = 'Stop'
$context = 'kind-watchtower'

# What each drill stops, and the alert it must raise.
$drills = @{
    api        = @{ Namespace = 'supplygrid'; Deployment = 'supplygrid-api'; Alert = 'TargetDown'; Target = 'supplygrid-health' }
    database   = @{ Namespace = 'supplygrid'; Deployment = 'supplygrid-db';  Alert = 'TargetDown'; Target = 'supplygrid-health' }
    watchtower = @{ Namespace = 'watchtower'; Deployment = 'watchtower';     Alert = 'WatchTowerDown'; Target = '' }
}
$plan = $drills[$Drill]

function Invoke-Kubectl {
    & kubectl --context $context @args
    if ($LASTEXITCODE -ne 0) { throw "kubectl $args failed (exit code $LASTEXITCODE)." }
}

function Get-FiringAlerts {
    $result = Invoke-RestMethod 'http://localhost:9090/api/v1/query?query=ALERTS%7Balertstate%3D%22firing%22%7D'
    @($result.data.result | ForEach-Object { "$($_.metric.alertname) $($_.metric.target)".Trim() })
}

# Waits for an email whose subject has the given state (FIRING or RESOLVED), alert and target, sent
# after $since. Returns the seconds from $since to when Mailpit received it.
function Wait-ForEmail([string] $state, [datetime] $since) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $messages = (Invoke-RestMethod 'http://localhost:8025/api/v1/messages?limit=100').messages
        $match = $messages | Where-Object {
            $_.Subject -like "*$state*" -and $_.Subject -like "*$($plan.Alert) $($plan.Target)*" -and
            ([datetime] $_.Created).ToUniversalTime() -gt $since
        } | Select-Object -Last 1
        if ($match) {
            return [int] (([datetime] $match.Created).ToUniversalTime() - $since).TotalSeconds
        }
        Start-Sleep -Seconds 2
    }
    throw "No $state email for $($plan.Alert) arrived within $TimeoutSeconds seconds."
}

# Safety: act only on WatchTower's own local cluster.
$current = kubectl config current-context
if ($current -ne $context) { throw "kubectl context is '$current'. Run: kubectl config use-context $context" }

# Start from a quiet system, so the email measured is the one this drill caused.
$firing = Get-FiringAlerts
if ($firing.Count -gt 0) { throw "Alerts are already firing: $($firing -join ', '). Wait until they resolve." }

$deployment = "deployment/$($plan.Deployment)"
Write-Host "==> Drill '$Drill': stopping $($plan.Deployment)" -ForegroundColor Cyan
$stopped = (Get-Date).ToUniversalTime()
Invoke-Kubectl -n $plan.Namespace scale $deployment --replicas=0 | Out-Null
try {
    $toAlert = Wait-ForEmail 'FIRING' $stopped
    Write-Host "    Alert email ($($plan.Alert)) after $toAlert seconds"
}
finally {
    # Always start it again, even if the drill failed or was stopped with Ctrl+C.
    Write-Host "==> Starting $($plan.Deployment) again" -ForegroundColor Cyan
    $started = (Get-Date).ToUniversalTime()
    Invoke-Kubectl -n $plan.Namespace scale $deployment --replicas=1 | Out-Null
}
Invoke-Kubectl -n $plan.Namespace rollout status $deployment --timeout=300s | Out-Null
$toReady = [int] ((Get-Date).ToUniversalTime() - $started).TotalSeconds
Write-Host "    Ready again after $toReady seconds"
$toResolved = Wait-ForEmail 'RESOLVED' $started
Write-Host "    Resolved email after $toResolved seconds"

# One line for the results table in docs/DRILLS.md.
$date = Get-Date -Format 'yyyy-MM-dd HH:mm'
Write-Host ""
Write-Host "| $date | $Drill | $($plan.Alert) | $toAlert s | $toReady s | $toResolved s |"
