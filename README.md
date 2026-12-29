# WatchTower

Uptime checks, alerts and a Grafana dashboard for web services, on a local Kubernetes cluster that one command builds and one command removes.

WatchTower checks websites and APIs on a schedule, starting with [SupplyGrid](https://github.com/jainiltailor/SupplyGrid), and records whether each one is up and how fast it answered. Prometheus collects the results, raises an alert when a service goes down, slows down or keeps failing, and Alertmanager sends the alert as an email. Grafana shows status, uptime and response times on one page. Everything runs on one computer and costs nothing: no cloud account and no paid service.

![The WatchTower dashboard in Grafana after 2 hours of checks. SupplyGrid's uptime is below 100% only because of its first minutes while starting up.](docs/images/dashboard.png)

## What it shows

- **A checker service in .NET 10:** one timer per target, timeouts on every check, failures sorted by reason, Prometheus metrics, liveness and readiness endpoints, and 56 automated tests.
- **Kubernetes done properly:** probes, resource requests and limits from measurement, non-root containers with read-only filesystems, secrets created from an ignored `.env` file, and manifests checked with kubeconform in CI.
- **Infrastructure as code:** Terraform creates the kind cluster, the namespaces and the Prometheus, Alertmanager and Grafana Helm chart, with every version pinned. `up.ps1` builds everything; `down.ps1` removes it and proves nothing is left.
- **Alerts that are tested, not hoped for:** every rule has promtool tests for firing and for staying quiet, and scripted failure drills measure how long an outage takes to reach the inbox.
- **CI and releases:** GitHub Actions builds, tests and lints everything, runs a smoke test on a real kind cluster for every pull request, and publishes the image to GitHub's container registry for each release.

## How it works

```mermaid
flowchart LR
    subgraph cluster["kind cluster, built by Terraform"]
        subgraph sg["namespace supplygrid"]
            api["SupplyGrid API"] --> db[("SQL Server")]
        end
        subgraph wt["namespace watchtower"]
            checker["WatchTower<br/>checks every 15 s"]
        end
        subgraph mon["namespace monitoring"]
            prom["Prometheus<br/>metrics and alert rules"]
            am["Alertmanager<br/>groups and routes"]
            mail["Mailpit<br/>local inbox"]
            graf["Grafana<br/>dashboard"]
        end
    end
    web["example.com"]
    checker -- "GET /health, /products" --> api
    checker -- "GET /" --> web
    prom -- "scrapes /metrics" --> checker
    prom -- "firing alerts" --> am
    am -- "email" --> mail
    graf -- "queries" --> prom
```

1. WatchTower checks each target on its own timer and records `watchtower_target_up`, a response-time histogram and failures by reason.
2. Prometheus collects those metrics every 15 seconds, found through a ServiceMonitor.
3. Alert rules turn a lasting problem into an alert, such as a target down for 1 minute.
4. Alertmanager groups alerts by alert and target, holds back alerts another one already explains, and emails both the problem and its resolution to Mailpit.
5. Grafana reads the same metrics for the dashboard, which is JSON in Git loaded from a labelled ConfigMap.

## Alerts

| Alert | When it fires | Severity |
|---|---|---|
| `TargetDown` | A target failed its checks for 1 minute | critical |
| `SlowResponse` | 95% of a target's checks took over 1 second while it stayed up, for 5 minutes | warning |
| `HighFailureRate` | Over 20% of a target's checks failed in 10 minutes, and it went down and up at least twice, for 5 minutes | warning |
| `WatchTowerDown` | Prometheus could not collect WatchTower's metrics for 1 minute | critical |

![An alert email in Mailpit: WatchTowerDown, sent while the cluster was starting](docs/images/alert-email.png)

The rules are in [alerts/watchtower-rules.yaml](alerts/watchtower-rules.yaml), with their tests in [alerts/tests](alerts/tests).

## Measured results

Measured on the local cluster ([how, and the full results](docs/DRILLS.md)):

| Measure | Target | Result |
|---|---|---|
| Alert email after SupplyGrid's API stops | under 2 minutes | 81 seconds |
| Alert email after SupplyGrid's database stops | under 2 minutes | 115 seconds |
| Alert email after WatchTower itself stops | under 2 minutes | 106 seconds |
| Resolved email after the part starts again | under 2 minutes | 58 seconds, in all three drills |
| False alarms on a healthy system | none in 2 hours | none: 0 alerts, 0 emails |
| WatchTower's memory with 50 targets every 15 seconds | under 50 MB | 50.1 MiB at most (about 52.5 MB), so just over |
| `up.ps1` from no cluster to a working dashboard | under 10 minutes | 500 seconds, with images already downloaded |
| `down.ps1` leaves nothing behind | nothing left | nothing left, checked by the script itself |

The drills also found problems that every unit test had missed, now fixed: `HighFailureRate` and `SlowResponse` fired after an outage was already over; on a busy node the liveness probe restarted WatchTower again and again while it was starting; and after a Docker restart `down.ps1` could not remove the stopped cluster. Taking the dashboard screenshot found one more: the uptime panels showed a target twice after WatchTower restarted.

## Run it

Needs Docker Desktop, Terraform 1.17 and kubectl, on Windows with PowerShell. The whole cluster used 2.9 GiB of memory (measured with `docker stats`), so give Docker enough to spare.

1. Copy `.env.example` to `.env` and fill in the three values. Git ignores `.env`.
2. Build everything from nothing:

   ```powershell
   .\up.ps1
   ```

3. Open the parts. Every address is published on 127.0.0.1 only.

   | Address | What it is |
   |---|---|
   | http://localhost:3000 | Grafana (user `admin`, password from `.env`): the **WatchTower** dashboard |
   | http://localhost:8025 | Mailpit: the inbox where alert emails arrive |
   | http://localhost:9090/alerts | Prometheus: alert rules and their state |
   | http://localhost:9093 | Alertmanager: alerts firing now |
   | http://localhost:8090/metrics | WatchTower's metrics |
   | http://localhost:8088/health | SupplyGrid, the service being checked |

4. Break something and watch the alert arrive: `.\drills\Invoke-Drill.ps1 -Drill api`
5. Remove it all, and check nothing is left: `.\down.ps1`

To run only the checker, with the .NET 10 SDK: `dotnet run --project src/WatchTower -- --once` checks every target in [config/targets.yaml](config/targets.yaml) once and prints the results. `dotnet test` runs the tests.

The image is published as `ghcr.io/jainiltailor/watchtower:<version>` for each release.

## Repository layout

| Folder | What is in it |
|---|---|
| [src/WatchTower](src/WatchTower) | The checker service |
| [tests](tests) | Automated tests, including the dashboard and targets-file checks |
| [infra](infra) | Terraform: the kind cluster, namespaces and the monitoring Helm chart |
| [k8s](k8s) | Kubernetes manifests for WatchTower, SupplyGrid and Mailpit, and the dashboard |
| [alerts](alerts) | Alert rules, their tests and the Alertmanager settings |
| [drills](drills) | Failure drills and the false-alarm watcher |
| [docs](docs) | The project brief, task list and drill results |

## Why I built it

My first project, SupplyGrid, is an API with a database. Once it was running, the only way to know whether it was still up, or getting slower, was to check it myself. I wanted to learn how platform teams answer that question: with the tools they use at work (Kubernetes, Prometheus, Alertmanager, Grafana and Terraform), set up from code so anyone can rebuild it.

I also wanted to prove the alerts work instead of assuming they do. That is why the project ends with drills that break things on purpose and time the emails. The drills found problems the unit tests had missed: two alert rules that fired after an outage was already over, a probe that kept restarting WatchTower while it was starting, and a clean-up script that failed after Docker restarted.

Everything runs on one computer and costs nothing, so anyone can clone it and see it work.

## How it was built

Designed and reviewed by Jainil Tailor, and built with AI assistance.
