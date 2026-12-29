# Alerts

| File | What it is |
|---|---|
| `watchtower-rules.yaml` | The alert rules, in Prometheus's rule format. Terraform loads them into the cluster as a PrometheusRule. |
| `tests/watchtower-rules.test.yaml` | promtool tests: each alert fires when it should and stays quiet when it should not. |
| `alertmanager.yaml` | Where alerts go: grouped, with related alerts held back, as emails to Mailpit (http://localhost:8025). |

Check and test the rules (needs Docker, nothing to install). From PowerShell in the repository root:

```powershell
docker run --rm -v "${PWD}/alerts:/alerts:ro" --entrypoint promtool prom/prometheus:v3.10.0 check rules /alerts/watchtower-rules.yaml
docker run --rm -v "${PWD}/alerts:/alerts:ro" --entrypoint promtool prom/prometheus:v3.10.0 test rules /alerts/tests/watchtower-rules.test.yaml
```

Check the Alertmanager settings, and which receiver an alert would go to:

```powershell
docker run --rm -v "${PWD}/alerts:/alerts:ro" --entrypoint amtool prom/alertmanager:v0.31.0 check-config /alerts/alertmanager.yaml
docker run --rm -v "${PWD}/alerts:/alerts:ro" --entrypoint amtool prom/alertmanager:v0.31.0 config routes test --config.file=/alerts/alertmanager.yaml alertname=TargetDown target=supplygrid-health
```

After changing a rule or the Alertmanager settings, run `.\up.ps1` to load it into the cluster. Firing alerts show at http://localhost:9090/alerts and http://localhost:9093, and their emails at http://localhost:8025.
