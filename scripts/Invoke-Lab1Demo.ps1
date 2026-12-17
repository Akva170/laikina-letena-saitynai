param([ValidateRange(0,2000)][int]$DelayMs = 850)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
$previous = $env:LAIKINA_DEMO_DELAY_MS
try {
    $env:LAIKINA_DEMO_DELAY_MS = "$DelayMs"
    dotnet test LaikinaLetena.slnx --no-restore --filter 'FullyQualifiedName~ApiCollectionTests&DisplayName~True' --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE -ne 0) { throw 'Demonstracija nesėkminga; patikrinti visas užklausas.' }
}
finally {
    $env:LAIKINA_DEMO_DELAY_MS = $previous
    Pop-Location
}
