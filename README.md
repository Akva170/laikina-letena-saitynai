# Laikina letena

## Vieša sistema — 2026-12-18

**[Atverti sistemą](https://laikina-letena-api-svn45.azurewebsites.net/animals)** · [Swagger](https://laikina-letena-api-svn45.azurewebsites.net/swagger) · [OpenAPI](https://laikina-letena-api-svn45.azurewebsites.net/openapi/v1.json).

React ir ASP.NET Core API publikuoti viename esamame Azure App Service F1, PostgreSQL liko esamas. Nauji mokami ištekliai nekurti. Vartotoja patvirtino bendrą talpinimą, nes Azure for Students regionų politika neleidžia Static Web Apps regionų. Įdiegta ir L2 login / 2FA konkurencijos pataisa. [Trumpa kriterijų patikra ir likę vartotojos veiksmai](docs/verification/published.md) · [Pakartojamas publikavimas](docs/deployment/frontend.md).

Nauja patikra: 88/88 backend, 9/9 kliento testų; lint, formatas ir build sėkmingi; 10 viešos naršyklės / HTTP patikrų, 0 netikėtų 5xx ir 0 JS klaidų. Tai nepakeičia vartotojos rolių / authenticator / Postman priėmimo. Galutinė akademinė ataskaita atidėta. Toliau datuoti įrašai išsaugo ankstesnę etapų eigą.

## Dabartinis LAB 3 darbas, 2026-12-18

Vietinė `lab3` šaka iš patikrinto `515199f`. Sutvarkyta L2 login / 2FA lenktyninė būsena, po penkių maketų vizualinės krypties patvirtinimo įgyvendintas React / TypeScript strict klientas: trijų objektų CRUD, filtrai, puslapiai, hierarchija, trys rolės, registracija / login / logout / refresh, naudotojų rolės ir TOTP / atsarginiai kodai. Žetonai tik atmintyje; reload reikalauja naujo login. Ankstesnės etapų būsenos žemiau yra istoriniai įrašai.

[Kliento paleidimas ir struktūra](frontend/README.md) · [L3 kriterijų / tikrų įrodymų matrica](docs/verification/lab3.md) · [30 rankinės patikros ir ekranvaizdžių žingsnių](docs/verification/lab3-manual.md) · [Patvirtinti maketai](docs/wireframes/lab3/index.html).

Šis skyrius aprašo ankstesnį vietinį L3 įgyvendinimą. Publikavimo rezultatas ir dabartinės priėmimo ribos pateikti šio README pradžioje; [diegimo instrukcija](docs/deployment/frontend.md).

„Laikina letena“ - projektuojama gyvūnų katalogo ir laikinos globos paraiškų sistema SAITYNŲ moduliui. Jos uždavinys - susieti prieglaudų informaciją apie globos ieškančius gyvūnus su žmonių paraiškomis ir aiškia jų nagrinėjimo eiga. Globėjas randa gyvūną ir pateikia paraišką, prieglaudos darbuotojas ją nagrinėja, administratorius valdo prieglaudas ir darbuotojų priskyrimus.

## LAB 0 rezultatas

- [Projekto aprašas](docs/lab0/project-description.md) ir [3 puslapių PDF](docs/lab0/project-description.pdf).
- [Atnaujinta tikro diegimo UML diagrama](docs/architecture/deployment.svg) ir [redaguojamas diagrams.net modelis](docs/architecture/deployment.drawio); pradinis L0 aprašas išsaugotas atskirai.
- [L0-01 patikra ir likę punktai](docs/verification/lab0.md).
- [Vietinės aplinkos faktai](docs/architecture/environment.md).

![Diegimas į Azure](docs/architecture/deployment.svg)

Pagrindiniai objektai: `Shelter` → `Animal` → `FosterApplication`, ryšiai 1:N → 1:N. Naudotojas yra atskira tapatybės esybė. Tema ir objektai dar nesuderinti su dėstytoju (L0-02).

## Technologijos ir etapai

LAB 1 realizuotas C# / ASP.NET Core 10 REST API su Entity Framework Core ir PostgreSQL; LAB 2 papildė jį JWT autentifikavimu ir autorizacija (`lab2` šaka). React su TypeScript, Vite ir CSS numatytas LAB 3. LAB 1 veikia vietoje. Nuo LAB 2 backend ir DB talpinami Microsoft Azure (Azure for Students, Denmark East): App Service `laikina-letena-api-svn45` ir PostgreSQL 18 Flexible Server; kodą diegia GitHub Actions. Ištekliai, konfigūracija, migracijos ir kaina – [docs/deployment/azure.md](docs/deployment/azure.md).

Įrankių patikra, vykdoma prireikus iš PowerShell:

```powershell
& 'C:\AI-Workspace\Projects\laikina-letena-saitynai\scripts\Test-Environment.ps1'
```

Tai įrankių ir DB pasiekiamumo patikra. Programos komandos pateiktos toliau.

## LAB 1 paleidimas

Komandos vykdomos PowerShell iš repository šaknies. Reikia .NET SDK 10.0.405 su runtime 10.0.16 (global.json; saugos pataisa CVE-2026-128145), veikiančio PostgreSQL 18 serverio ir vietinės `laikina_letena` DB su naudotoju `laikina_letena_app`. Programos inicializacija nekuria DB ar PostgreSQL paskyros. Paketų versijos fiksuotos csproj ir packages.lock.json: EF Core / ASP.NET Core paketai 10.0.16, tiesiogiai fiksuotas `Microsoft.Bcl.Cryptography` 10.0.16, Npgsql EF provider 10.0.3.

**Vykdyti kartą naujoje vietinėje aplinkoje:**

```powershell
Set-Location 'C:\AI-Workspace\Projects\laikina-letena-saitynai'
dotnet restore LaikinaLetena.slnx --locked-mode
& .\scripts\Set-LocalDatabaseConnection.ps1
```

Skriptas paprašo dviejų skirtingos paskirties slaptažodžių: esamo PostgreSQL naudotojo slaptažodžio ir bent 12 simbolių vietinių demonstracinių paskyrų slaptažodžio. Jie išsaugomi .NET User Secrets (`laikina-letena-local`), o ne Git. Sėkmės pranešimas rodomas tame pačiame PowerShell lange. Dabartiniame kompiuteryje šis žingsnis jau atliktas, todėl jo kartoti nereikia. User Secrets yra vietinio kūrimo saugykla, ne debesijos paslapčių saugojimo sprendimas.

**LAB 2: vykdyti kartą, jei User Secrets dar nėra `Jwt:SigningKey`** (reikšmė nerodoma ir į Git nepatenka):

```powershell
$bytes = New-Object byte[] 64
$rng = [Security.Cryptography.RandomNumberGenerator]::Create(); $rng.GetBytes($bytes); $rng.Dispose()
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($bytes)) --project backend/LaikinaLetena.Api | Out-Null
Remove-Variable bytes, rng
```

Be šio rakto (ar esant trumpesniam nei 256 bitai) API nepasileidžia. Pakeitus raktą anksčiau išduoti access JWT nebegalioja; refresh tokenai lieka galioti.

**Vykdyti kartą po pradinio sukonfigūravimo:**

```powershell
dotnet run --project backend/LaikinaLetena.Api --launch-profile http -- --inspect-db
dotnet run --project backend/LaikinaLetena.Api --launch-profile http -- --initialize-db
```

Pirma komanda tikrina autentifikuotą ryšį ir išvardija lentelių pavadinimus. Antra pritaiko migracijas `lab1` schemai (įskaitant LAB 2 `AddAuthSessions`) ir tuščiai schemai įkelia pradinius duomenis: 5 prieglaudas, 10 gyvūnų, 5 paraiškas, 5 paskyras. Ji atsisako veikti kitoje DB arba ne vietiniame serveryje ir sustoja radusi nesusietas `lab1` lenteles. Pakartotinė inicializacija duomenų nedubliuoja. Jau sukurtų paskyrų slaptažodžių neperrašo; vien pakeitus Seed:Password esamų paskyrų slaptažodis nepasikeičia. Esama projekto schema jau inicializuota.

**Vykdyti programos paleidimui:**

```powershell
dotnet run --project backend/LaikinaLetena.Api --launch-profile http
```

API: `http://localhost:5123`. Swagger UI: **`http://localhost:5123/swagger`**. Proceso patikra: `/health`, DB / migracijų parengtis: `/health/ready`, gyvas OpenAPI: `/openapi/v1.json`. Stabdymas – Ctrl+C tame pačiame lange. Swagger skirtas API užklausoms; React naudotojo sąsaja numatyta LAB 3. `/` nėra programos puslapis.

Swagger lange išskleisti metodą, spausti **Try it out**, užpildyti laukus ir **Execute**. Apsaugotiems metodams pirmiausia atlikti `POST /api/auth/login`, nukopijuoti tik `accessToken` reikšmę ir įvesti per **Authorize**, be `Bearer` priešdėlio. Pasibaigus 15 min. naujas access tokenas gaunamas per `POST /api/auth/refresh` be slaptažodžio. Detalūs [Swagger žingsniai ir ekranvaizdžiai](docs/openapi/README.md#swagger-demonstracija), [Postman importavimas ir vykdymas](tests/api/README.md#postman-naudojimas).

## API ir vietinės paskyros

- [API sutartis](docs/contracts/api-contract.md): DTO, filtrai, PATCH, būsenos ir klaidos.
- [LAB 2 auth sutartis](docs/contracts/auth-contract.md): JWT claims, refresh rotacija, logout, rolių priskyrimas.
- [Skaitomas API aprašas ir pavyzdžiai](docs/openapi/README.md), [OpenAPI JSON eksportas](docs/openapi/lab1.openapi.json), [api-spec.yaml](api-spec.yaml).
- [92 užklausų rinkinys ir naudojimas](tests/api/README.md).
- [L1-01–L1-10 patikros ir išsaugojimo istorija](docs/verification/lab1.md), [L2-01–L2-04 patikros](docs/verification/lab2.md).

| Prisijungimo el. paštas | Rolė | Apimtis |
|---|---|---|
| admin@example.test | administrator | Visos prieglaudos; galioja būsenų ir ryšių apribojimai |
| kaunas@example.test | shelterStaff | Kauno prieglauda |
| vilnius@example.test | shelterStaff | Vilniaus prieglauda |
| caregiver1@example.test | caregiver | Savo paraiškos |
| caregiver2@example.test | caregiver | Savo paraiškos |

Visoms paskyroms pradinio kūrimo metu naudojamas lokaliai įvestas demonstracinis slaptažodis. Duomenys sintetiniai. Nuotraukų URL yra modelio pavyzdžiai; vaizdų failai šiame etape neteikiami.

LAB 2: `POST /api/auth/register` sukuria tik caregiver paskyrą; įjungus 2FA login reikalauja ir programėlės kodo; `POST /api/auth/login` grąžina 15 min. Bearer JWT (`sub`, `role`, `sid`) ir 7 d. refresh tokeną; `POST /api/auth/refresh` rotuoja porą be slaptažodžio; `POST /api/auth/logout` iškart atšaukia dabartinę sesiją; `GET /api/auth/me` grąžina profilį. Administratorius per `GET /api/users` ir `PATCH /api/users/{id}/role` priskiria darbuotojus prieglaudoms. Vieši yra prieglaudų ir gyvūnų GET, paraiškoms bei rašymui tikrinama rolė ir savininkas. Išsamiai: [auth sutartis](docs/contracts/auth-contract.md). Paleidimas ne Development režimu sustabdomas. Viešas API publikavimas neatliktas.

## Patikros

**Vykdyti pakeitus kodą:**

```powershell
dotnet build LaikinaLetena.slnx --configuration Release --no-restore
dotnet format LaikinaLetena.slnx --no-restore --verify-no-changes
dotnet test LaikinaLetena.slnx --no-restore --logger 'console;verbosity=minimal'
```

Testams reikia tos pačios vietinės DB prieigos per User Secrets ir teisės kurti schemas. Kiekviena integracinė patikra sukuria unikalią `lab1_test_<GUID>` schemą, joje vykdo visų migracijų SQL ir seed. JWT raktas testams generuojamas atsitiktinai kiekvienam paleidimui; User Secrets rakto testams nereikia. Migracijos fiksuota `lab1` vardų sritis pakeičiama tik testinės schemos vardu. Baigus pašalinama tik to bandymo schema; darbinė `lab1` schema nekeičiama. Sutrikus testų procesui schema gali likti – bendro schemų šalinimo komandos nėra.

Visą HTTP rinkinį galima tikrinti atskirai, nepaleidus API kitame lange:

```powershell
dotnet test LaikinaLetena.slnx --no-restore --filter FullyQualifiedName~ApiCollectionTests --logger 'console;verbosity=normal'
```

Ši patikra naudoja tikrą Kestrel loopback adresą su automatiniu portu ir tikrą PostgreSQL. Ji pakartoja rinkinio HTTP užklausas, tikrina statusus, medijos tipus, kūnus pagal gyvą kontraktą, Location, tuščius 204, kintamųjų perėmimą ir visų 31 OpenAPI operacijos padengimą. Atskiras theory variantas vykdo 5 pasiruošimo ir 17 demonstracijos užklausų. Postman JavaScript variklis joje nevykdomas. Likę HTTP testai naudoja ASP.NET Core TestServer su tikra PostgreSQL baze; DB konkurencijos pakaitalas atmintyje nenaudojamas.

## Diagramos redagavimas

`deployment.drawio` yra nesuspaustas XML modelis diagrams.net įrankiui. Jį galima atidaryti naršyklėje per diagrams.net „Device“ / „Open From Device“; naujo įrankio diegti nereikia. Eksportas `deployment.svg` pateikiamas tiesioginei peržiūrai. Pakeitus modelį eksportą ir PDF reikia atnaujinti kartu. Modelyje nėra paslapčių ar tiekėjo prisijungimų.


## L1 užbaigimo būsena, 2026-12-17

**Parengta rankinei patikrai.** 52/52 automatiniai testai sėkmingi; locked restore, Release build ir formato patikra sėkmingi. Build: 0 klaidų, 2 NU1903 įspėjimai dėl esamos tranzityvios Microsoft.Bcl.Cryptography 10.0.2 priklausomybės. [Šviežia L1 įrodymų matrica](docs/verification/lab1.md).

Gyvas OpenAPI, Swagger, JSON eksportas ir šaknies YAML remiasi tais pačiais kodo metaduomenimis. Eksportams atnaujinti vykdyti:

~~~powershell
& .\scripts\Update-OpenApi.ps1
~~~

Tik atitikčiai tikrinti vykdyti:

~~~powershell
& .\scripts\Update-OpenApi.ps1 -Check
~~~

Pakartojamai vietinei demonstracijai vykdyti:

~~~powershell
& .\scripts\Invoke-Lab1Demo.ps1 -DelayMs 850
~~~

Tikras .NET Kestrel HTTP scenarijus pamatuotas 14,933 s (17 užklausų, 16 tarpų po 850 ms); setup/login 0,777 s atskirai. Postman JavaScript / vartotojos Runner vykdymas patvirtinti: 283/283, DEMO 132/132 ir 15,430 s. Bendras L1 priėmimas bei rankinių įrašų sutvarkymas sekami atskirai. [Detalūs rankiniai žingsniai, JSON ir kadrai](C:/AI-Workspace/Outputs/laikina-letena/L1_Patikra_ir_ekranvaizdziu_instrukcija.md). Trumpas Postman pasirinkimas: tik 5 [SETUP] ir 17 [DEMO]; visas regresinis pasirinkimas – visos 50 užklausų.

LAB 2, React, Docker, publikavimas ir galutinė ataskaita nepradėti. L1 pakeitimai parengti vienam vietiniam commit pagal vartotojos 2026-12-17 leidimą. Push į šį leidimą neįeina.


## Vartotojos Postman rezultatai, 2026-12-17

Tikras Postman Desktop 12.41.3 JavaScript / GUI vykdymas patvirtintas vartotojos pateiktais ekranvaizdžiais. Visas L1 rinkinys: 283/283 assertions sėkmingi, Failed=0, Errors=0, Skipped=0, bendra Runner trukmė 10,985 s. Trumpas 5 SETUP + 17 DEMO pasirinkimas: 132/132 assertions sėkmingi, Failed=0, Errors=0, Skipped=0; bendra Runner trukmė 22,179 s. Paskutinio DEMO testo parodyta matuojamos dalies trukmė **15430 ms (15,430 s)**, setup/login neįeina; Delay=850 ms. Tai tikras Postman matavimas, atskiras nuo ankstesnio .NET Stopwatch 14933,4 ms rezultato. Apytikslės 15 s demonstracijos reikalavimas patvirtintas.

Ankstesni nepilni pasirinkimai su praleistomis priklausomomis užklausomis buvo nesėkmingi; jų 400/405 ir 401 rezultatai nelaikomi sėkme. Galutinis teisingas pasirinkimas praėjo visas patikras. Paskutinės sukurtos demonstracijos prieglaudos DELETE /api/shelters/10 grąžino 204, patikrintas tuščias kūnas ir Content-Type nebuvimas. Tai nepatvirtina atskirai Swagger sukurtų rankinių įrašų sutvarkymo.

Ekranvaizdžiai (vartotojos pateikti, ne sugeneruoti): [42-postman-full-run.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/42-postman-full-run.png), [43-postman-demo-run.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/43-postman-demo-run.png), [44-postman-demo-time.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/44-postman-demo-time.png).

Postman vykdymo ir demonstracijos spraga uždaryta. Rankinių Swagger bandymų įrašų sutvarkymas, bendras vartotojos L1 priėmimas, temos patvirtinimas / gynimas / pateikimas ir atskirai autorizuojamas Git išsaugojimas lieka atskiri punktai. Kodas, Word/PDF, L2 ir Git istorija šiuo rezultatų įrašu nekeičiami.

## L2 būsena, 2026-12-17

**Parengta rankinei patikrai** (lab2 šaka iš `361f455`, neišsaugota commit). Ankstesnis NU1903 įspėjimas pašalintas: pažeidžiamų paketų nėra, Release build 0 įspėjimų / 0 klaidų, formatas tvarkingas, 66/66 testai, OpenAPI 19 kelių / 28 operacijos atitinka eksportus. Darbinėje DB pritaikyta papildoma `AddAuthSessions` migracija (prieš tai `lab1` atsarginė kopija); esami duomenys nepakito. Tikras HTTP scenarijus su darbine DB: 28/28, be 5xx. Papildomai 2026-12-18 realizuotas neprivalomas TOTP 2FA (`/api/auth/two-factor/setup|enable|disable`, login su `twoFactorCode` / `recoveryCode`, vienkartiniai kodai, užraktas po 5 klaidų): 77/77 testai, OpenAPI 22 keliai / 31 operacija, Postman 92 užklausos, darbinėje DB pritaikyta `AddTwoFactor`, tikras 2FA HTTP 25/25. Tikras Postman JavaScript L2 / 2FA vykdymas ir vartotojos rankinis priėmimas dar laukia: [L2 patikra](docs/verification/lab2.md), [rankiniai žingsniai](C:/AI-Workspace/Outputs/laikina-letena/L2_Patikra_ir_ekranvaizdziu_instrukcija.md). React, publikavimas ir galutinė ataskaita nepradėti.
