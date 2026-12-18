# LAB 3 įgyvendinimas ir techniniai įrodymai

## Publikavimo papildymas — 2026-12-18

**Frontend ir API publikuoti** `https://laikina-letena-api-svn45.azurewebsites.net`, viename esamame App Service F1. Nauja DB, Static Web Apps ar mokami ištekliai nekurti. Bendrą talpinimą vartotoja patvirtino po realios Azure regionų politikos patikros. Šis papildymas pakeičia toliau išsaugotus istorinius teiginius apie nepradėtą publikavimą.

- L2 pataisa ir vietinis CORS dabar yra įdiegtame API. Produkcinis klientas naudoja tą patį origin, todėl papildomo CORS origin nereikia; vietinio kūrimo exact-origin taisyklės išsaugotos.
- Nauji backend testai po talpinimo pakeitimo: **88/88**, praleistų 0. Kliento testai **9/9**; lint, formatas, TypeScript / Vite build sėkmingi.
- Vietinis bendro paketo tikrinimas: 9/9 maršrutų; UI gilieji adresai 200 HTML, API JSON, neteisingi API / assets adresai 404 problem+json.
- Viešas Chrome / HTTP tikrinimas: **10 patikrų**, 31 OpenAPI operacija, tikras katalogas / detalių gilusis adresas / prieglaudos / 390 px vaizdas; 0 netikėtų 5xx, 0 JS klaidų. Gauti 200, 401 ir 404 pagal scenarijų. Tai read-only patikra; naujų paskyrų ar domeno įrašų Azure nekūrė.
- Azure deployment `8762d350-dee9-4dde-9854-a1603254c2bf`: status 4, active=true. Bendrai publikuoto ZIP SHA-256 `4D41B660C4C25E9B07D6E2507F9D52419AB67074977F4ED8C3377B2E295DE64A`.
- Įrodymai: `C:/AI-Workspace/Outputs/laikina-letena/publish-2026-12-18/`: `combined.trx`, `local-routing.json`, `public-smoke.json`, `public-desktop.png`, `public-mobile.png`. Pirmas smoke bandymas turėjo klaidingą patikros kelią `/api/applications` (tikras `/api/foster-applications`); atskiras nesėkmingo patikros bandymo JSON išsaugotas. Tai buvo patikros scenarijaus klaida, ne 5xx ar programos defektas.

**L3-06 publikavimo kriterijus techniškai patikrintas.** Likęs vartotojos prisijungimo / rolių / 2FA ir Postman priėmimas trumpai pateiktas [published.md](published.md). Galutinė akademinė ataskaita nerengiama. Git išsaugojimo būsena fiksuojama tame pačiame dokumente.

## Ankstesnis vietinis įgyvendinimas (istorija)

2026-12-18. **Vietinis įgyvendinimas patikrintas; visas L3 dar neužbaigtas dėl publikavimo ir vartotojos priėmimo.** Tai techninė matrica, ne akademinė ataskaita. Šaltiniai: Kriterijai (1).pdf 6–8 psl., maketams 9 psl.; perskaitytas tik vartotojos nurodytas kompaktiškas kontekstas, būtinos sutartys / kodas ir šie PDF puslapiai. Pokalbio / paskaitų archyvas nekrautas.

## Parengtis ir ribos

- Vietinis ir `git ls-remote origin refs/heads/lab2` sutapo: `515199ffc9f2bc293166fc59b2959a618ad67445`. Sukurta vietinė `lab3`, HEAD liko tas pats, commit / push / merge / reset neatlikti.
- Išsaugoti keturi prieš darbą buvę pakeitimai: `docs/architecture/deployment.drawio`, `deployment.svg`, `docs/deployment/azure.md`, `docs/verification/lab2.md`. Paskutinis papildytas L2 pataisos įrodymais; ankstesni pakeitimai neišmesti. Obsidian pastabos ir akademiniai originalai nekeisti.
- Patikrinta .NET SDK 10.0.405, runtime 10.0.16, Node 24.15.0, npm 11.12.1, Git 2.54.0.windows.1, PostgreSQL 18.6 ir priimantis ryšius localhost:5432. Pirminis sandbox ryšio / MSBuild pipe ribojimas išspręstas tų patikrų vykdymu už sandbox ribų, ne sistemos perkonfigūravimu.
- 2026-12-18 vartotoja prieš React įgyvendinimą patvirtino penkių maketų kryptį, vietinius SVG ir žetonus tik atmintyje. Jokios .env, paslapčių ar globalių sistemos / DB nustatymų keitimo nebuvo. Naujos Node priklausomybės tik `frontend`, su lockfile; TypeScript 5.9.3 pasirinktas pagal linter deklaruojamą suderinamumą, npm peer patikra neapeita.

## Kriterijus → realizacija → patikra

