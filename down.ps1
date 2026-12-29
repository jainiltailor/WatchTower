# Removes everything up.ps1 created, then proves nothing is left behind.
# Run from PowerShell in the repository root:   .\down.ps1

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Assert-Success([string] $what) {
    if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)." }
}

# The namespaces live inside the cluster, so deleting the cluster deletes them too. Terraform would
# otherwise delete them one by one first and wait for every pod to stop. Forgetting them makes it quick.
# Addresses lose their [key] part ("kubernetes_namespace_v1.this" covers every namespace), because
# Windows PowerShell drops the quotes inside ["key"] when it passes them to a program.
$inCluster = terraform -chdir=infra state list |
    Where-Object { $_ -like 'kubernetes_*' -or $_ -like 'helm_*' } |
    ForEach-Object { $_ -replace '\[.*\]$', '' } |
    Sort-Object -Unique
foreach ($address in $inCluster) {
    terraform -chdir=infra state rm $address
    Assert-Success "terraform state rm $address"
}

Write-Host '==> Delete the cluster with Terraform' -ForegroundColor Cyan
# Terraform asks for every variable, even to delete. The Grafana password only matters when installing,
# so any value will do here and .env is not needed.
if (-not $env:TF_VAR_grafana_admin_password) { $env:TF_VAR_grafana_admin_password = 'not-needed-to-delete' }
# No refresh first: reading the cluster's state needs its node running, and after a Docker restart it
# is stopped. Deleting works either way.
terraform -chdir=infra destroy -input=false -auto-approve -refresh=false
Assert-Success 'terraform destroy'

Write-Host '==> Check nothing is left' -ForegroundColor Cyan
$problems = @()

$containers = docker ps --all --filter 'name=watchtower-control-plane' --format '{{.Names}}'
if ($containers) { $problems += "a cluster container is still there: $containers" }

$contexts = kubectl config get-contexts --output name | Where-Object { $_ -eq 'kind-watchtower' }
if ($contexts) { $problems += 'the kubectl context kind-watchtower is still there' }

$resources = terraform -chdir=infra state list
if ($resources) { $problems += "Terraform still tracks: $($resources -join ', ')" }

if ($problems) { throw "Not everything was removed: $($problems -join '; ')." }

Write-Host 'Nothing left: no cluster container, no kubectl context, no Terraform resources.' -ForegroundColor Green
