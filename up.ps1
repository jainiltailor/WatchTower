# Builds WatchTower's local setup from nothing: a kind cluster in Docker and its namespaces.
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

Write-Step 'Check Docker is running'
docker version --format '{{.Server.Version}}'
Assert-Success 'Docker (start Docker Desktop first)'

Write-Step 'Create the cluster and namespaces with Terraform'
terraform -chdir=infra init -input=false
Assert-Success 'terraform init'
terraform -chdir=infra apply -input=false -auto-approve
Assert-Success 'terraform apply'

Write-Step 'Point kubectl at the cluster'
kubectl config use-context kind-watchtower
Assert-Success 'kubectl config use-context'
kubectl get nodes
Assert-Success 'kubectl get nodes'

Write-Host ""
Write-Host 'The cluster is ready.' -ForegroundColor Green
