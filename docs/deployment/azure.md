# Diegimas į Azure

React sąsaja ir ASP.NET Core API veikia viename Linux App Service. React failai dedami į API `wwwroot`, todėl naršyklė kreipiasi į API tuo pačiu adresu. PostgreSQL veikia atskirame Azure serveryje.

| Išteklius | Pavadinimas / nustatymai |
|---|---|
| Resource group | `rg-laikina-letena` |
| App Service | `laikina-letena-api-svn45`, .NET 10, planas F1 |
| PostgreSQL Flexible Server | `laikina-letena-pg-svn45`, PostgreSQL 18, B1ms |
| DB ir schema | `laikina_letena`, `lab1` |
| Regionas | Denmark East |

[Sistema](https://laikina-letena-api-svn45.azurewebsites.net/animals) · [Swagger](https://laikina-letena-api-svn45.azurewebsites.net/swagger) · [DB parengtis](https://laikina-letena-api-svn45.azurewebsites.net/health/ready)

App Service konfigūracijoje saugomi DB ryšys, `Jwt__SigningKey` ir `PublicBaseUrl`. Reikalaujama HTTPS, DB ryšiui naudojamas TLS. Programos DB paskyra turi duomenų skaitymo bei keitimo teises; migracijoms naudojama atskira administratoriaus prieiga.

## GitHub Actions

`.github/workflows/azure-api.yml` surenka React, paleidžia backend testus su atskira PostgreSQL ir paruošia bendrą paketą. Diegimui naudojami:

- Actions secret `AZURE_WEBAPP_PUBLISH_PROFILE`;
- Actions variable `AZURE_WEBAPP_NAME`.

Publikavimo profilio ir App Service paslapčių saugykloje nėra. F1 planas po neveiklos užmigdo programą, todėl pirmas atsakymas gali būti lėtesnis. PostgreSQL kainodara atskira nuo App Service plano.

## Paketo parengimas

Reikia Node.js 24, .NET SDK, vietinio PostgreSQL testams ir Azure CLI.

**Vykdyti ruošiant naują paketą**, iš saugyklos šaknies:

```powershell
npm --prefix frontend ci
dotnet restore LaikinaLetena.slnx --locked-mode
dotnet test LaikinaLetena.slnx -c Release --no-restore

$packageRoot = Join-Path $PWD ('.local/publish-' + [Guid]::NewGuid().ToString('N'))
.\scripts\azure\Build-WebPackage.ps1 -OutputDirectory $packageRoot
Compress-Archive -Path (Join-Path $packageRoot '*') -DestinationPath ($packageRoot + '.zip')
```

**Vykdyti tik diegiant. Ši komanda pakeičia esamos programos failus ir ją perkrauna:**

```powershell
az webapp deploy -g rg-laikina-letena -n laikina-letena-api-svn45 --src-path ($packageRoot + '.zip') --type zip --clean true --restart true
```

Po diegimo patikrinti `/animals`, `/swagger` ir `/health/ready`. `scripts/azure/Deploy-Azure.ps1` skirtas pradiniam išteklių ir DB parengimui; įprastam kodo atnaujinimui jo vykdyti nereikia.
