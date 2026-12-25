# Creates (or updates) the Kubernetes secret SupplyGrid needs, from the values in .env.
# up.ps1 runs this; run it yourself after changing .env, then restart SupplyGrid:
#   .\scripts\New-SupplyGridSecret.ps1
#   kubectl --namespace supplygrid rollout restart deployment
#
# JK's part. The passwords go straight from .env into the cluster: they are never written to a file in Git.

param([string] $EnvFile = (Join-Path $PSScriptRoot '..\.env'))

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $EnvFile)) {
    throw "No .env file at $EnvFile. Copy .env.example to .env and fill it in."
}

# Read NAME=value lines, skipping blank lines and comments.
$values = @{}
foreach ($line in Get-Content $EnvFile) {
    $line = $line.Trim()
    if ($line -eq '' -or $line.StartsWith('#')) { continue }
    $name, $value = $line -split '=', 2
    $values[$name.Trim()] = "$value".Trim()
}

foreach ($required in 'MSSQL_SA_PASSWORD', 'DEV_TOKEN_SIGNING_KEY') {
    if (-not $values[$required]) { throw "$required is empty in .env. See .env.example." }
}

$password = $values['MSSQL_SA_PASSWORD']
$connection = "Server=supplygrid-db;Database=SupplyGrid;User Id=sa;Password=$password;TrustServerCertificate=True;Connect Timeout=5"

# "create --dry-run" only prints the secret; "apply" then creates it the first time and updates it later.
$secret = kubectl create secret generic supplygrid-secrets --namespace supplygrid `
    --from-literal="MSSQL_SA_PASSWORD=$password" `
    --from-literal="ConnectionStrings__Database=$connection" `
    --from-literal="Authentication__Development__SigningKey=$($values['DEV_TOKEN_SIGNING_KEY'])" `
    --dry-run=client --output yaml
if ($LASTEXITCODE -ne 0) { throw 'kubectl create secret failed.' }

$secret | kubectl apply --filename -
if ($LASTEXITCODE -ne 0) { throw 'kubectl apply of the secret failed.' }
