[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$postgresBin = 'C:\Program Files\PostgreSQL\18\bin'

Push-Location -LiteralPath $projectRoot
try {
    foreach ($tool in @('dotnet', 'node', 'npm.cmd', 'git')) {
        if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
            throw "Required tool is not on PATH: $tool"
        }
    }

    $sdkVersion = & dotnet --version
    if ($LASTEXITCODE -ne 0 -or $sdkVersion -notmatch '^10\.0\.4\d+$') {
        throw "Expected a stable .NET SDK 10.0.4xx selected by global.json; found: $sdkVersion"
    }
    Write-Output "Selected .NET SDK: $sdkVersion"

    $nodeVersion = & node --version
    if ($LASTEXITCODE -ne 0 -or $nodeVersion -notmatch '^v24\.') {
        throw "Expected Node.js 24.x; found: $nodeVersion"
    }
    Write-Output "Node.js: $nodeVersion"
    & npm.cmd --version
    if ($LASTEXITCODE -ne 0) { throw 'npm version check failed.' }
    & git --version
    if ($LASTEXITCODE -ne 0) { throw 'Git version check failed.' }

    foreach ($program in @('psql.exe', 'pg_isready.exe')) {
        if (-not (Test-Path -LiteralPath (Join-Path $postgresBin $program))) {
            throw "PostgreSQL tool not found: $program"
        }
    }
    & (Join-Path $postgresBin 'psql.exe') --version
    if ($LASTEXITCODE -ne 0) { throw 'psql version check failed.' }
    & (Join-Path $postgresBin 'pg_isready.exe') -h localhost -p 5432
    if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL is not accepting connections on localhost:5432.' }

    Write-Output 'Tool checks passed. Database authentication and application execution are separate checks.'
}
finally {
    Pop-Location
}
