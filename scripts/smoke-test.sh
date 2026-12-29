#!/usr/bin/env bash
# Smoke test: deploys WatchTower to a running kind cluster and checks it really works there: the pod
# starts, becomes ready, and its metrics show every target, with the public website up.
# CI runs it on a fresh cluster (see .github/workflows/ci.yml). Locally, after .\up.ps1, run it in
# Git Bash from the repository root:   bash scripts/smoke-test.sh
set -euo pipefail

context=kind-watchtower
node=watchtower-control-plane
metrics=http://localhost:8090/metrics
kubectl() { command kubectl --context "$context" "$@"; }

echo "==> Build the image and load it into the cluster"
docker build --quiet --tag watchtower:dev . > /dev/null
# kind has its own container runtime, so the image is copied in rather than pulled from a registry.
docker save --platform linux/amd64 watchtower:dev | docker exec -i "$node" ctr --namespace k8s.io images import - > /dev/null

echo "==> Deploy WatchTower"
# The ServiceMonitor needs the Prometheus Operator, which this test does not install, so leave it out.
kubectl kustomize k8s/watchtower \
  | docker run --rm -i mikefarah/yq:4.48.1 'select(.kind != "ServiceMonitor")' \
  | kubectl apply -f -
kubectl -n watchtower rollout restart deployment/watchtower > /dev/null
kubectl -n watchtower rollout status deployment/watchtower --timeout=180s

echo "==> Check its metrics"
# The rollout waits for readiness, which needs every target checked once. The website may need a
# second check after the pod starts, so allow up to a minute.
for attempt in $(seq 1 12); do
  body=$(curl --silent --fail "$metrics" || true)
  if grep -q '^watchtower_target_up{target="example-website"} 1' <<< "$body"; then break; fi
  sleep 5
done

failed=0
for target in supplygrid-health supplygrid-products example-website; do
  if grep -q "^watchtower_target_up{target=\"$target\"}" <<< "$body"; then
    echo "    ok: $(grep "^watchtower_target_up{target=\"$target\"}" <<< "$body")"
  else
    echo "    missing: no watchtower_target_up for $target"; failed=1
  fi
done
grep -q '^watchtower_target_up{target="example-website"} 1' <<< "$body" \
  || { echo "    example-website is not up"; failed=1; }
grep -q '^watchtower_check_duration_seconds_bucket' <<< "$body" \
  || { echo "    no response-time histogram"; failed=1; }

if [ "$failed" -ne 0 ]; then
  echo "Smoke test failed. Pod details:"
  kubectl -n watchtower describe pods
  kubectl -n watchtower logs deployment/watchtower --tail=50
  exit 1
fi
echo "Smoke test passed."