| ID / šaltinis | Realizacija | Tikras įrodymas ir būsena |
|---|---|---|
| Maketai, K 9 | Penki redaguojami SVG, HTML peržiūra, maršrutų manifestas ir Python generatorius | Vartotojos krypties patvirtinimas gautas prieš React. [Maketų / realių kadrų atitiktys](../wireframes/lab3/README.md). Vietinis punktas įvykdytas |
| L3-01, K 6: trys objektai | `AnimalsPage`, `SheltersPage`, `ApplicationsPage`, bendri `Editors`: list / details / POST / PATCH / DELETE; filtrai, puslapiai, Shelter → Animal → Application keliai | Produkcinio rinkinio Chrome eiga realiai sukūrė, skaitė, keitė ir pašalino visus tris objektus tikroje PostgreSQL schemoje. Patikrintas priklausomo gyvūno 409 ir neteisingos hierarchijos 404. Vietoje patikrinta |
| L3-01: vieša / caregiver / staff / admin prieiga | Sąlyginiai veiksmai, serverio JWT / ownership išlieka; `UsersPage` rolių / prieglaudos priskyrimas | Vieši katalogai, globėjo savi CRUD, svetimos paraiškos atmetimas, darbuotojo savos / svetimos prieglaudos valdymas, admin rolės ir tikslinės sesijos atšaukimas. Vietoje patikrinta |
| L3-01: auth, atnaujinimas ir 2FA | `api/session.ts`, `AuthPage`, `AccountPage`: register/login/logout, single-flight refresh, vienas retry, TOTP setup/enable/disable/recovery | Tikri naršyklės register, refresh 200, logout 204, atminties praradimas po reload, 2FA įjungimas, recovery login, replay 401, TOTP login ir disable. 9 klientų protokolo testai papildo konkurenciją; tikros programėlės / 15 min. rankinis priėmimas laukia |
| L3-02, K 6: įvedimai ir JSON | Text / search / email / password / tel / date / number / checkbox, select, textarea; JSON fetch ir DTO tipai | Per realias formas pateikti domeno / login / role / 2FA duomenys. API kontrakto integraciniai testai tikrina JSON. Įvykdyta daugiau nei keturių tipų riba |
| L3-03, K 6–7: vaizdai, SVG, sritys | Vietiniai SVG ir fallback, `max-width:100%`, `Icon`, header / main / footer su nuorodomis ir elementais | 1440 / 768 / 390 / 320 px Chrome patikra tikrina vaizdų decode / fit, kortelių stulpelius ir jokio horizontalaus overflow. Tikri kadrai 01, 06–08, 14, 17 |
| L3-03: CRUD modalai | `Modal`, `MutationForm`, entity / delete / decision / role dialogai | Tikras create / edit / delete, klaida lieka modale; 12 Tab žingsnių fokuso ciklas, Escape ir fokuso grąžinimas; busy ir serverio klaidų būsena. Kadrai 03, 12, 15 |
| L3-04, K 7: animacijos | Kortelių / mygtukų transitions, modalo / pranešimo atsiradimas, loading spinner | Tikrintas computed transition ir `prefers-reduced-motion` išjungimas, realios loading būsenos. Ekranvaizdžiuose baigtos animacijos stabilizuotos Playwright, neperpieštas turinys |
| L3-04: vientisas CSS, šriftas ir feedback | CSS layers, žalia / šilta / terakotos paletė, vietinis Manrope su latin-ext, grid, inline error / aria-live success | Šriftas realiai įkeltas, tą patį stilių rodo skirtingų puslapių kadrai. Loading / empty / offline / retry ir sėkmė patikrinti. 0 browser alert, 0 JS runtime exceptions |
| L3-05, K 7: responsive | Breakpoint 1100 ir 760 px; desktop horizontalus meniu, mobilus SVG hamburger | 1440 px – 3 stulpeliai, 768 – 2, 390 ir 320 – 1. Mobilus meniu atidarymas / Escape / fokuso grąžinimas. Admin ir staff planšetės kadrai. Vietoje patikrinta |
| L3-06, K 7–8: backend / DB viešai | Esamas Azure API ir PostgreSQL | Nauja read-only health / ready / animals / OpenAPI patikra: visi 200 (`public-backend-readiness.json`). Tai neįrodo naujos login / CORS pataisos diegimo; ji dar vietinė |
| L3-06: frontend viešai ir visas scenarijus | Parengtas vietinis `dist`, SPA fallback ir konkretus Free hosting pasiūlymas | **Neįvykdyta viešai.** Reikia atskiro publikavimo / tikslaus CORS leidimo ir hosted E2E su realiu frontend URL. Lokalus preview šio punkto neuždaro |
| L3-07, K 8: paaiškinimas / gynimas | Kliento struktūra ir sprendimai aprašyti `frontend/README.md` | Dokumentacija yra; vartotojos gynimo gebėjimas testais nepatvirtinamas. Gynimo mokymas atidėtas |

## Vykdytos patikros

