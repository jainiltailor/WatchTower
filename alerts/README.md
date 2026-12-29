# Alerts

| File | What it is |
|---|---|
| `watchtower-rules.yaml` | The alert rules, in Prometheus's rule format. Terraform loads them into the cluster as a PrometheusRule. |
| `tests/watchtower-rules.test.yaml` | promtool tests: each alert fires when it should and stays quiet when it should not. |

Check and test the rules (needs Docker, nothing to install). From PowerShell in the repository root:

```powershell
docker run --rm -v "${PWD}/alerts:/alerts:ro" --entrypoint promtool prom/prometheus:v3.10.0 check rules /alerts/watchtower-rules.yaml
docker run --rm -v "${PWD}/alerts:/alerts:ro" --entrypoint promtool prom/prometheus:v3.10.0 test rules /alerts/tests/watchtower-rules.test.yaml
```

After changing a rule, run `.\up.ps1` to load it into the cluster. Firing alerts show at http://localhost:9090/alerts.
