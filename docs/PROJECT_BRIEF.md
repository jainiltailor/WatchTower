# WatchTower: Project Brief

**Owner:** Jainil Tailor
**Effort:** about 15 hours over 14 tasks. No fixed dates: WatchTower is built alongside the other portfolio projects.
**Status:** Draft for owner's edits. Language decided: .NET 10 (see below).

## Problem

Small teams often learn that their service is down from a customer. Nobody records response times, so a slow decline goes unnoticed until it becomes an outage. When monitoring does exist, it is often set up by hand on one machine, nobody can rebuild it, and its alerts are either missing or so noisy that people ignore them.

## Goal

A monitoring system that checks websites and APIs on a schedule, starting with SupplyGrid, records their response times, raises an alert when something fails or slows down, and shows everything on one dashboard. It runs on a local Kubernetes cluster that one command builds from nothing and one command removes.

## Users

| User | Needs to |
|---|---|
| On-call engineer | Be told quickly when a service is down or slow, and be told again when it recovers |
| Team lead | See on one page whether services are up, how fast they are, and how often they failed this week |
| Developer adding a service | Add a new check by editing one config file, without changing code |
| Platform engineer | Rebuild the whole setup from code and trust that it matches what is in Git |

## In scope

1. A checker service that calls each target's URL on a schedule and records whether it was up and how long it took
2. Checks configured in one YAML file: URL, method, expected status, optional text the response must contain, timeout and interval
3. Metrics in the Prometheus format: up or down, response time, and failures by reason
4. A local Kubernetes cluster (kind) created and removed with Terraform
5. WatchTower and SupplyGrid running in the cluster with health probes, resource limits and no secrets in Git
6. Prometheus collecting the metrics, and Grafana showing one dashboard, installed from pinned Helm charts by Terraform
7. Alert rules for a service down, slow responses, a high failure rate and the checker itself going quiet, each covered by a test
8. Alert notifications that group related alerts and say when a problem is resolved, delivered as emails to Mailpit, a free local inbox running in the cluster
9. Failure drills that break SupplyGrid on purpose and measure how fast the alert arrives

## Out of scope

- A cloud Kubernetes cluster such as AKS (it costs money; the same manifests would work there)
- Checks from several regions or locations
- A public status page
- On-call rotas, phone calls or escalation
- Real email, chat or SMS delivery (these need outside accounts; Mailpit shows exactly what would be sent)
- Logs and traces (SupplyGrid already sends these to the Aspire dashboard)
- Checks that need a login token (only public endpoints such as `/health` are checked)
- Changes to SupplyGrid's own repository (WatchTower uses its published image)

## Language decision: .NET first

The plan leaves the checker's language open. Only Tasks 1 to 4 depend on it; the Kubernetes, Terraform, Prometheus and Grafana work is the same either way.

| | Go | .NET 10 |
|---|---|---|
| Fit with target roles | Kubernetes, Prometheus, Terraform and most platform tools are written in Go; platform job adverts often ask for it | Matches the backend roles, but SupplyGrid and DbPilot already prove .NET |
| Range shown | Adds a second language to the profile | Third .NET project in a row |
| Prometheus support | Official `client_golang` library, the reference implementation | `prometheus-net` or the OpenTelemetry Prometheus exporter, both mature |
| Container image | One static binary in a distroless image, about 10 to 20 MB | Chiseled ASP.NET image, about 100 MB |
| Speed of building | Slower at first: new syntax, error handling and testing style | Fastest: JK knows the language and tooling well |
| Interview risk | JK must explain Go code he is still learning | Low |
| Size of the code | Small: about 500 to 800 lines, mostly standard library | Similar |

Claude recommended Go, because the checker is small and is the kind of tool platform teams write in Go.

**Owner's decision: .NET 10 first, then Go.** .NET keeps Tasks 1 to 4 fast and the interview answers strong, so the time goes into Kubernetes, Prometheus and Terraform, which are the new skills here. Go remains the second choice. What "then Go" means in practice is still open (see the note in `TASKS.md`); until it is settled, nothing in Go is planned.

## Design principles

