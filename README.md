# WatchTower

Uptime checks, alerts and a Grafana dashboard for web services, on a local Kubernetes cluster built with Terraform.

WatchTower checks websites and APIs on a schedule (starting with [SupplyGrid](https://github.com/jainiltailor/SupplyGrid)), records whether each one is up and how fast it answered, and publishes the results as Prometheus metrics. Later releases add the Kubernetes cluster, alerts and the dashboard; see [the plan](docs/PROJECT_BRIEF.md) and [the task list](docs/TASKS.md).

## Run the checker

Needs the .NET 10 SDK. From the repository root:

```powershell
dotnet run --project src/WatchTower -- --once     # check every target once and print the results
dotnet run --project src/WatchTower               # keep checking; metrics at http://localhost:5000/metrics
```

The targets are in [config/targets.yaml](config/targets.yaml). Start SupplyGrid first (`docker compose up` in its folder) to see its checks pass.

| Endpoint | What it shows |
|---|---|
| `/metrics` | `watchtower_target_up`, `watchtower_check_duration_seconds` and `watchtower_check_failures_total`, by target |
| `/healthz` | Whether WatchTower itself is still checking (liveness) |
| `/readyz` | Whether every target has been checked at least once (readiness) |

## Run the tests

```powershell
dotnet test
```

## How it was built

Designed and reviewed by Jainil Tailor, and built with AI assistance.
