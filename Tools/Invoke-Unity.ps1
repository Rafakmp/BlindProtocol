param(
    [Parameter(Mandatory=$true)][string]$Command,
    [string]$Parameters = '{}',
    [int]$TimeoutSeconds = 60
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$descriptorPath = Join-Path $projectRoot 'Library/Pipeline/.unity-pipeline-port'
$descriptor = Get-Content -LiteralPath $descriptorPath -Raw | ConvertFrom-Json
$headers = @{ Authorization = "Bearer $($descriptor.evalToken)"; 'Content-Type' = 'application/json' }
$body = @{ command = $Command; parameters = ($Parameters | ConvertFrom-Json) } | ConvertTo-Json -Depth 20
$response = Invoke-WebRequest -UseBasicParsing -Uri "http://127.0.0.1:$($descriptor.port)/api/exec" -Headers $headers -Method Post -Body $body -TimeoutSec $TimeoutSeconds
$response.Content
