$ErrorActionPreference = 'Stop'
dotnet test (Join-Path $PSScriptRoot 'Catan.sln') -p:NuGetAudit=false
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
