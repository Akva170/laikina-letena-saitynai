# React klientas · LAB 3

React, TypeScript strict, Vite, CSS, React Router. Sąsaja lietuviška; kodas anglų kalba. Dizaino kryptis ir penki [SVG maketai](../docs/wireframes/lab3/index.html) patvirtinti vartotojos 2026-12-18. Tai techninė dokumentacija, ne galutinė akademinė ataskaita.

## Viešas naudojimas

Sistema jau publikuota: https://laikina-letena-api-svn45.azurewebsites.net/animals. Vienas Azure App Service aptarnauja UI ir API; naršyklėje nieko diegti nereikia. Produkcinis klientas pagal nutylėjimą naudoja tą patį origin. [Diegimo instrukcija](../docs/deployment/frontend.md) · [Trumpa priėmimo patikra](../docs/verification/published.md).

## Vietinis paleidimas

Reikia Node.js 24, npm ir veikiančios API. Pradinės vietinės DB / User Secrets parengimas aprašytas pagrindiniame README; jau sukonfigūruotų paslapčių nekurkite iš naujo. Slaptažodžiai pokalbyje ir Git nesaugomi.

**Vykdyti kartą arba pasikeitus lockfile** iš `frontend`:

```powershell
npm ci
```

**Vykdyti paleidžiant**, atskiruose PowerShell languose:

```powershell
# Saugyklos šaknyje
dotnet run --project backend/LaikinaLetena.Api --launch-profile http
```

```powershell
# frontend kataloge
npm run dev
```

Klientas: `http://127.0.0.1:5173/animals`. API pagal nutylėjimą: `http://localhost:5123`. Kitas viešas API adresas nustatomas tik proceso `VITE_API_URL` aplinkos kintamuoju prieš Vite paleidimą / build. Vite konfigūracijoje negali būti paslapčių. `.env` failas nekuriamas. Nevykdykite vietinių CRUD bandymų prieš Azure DB.

**Vykdyti patikrai** iš `frontend`:

```powershell
npm run lint
npm run typecheck
npm run format:check
npm test
npm run build
```

`npm run preview` rodo `dist` ties `http://127.0.0.1:4173`. Tai vietinis produkcinio rinkinio peržiūros serveris, ne publikavimas. Vite `strictPort` neleidžia tyliai persikelti į kitą, CORS neleistą portą.

Vietiniam preview su atskiru API prieš `npm run build` nustatyti `$env:VITE_API_URL = 'http://localhost:5123'` (izoliuotam E2E – fixture API adresą). Be šio kintamojo produkcinis klientas naudoja savo origin, kaip ir bendrame Azure diegime. `Build-WebPackage.ps1` pakartotiniam Azure paketui adresą sutvarko pats, `.env` failo nereikia.

## Struktūra ir sutartys

- `src/pages`: katalogai, detalės, registracija / login, paskyra / 2FA, administratoriaus naudotojai.
- `src/components`: modalai, formos, filtrai, navigacijos SVG, kortelės ir būsenos.
- `src/api`: JSON užklausos, sutarties tipai, žetonų gyvavimo ciklas; API teises ir ryšius tikrina serveris.
- `src/styles.css`: vientisa paletė, 1100 px ir 760 px breakpoint, transitions / animacijos ir `prefers-reduced-motion`.
- `public/images`: originalios vietinės SVG iliustracijos. Žinomi sintetiniai `/images/animal-N.jpg` nėra užklausomi; kiti nepavykę vaizdai pakeičiami iliustracija. Įkėlimo funkcijos nėra.
- Manrope iš `@fontsource/manrope` įtraukiamas vietoje, su `latin-ext` lietuviškiems rašmenims. Licencija: `public/Manrope-LICENSE.txt`. Jokios užklausos į Google Fonts nereikia.

Access ir refresh žetonai laikomi tik atmintyje. Perkrovimas / naujas skirtukas reikalauja naujo prisijungimo. Prieš apsaugotą užklausą, jei liko ne daugiau kaip 30 s, vykdomas refresh; vienu metu veikia viena refresh užklausa. Pavėluotas 401 nuo seno access naudoja jau atnaujintą porą. Užklausa kartojama daugiausia kartą; refresh nesėkmė panaikina vietinę sesiją. Sėkmingas logout pirmiausia atšaukia sesiją serveryje. Ryšio klaida nelaikoma sėkmingu logout: paliekama galimybė jį pakartoti. Sesijos kartos numeris neleidžia vėlyvam atsakymui atkurti jau panaikinto prisijungimo.

## Pakartojama tikra naršyklės patikra

Reikia įdiegto Chrome ir vietinės projekto PostgreSQL prieigos per esamus User Secrets. Playwright yra projekto dev dependency; globalaus ar naujo browser diegimo nereikia. Testai tikrina API fixture žymą prieš mutacijas, todėl negali būti nukreipti į darbinę arba Azure API.

**Vykdyti tik automatinei izoliuotai patikrai** saugyklos šaknyje:

```powershell
dotnet run --project tests/LaikinaLetena.UiTestHost
```

Host sukuria vieną `lab1_test_<GUID>` schemą, seed ir atsitiktinius sintetinius slaptažodžius. Tik `.local/lab3-ui-session.json` laikinai turi šios patikros ryšio metaduomenis; jo nerodykite, nekelkite ir nefotografuokite. `lab1` schema nekeičiama. Host automatiškai baigiasi po 60 min.

**Vykdyti kitame lange** iš `frontend`, prieš testinio kliento paleidimą:

```powershell
$env:VITE_API_URL = (Get-Content ../.local/lab3-ui-session.json -Raw | ConvertFrom-Json).apiUrl
npm run dev
```

**Vykdyti trečiame lange** iš `frontend`:

```powershell
npm run test:e2e
```

Testuojant produkcinį rinkinį vietoj dev serverio naudoti `npm run build -- --outDir .local/e2e-dist`, tada `npm run preview -- --outDir .local/e2e-dist`; testų lange nustatyti `$env:LAB3_CLIENT_URL = 'http://127.0.0.1:4173'`. `LAB3_EVIDENCE_DIR` leidžia pasirinkti artefaktų katalogą. Testai fotografuoja tik suplanuotas saugias būsenas, nerašo HAR / trace su tokenais ir nefotografuoja 2FA paslapties / atsarginių kodų.

**Vykdyti baigus** saugyklos šaknyje:

```powershell
New-Item -ItemType File -Path .local/lab3-ui-session.json.stop
```

Tai signalas host procesui užbaigti darbą: jis pašalina tik savo unikalią testinę schemą ir savo laikinus metaduomenis. Sėkmę patvirtina `Disposable UI schema removed.`. Vite / preview sustabdomi Ctrl+C jų languose. Prieš naują testų eigą pradėkite naują fixture. Testinės schemos ID ir ekranuose matomi ID nėra darbinės DB ID.

[Kriterijų ir įrodymų matrica](../docs/verification/lab3.md) · [Rankiniai žingsniai](../docs/verification/lab3-manual.md) · [Publikavimo pasiūlymas](../docs/deployment/frontend.md).
