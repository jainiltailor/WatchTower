# WatchTower: Task List

Work through the tasks in order, as many per day as time allows. Each task is one GitHub issue, one branch and one pull request. Task numbers match issue numbers.

**Dates:** none. WatchTower is built alongside the other portfolio projects, so progress is tracked by effort, not by date.
**Total:** about 15 hours of JK's time. If a milestone runs over 1.5 times its estimate, cut scope in the order in `PROJECT_BRIEF.md`.
**Language:** .NET 10, chosen by JK (see `PROJECT_BRIEF.md`). Go is his second choice; whether that means a Go version after v1.0.0 is still to be decided, and it is not part of these 14 tasks.

## v0.1.0: Check and record (4 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 1 | Project setup | 1 | Write the Dockerfile's final stage (chiseled base image, non-root user) | `watchtower --version` runs, the image builds, CI builds and tests every pull request, and `.gitignore` covers .NET build output, `.env`, `private/`, `CLAUDE.md`, Terraform state and kubeconfig files |
| 2 | Targets and checks | 1 | Write the "response must contain this text" check and its test | Targets load from a YAML file with clear errors for bad config; one check returns up or down, the response time and a reason (wrong status, timeout, connection refused, missing text), tested against a local test server |
| 3 | Scheduler | 1 | Write the test proving a slow target does not delay the others | Every target is checked on its own interval at the same time as the others, a check never overlaps itself, and the service stops cleanly on Ctrl+C or a stop signal |
| 4 | Prometheus metrics | 1 | Choose the response-time histogram buckets and explain why | `/metrics` shows up or down per target, a response-time histogram and a failure counter by reason; `/healthz` reports the checker's own health; label names are tested |

## v0.2.0: Run on Kubernetes (5 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 5 | Local cluster with Terraform | 1 | Write `down.ps1` and prove it leaves nothing behind | `up.ps1` creates a kind cluster and namespaces through Terraform, `down.ps1` removes them, and CI runs `terraform fmt -check` and `terraform validate` |
| 6 | WatchTower on Kubernetes | 1 | Set the resource requests and limits from measured usage | WatchTower runs in the cluster from a Deployment, a Service and a ConfigMap of targets, with readiness and liveness probes, limits and a non-root user; CI checks the manifests with `kubeconform` |
| 7 | SupplyGrid in the cluster | 1.5 | Write the step that creates the Kubernetes secrets from `.env` | SupplyGrid's published API image and SQL Server run in the cluster with the same settings as its `compose.yaml`, `/health` passes, and WatchTower checks it |
| 8 | Prometheus and Grafana | 1.5 | Turn off the chart parts WatchTower does not need and set data retention | Terraform installs the pinned Prometheus and Grafana Helm chart, Prometheus collects WatchTower's metrics, and Grafana opens on localhost with Prometheus already connected |

## v0.3.0: Alerts and dashboard (3 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 9 | Alert rules | 1 | Write the slow-response rule and its tests | Rules for a target down, slow responses, a high failure rate and WatchTower going quiet each say what to check, and `promtool` tests in CI prove each one fires and stays quiet |
| 10 | Alert notifications | 1 | Choose the grouping and repeat intervals | Alertmanager groups alerts per target, sends a resolved message, stops a slow-response alert when the same target is down, and delivers each alert as an email to Mailpit, a free inbox running inside the cluster and opened on localhost (no outside account or service) |
| 11 | Dashboard | 1 | Write the uptime percentage query | One Grafana dashboard, stored as JSON in Git and loaded automatically, shows status per target, response times (median and 95th percentile), uptime over 24 hours and 7 days, failures by reason and firing alerts |

## v1.0.0: Prove and release (3 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 12 | Failure drills | 1 | Run the drills and record the measured times | Scripted drills stop SupplyGrid's API, stop its database and stop WatchTower itself; the time to alert and to resolve is measured for each, and a 2-hour healthy run raises no alerts |
| 13 | Publish and smoke test | 1 | Choose the image tags a release creates | A release tag publishes the image to GitHub's container registry, and CI starts a kind cluster, deploys WatchTower and checks its metrics |
| 14 | README and demo | 1 | Write the "Why I built it" section | A recruiter understands it in two minutes, with an architecture diagram, dashboard and alert screenshots, and only measured numbers |

## Interview questions (two per task)

Claude asks these at the end of each task and corrects the answers in `private/WatchTower-Interview-Questions.md`.

1. **Project setup**
   - Why use a multi-stage Dockerfile, and what does a chiseled final image remove?
   - Why should a container run as a non-root user, even on your own laptop?
2. **Targets and checks**
   - Why must every check have a timeout, and what happens to a monitoring tool without one?
   - Why is a 200 status not always proof that a service is healthy?
3. **Scheduler**
   - How do you stop one slow target from delaying checks on the others?
   - What does a graceful shutdown do, and why does Kubernetes need it?
4. **Prometheus metrics**
   - Why record response times in a histogram rather than an average?
   - Why is a label such as the full URL with query string, or a user ID, dangerous in Prometheus?
5. **Local cluster with Terraform**
   - What is Terraform state, and why must it never be committed?
   - Why build the cluster with Terraform instead of typing `kind create cluster`?
6. **WatchTower on Kubernetes**
   - What is the difference between a readiness probe and a liveness probe, and what goes wrong if you mix them up?
   - What happens to a pod that goes over its memory limit, and to one that goes over its CPU limit?
7. **SupplyGrid in the cluster**
   - Why is a Kubernetes Secret not encrypted by default, and how would you protect it in production?
   - Why does SQL Server need a persistent volume, and what happens to its data without one?
8. **Prometheus and Grafana**
   - Prometheus pulls metrics instead of services pushing them. What are the benefits and the drawbacks?
   - What does a ServiceMonitor do, and why is it better than a fixed list of addresses?
9. **Alert rules**
   - What does `for: 2m` do in an alert rule, and what is the trade-off in choosing its length?
   - Why alert when WatchTower stops reporting, and how does `absent()` help?
10. **Alert notifications**
    - What is the difference between grouping and inhibition in Alertmanager?
    - What makes an alert worth waking someone up for?
11. **Dashboard**
    - How do you work out uptime percentage from Prometheus data?
    - Why show the 95th percentile response time as well as the median?
12. **Failure drills**
    - What decides how long it takes from an outage to an alert, and how would you make it faster?
    - Why break a system on purpose, and what did your drills show?
13. **Publish and smoke test**
    - Why tag images with the version and not only `latest`?
    - What does a smoke test catch that unit tests miss?
14. **README and demo**
    - Walk me through what happens from SupplyGrid going down to the alert arriving.
    - What would you change to run WatchTower on AKS instead of a local cluster?

## Start the next task only when

- The current pull request is merged and its tests pass
- JK can answer the two interview questions

## Release review (JK writes one for each release, kept private)

- **Planned:**
- **Delivered:**
- **What changed and why:**
- **Hardest decision:**
- **What I would do differently:**
