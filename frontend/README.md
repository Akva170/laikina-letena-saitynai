# React klientas

React, TypeScript, Vite ir React Router. Puslapiai bei pranešimai pateikiami lietuviškai.

## Paleidimas

Reikia Node.js 24 ir veikiančios API. DB bei User Secrets parengimas aprašytas [pagrindiniame README](../README.md#vietinis-paleidimas).

**Vykdyti vieną kartą arba pasikeitus lockfile**, iš `frontend`:

```powershell
npm ci
```

**Vykdyti paleidžiant:**

```powershell
npm run dev
```

Klientas pasiekiamas `http://127.0.0.1:5173/animals`, vietinė API – `http://localhost:5123`. `VITE_API_URL` leidžia nurodyti kitą API adresą. Produkciniame rinkinyje, jei šis kintamasis nenustatytas, naudojamas tas pats adresas kaip ir svetainės.

## Kodas

- `src/pages` – katalogai, detalės, prisijungimas, paskyra ir naudotojų valdymas.
- `src/components` – formos, modalai, filtrai, navigacija ir bendri elementai.
- `src/api` – HTTP užklausos, duomenų tipai ir sesijos valdymas.
- `src/styles.css` – spalvos, išdėstymas, animacijos ir 1100 px bei 760 px lūžio taškai.
- `public/images` – gyvūnų nuotraukos ir SVG iliustracijos.

Manrope šriftas įtrauktas `src/main.tsx` iš `@fontsource/manrope`. SVG meniu ikonėlės aprašytos `src/components/Icon.tsx`. Sąsajos maketai yra [docs/wireframes/lab3](../docs/wireframes/lab3/README.md).

Access ir refresh žetonai laikomi atmintyje. Prieš apsaugotą užklausą, kai access žetonui liko ne daugiau kaip 30 sekundžių, siunčiama refresh užklausa. Vienu metu vykdomas vienas atnaujinimas. Perkrovus puslapį sesija neatsikuria. Atsijungimas atšaukia sesiją serveryje; nepavykus susisiekti, galima bandyti dar kartą.

## Patikros

**Vykdyti pakeitus klientą**, iš `frontend`:

```powershell
npm run lint
npm run typecheck
npm run format:check
npm test
npm run build
```

`npm run preview` rodo surinktą klientą adresu `http://127.0.0.1:4173`. Peržiūrai su atskira vietine API prieš build nustatyti `$env:VITE_API_URL = 'http://localhost:5123'`.

## Naršyklės testai

Reikia Chrome ir vietinės PostgreSQL prieigos. Testai naudoja atskirą testinę schemą ir tikrina serverio žymą prieš keisdami duomenis.

**Vykdyti testavimui**, iš saugyklos šaknies:

```powershell
dotnet run --project tests/LaikinaLetena.UiTestHost
```

**Vykdyti kitame lange**, iš `frontend`:

```powershell
$env:VITE_API_URL = (Get-Content ../.local/lab3-ui-session.json -Raw | ConvertFrom-Json).apiUrl
npm run dev
```

**Vykdyti trečiame lange**, iš `frontend`:

```powershell
npm run test:e2e
```

**Vykdyti baigus**, iš saugyklos šaknies:

```powershell
New-Item -ItemType File -Path .local/lab3-ui-session.json.stop
```

Serveris pašalina tik savo testinę schemą. Vite sustabdomas su Ctrl+C. `.local` metaduomenyse yra laikinų testinių prisijungimų, todėl jų nereikia kelti į Git.
