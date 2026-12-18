<#
.SYNOPSIS
  Builds React and the API into one App Service deployment directory. Does not deploy or change Git.
.DESCRIPTION
  Requires restored .NET packages and frontend dependencies (npm ci). No secrets are read.
  The production client uses the current origin; development retains the local API default.
#>
[CmdletBinding()]
param([Parameter(Mandatory = $true)][string] $OutputDirectory)
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outputPath = [IO.Path]::GetFullPath($OutputDirectory)
if ((Test-Path -LiteralPath $outputPath) -and (Get-ChildItem -LiteralPath $outputPath -Force | Select-Object -First 1)) {
    throw 'OutputDirectory must be new or empty; existing files will not be overwritten.'
}
New-Item -ItemType Directory -Force -Path $outputPath | Out-Null
$previousApiUrl = $env:VITE_API_URL
try {
    # Do not embed an inherited development API URL in the production bundle.
    $env:VITE_API_URL = ''
    Push-Location (Join-Path $repo 'frontend')
    try {
        & npm run build
        if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed.' }
    } finally { Pop-Location }
    & dotnet publish (Join-Path $repo 'backend/LaikinaLetena.Api') -c Release --no-restore -o $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }
    $webRoot = Join-Path $outputPath 'wwwroot'
    New-Item -ItemType Directory -Force -Path $webRoot | Out-Null
    Get-ChildItem (Join-Path $repo 'frontend/dist') | Where-Object { $_.Name -ne 'staticwebapp.config.json' } |
        Copy-Item -Destination $webRoot -Recurse
    Write-Host "Combined App Service package ready: $outputPath"
} finally {
    $env:VITE_API_URL = $previousApiUrl
}
