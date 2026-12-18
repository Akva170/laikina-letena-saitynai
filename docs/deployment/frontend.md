# React ir API publikavimas Azure App Service

2026-12-18. **Publikuota.** Sistema: https://laikina-letena-api-svn45.azurewebsites.net/animals; API tuo pačiu origin, Swagger `/swagger`. Vienas App Service F1 aptarnauja React `wwwroot` failus ir ASP.NET Core API. PostgreSQL išteklius ir DB schema nepakeisti. Galutinė akademinė ataskaita nerengiama.

## Patvirtintas sprendimas

Vartotoja patvirtino bendrą talpinimą esamame App Service, kai patikra nustatė, kad Azure for Students leidžiami regionai nesutampa su Static Web Apps regionais. Static Web Apps išteklius nekurtas; politika nekeista. Naujo serverio, Docker, domeno ar mokamo plano nereikia. Papildomas frontend išteklių mokestis neatsirado; esama PostgreSQL kainodara / kreditai išlieka atskiri.

Klientas produkcijoje pagal nutylėjimą kreipiasi į `window.location.origin`; Development išlaiko `http://localhost:5123`. `VITE_API_URL` yra tik pasirenkamas viešas URL, ne paslaptis. Bendro paketo build pašalina paveldėtą API URL tik savo proceso aplinkoje ir po darbo jį atkuria. Cookies nepridėti; žetonai lieka tik atmintyje. Produkcijai naujos CORS taisyklės nereikėjo; vietinių klientų exact-origin taisyklės išsaugotos.

`Program.cs` aptarnauja tik `wwwroot` failus ir žinomų React maršrutų fallback. `/api/*`, `/assets/*`, `/health/*` neperrašomi į HTML; neteisingi API / failų keliai lieka 404. `index.html` gauna `Cache-Control: no-cache`. JS, CSS, SVG ir šriftai pasiekiami per HTTPS.

## Atliktas diegimas ir patikra

- Bendras ZIP parengtas nauju `scripts/azure/Build-WebPackage.ps1`; įkeltas `az webapp deploy --type zip` į esamą `laikina-letena-api-svn45`.
- Deployment `8762d350-dee9-4dde-9854-a1603254c2bf`, status 4, active=true.
- ZIP SHA-256: `4D41B660C4C25E9B07D6E2507F9D52419AB67074977F4ED8C3377B2E295DE64A`.
- 88/88 backend, 9/9 kliento testų, lint / formatas / TypeScript / build sėkmingi; 9 vietinių maršrutų ir 10 viešų read-only browser/HTTP patikrų. 31 OpenAPI operacija; 0 netikėtų 5xx ir JS klaidų. [Trumpa priėmimo patikra](../verification/published.md).
- DB, JWT paslaptis ir Data Protection raktai nekeisti, migracijų nebuvo. Slaptų reikšmių į paketą ar Git neįtraukta.
- Įrodymai ir paketas: `C:/AI-Workspace/Outputs/laikina-letena/publish-2026-12-18/`. Darbui naudotas vietinis `lab3` variantas; Git commit / push tik atskirai autorizavus.

## Pakartojamas build ir diegimas

**Dabar nekartoti: šis diegimas jau atliktas.** Toliau komandos skirtos būsimiems kodo pakeitimams, tik turint atitinkamą leidimą publikuoti. Vykdyti saugyklos šaknyje, prisijungus prie tinkamos Azure prenumeratos. Naujas paketo katalogas būtinas, esamas turinys neperrašomas.

```powershell
npm --prefix frontend ci
dotnet restore LaikinaLetena.slnx --locked-mode
dotnet test LaikinaLetena.slnx -c Release --no-restore

$packageRoot = Join-Path $PWD ('.local/publish-' + [Guid]::NewGuid().ToString('N'))
.\scripts\azure\Build-WebPackage.ps1 -OutputDirectory $packageRoot
Compress-Archive -Path (Join-Path $packageRoot '*') -DestinationPath ($packageRoot + '.zip')
```

**Publikavimo komanda pakeičia tikslinės programos failus ir ją perkrauna.** Ji taikoma tik esamam projekto App Service; prieš vykdant visos ankstesnės komandos turi būti sėkmingos. DB ir paslapčių parengimo skripto `Deploy-Azure.ps1` pakartotinai vykdyti nereikia.

```powershell
& 'C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin\az.cmd' webapp deploy `
    -g rg-laikina-letena -n laikina-letena-api-svn45 `
    --src-path ($packageRoot + '.zip') --type zip --clean true --restart true
```

Bendra GitHub Actions eiga parengta `.github/workflows/azure-api.yml`: Node 24, npm ci / lint / test / build, .NET build / PostgreSQL testai, bendras publish. `lab3` įtraukta į filtrus. Ji gali diegti tik kai failas ir kodas realiai yra GitHub; šis pirmas bendras diegimas vyko tiesiogiai CLI. Jau parengti GitHub secret `AZURE_WEBAPP_PUBLISH_PROFILE` ir variable `AZURE_WEBAPP_NAME` naudojami nekeičiat jų reikšmių; profilio į Git nekelti. Nepushinti senos laboratorinio etapo šakos vien dėl pakartotinio publikavimo.

Oficialūs šaltiniai: [ASP.NET Core statiniai failai](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/map-static-files), [az webapp deploy](https://learn.microsoft.com/en-us/cli/azure/webapp#az-webapp-deploy). Bendra vieno origin architektūra nekeičia REST API ar frontend kriterijų apimties.
