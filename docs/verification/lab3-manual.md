# LAB 3 rankinė patikra ir ekranvaizdžiai

## Trumpa viešos sistemos patikra

Sistema jau Azure; vietinių serverių šiai patikrai paleisti nereikia. Atlikti tik penkis [published.md](published.md#trumpa-vartotojos-patikra) punktus. Toliau išsaugota išsami vietinės patikros instrukcija yra pasirenkama, jos kartoti vien dėl publikavimo nereikia.

2026-12-18. Ši instrukcija skirta vartotojos priėmimui. Automatinių bandymų rezultatai yra [lab3.md](lab3.md); jie nėra vartotojos atliktos patikros patvirtinimas. Galutinė akademinė ataskaita ir gynimo mokymas atidėti.

## Pasiruošimas

1. **Vykdyti** PowerShell saugyklos šaknyje `C:\AI-Workspace\Projects\laikina-letena-saitynai`:

   ```powershell
   git status --short --branch
   .\scripts\Test-Environment.ps1
   ```

   Tikėtina šaka `lab3`; yra šio darbo ir keturi išsaugoti ankstesni dokumentų pakeitimai. .NET 10.0.405, Node 24, npm ir PostgreSQL turi būti pasiekiami. Nei `main`, nei užbaigtų laboratorinių šakų nekeisti.

2. Vietinė DB ir User Secrets šiame kompiuteryje jau parengti. **Praleisti** DB kūrimą, migracijų inicializaciją ir paslapčių keitimą, jei API `/health/ready` veikia. Jei ne, naudoti pagrindiniame README pateiktą konkretaus trūkumo parengimą, neperkurti DB. Slaptažodžius įvesti tik vietoje; jų nesiųsti pokalbyje.

3. **Vykdyti** API atskirame PowerShell lange iš saugyklos šaknies:

   ```powershell
   dotnet run --project backend/LaikinaLetena.Api --launch-profile http
   ```

   Atverti `http://localhost:5123/health/ready`: tikėtina `{"status":"ready"}`. Tai API adresas, ne React puslapis.

4. **Vykdyti kartą** po kliento gavimo arba lockfile pasikeitimo, kitame lange:

   ```powershell
   Set-Location C:\AI-Workspace\Projects\laikina-letena-saitynai\frontend
   npm ci
   ```

   **Vykdyti paleidžiant** tame pačiame lange:

   ```powershell
   npm run dev
   ```

   Naršyklėje atverti **`http://127.0.0.1:5173/animals`**. Portas užimtas – sustabdyti ankstesnį savo Vite / preview procesą. Nesikeisti į atsitiktinį portą, nes CORS leidžia tik sutartus origin. Jei naudotas automatinių testų host, pirmiausia jį užbaigti pagal `frontend/README.md` ir naujame PowerShell lange paleisti įprastą klientą be testinio `VITE_API_URL`.

5. Įrodymams sukurti katalogą `C:\AI-Workspace\Outputs\laikina-letena\lab3-2026-12-18\manual`. Toliau pateikti vardai skirti **jūsų** kadrams šiame kataloge. Agentas jau turi atskirus tikrus automatinių bandymų kadrus tėviniame kataloge; jų nepervadinkite į savo rankinį priėmimą. Fotografuoti tik baigtą būseną, palaukus modalo animacijos. Nerodyti slaptažodžių, tokenų, autentifikavimo programėlės paslapties, QR ar atsarginių kodų.

## Vieša dalis ir prisitaikymas

6. Neprisijungus `/animals`: matyti header su SVG ikonomis, filtrais, gyvūnų kortelėmis ir atskiru žaliu footer. Iliustracija pažymėta kaip iliustracija; ji neapsimetama tikra gyvūno nuotrauka. Atverti gyvūną per **Susipažinti →**; matyti aprašymas, lytis, gimimo data ir nuoroda į prieglaudą. Per ją grįžti į prieglaudos detales ir jos gyvūnus. Kadras `01-public-catalog-desktop.png`.

7. Paieškoje įvesti `zzzz-no-match`, spausti **Filtruoti**: „Įrašų nerasta“. **Išvalyti** atkuria sąrašą. Parinkti rūšį, lytį, prieglaudą, paraiškų priėmimą ir 3 įrašus puslapyje; **Filtruoti**, tada **Kitas →**. URL turi filtrus ir `page=2`, sąrašas pasikeičia; neaktyvūs kraštiniai puslapių mygtukai negali veikti. Kadrai `02-filtered-pagination.png`, `03-empty.png`.

8. Atverti meniu **Prieglaudos**, ieškoti miesto `Kaunas`; **Filtruoti**, atverti įrašą. Kontaktai, aprašymas ir tik šios prieglaudos gyvūnai turi sutapti su detalėmis. Neprisijungus nėra kūrimo / redagavimo / šalinimo mygtukų.

9. Chrome DevTools → Toggle device toolbar. Tikrinti 1440 × 1000, 768 × 1024, 390 × 844 ir 320 × 844. Katalogo stulpeliai: 3 / 2 / 1 / 1; vaizdai neviršija kortelių, nėra horizontalaus puslapio slinkimo. Mobiliame lange **Atverti meniu** parodo navigaciją; `Tab`, tada `Escape` uždaro meniu ir grąžina fokusą mygtukui. Patikrinti ir paskyros / paraiškų ekranus. Kadrai `04-tablet.png`, `05-mobile-menu.png`, `06-mobile-320.png`.

10. DevTools → Network → Offline, pakeisti katalogo filtrą ir spausti **Filtruoti**: matyti aiški ryšio klaida bei **Bandyti dar kartą**. Grąžinti Online ir spausti šį mygtuką: įrašai vėl gaunami. Su Slow 3G matyti „Kraunama…“. Naršyklės `alert` neturi būti. Kadrai `07-network-error.png`, `08-loading.png`. Po patikros grąžinti įprastą tinklą.

## Paskyros, žetonai ir saugus duomenų rinkinys

11. **Prisijungti** → **Registruotis**. Įvesti vardą `L3 rankinis globėjas`, unikalų sintetinį adresą, pvz. `l3-caregiver-20261218@example.test`, ir savo **vietoje pasirinktą** 12–128 simbolių slaptažodį. **Sukurti paskyrą** turi nuvesti į login; prisijungti tais pačiais duomenimis. Nauja rolė – Globėjas. Nesirinkti jau naudojamo el. pašto. Pakartotinė registracija tuo pačiu adresu turi rodyti konfliktą, ne 500. Kadras `09-registration-result.png`, be slaptažodžio.

12. **Paskyra** → **Atnaujinti sesiją**. Turi būti sėkmės pranešimas, o Network – vienas `POST /api/auth/refresh` 200; nereikia iš naujo įvesti slaptažodžio. **Nefotografuoti** response kūno, kuriame tokenai. Kadras `10-session-renewed.png` su pranešimu. Application → Local Storage / Session Storage: klientas nesaugo žetonų.

13. Perkrauti paskyros puslapį F5: turi prašyti prisijungti iš naujo – tai patvirtintas atminties režimas. Prisijungti dar kartą. Automatinį atnaujinimą atskirai tikrinti: palikti puslapį neperkrautą bent 15 min., tada per meniu eiti į **Paraiškos**. Apsaugota užklausa turi atnaujinti žetonus ir tęstis be login; Network neturi kartotis refresh ciklas. Šis 15 min. rankinis laukimo scenarijus dar nėra vartotojos patvirtintas.

14. **Paskyra** → **Atsijungti**: Network `POST /api/auth/logout` 204, UI „Serverio sesija atšaukta“, apsaugoti puslapiai vėl prašo login. Ryšio nesėkmė neturi būti rodoma kaip sėkmingas serverio logout. Kadras `11-logout.png`.

15. **Svarbu:** tolimesni žingsniai kuria, keičia ir **šalina tik naujus šiai patikrai sukurtus sintetinius įrašus**. Nenaudoti senų paraiškų ar prieglaudų šalinimui. Administratoriumi prisijungti `admin@example.test` su jau vietoje sukonfigūruotu demonstraciniu slaptažodžiu. Jo nekeisti ir nekopijuoti į instrukciją.

## Trijų objektų CRUD ir rolės

16. **Prieglaudos** → **+ Pridėti prieglaudą**. Modalas: Pavadinimas `L3 rankinės patikros prieglauda`, Aprašymas `Sintetinė vietinė prieglauda L3 patikrai.`, Miestas `Kaunas`, Adresas `Patikros g. 3`, El. paštas `l3-shelter-20261218@example.test`, Telefono numeris `+37060000003`. **Išsaugoti**: modalas užsidaro, sėkmė, įrašas sąraše. Jį atverti ir užsirašyti iš URL prieglaudos ID **SID**. **Redaguoti** → pakeisti aprašymą → **Išsaugoti**; detalė turi atsinaujinti. Kadras `12-shelter-detail.png`.

17. Tos prieglaudos puslapyje **+ Pridėti gyvūną**. Vardas `L3 Mila`, Rūšis `Šuo`, Lytis `Patelė`, Gimimo data `2023-02-01`, Aprašymas `Rami sintetinė kalytė vietinei patikrai.`, nuotraukos adresą palikti tuščią, **Priimti naujas globos paraiškas** pažymėti. **Išsaugoti**: naujas gyvūnas tik šioje prieglaudoje. Atverti jį, užsirašyti **AID**. **Redaguoti** → pakeisti aprašymą ir palikti gimimo datą tuščią → **Išsaugoti**: aprašymas naujas, data „Nenurodyta“, tėvinė prieglauda neperkelta. Kadrai `13-animal-edit-modal.png`, `14-animal-detail.png`.

18. Per **Paskyra → Atsijungti**, tada prisijungti 11 žingsnio nauju globėju. Naudoti **Gyvūnai** ir paiešką `L3 Mila`, atverti detalę → **Pateikti globos paraišką**. Globos pradžia `2027-01-05`, pabaiga `2027-02-05`, telefonas `+37060000004`, sąlygos `Ramus butas ir kasdienė gyvūno priežiūra.`. **Pateikti paraišką**: sukurta laukianti paraiška, atvertas `/applications`. Užsirašyti **PID** iš jos detalių URL. Jei datos jau praėjusios, abu laikotarpius paslinkti į ateitį. Kadras `15-application-create-modal.png` prieš pateikimą, paskui `16-application-pending.png`.

19. Paraiškos detalėje **Redaguoti** → pakeisti telefoną į `+37060000005` → **Išsaugoti**. Pakeitimas turi išlikti. **Pašalinti** atveria atskirą patvirtinimo modalą: pirmiausia **Atšaukti** – įrašas lieka; pakartoti **Pašalinti → Pašalinti** – įrašo nebėra. Sukurti **antrą** paraišką tam pačiam gyvūnui, ją naudoti sprendimų žingsniams; naują jos ID laikyti **PID**. Tai patikrina visus paraiškos CRUD veiksmus.

20. Dar vieną naują sintetinę paskyrą užregistruoti su vardu `L3 rankinis darbuotojas`, adresu `l3-staff-20261218@example.test` ir atskirai vietoje pasirinktu slaptažodžiu. Kol jos rolė Globėjas, per **Paraiškos** neturi matytis pirmo globėjo paraiška. Šiame SPA skirtuke, esant galiojančiam prisijungimui, tiesiogiai tiriant svetimą resursą tikėtinas 403; įprastas F5 dėl atminties režimo pirmiau panaikina prisijungimą. Serverio svetimų resursų apsauga papildomai patikrinta automatiškai.

21. Administratoriumi **Naudotojai** → naujos `l3-staff-…` paskyros **Keisti rolę** → Rolė `Prieglaudos darbuotojas`, Prieglauda `L3 rankinės patikros prieglauda` → **Išsaugoti**. Pasikeitusi rolė rodoma sąraše; ankstesnės tikslinės paskyros sesijos atšaukiamos. Savo administratoriaus rolės keitimo mygtuko nėra. Kadras `17-admin-role-assignment.png`.

22. Prisijungti nauju darbuotoju. Savo prieglaudos / gyvūno detalėse **Redaguoti** yra ir išsaugo pakeitimus; kitos prieglaudos detalėse šių veiksmų nėra. Prieglaudos šalinimas darbuotojui nerodomas. Gyvūno detalė → **Gyvūno paraiškos**: URL `/shelters/SID/animals/AID/applications`. Tikrinti filtrą `Laukiama`, sąrašą, **Santrauka →**, **Atverti paraišką →** ir hierarchines breadcrumb nuorodas. Kadras `18-staff-applications.png`.

23. Laukiančios paraiškos detalė → **Priimti sprendimą** → `Atmesti`: be priežasties forma neturi būti priimta; **Atšaukti** palieka būseną. Pakartoti **Priimti sprendimą** → `Patvirtinti` → **Išsaugoti**. Būsena `Patvirtinta`, gyvūnui naujų paraiškų priėmimas uždarytas. Globėjas šios paraiškos nebegali redaguoti / šalinti. Kadras `19-approved.png`. Naujos paraiškos mygtuko uždarytam gyvūnui nėra; vien tik kliento paslėpimas nepakeičia serverio 409 apsaugos.

24. Darbuotoju patvirtintai paraiškai **Priimti sprendimą** → `Užbaigti globą` → **Išsaugoti**: būsena `Užbaigta`. Priėmimas gyvūnui automatiškai neatidaromas. Atšaukimo kelias taip pat reikalauja priežasties; jo patikrai naudoti papildomą atskirą sintetinį ciklą, nebandyti pakeisti jau užbaigtos paraiškos.

25. Kol gyvūnas turi paraišką, savo gyvūno **Pašalinti → Pašalinti** turi parodyti 409 konflikto pranešimą modale, įrašas lieka. **Atšaukti** uždaro modalą. Kadras `20-delete-conflict.png`. Administratoriaus prieglaudos su gyvūnais ar priskirtais darbuotojais šalinimas taip pat ribojamas.

26. Valymas, **tik šio bandymo naujiems įrašams**: administratoriumi pašalinti užbaigtą PID, tada gyvūną AID. Naujos testinės darbuotojo paskyros rolę grąžinti į Globėjas (kad nebeliktų darbuotojo FK), tada pašalinti SID. Kiekvienas sėkmingas DELETE: 204 ir įrašo nebėra. Paskyrų šalinimo API nėra – naujos sintetinės testinės paskyros lieka; jų nenuslėpti patikros pastabose. Esamų paskyrų nekeisti.

## 2FA, klaviatūra ir baigiamasis priėmimas

27. Nauju savo testiniu globėju **Paskyra → Paruošti 2FA**. Tik savo autentifikavimo programėlėje rankiniu būdu pridėti `Laikina letena`, paskyros el. paštą ir parodytą paslaptį: SHA1, 6 skaitmenys, 30 s. Įvesti galiojantį kodą → **Įjungti**. Dešimt atsarginių kodų saugiai išsaugoti vietoje → **Išsaugojau, uždaryti**. Fotografuoti **tik paskyros būseną „Įjungtas“**, `21-2fa-enabled.png`. Paslapties / kodų nefotografuoti ir nesiųsti.

28. Atsijungti, prisijungti slaptažodžiu: UI paprašo programėlės kodo. Įvesti naują, dar nenaudotą kodą: login sėkmingas. Kitu prisijungimu pasirinkti **Naudoti atsarginį kodą** ir panaudoti vieną kodą; pakartotinai tas pats kodas turi būti atmestas. Grįžus į paskyrą **Išjungti 2FA** → slaptažodis ir šviežias programėlės arba **kitas nepanaudotas** atsarginis kodas → **Išjungti**: būsena `Neįjungtas`. Kadras `22-2fa-disabled.png`. Agentas tikrino realų TOTP protokolą, tačiau šis jūsų bandymas su tikra programėle dar reikalingas.

29. Tik klaviatūra atverti kūrimo / redagavimo modalą. `Tab` / `Shift+Tab` turi cikluoti modalo valdikliuose, fonas nepasiekiamas; `Escape` uždaro ir grąžina fokusą atvėrusiam mygtukui. Išsaugojimo metu pakartotinis pateikimas ir uždarymas neleidžiami. Matyti fokuso kontūras. DevTools Rendering → Emulate CSS media `prefers-reduced-motion: reduce`: įprastos transitions / animacijos išjungiamos; valdymas veikia. Kadras `23-keyboard-focus.png`.

30. Užrašyti datą, browser / viewport, paskyrų roles, SID / AID / PID, kiekvieno žingsnio rezultatą ir rastas klaidas. **Nežymėti L3 visiškai užbaigtu:** dar reikalingas atskirai leistas frontend ir backend pataisos publikavimas, realaus viešo kliento E2E bei vartotojos priėmimas. Dabartinis viešas API: `https://laikina-letena-api-svn45.azurewebsites.net`; frontend viešo adreso dar nėra. Po publikavimo pakartoti 6–14, 18, 22–24 ir 27–29 žingsnius su realiu suteiktu frontend HTTPS origin ir atskirais sintetiniais įrašais; įrašyti naujus `hosted-…png` kadrus. Tiesioginis giliųjų maršrutų atidarymas turi krauti SPA; apsaugotam puslapiui po reload reikės login.

L2 tikro Postman Runner (92 užklausos ir TOTP JavaScript), Swagger ir bendras rankinis priėmimas lieka atskiri: `C:/AI-Workspace/Outputs/laikina-letena/L2_Patikra_ir_ekranvaizdziu_instrukcija.md`. React / .NET testai nėra tikro Postman JavaScript vykdymo pakaitalas.
