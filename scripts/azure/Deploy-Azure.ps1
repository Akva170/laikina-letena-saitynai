<#
.SYNOPSIS
  Creates (idempotently) the Azure resources for the Laikina letena API and copies the local lab1 schema.

.DESCRIPTION
  Resources: resource group, PostgreSQL Flexible Server (Burstable B1ms), database laikina_letena,
  least-privilege application role, Linux App Service plan + Web App (.NET 10).
  Secrets (DB admin / app passwords, JWT signing key) are generated here, never printed, and stored only in
  .local\azure.secrets.xml (DPAPI-encrypted for the current Windows user; .local is git-ignored).
  Code is deployed by GitHub Actions (.github/workflows/azure-api.yml); this script writes the publish profile
  to .local\publish-profile.xml for the repository secret AZURE_WEBAPP_PUBLISH_PROFILE.

  Prerequisites: az login (Azure for Students subscription), local PostgreSQL 18 client tools, local DB credentials
  in User Secrets 'laikina-letena-local'.
#>
[CmdletBinding()]
param(
    # Defaults match the deployed environment, so a plain run (e.g. "Run with PowerShell") asks for nothing.
    [string] $Location = 'denmarkeast',
    [ValidatePattern('^[a-z0-9]{3,8}$')] [string] $Suffix = 'svn45',
    [string] $ResourceGroup = 'rg-laikina-letena',
    [string] $PostgresVersion = '18',
    [ValidateSet('F1', 'B1')] [string] $AppSku = 'F1',
    [switch] $SkipDataCopy
)
# Windows PowerShell 5.1 turns any native stderr line into an error record; native results are judged by exit codes.
$ErrorActionPreference = 'Continue'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$az = 'C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin\az.cmd'
$pgBin = 'C:\Program Files\PostgreSQL\18\bin'
$pgServer = "laikina-letena-pg-$Suffix"
$appName = "laikina-letena-api-$Suffix"
$plan = 'plan-laikina-letena'
$adminUser = 'llAdmin'
$appRole = 'laikina_letena_app'
$localDir = Join-Path $repo '.local'
$secretsFile = Join-Path $localDir 'azure.secrets.xml'
$work = Join-Path ([IO.Path]::GetTempPath()) ("ll-azure-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $localDir, $work -ErrorAction Stop | Out-Null

function Invoke-Az {
    # Output is suppressed unless a query result is requested, so secrets passed via files never echo back.
    param([Parameter(ValueFromRemainingArguments)] [string[]] $Arguments)
    $result = & $az @Arguments
    if ($LASTEXITCODE -ne 0) { throw "az $($Arguments[0..2] -join ' ') nepavyko (exit $LASTEXITCODE)." }
    return $result
}
function New-Secret([int] $Bytes, [switch] $Url) {
    $buffer = New-Object byte[] $Bytes
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); $rng.GetBytes($buffer); $rng.Dispose()
    $value = [Convert]::ToBase64String($buffer)
    if ($Url) { $value = $value.TrimEnd('=').Replace('+', 'A').Replace('/', 'b') }
    return $value
}
function Get-Plain([Security.SecureString] $Secure) {
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}

