<#
.SYNOPSIS
    Watches a healthy system for a while and reports every alert that fired or was about to fire, and
    every email sent. A good result is none: no false alarms.

.EXAMPLE
    .\drills\Watch-Healthy.ps1 -Minutes 120
#>
param(
    [int] $Minutes = 120,
    [int] $EverySeconds = 30
)

$ErrorActionPreference = 'Stop'
$context = 'kind-watchtower'
$current = kubectl config current-context
if ($current -ne $context) { throw "kubectl context is '$current'. Run: kubectl config use-context $context" }

$start = (Get-Date).ToUniversalTime()
$end = $start.AddMinutes($Minutes)
$seen = @{}
$checks = 0
Write-Host "==> Watching for $Minutes minutes, until $($end.ToLocalTime().ToString('HH:mm'))" -ForegroundColor Cyan

while ((Get-Date).ToUniversalTime() -lt $end) {
    # Pending alerts count too: they show a rule came close to firing.
    $result = Invoke-RestMethod 'http://localhost:9090/api/v1/query?query=ALERTS'
    foreach ($alert in $result.data.result) {
        $key = "$($alert.metric.alertname) $($alert.metric.target) ($($alert.metric.alertstate))".Trim()
        if (-not $seen.ContainsKey($key)) {
            $seen[$key] = Get-Date
            Write-Host "    $(Get-Date -Format 'HH:mm:ss') $key" -ForegroundColor Yellow
        }
    }
    $checks++
    Start-Sleep -Seconds $EverySeconds
}

$emails = @((Invoke-RestMethod 'http://localhost:8025/api/v1/messages?limit=100').messages |
    Where-Object { ([datetime] $_.Created).ToUniversalTime() -gt $start })
$upNow = (Invoke-RestMethod 'http://localhost:9090/api/v1/query?query=watchtower_target_up').data.result |
    ForEach-Object { "$($_.metric.target)=$($_.value[1])" }

Write-Host ""
Write-Host "Watched $Minutes minutes ($checks checks of Prometheus)."
Write-Host "Alerts seen: $($seen.Count). Emails sent: $($emails.Count). Targets now: $($upNow -join ', ')."
if ($seen.Count -eq 0 -and $emails.Count -eq 0) {
    Write-Host 'No false alarms.' -ForegroundColor Green
} else {
    $seen.Keys | ForEach-Object { Write-Host "  alert: $_" }
    $emails | ForEach-Object { Write-Host "  email: $($_.Subject)" }
    exit 1
}
