# WatchTower

Uptime checks, alerts and a Grafana dashboard for web services, on a local Kubernetes cluster built with Terraform.

WatchTower checks websites and APIs on a schedule (starting with [SupplyGrid](https://github.com/jainiltailor/SupplyGrid)), records whether each one is up and how fast it answered, and publishes the results as Prometheus metrics. Alerts and the dashboard come in the next release; see [the plan](docs/PROJECT_BRIEF.md) and [the task list](docs/TASKS.md).

Everything runs on your own computer and costs nothing: no cloud account and no paid service.

## Run it on Kubernetes

Needs Docker Desktop (with about 4 GB of memory for Docker), Terraform 1.17 and kubectl.

1. Copy `.env.example` to `.env` and fill in the three values. Git ignores `.env`.
2. Build everything from nothing: a kind cluster, Prometheus and Grafana, SupplyGrid and WatchTower.

   ```powershell
   .\up.ps1
   ```

3. Remove it all again, and check nothing is left:

   ```powershell
   .\down.ps1
   ```

| Address | What it is |
|---|---|
| http://localhost:8090/metrics | WatchTower's metrics |
| http://localhost:8088/health | SupplyGrid, the service being checked |
| http://localhost:9090/targets | Prometheus: what it collects, and whether each source is up |
| http://localhost:3000 | Grafana (user `admin`, password from `.env`) |

All addresses are published on 127.0.0.1 only, so nothing is reachable from other computers.

How the parts fit together: Terraform ([infra/](infra)) creates the cluster, the namespaces and the kube-prometheus-stack Helm chart. The apps are plain Kubernetes YAML in [k8s/](k8s), applied with Kustomize. A ServiceMonitor tells Prometheus to collect WatchTower's metrics every 15 seconds.

Measured with `docker stats` before moving to the cluster: with 50 targets checked every 15 seconds, WatchTower used 40 MiB of memory and about 3% of one CPU core, so its pod asks for 64 Mi of memory and is limited to 128 Mi.

## Run the checker on its own

Needs the .NET 10 SDK. From the repository root:

```powershell
dotnet run --project src/WatchTower -- --once     # check every target once and print the results
dotnet run --project src/WatchTower               # keep checking; metrics at http://localhost:5000/metrics
```

The targets are in [config/targets.yaml](config/targets.yaml); the cluster uses [k8s/watchtower/targets.yaml](k8s/watchtower/targets.yaml).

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
