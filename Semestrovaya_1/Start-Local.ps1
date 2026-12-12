param([string]$PostgresBin = 'C:\Program Files\PostgreSQL\18\bin', [int]$DatabasePort = 55435, [int]$WebPort = 8080)
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
& (Join-Path $projectRoot 'Start-Database.ps1') -PostgresBin $PostgresBin -DatabasePort $DatabasePort
$env:CATAN_DB = "Host=127.0.0.1;Port=$DatabasePort;Database=catan;Username=catan"
$env:CATAN_URL = "http://127.0.0.1:$WebPort/"
if (!$env:CATAN_ADMIN_PASSWORD) { $env:CATAN_ADMIN_PASSWORD = 'Catan-Captain-2026!' }
Write-Host "Local demo: http://127.0.0.1:$WebPort / login: admin"
Write-Host 'Default demo password: Catan-Captain-2026! (unless overridden on first start)'
dotnet run --no-launch-profile --project (Join-Path $projectRoot 'src\Catan.csproj') -p:NuGetAudit=false