Artefaktų katalogas: `C:/AI-Workspace/Outputs/laikina-letena/lab3-2026-12-18/`.

Parengti vietiniai, niekur neįkelti `frontend-public-ready.zip` (262 693 B) ir `api-public-ready.zip` (4 061 751 B); SHA-256 ir paskirtis – `build-artifacts.json`. Viešinimui parengtas frontend turi tik viešą Azure API URL. Tikra browser eiga buvo su tuo pačiu šaltiniu produkciniu režimu, bet izoliuotu vietiniu API adresu; viešo Azure integravimo tai nepatvirtina. Testinės schemos ir jos laikinų prisijungimo metaduomenų pašalinimą patvirtina `fixture-cleanup.json` ir host žurnalas. Testų serveriai uždaryti; normaliam paleidimui naudoti `frontend/README.md`.

| Patikra | Rezultatas / artefaktas |
|---|---|
| L2 baziniai Release testai | 77/77, `baseline.trx` |
| Valdomos login / enable abiejų eiliškumų ir aktualios rolės regresijos prieš pataisą | 0/3, tikslinės elgesio klaidos, `race-before.trx` |
| Tos pačios regresijos po pataisos | 3/3, `race-after.trx` |
| Backend po L2 pataisos | 80/80, `backend-after-fix.trx` |
| Backend su exact-origin CORS | 88/88, `backend-with-cors.trx`: leidžiami keturi vietiniai origin, svetimi / klaidinantys origin atmetami, CORS neapeina 401 |
| Galutinis Release build | Sėkmingas, 0 warnings / 0 errors; vietinis API publish artefaktas, jokio diegimo |
| C# formatas | `dotnet format LaikinaLetena.slnx --no-restore --verify-no-changes` sėkmingas; atskirai sutvarkytas naujo UI host formatas |
| Frontend | `npm run lint`, `npm run typecheck`, `npm run format:check`, `npm test` (9/9) ir produkcinis build sėkmingi; `npm audit` – 0 vulnerabilities |
| Tikra Chrome / reali API / PostgreSQL eiga | 12/12 scenarijų produkciniame rinkinyje ties `http://127.0.0.1:4173`, `ui-results.json`; 17 tikrų saugių ekranvaizdžių, 0 JS runtime exceptions / alert / netikėtų 5xx |
| Viešo backend skaitymas | Keturi 200, `public-backend-readiness.json`; mutacijų Azure nebuvo |

Naršyklės eiga yra automatizuota tikros sąsajos patikra, ne vartotojos rankinė patikra. UI testų API naudoja tik šio bandymo unikalią `lab1_test_<GUID>` schemą, atsitiktinius sintetinius slaptažodžius ir fixture header apsaugą prieš mutacijas. Sesijos slapti testiniai metaduomenys nėra įrodymų JSON. Baigus host pašalina tik savo schemą / laikinus metaduomenis; darbinė `lab1` ir Azure DB nekeičiamos. Kartojimas: [frontend/README.md](../../frontend/README.md).

Patikros metu aptiktos ir pašalintos dvi realios UI klaidos: native browser `fetch` netinkamas receiver (pridėtas devintas regresinis testas) ir Tab fokuso išėjimas iš modalo (patikrintas 12 Tab ciklas). Formos valdikliams suteikti stabilūs accessible names, kad esamas textarea turinys / select parinktys netaptų žymos dalimi. Puslapiavimo ir ryšio testai sinchronizuoti su tikru render bei React dev režimo užklausomis. Ankstesni nepraėję bandymai nelaikomi sėkmingais; galutinė produkcinė eiga pateikta `ui-results.json`.

## Kas dar nepriimta

1. [Publikavimas](../deployment/frontend.md): naujas Free frontend, vietinės API pataisos diegimas, tikslus produkcinis CORS, realus viešas URL ir visos sistemos hosted E2E. Esamas GitHub Actions filtras `lab3` nediegia. Nieko nepublikuota ir mokamų išteklių nekurta.
2. Vartotojos [30 žingsnių rankinis priėmimas ir ekranvaizdžiai](lab3-manual.md), įskaitant tikrą authenticator programėlę ir 15 min. atnaujinimo stebėjimą. Automatiniai kadrai nepateikiami kaip vartotojos kadrai.
3. Ankstesnis L2 realus Postman Runner 92 užklausų / JavaScript ir Swagger priėmimas lieka nepatvirtinti. L3 testai to nepakeičia.
4. Temos derinimas / atsiskaitymas ir gynimo gebėjimas atskiri. Galutinė akademinė ataskaita ir gynimo mokymas nerengiami šiame darbe.
5. Git commit / push / publikavimo autorizacijos atskiros. Galutinis medis vietinis, `lab3`, HEAD `515199f`, niekas nestaged. Visas saugyklos failų sąrašas pateikiamas `git-status.txt` artefakte; pakeitimai neišsiųsti į GitHub.