- **Everything is code.** The cluster, the monitoring stack, the alert rules and the dashboard all live in Git. Nothing is clicked together by hand.
- **One command up, one command down.** `up.ps1` builds everything from nothing; `down.ps1` removes it and leaves nothing running.
- **Alerts must be worth waking up for.** Every alert has a `for` duration to avoid flapping, says what is wrong and what to check, and is tested to fire and to stay quiet.
- **Monitor the monitor.** If WatchTower itself stops reporting, that raises an alert too.
- **Free and local.** No cloud resources, no paid services, no account that needs a payment card, all versions pinned. The only outside services are GitHub Actions and GitHub's container registry, which are free for public repositories.

## Success measures

| Measure | Target |
|---|---|
| Time to alert | A SupplyGrid outage raises a firing alert within 2 minutes, measured in failure drills |
| Time to recover | A resolved notification arrives within 2 minutes of SupplyGrid recovering |
| Alert rules | Every rule has `promtool` tests for firing and for staying quiet, run in CI |
| False alarms | A 2-hour run against a healthy SupplyGrid raises no alerts |
| Checker cost | Checking 50 targets every 15 seconds uses under 50 MB of memory, measured in the cluster |
| Rebuild | `up.ps1` goes from no cluster to a working dashboard in under 10 minutes, measured |
| Clean removal | `down.ps1` leaves no cluster, containers or Terraform resources behind |
| Kubernetes basics | Every pod has readiness and liveness probes, resource requests and limits, and runs as non-root; manifests pass `kubeconform` in CI |
| Secrets | No password or webhook URL in Git; all come from the ignored `.env` |
| Cost | £0 |

These are targets. Publish only results that have been measured.

## Milestones

| Release | Tasks | Estimated effort | Outcome |
|---|---|---|---|
| v0.1.0 | 1 to 4 | 4 hours | A checker that records response times and exposes Prometheus metrics |
| v0.2.0 | 5 to 8 | 5 hours | WatchTower, SupplyGrid, Prometheus and Grafana running on a local Kubernetes cluster built by Terraform |
| v0.3.0 | 9 to 11 | 3 hours | Tested alert rules, alert notifications and one dashboard |
| v1.0.0 | 12 to 14 | 3 hours | Failure drills with measured results, published image, README and demo |

Milestones have no dates. Each release follows the one before it, whenever its tasks are done.

## Risks

| Risk | Likelihood | Impact | Response |
|---|---|---|---|
| A third .NET project shows less range to platform employers | Medium | Low | The range comes from Kubernetes, Prometheus, Grafana and Terraform; a Go version is the owner's second choice if time allows |
| Tasks take longer than estimated, with time shared across several projects at once | Medium | High | Compare actual hours with the estimate at each release; if a milestone runs over 1.5 times its estimate, cut scope in the order below |
| The cluster runs out of memory (Prometheus stack plus SQL Server on Docker Desktop) | Medium | Medium | Turn off unused parts of the Prometheus chart, set limits, raise the WSL 2 memory limit; if still short, check SupplyGrid running in Docker Compose instead |
| Helm chart or provider updates break the setup | Medium | Medium | Pin every chart, image and provider version |
| Noisy alerts that flap | Medium | Medium | `for` durations, grouping, and tests that prove the rules stay quiet on healthy data |
| The Terraform kind provider is community-maintained and may lag behind kind | Low | Medium | Pin its version; fall back to `kind create cluster` with a config file inside `up.ps1` |
| A webhook URL or password is pushed to Git | Low | High | Keep them in `.env`, create Kubernetes secrets from it, check `git diff --staged` before every commit, and replace any leaked value at once |
| SupplyGrid's published image is private or out of date | Low | Medium | Check in Task 7; build the image locally from the SupplyGrid folder if needed |

**Cut scope in this order** (when a milestone runs over 1.5 times its estimated hours): the CI smoke test on a kind cluster, SupplyGrid running inside the cluster (check it in Docker Compose instead), the Mailpit inbox (alerts stay visible in Alertmanager and on the dashboard). Never cut the alert rule tests, the measured failure drills, probes and resource limits, keeping secrets out of Git, or a clean `down.ps1`.

## Definition of done

- It works locally and its tests pass
- The owner has run it and reviewed the code
- The owner has written or changed one part
- The owner can answer two interview questions about it
- It is merged through a pull request

## How it was built

Designed and reviewed by Jainil Tailor, and built with AI assistance.
