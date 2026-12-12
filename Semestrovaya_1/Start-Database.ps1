param([string]$PostgresBin = 'C:\Program Files\PostgreSQL\18\bin', [int]$DatabasePort = 55435, [int]$WebPort = 8080)
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$localData = Join-Path $projectRoot '.local'
$databaseData = Join-Path $localData 'postgres'
if (!(Test-Path (Join-Path $PostgresBin 'initdb.exe'))) { throw 'PostgreSQL not found. Set -PostgresBin or use docker compose.' }
New-Item -ItemType Directory -Force $localData | Out-Null
if (!(Test-Path (Join-Path $databaseData 'PG_VERSION'))) {
    & "$PostgresBin\initdb.exe" -D $databaseData -U catan -A trust --encoding=UTF8 --locale=C
    if ($LASTEXITCODE -ne 0) { throw 'Database initialization failed' }
}
& "$PostgresBin\pg_ctl.exe" -D $databaseData status | Out-Null
if ($LASTEXITCODE -ne 0) {
    $databaseLog = Join-Path $localData 'postgres.log'
    # start postgres in its own console to survive stopping the web server
    $arguments = '-D "{0}" -l "{1}" -o "-p {2} -h 127.0.0.1" start' -f $databaseData, $databaseLog, $DatabasePort
    $startup = Start-Process -FilePath (Join-Path $PostgresBin 'pg_ctl.exe') -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $startup.WaitForExit()
    if ($startup.ExitCode -ne 0) { throw 'Database start failed (port may be occupied)' }
}
$exists = & "$PostgresBin\psql.exe" -h 127.0.0.1 -p $DatabasePort -U catan -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='catan'"
if ($exists -ne '1') {
    & "$PostgresBin\createdb.exe" -h 127.0.0.1 -p $DatabasePort -U catan catan
    if ($LASTEXITCODE -ne 0) { throw 'Database creation failed' }
}
