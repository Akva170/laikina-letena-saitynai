[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$projectFile = Join-Path (Split-Path -Parent $PSScriptRoot) 'backend\LaikinaLetena.Api\LaikinaLetena.Api.csproj'
$databasePassword = Read-Host 'PostgreSQL laikina_letena_app slaptažodis' -AsSecureString
$loginPassword = Read-Host 'Vietinių bandymo paskyrų slaptažodis (bent 12 simbolių)' -AsSecureString
$databaseValue = [System.Net.NetworkCredential]::new('', $databasePassword).Password
$loginValue = [System.Net.NetworkCredential]::new('', $loginPassword).Password
if ($loginValue.Length -lt 12) { throw 'Bandymo paskyrų slaptažodis turi būti bent 12 simbolių.' }
$builder = [System.Data.Common.DbConnectionStringBuilder]::new()
$builder['Host'] = 'localhost'
$builder['Port'] = 5432
$builder['Database'] = 'laikina_letena'
$builder['Username'] = 'laikina_letena_app'
$builder['Password'] = $databaseValue
$values = @{
    'ConnectionStrings:ShelterDatabase' = $builder.ConnectionString
    'Seed:Password' = $loginValue
}
$values | ConvertTo-Json -Compress | dotnet user-secrets set --project $projectFile
if ($LASTEXITCODE -ne 0) { throw 'User Secrets įrašymas nepavyko.' }
$databaseValue = $null
$loginValue = $null
$values = $null
$builder.Clear()
Write-Output 'Vietinis DB ryšys ir bandymo paskyrų slaptažodis įrašyti į User Secrets. Git failai nekeisti.'
