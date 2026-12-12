param([string]$PostgresBin = 'C:\Program Files\PostgreSQL\18\bin')
& "$PostgresBin\pg_ctl.exe" -D (Join-Path $PSScriptRoot '.local\postgres') stop -m fast