try {
    $account = Invoke-Az account show --query '{name:name, state:state}' --output json | ConvertFrom-Json
    Write-Host "Prenumerata: $($account.name) ($($account.state))"

    # 1. Secrets: reuse on re-runs so the deployed app keeps working.
    if (Test-Path $secretsFile) { $secrets = Import-Clixml $secretsFile -ErrorAction Stop }
    else {
        $secrets = [ordered]@{
            PgAdminPassword = ConvertTo-SecureString ('Aa1-' + (New-Secret 24 -Url)) -AsPlainText -Force
            AppDbPassword   = ConvertTo-SecureString ('Aa1-' + (New-Secret 24 -Url)) -AsPlainText -Force
            JwtSigningKey   = ConvertTo-SecureString (New-Secret 64) -AsPlainText -Force
        }
        $secrets | Export-Clixml $secretsFile -ErrorAction Stop
        Write-Host "Sugeneruotos slaptos reikšmės išsaugotos (DPAPI): $secretsFile"
    }
    $pgAdminPassword = Get-Plain $secrets.PgAdminPassword
    $appDbPassword = Get-Plain $secrets.AppDbPassword

    # 2. Resource group and PostgreSQL Flexible Server.
    # The group's own location is only metadata; an existing group is reused as is.
    if ((& $az group exists --name $ResourceGroup) -ne 'true') { Invoke-Az group create --name $ResourceGroup --location $Location --output none }
    $myIp = (Invoke-RestMethod -Uri 'https://api.ipify.org' -TimeoutSec 15 -ErrorAction Stop).Trim()
    $existing = & $az postgres flexible-server show --resource-group $ResourceGroup --name $pgServer --query name --output tsv 2>$null
    if (-not $existing) {
        Write-Host "Kuriamas PostgreSQL serveris $pgServer (gali užtrukti 5–10 min.)..."
        Invoke-Az postgres flexible-server create --resource-group $ResourceGroup --name $pgServer --location $Location `
            --tier Burstable --sku-name Standard_B1ms --storage-size 32 --version $PostgresVersion `
            --admin-user $adminUser --admin-password $pgAdminPassword --public-access $myIp `
            --zonal-resiliency Disabled --backup-retention 7 --yes --output none
    }
    # Azure services (App Service outbound) only; plus the current client IP for the data copy.
    Invoke-Az postgres flexible-server firewall-rule create --resource-group $ResourceGroup --server-name $pgServer `
        --name AllowAzureServices --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0 --output none
    Invoke-Az postgres flexible-server firewall-rule create --resource-group $ResourceGroup --server-name $pgServer `
        --name ClientDeployIp --start-ip-address $myIp --end-ip-address $myIp --output none
    $dbExists = & $az postgres flexible-server db show --resource-group $ResourceGroup --server-name $pgServer --name laikina_letena --query name --output tsv 2>$null
    if (-not $dbExists) {
        Invoke-Az postgres flexible-server db create --resource-group $ResourceGroup --server-name $pgServer --name laikina_letena --output none
    }
    $pgHost = "$pgServer.postgres.database.azure.com"

    # 3. Copy the local lab1 schema (structure, data, EF migration history). Only into an empty target.
    $env:PGSSLMODE = 'require'
    $env:PGPASSWORD = $pgAdminPassword
    $remote = @('-h', $pgHost, '-U', $adminUser, '-d', 'laikina_letena', '-X', '-q', '-v', 'ON_ERROR_STOP=1')
    $hasSchema = (& "$pgBin\psql.exe" @remote -A -t -c "SELECT to_regclass('lab1.shelters') IS NOT NULL" | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Nepavyko prisijungti prie Azure PostgreSQL.' }
    if ($SkipDataCopy) { Write-Host 'Duomenų kopijavimas praleistas (-SkipDataCopy).' }
    elseif ($hasSchema -eq 't') { Write-Host 'Azure DB jau turi lab1 schemą – kopija nekartojama, duomenys neliečiami.' }
    else {
        $userSecrets = Get-Content "$env:APPDATA\Microsoft\UserSecrets\laikina-letena-local\secrets.json" -Raw -ErrorAction Stop | ConvertFrom-Json
        $local = @{}
        foreach ($part in $userSecrets.'ConnectionStrings:ShelterDatabase'.Split(';')) { if ($part -match '^\s*([^=]+)=(.*)$') { $local[$matches[1].Trim().ToLowerInvariant()] = $matches[2] } }
        $dump = Join-Path $work 'lab1.dump'
        $env:PGSSLMODE = 'prefer'; $env:PGPASSWORD = $local['password']
        & "$pgBin\pg_dump.exe" -h $local['host'] -U $local['username'] -d $local['database'] -n lab1 -Fc --no-owner --no-privileges -f $dump
        if ($LASTEXITCODE -ne 0) { throw 'pg_dump nepavyko.' }
        $env:PGSSLMODE = 'require'; $env:PGPASSWORD = $pgAdminPassword
        & "$pgBin\pg_restore.exe" -h $pgHost -U $adminUser -d laikina_letena --no-owner --no-privileges --exit-on-error $dump
        if ($LASTEXITCODE -ne 0) { throw 'pg_restore nepavyko.' }
        Write-Host 'Vietinė lab1 schema nukopijuota į Azure.'
    }

    # 4. Least-privilege application role: data access only, no DDL.
    $env:APP_DB_PASSWORD = $appDbPassword
    $roleSql = Join-Path $work 'role.sql'
    @"
\getenv app_password APP_DB_PASSWORD
SELECT format('CREATE ROLE $appRole LOGIN PASSWORD %L', :'app_password') WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = '$appRole') \gexec
SELECT format('ALTER ROLE $appRole PASSWORD %L', :'app_password') \gexec
GRANT CONNECT ON DATABASE laikina_letena TO $appRole;
GRANT USAGE ON SCHEMA lab1 TO $appRole;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA lab1 TO $appRole;
GRANT USAGE, SELECT, UPDATE ON ALL SEQUENCES IN SCHEMA lab1 TO $appRole;
ALTER DEFAULT PRIVILEGES IN SCHEMA lab1 GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO $appRole;
ALTER DEFAULT PRIVILEGES IN SCHEMA lab1 GRANT USAGE, SELECT, UPDATE ON SEQUENCES TO $appRole;
"@ | Set-Content $roleSql -Encoding ascii
    & "$pgBin\psql.exe" @remote -f $roleSql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Programos rolės sukūrimas nepavyko.' }
    Remove-Item Env:APP_DB_PASSWORD
    # Via a file: Windows PowerShell 5.1 strips the inner double quotes of native arguments.
    $auditSql = Join-Path $work 'audit.sql'
    'SELECT (SELECT count(*) FROM lab1.shelters), (SELECT count(*) FROM lab1.animals), (SELECT count(*) FROM lab1.foster_applications), (SELECT count(*) FROM lab1.actors), (SELECT count(*) FROM lab1."__EFMigrationsHistory");' | Set-Content $auditSql -Encoding ascii
    $audit = & "$pgBin\psql.exe" @remote -A -t -F ' / ' -f $auditSql
    Write-Host "Azure DB: prieglaudos / gyvūnai / paraiškos / paskyros / migracijos = $audit"

    # 5. App Service (Linux, .NET 10) with settings; secrets go through a temporary file, not the command line.
    Invoke-Az appservice plan create --resource-group $ResourceGroup --name $plan --location $Location --is-linux --sku $AppSku --output none
    $appExists = & $az webapp show --resource-group $ResourceGroup --name $appName --query name --output tsv 2>$null
    if (-not $appExists) {
        Invoke-Az webapp create --resource-group $ResourceGroup --plan $plan --name $appName --runtime 'DOTNETCORE:10.0' --output none
    }
    $publicUrl = "https://$appName.azurewebsites.net"
    $settingsFile = Join-Path $work 'settings.json'
    @(
        @{ name = 'ASPNETCORE_ENVIRONMENT'; value = 'Production'; slotSetting = $false }
        @{ name = 'PublicBaseUrl'; value = $publicUrl; slotSetting = $false }
        @{ name = 'Jwt__SigningKey'; value = (Get-Plain $secrets.JwtSigningKey); slotSetting = $false }
        @{ name = 'ConnectionStrings__ShelterDatabase'; value = "Host=$pgHost;Database=laikina_letena;Username=$appRole;Password=$appDbPassword;SSL Mode=Require"; slotSetting = $false }
    ) | ConvertTo-Json | ForEach-Object { [IO.File]::WriteAllText($settingsFile, $_, (New-Object Text.UTF8Encoding($false))) }
    Invoke-Az webapp config appsettings set --resource-group $ResourceGroup --name $appName --settings "@$settingsFile" --output none
    Invoke-Az webapp update --resource-group $ResourceGroup --name $appName --https-only true --output none
    Invoke-Az webapp config set --resource-group $ResourceGroup --name $appName --min-tls-version 1.2 --ftps-state Disabled --http20-enabled true --generic-configurations healthCheckPath=/health/ready --output none

    # 6. Publish profile for GitHub Actions (requires SCM basic publishing credentials).
    $appId = (Invoke-Az webapp show --resource-group $ResourceGroup --name $appName --query id --output tsv).Trim()
    Invoke-Az resource update --ids "$appId/basicPublishingCredentialsPolicies/scm" --set properties.allow=true --output none
    $publishProfileFile = Join-Path $localDir 'publish-profile.xml'
    Invoke-Az webapp deployment list-publishing-profiles --resource-group $ResourceGroup --name $appName --xml | Set-Content $publishProfileFile -Encoding utf8
    Write-Host "Publish profile (slaptas) išsaugotas: $publishProfileFile"
    Write-Host "Web App: $appName  URL: $publicUrl  Swagger: $publicUrl/swagger"
}
catch {
    $failed = $true
    Write-Host ''
    Write-Host ('KLAIDA: ' + $_.Exception.Message) -ForegroundColor Red
    Write-Host 'Jau sukurti ištekliai paliekami; scenarijų galima paleisti iš naujo – jis tęs nuo to, ko trūksta.'
}
finally {
    Remove-Item Env:PGPASSWORD, Env:PGSSLMODE, Env:APP_DB_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}

# A window opened by Explorer / "Run with PowerShell" stays open so the result or error can be read.
if (-not [Console]::IsOutputRedirected -and [Environment]::UserInteractive) { [void](Read-Host 'Paspausti Enter, kad langas užsidarytų') }
if ($failed) { exit 1 }
