# LAB 1–2 užklausų rinkinys

Atnaujinta 2026-12-17 (LAB 2). Vienas Postman Collection v2.1 failas lab1.postman_collection.json („Laikina letena — LAB 1–2“): **92 užklausos** – 50 L1, 28 `[L2]` ir 14 `[2FA]`, visos 31 OpenAPI API operacijos ir papildomas OpenAPI dokumento GET. Failo vardas paliktas, kad nesikeistų nuorodos. local.postman_environment.json – vietinis šablonas su baseUrl ir tuščiu slaptu demoPassword.

## Vietinis Postman vykdymas

1. Paleisti API pagal repository README; /health/ready turi būti 200.
2. Postman Desktop → Import → Files: pasirinkti kolekcijos JSON ir aplinkos JSON šiame aplanke. Pasirinkti aplinką „Laikina letena — vietinė aplinka“.
3. Environments → demoPassword užpildyti tik vietine slapta reikšme. Nenaudoti DB slaptažodžio, neeksportuoti ir nesinchronizuoti užpildytos aplinkos / užklausų su paslaptimis.
4. Collections → „Laikina letena — LAB 1–2“ → Run collection. Pilnai regresijai pažymėti **visas 92**, originalia tvarka; Iterations=1, Delay=0. Jei anksčiau importuota L1 versija, ją pirmiausia pakeisti nauju importu (Replace).
5. Run. Laukiama 92 requests, 0 failed assertions / script errors; 4xx yra numatyti testai, vertinami pagal Test Results. 201 tikrinama Location; 204 – tuščias kūnas ir nėra Content-Type; klaidoms – application/problem+json ir statusas / title; 401 – Bearer iššūkis. Resursams tikrinami laukai / ryšiai, sudėtinė shelter santrauka, filtrai, puslapiai ir nuorodos.
6. Sėkmingo vykdymo pabaigoje nauji rinkinio įrašai pašalinami. Pradiniai duomenys nekeičiami. Nutraukus vykdymą identifikuoti tik jo 201 atsakymų naujus ID ir tvarkyti vaikus prieš tėvus; nevalyti visos DB.

Kiekviena užklausa turi individualų statuso testą; bendri assertions yra collection-level test skripte ir paveldimi. expectedStatus nustatomas kiekvienos užklausos pre-request skripte, o ID / tokenai – tik pm.variables vykdymo atmintyje. Pirmas žingsnis išvalo vykdymo kintamuosius. Capture atliekamas tik gavus laukiamą sėkmės statusą; passwordJson saugiai JSON užkoduoja vietinę slaptažodžio reikšmę. Joks tokenas / slaptažodis nespausdinamas skriptuose. Pavieniai Send paspaudimai neišlaiko šių run-local kintamųjų grandinės; rankiniams bandymams skirta Swagger seka.

## LAB 2 dalis

28 `[L2]` užklausos eina po L1 dalies ir naudoja tą patį demoPassword prisijungimams. Seka: registracija (201, Location), dubliuotas el. paštas (409), bandymas perduoti `role` (400), login, `me`, refresh rotacija, rotuoto access tokeno naudojimas, seno refresh tokeno pakartojimas (401) ir to pasekmė – visa sesija atšaukta (naujausias refresh ir access – 401), atskira sesija su logout (204) ir jos tokenai po logout (401), suklastotas / trūkstamas tokenas ir neteisingas slaptažodis (401), naudotojų sąrašas administratoriui (200) ir globėjui (403), rolės keitimo klaidos (400 be prieglaudos, 409 savo rolė, 403 globėjui), darbuotojo priskyrimas prieglaudai (200), senas tokenas po rolės keitimo (401) ir rolės grąžinimas (200).

Bendri testai tikrina: refreshToken 43 simboliai, `expiresAt` < `refreshTokenExpiresAt`, `Cache-Control: no-store`, JWT `sub` / `role` / `sid` (dekoduojama atob, parašas netikrinamas klientu), naudotojo resurso laukus ir nuorodas. Registracijos el. paštas (`l2-<laikas>@example.test`) ir slaptažodis generuojami pre-request skripte, į failą neįrašomi.

