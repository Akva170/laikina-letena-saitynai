# Laikina letena

„Laikina letena“ - projektuojama gyvūnų katalogo ir laikinos globos paraiškų sistema SAITYNŲ moduliui. Jos uždavinys - susieti prieglaudų informaciją apie globos ieškančius gyvūnus su žmonių paraiškomis ir aiškia jų nagrinėjimo eiga. Globėjas randa gyvūną ir pateikia paraišką, prieglaudos darbuotojas ją nagrinėja, administratorius valdo prieglaudas ir darbuotojų priskyrimus.

## LAB 0 rezultatas

- [Projekto aprašas](docs/lab0/project-description.md) ir [3 puslapių PDF](docs/lab0/project-description.pdf).
- [Numatoma UML deployment diagrama](docs/architecture/deployment.svg) ir [redaguojamas diagrams.net modelis](docs/architecture/deployment.drawio).
- [L0-01 patikra ir likę punktai](docs/verification/lab0.md).
- [Vietinės aplinkos faktai](docs/architecture/environment.md).

![Numatomas diegimas](docs/architecture/deployment.svg)

Pagrindiniai objektai: `Shelter` → `Animal` → `FosterApplication`, ryšiai 1:N → 1:N. Naudotojas yra atskira tapatybės esybė. Tema ir objektai dar nesuderinti su dėstytoju (L0-02).

## Technologijos ir etapai

LAB 1 realizuotas C# / ASP.NET Core 10 REST API su Entity Framework Core ir PostgreSQL. React su TypeScript, Vite ir CSS numatytas LAB 3. LAB 1 veikia vietoje; nuo LAB 2 rengiamas backend ir DB talpinimas, publikavimas atliekamas suderinus tiekėją ir leidimą. Debesijos tiekėjas dar nepasirinktas.

Įrankių patikra, vykdoma prireikus iš PowerShell:

```powershell
& 'C:\AI-Workspace\Projects\laikina-letena-saitynai\scripts\Test-Environment.ps1'
```

Tai įrankių ir DB pasiekiamumo patikra. Programos komandos pateiktos toliau.

## LAB 1 paleidimas

Komandos vykdomos PowerShell iš repository šaknies. Reikia .NET SDK 10.0.403 (global.json), veikiančio PostgreSQL 18 serverio ir vietinės `laikina_letena` DB su naudotoju `laikina_letena_app`. Programos inicializacija nekuria DB ar PostgreSQL paskyros. Paketų versijos fiksuotos csproj ir packages.lock.json: EF Core 10.0.14, Npgsql EF provider 10.0.3.

**Vykdyti kartą naujoje vietinėje aplinkoje:**

```powershell
Set-Location 'C:\AI-Workspace\Projects\laikina-letena-saitynai'
dotnet restore LaikinaLetena.slnx --locked-mode
& .\scripts\Set-LocalDatabaseConnection.ps1
```

Skriptas paprašo dviejų skirtingos paskirties slaptažodžių: esamo PostgreSQL naudotojo slaptažodžio ir bent 12 simbolių vietinių demonstracinių paskyrų slaptažodžio. Jie išsaugomi .NET User Secrets (`laikina-letena-local`), o ne Git. Sėkmės pranešimas rodomas tame pačiame PowerShell lange. Dabartiniame kompiuteryje šis žingsnis jau atliktas, todėl jo kartoti nereikia. User Secrets yra vietinio kūrimo saugykla, ne debesijos paslapčių saugojimo sprendimas.

**Vykdyti kartą po pradinio sukonfigūravimo:**

```powershell
dotnet run --project backend/LaikinaLetena.Api --launch-profile http -- --inspect-db
dotnet run --project backend/LaikinaLetena.Api --launch-profile http -- --initialize-db
```

Pirma komanda tikrina autentifikuotą ryšį ir išvardija lentelių pavadinimus. Antra pritaiko migracijas `lab1` schemai ir įkelia pradinius duomenis: 5 prieglaudas, 10 gyvūnų, 5 paraiškas, 5 paskyras. Ji atsisako veikti kitoje DB arba ne vietiniame serveryje ir sustoja radusi nesusietas `lab1` lenteles. Pakartotinė inicializacija duomenų nedubliuoja. Jau sukurtų paskyrų slaptažodžių neperrašo; vien pakeitus Seed:Password esamų paskyrų slaptažodis nepasikeičia. Esama projekto schema jau inicializuota.

