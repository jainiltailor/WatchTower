# Builds WatchTower's local setup from nothing: a kind cluster in Docker, its namespaces, Prometheus and
# Grafana, WatchTower, and SupplyGrid for it to check. Needs a .env file: copy .env.example to .env and fill it in.
# Run from PowerShell in the repository root:   .\up.ps1
# Remove everything again with:                 .\down.ps1
# Everything runs on this computer and costs nothing.

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Assert-Success([string] $what) {
    if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)." }
}

function Write-Step([string] $text) {
    Write-Host ""
    Write-Host "==> $text" -ForegroundColor Cyan
}

if (-not (Test-Path .env)) { throw 'No .env file. Copy .env.example to .env and fill it in first.' }

Write-Step 'Check Docker is running'
docker version --format '{{.Server.Version}}'
Assert-Success 'Docker (start Docker Desktop first)'

# Terraform reads TF_VAR_<name> environment variables as its variables.
$grafanaPassword = Get-Content .env | Where-Object { $_ -match '^\s*GRAFANA_ADMIN_PASSWORD\s*=' } |
    ForEach-Object { ($_ -split '=', 2)[1].Trim() } | Select-Object -First 1
if (-not $grafanaPassword) { throw 'GRAFANA_ADMIN_PASSWORD is empty in .env. See .env.example.' }
$env:TF_VAR_grafana_admin_password = $grafanaPassword

Write-Step 'Create the cluster, namespaces, Prometheus and Grafana with Terraform (first run: about 5 minutes)'
terraform -chdir=infra init -input=false
Assert-Success 'terraform init'
terraform -chdir=infra apply -input=false -auto-approve
Assert-Success 'terraform apply'

Write-Step 'Point kubectl at the cluster'
kubectl config use-context kind-watchtower
Assert-Success 'kubectl config use-context'
kubectl get nodes
Assert-Success 'kubectl get nodes'

Write-Step 'Build the WatchTower image and load it into the cluster'
docker build --tag watchtower:dev .
Assert-Success 'docker build'
# kind runs its own container runtime, so the image is copied in rather than pulled from a registry.
$tar = Join-Path ([System.IO.Path]::GetTempPath()) 'watchtower-image.tar'
docker save --platform linux/amd64 --output $tar watchtower:dev
Assert-Success 'docker save'
docker cp $tar watchtower-control-plane:/watchtower-image.tar
Assert-Success 'docker cp'
docker exec watchtower-control-plane ctr --namespace k8s.io images import /watchtower-image.tar
Assert-Success 'importing the image into the cluster'
docker exec watchtower-control-plane rm /watchtower-image.tar
Remove-Item $tar

Write-Step 'Create the secrets from .env'
& .\scripts\New-SupplyGridSecret.ps1

Write-Step 'Deploy to the cluster'
kubectl apply -k k8s
Assert-Success 'kubectl apply'
# The image tag stays watchtower:dev, so restart to make sure the pod runs the image just built.
kubectl --namespace watchtower rollout restart deployment/watchtower
Assert-Success 'kubectl rollout restart'
kubectl --namespace watchtower rollout status deployment/watchtower --timeout=180s
Assert-Success 'waiting for WatchTower to be ready'
# SQL Server and SupplyGrid's first start (creating the database) can take a few minutes.
kubectl --namespace supplygrid rollout status deployment/supplygrid-db --timeout=300s
Assert-Success 'waiting for SupplyGrid''s database'
kubectl --namespace supplygrid rollout status deployment/supplygrid-api --timeout=300s
Assert-Success 'waiting for SupplyGrid''s API'

Write-Host ""
Write-Host 'Ready.' -ForegroundColor Green
Write-Host '  WatchTower:  http://localhost:8090/metrics'
Write-Host '  SupplyGrid:  http://localhost:8088/health'
Write-Host '  Prometheus:  http://localhost:9090/targets'
Write-Host '  Grafana:     http://localhost:3000  (user admin, password from .env)'
Write-Host '  Alerts:      http://localhost:9093  (emails at http://localhost:8025)'