## 2FA dalis

14 `[2FA]` užklausų eina po `[L2]` dalies ir naudoja tą pačią naujai registruotą paskyrą: login → `two-factor/setup` (paslaptis išsaugoma tik vykdymo kintamajame `totpSecret`) → `enable` su neteisingu (400) ir teisingu kodu (200, 10 atsarginių kodų) → `me` rodo `twoFactorEnabled: true` → login be kodo ir su neteisingu kodu (401, `twoFactorRequired: true`) → login su kodu (200) → tas pats kodas dar kartą (401) → login su atsarginiu kodu (200) ir pakartotinai (401) → `disable` be antro faktoriaus (400) ir su atsarginiu kodu (204) → login be kodo (200).

TOTP kodus Postman pre-request skriptas apskaičiuoja integruota `crypto-js` biblioteka (RFC 6238, SHA1, 30 s, 6 skaitmenys); kodas ir paslaptis neišvedami. Skripto algoritmas patikrintas RFC 6238 vektoriais Node aplinkoje su `node:crypto` pakaitalu; tikras Postman `crypto-js` vykdymas dar turi būti patvirtintas Runner'yje. .NET pakartojimas kodus skaičiuoja tuo pačiu algoritmu pagal `x-totp` žymą. Kompiuterio laikrodis turi būti sinchronizuotas (±30 s).

**Liekantys įrašai:** kiekvienas pilnas vykdymas palieka vieną naują `l2-…@example.test` globėjo paskyrą (naudotojų šalinimo API nėra – tai numatyta) ir atšauktų / pasibaigusių sesijų įrašus `auth_sessions` / `refresh_tokens` lentelėse. Priskirta darbuotojo rolė grąžinama į caregiver toje pačioje sekoje. Nutraukus vykdymą tarp „[L2] Darbuotojo priskyrimas prieglaudai“ ir „[L2] Globėjo rolės grąžinimas“, tos naujos paskyros rolę grąžinti rankiniu administratoriaus PATCH `/api/users/{id}/role` su `{"role":"caregiver"}`.

## Trumpa demonstracija

Tas pats rinkinys, pasirinkti **tik 5 [SETUP] ir 17 [DEMO]**, iš viso 22. Iterations=1, Delay=850 ms stebimam maždaug 15 s tempui. Visos 15 pagrindinių operacijų ir du papildomi 400/404 yra DEMO dalyje. Prisijungimai ir diagnostika – prieš ją.

Paskutinėje [DEMO] Prieglaudos šalinimas užklausoje Test Results testo vardas „DEMO trukmė be setup: … ms“ parodo Date.now skirtumą nuo pirmos DEMO pre-request iki paskutinės atsakymo. Jo nevertinti kaip patvirtinto, kol tikrai nepaleistas Postman JavaScript. Bendras Runner laikas apima setup/login. Pilname 92 užklausų vykdyme tas intervalas apima ir papildomą regresiją, todėl nėra trumpa demonstracija.

Tikras .NET HTTP matavimas: **14933,4 ms** scenarijui su 16 tarpų po 850 ms; setup/login **777,0 ms** atskirai. Tai ne Postman JS ar GUI rezultatas. Postman Desktop 12.41.3 jau įdiegtas. Vartotojos tikras JS / GUI vykdymas patvirtintas: 283/283 ir DEMO 132/132; DEMO 15430 ms. Node sintaksės patikra lieka atskiras ankstesnis įrodymas.

## Pakartojama .NET HTTP patikra

**Vykdyti iš repository šaknies**:

~~~powershell
dotnet test LaikinaLetena.slnx --no-restore --filter FullyQualifiedName~ApiCollectionTests --logger 'console;verbosity=normal'
~~~

