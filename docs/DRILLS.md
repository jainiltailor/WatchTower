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
| 2026-12-23 20:58 | api | TargetDown | 81 s | 11 s | 58 s |
| 2026-12-23 21:02 | database | TargetDown | 115 s | 16 s | 58 s |
| 2026-12-23 21:11 | watchtower | WatchTowerDown | 106 s | 7 s | 58 s |

All three alert emails arrived within the 2-minute target, and all three resolved emails within 2 minutes of the part being started again. The database drill was the slowest to alert, at 115 seconds, still inside the 70 to 115 seconds the chain of waits above allows.

### Other measurements

| What | Result | How it was measured |
|---|---|---|
| False alarms on a healthy system | None in 2 hours: 0 alerts fired or pending, 0 emails | `Watch-Healthy.ps1 -Minutes 120`, 2026-12-24 09:00 to 11:00 |
| WatchTower with 50 targets every 15 seconds | 50.1 MiB of memory at most, 0.016 CPU cores on average, all 50 targets up | 7 minutes in the cluster, from the kubelet's container metrics in Prometheus, 2026-12-24 |
| Rebuild from no cluster | 500 seconds, with the container images already downloaded | `up.ps1` timed with `Measure-Command`, 2026-12-23 |
| Removal | Nothing left: no container, kubectl context or Terraform resource | `down.ps1`'s own checks, every time it ran |

The 50-target memory result is just over the brief's target of under 50 MB (50.1 MiB is about 52.5 MB). It is well inside the pod's 128 Mi limit, so nothing was changed.

## What the drills found

- **Alerts that fired after the outage was over.** Failed and timed-out checks stayed inside the rules' windows (10 minutes for `HighFailureRate`, 5 for `SlowResponse`), so both rules fired minutes after the target had recovered. Fixed: `HighFailureRate` needs the target to go down and up at least twice, and `SlowResponse` needs it to have been up for the whole 5 minutes. Each case has a promtool test.
- **A restart loop on a busy node.** With the node short of CPU, WatchTower started slowly, its probes timed out after the default 1 second, and the liveness probe restarted it 4 times in 9 minutes. Fixed with a startup probe, longer probe timeouts and a 500m CPU limit. On the next rebuild it started with no restarts.
- **`down.ps1` failed after Docker restarted.** Terraform refreshed the cluster's state first, which needs the node running. Fixed: it deletes without refreshing.
- **Start-up alerts.** Right after `up.ps1`, `WatchTowerDown` and `TargetDown` each fired for about a minute while the parts were still starting. They were correct, so this was left as it is.
- **Two outages in 10 minutes count as on and off.** Running the API and database drills a few minutes apart made `HighFailureRate` fire for SupplyGrid. That is the rule doing its job; wait 10 minutes between drills.
