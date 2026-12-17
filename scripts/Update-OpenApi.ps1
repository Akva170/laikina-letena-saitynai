param([switch]$Check)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
$previous = $env:LAIKINA_UPDATE_OPENAPI
try {
    $env:LAIKINA_UPDATE_OPENAPI = if ($Check) { '0' } else { '1' }
    dotnet test LaikinaLetena.slnx --no-restore --filter FullyQualifiedName~OpenApiContractTests --logger 'console;verbosity=normal'
    if ($LASTEXITCODE -ne 0) { throw 'OpenAPI generavimas / patikra nesėkminga.' }
}
finally {
    $env:LAIKINA_UPDATE_OPENAPI = $previous
    Pop-Location
}