Theory turi du variantus: visas rinkinys ir setup + demonstracija. .NET skaito tas pačias request bei x-verification deklaracijas, **nevykdo event JavaScript**. Tikrinami tikri Kestrel HTTP atsakymai prieš tikrą PostgreSQL unikalioje lab1_test schemoje. Kūnai papildomai lyginami su gyvo OpenAPI schemomis. Skaičius gaunamas iš failo; visų 31 operacijos aprėptis tikrinama pilname variante, demonstracijos variante – 15 skirtingų pagrindinių operacijų ir 17 matuojamų užklausų.

**Vykdyti matuojamai .NET demonstracijai**:

~~~powershell
& .\scripts\Invoke-Lab1Demo.ps1 -DelayMs 850
~~~

Išvedami tik metodai / keliai / statusai, setup_ms, scenario_ms ir delay_ms; ne paslaptys. Testinės schemos paruošimas / seed / pašalinimas ir prisijungimai neįtraukiami į scenario_ms. Pašalinimas DELETE užklausomis į scenarijų įeina. xUnit trukmė nėra demonstracijos matavimas.

Hierarchijos 200 ir 404 (įskaitant kito gyvūno egzistuojančią paraišką), visų rolių / savininkų ribos, invalid payload, filtrai, puslapiai, konfliktai ir cleanup yra pilname rinkinyje. Vienalaikių patvirtinimų garantija papildomai tikrinama ApplicationTests ir tikru DB unikaliu indeksu.

[Tikslūs rankiniai L1 žingsniai, kūnai ir visi 50 laukiami statusai](C:/AI-Workspace/Outputs/laikina-letena/L1_Patikra_ir_ekranvaizdziu_instrukcija.md). [L2 rankiniai žingsniai ir ekranvaizdžiai](C:/AI-Workspace/Outputs/laikina-letena/L2_Patikra_ir_ekranvaizdziu_instrukcija.md). Rezultatai: [L1](../../docs/verification/lab1.md), [L2](../../docs/verification/lab2.md).

L2 .NET pakartojimas tikrina tas pačias 28 užklausas be Postman JavaScript; tikras Postman Runner L2 vykdymas dar turi būti atliktas ir užfiksuotas rankiniu būdu.


## Vartotojos Postman rezultatai, 2026-12-17

Tikras Postman Desktop 12.41.3 JavaScript / GUI vykdymas patvirtintas vartotojos pateiktais ekranvaizdžiais. Visas L1 rinkinys: 283/283 assertions sėkmingi, Failed=0, Errors=0, Skipped=0, bendra Runner trukmė 10,985 s. Trumpas 5 SETUP + 17 DEMO pasirinkimas: 132/132 assertions sėkmingi, Failed=0, Errors=0, Skipped=0; bendra Runner trukmė 22,179 s. Paskutinio DEMO testo parodyta matuojamos dalies trukmė **15430 ms (15,430 s)**, setup/login neįeina; Delay=850 ms. Tai tikras Postman matavimas, atskiras nuo ankstesnio .NET Stopwatch 14933,4 ms rezultato. Apytikslės 15 s demonstracijos reikalavimas patvirtintas.

Ankstesni nepilni pasirinkimai su praleistomis priklausomomis užklausomis buvo nesėkmingi; jų 400/405 ir 401 rezultatai nelaikomi sėkme. Galutinis teisingas pasirinkimas praėjo visas patikras. Paskutinės sukurtos demonstracijos prieglaudos DELETE /api/shelters/10 grąžino 204, patikrintas tuščias kūnas ir Content-Type nebuvimas. Tai nepatvirtina atskirai Swagger sukurtų rankinių įrašų sutvarkymo.

Ekranvaizdžiai (vartotojos pateikti, ne sugeneruoti): [42-postman-full-run.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/42-postman-full-run.png), [43-postman-demo-run.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/43-postman-demo-run.png), [44-postman-demo-time.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/44-postman-demo-time.png).

Postman vykdymo ir demonstracijos spraga uždaryta. Rankinių Swagger bandymų įrašų sutvarkymas, bendras vartotojos L1 priėmimas, temos patvirtinimas / gynimas / pateikimas ir atskirai autorizuojamas Git išsaugojimas lieka atskiri punktai. Kodas, Word/PDF, L2 ir Git istorija šiuo rezultatų įrašu nekeičiami.