**Vykdyti programos paleidimui:**

```powershell
dotnet run --project backend/LaikinaLetena.Api --launch-profile http
```

API: `http://localhost:5123`. Proceso patikra: `/health`, DB / migracijų parengtis: `/health/ready`, gyvas OpenAPI: `/openapi/v1.json`. Stabdymas – Ctrl+C tame pačiame lange. HTML sąsaja šiame etape nesukurta; `/` nėra programos puslapis.

## API ir vietinės paskyros

- [API sutartis](docs/contracts/api-contract.md): DTO, filtrai, PATCH, būsenos ir klaidos.
- [Skaitomas API aprašas ir pavyzdžiai](docs/openapi/README.md), [OpenAPI eksportas](docs/openapi/lab1.openapi.json).
- [40 užklausų rinkinys ir naudojimas](tests/api/README.md).
- [L1-01–L1-10 patikros ir išsaugojimo istorija](docs/verification/lab1.md).

| Prisijungimo el. paštas | Rolė | Apimtis |
|---|---|---|
| admin@example.test | administrator | Visos prieglaudos; galioja būsenų ir ryšių apribojimai |
| kaunas@example.test | shelterStaff | Kauno prieglauda |
| vilnius@example.test | shelterStaff | Vilniaus prieglauda |
| caregiver1@example.test | caregiver | Savo paraiškos |
| caregiver2@example.test | caregiver | Savo paraiškos |

Visoms paskyroms pradinio kūrimo metu naudojamas lokaliai įvestas demonstracinis slaptažodis. Duomenys sintetiniai. Nuotraukų URL yra modelio pavyzdžiai; vaizdų failai šiame etape neteikiami.

POST `/api/auth/login` grąžina 15 minučių Bearer JWT. Pasirašymo raktas laikomas proceso atmintyje ir pasikeičia paleidus iš naujo. Vieši yra prieglaudų ir gyvūnų GET, paraiškoms bei rašymui tikrinama rolė ir savininkas. Tai vietinė L1 autentifikacija: registracija, refresh, logout / tokenų atšaukimas ir darbuotojų priskyrimo valdymas palikti LAB 2. Paleidimas ne Development režimu sustabdomas. Viešas API publikavimas neatliktas.

## Patikros

**Vykdyti pakeitus kodą:**

```powershell
dotnet build LaikinaLetena.slnx --configuration Release --no-restore
dotnet format LaikinaLetena.slnx --no-restore --verify-no-changes
dotnet test LaikinaLetena.slnx --no-restore --logger 'console;verbosity=minimal'
```

Testams reikia tos pačios vietinės DB prieigos per User Secrets ir teisės kurti schemas. Kiekviena integracinė patikra sukuria unikalią `lab1_test_<GUID>` schemą, joje vykdo pradinės migracijos SQL ir seed. Migracijos fiksuota `lab1` vardų sritis pakeičiama tik testinės schemos vardu. Baigus pašalinama tik to bandymo schema; darbinė `lab1` schema nekeičiama. Sutrikus testų procesui schema gali likti – bendro schemų šalinimo komandos nėra.

Visą HTTP rinkinį galima tikrinti atskirai, nepaleidus API kitame lange:

```powershell
dotnet test LaikinaLetena.slnx --no-restore --filter FullyQualifiedName~ApiCollectionTests --logger 'console;verbosity=normal'
```

Ši patikra naudoja tikrą Kestrel loopback adresą su automatiniu portu ir tikrą PostgreSQL. Ji pakartoja rinkinio HTTP užklausas, tikrina statusus / kintamųjų perėmimą ir visų OpenAPI operacijų padengimą. Postman JavaScript variklis joje nevykdomas. Likę HTTP testai naudoja ASP.NET Core TestServer su tikra PostgreSQL baze; DB konkurencijos pakaitalas atmintyje nenaudojamas.

## Diagramos redagavimas

`deployment.drawio` yra nesuspaustas XML modelis diagrams.net įrankiui. Jį galima atidaryti naršyklėje per diagrams.net „Device“ / „Open From Device“; naujo įrankio diegti nereikia. Eksportas `deployment.svg` pateikiamas tiesioginei peržiūrai. Pakeitus modelį eksportą ir PDF reikia atnaujinti kartu. Modelyje nėra paslapčių ar tiekėjo prisijungimų.
