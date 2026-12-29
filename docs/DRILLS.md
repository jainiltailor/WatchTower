# Failure drills

WatchTower's promise is simple: when something breaks, an email arrives within 2 minutes, and when it is fixed, a "resolved" email arrives within 2 minutes. The drills break things on purpose to measure that, instead of assuming it.

## How to run them

Start the cluster with `.\up.ps1`, wait until http://localhost:9090/alerts shows nothing firing, then run one drill at a time from PowerShell in the repository root:

```powershell
.\drills\Invoke-Drill.ps1 -Drill api          # stops SupplyGrid's API
.\drills\Invoke-Drill.ps1 -Drill database     # stops SupplyGrid's SQL Server
.\drills\Invoke-Drill.ps1 -Drill watchtower   # stops WatchTower itself
```

Each drill scales one Deployment to zero, waits for the alert email in Mailpit, scales it back up (always, even if the drill fails) and waits for the resolved email. It prints one line for the table below. It refuses to start while any alert is firing, so each email measured is the one the drill caused.

The false-alarm check watches a healthy system and lists every alert that fired or came close:

```powershell
.\drills\Watch-Healthy.ps1 -Minutes 120
```

## What decides the time to alert

| Step | Time it adds |
|---|---|
| WatchTower notices: the next check fails | up to 15 s (check interval) |
| Prometheus collects the new value | up to 15 s (scrape interval) |
| The rule sees it and starts its wait | up to 15 s (evaluation interval) |
| The rule's `for` wait | 60 s for TargetDown and WatchTowerDown |
| Alertmanager waits to group related alerts | 10 s (`group_wait`) |
| Email to Mailpit | under 1 s |

So an outage should be emailed after 70 to 115 seconds. The resolved email is quicker: there is no `for` wait when a problem ends, but the resolved email is sent at the next `group_interval` (1 minute).

## Results

| Date | Drill | Alert | Alert email after stopping | Ready again after starting | Resolved email after starting |
|---|---|---|---|---|---|
