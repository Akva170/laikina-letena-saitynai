# LAB 1 patikra

Atnaujinta 2026-12-17. **Parengta rankinei patikrai.** Techninė L1 užbaigimo apimtis įgyvendinta ir automatiškai patikrinta. Tikras Postman JavaScript / vartotojos Runner vykdymas ir 15,430 s DEMO patvirtinti; bendras priėmimas bei formalus atsiskaitymas sekami atskirai. Toliau nurodyti rezultatai nėra dėstytojo įvertinimas.

## L1-01–L1-10 ir papildomų reikalavimų įrodymai

Šaltiniai: Kriterijai (1).pdf 1–3 psl.; USER-REQUIREMENTS.md L1; API_documentation_testing_2026_LT.pptx fizinės 4–7 ir 21 skaidrės; AboutWbApps_module_2026_LT.pptx fizinės 11 / 15 skaidrės. Kopijos Reference/SAITYNAI, ištraukos ir šaltinių registras patikrinti. Visos tolesnių etapų eilutės toliau sekamos Obsidian 01-REQUIREMENTS; čia įgyvendinama tik L1.

Lentelės rezultatai yra šio techninio vykdymo rezultatai. Vartotojos priėmimas ir ekranvaizdžiai visoms taikomoms eilutėms dar laukia pagal [detalią instrukciją](C:/AI-Workspace/Outputs/laikina-letena/L1_Patikra_ir_ekranvaizdziu_instrukcija.md).

| ID | Realizacija | Patikra / faktinis įrodymas | 2026-12-17 rezultatas |
|---|---|---|---|
| L1-01 | [Entities.cs](../../backend/LaikinaLetena.Api/Models/Entities.cs), resursų DTO: Shelter, Animal, FosterApplication; Actor atskirai | ModelTests, DatabaseTests ir tikri CRUD atsakymai | Keli prasmingi laukai, serverio laikai ir ryšiai patikrinti |
| L1-02 | [Kontroleriai](../../backend/LaikinaLetena.Api/Controllers): kiekvienam POST, GET LIST, GET ID, PATCH, DELETE | ShelterTests, AnimalTests, ApplicationTests; ApiCollectionTests abu variantai | Visos 15 skirtingų pagrindinių operacijų patikrintos; 201 / 200 / 204 |
| L1-03 | Services filtrai AND, ID rūšiavimas; Resources.PageAsync | NavigationTests seka next, tikrina filtrus / nesikartojančius ID / tuščius puslapius; CRUD testai | Visi trys sąrašai ir filtrai / puslapiai patikrinti |
| L1-04 | Resursų ir puslapių links | NavigationTests GET seka self / tėvų / vaikų tikslus; status tikrinamas PATCH; rinkinio assertions tikrina nuorodų turinį | Veikiantys GET tikslai ir tinkamas statuso metodas patikrinti |
| L1-05 | AnimalResource + ShelterSummary | AnimalTests, rinkinio naujo gyvūno GET, schema / shelter ID ir miestas | Sudėtinis dviejų esybių atsakymas patikrintas |
| L1-06 | ShelterDbContext, tikra migracija, RESTRICT FK, du 1:N ryšiai | ModelTests / DatabaseTests / ApplicationTests; kelios paraiškos tam pačiam gyvūnui | 1:N → 1:N ir vienos aktyvios approved globoje apribojimas išliko |
| L1-07 | GET /api/shelters/{shelterId}/animals/{animalId}/foster-applications/{id} | ApplicationTests ir pilnas 50 užklausų Kestrel rinkinys: teisingi nauji S/A/P; svetimas esamas tėvas; esama paraiška kitam gyvūnui | 200 teisingai grandinei; 404 nesusijusiems egzistuojantiems ID |
| L1-08 | [Vienas 50 užklausų rinkinys](../../tests/api/lab1.postman_collection.json), tuščias aplinkos šablonas | Tikras .NET Kestrel HTTP replay: 50/50; visos 22 OpenAPI operacijos ir dokumento GET; Node vm.Script sintaksė | HTTP dalis ir tikras vartotojos Postman JS / GUI patvirtinti: 283/283; atskiriami nuo .NET |
| L1-09 | DatabaseSeed 5/10/5; esama lab1 DB | DatabaseTests izoliuoto seed patikra; tik skaitymo --inspect-db auditas darbinėje schemoje | Darbinėje schemoje 5 prieglaudos / 10 gyvūnų / 5 paraiškos; prasmingi laukai 5/10/5; nutrūkę ryšiai 0/0 |
| L1-10 | ApiExceptionHandler, DTO / PATCH validavimas, teisės, transakciniai užraktai ir indeksas | Visi 52 testai, 50 HTTP užklausų, valdomos konkurencijos regresijos; 201 Location / 204 empty | Numatyti 200/201/204/400/401/403/404/409/415; netikėtų 5xx negauta. Readiness gedimo teste tikėtinas 503 |
| OpenAPI | [Lab1OpenApiTransformer](../../backend/LaikinaLetena.Api/Infrastructure/Lab1OpenApiTransformer.cs), DTO / route metaduomenys → gyvas JSON / Swagger / [api-spec.yaml](../../api-spec.yaml) / JSON eksportas | OpenApiContractTests: JSON/YAML parseriai, OpenAPI.NET validatorius, $ref, visi media pavyzdžiai, 13 kelių / 22 operacijos, partial PATCH, eksporto palyginimas. Replay lygina HTTP kūnus su schemomis | Patikrinta; 503 ir tikri taikomi klaidų kodai aprašyti, 422 nepridėtas |
| Demonstracija | [Invoke-Lab1Demo.ps1](../../scripts/Invoke-Lab1Demo.ps1), tas pats rinkinys: 5 SETUP + 17 DEMO | Tikras Kestrel loopback, izoliuota PostgreSQL, Stopwatch, DelayMs=850 | **14933,4 ms** matuojama dalis; setup/login **777,0 ms** atskirai. Postman JS DEMO 15430 ms patvirtinta vartotojos kadru |
| L1-11 / L0-02 | Gynimo gebėjimas, temos patvirtinimas | Testai ir failai to neįrodo | Nepatvirtinta; formalus pateikimas / gynimas neatlikti |

## Šviežios patikros ir aplinkos ribos

Komandos vykdytos iš C:/AI-Workspace/Projects/laikina-letena-saitynai, Windows, .NET SDK 10.0.403 / runtime 10.0.14, vietinė PostgreSQL per esamą User Secrets ID laikina-letena-local. Nekeisti slaptažodžiai, DB / globalūs nustatymai. Izoliuotoms patikroms išlaikytos lab1_test_GUID schemos; darbinė lab1 schema tik skaityta. Sesijai naudotas esamas DOTNET_CLI_HOME / NUGET_PACKAGES po Outputs/laikina-letena/lab1-runtime.

Smėlio dėžėje .NET operacijas blokavo Service Control Manager prieigos ribojimas; komandos vykdytos su konkrečiam vietiniam veiksmui peržiūrėta išimtimi. Globalių įrankių / Postman runner nediegta. Vienintelė papildoma testų priklausomybė – Microsoft.OpenApi.YamlReader 2.12.2 (+ tranzityvus SharpYaml), skirta būtinai YAML sintaksės patikrai. Lockfile atnaujintas sąmoningai, išlaikant ankstesnį Swagger paketą.

| Patikra | Tikras rezultatas / artefaktas |
|---|---|
| dotnet restore LaikinaLetena.slnx --locked-mode | Exit 0; esamas NU1903 abiem projektams |
| dotnet build LaikinaLetena.slnx --configuration Release --no-restore | Exit 0; 0 klaidų, 2 NU1903 įspėjimai; C# įspėjimų nėra |
| dotnet format LaikinaLetena.slnx --no-restore --verify-no-changes | Exit 0; įrankis pranešė apie workspace įkėlimo įspėjimus |
| dotnet test LaikinaLetena.slnx --no-restore | **52/52 sėkmingi, 0 praleistų**, [TRX](C:/AI-Workspace/Outputs/laikina-letena/lab1-completion-2026-12-17/lab1-final.trx) |
| Update-OpenApi.ps1, po to įprastas kontrakto testas visame rinkinyje | Abu eksportai sugeneruoti; patikroje jų atitikimas sėkmingas; failai nekeičiami be update režimo |
| Pilnas ApiCollectionTests variantas | **50/50 HTTP užklausų**, visos 22 dokumentuotos operacijos; realūs kūnai atitinka schemas |
| Trumpas ApiCollectionTests variantas | 22/22: 5 setup + 17 DEMO, 15 unikalių CRUD/LIST; 400 invalid payload, 201 + Location, 204 empty ir 404 po pašalinimo |
| Invoke-Lab1Demo.ps1 -DelayMs 850 | [Matavimo išvestis](C:/AI-Workspace/Outputs/laikina-letena/lab1-completion-2026-12-17/demo-dotnet.txt): setup_ms=777,0; scenario_ms=14933,4; 17 užklausų, 16 tarpų |
| --inspect-db (be initialize) | [Darbinės schemos auditas](C:/AI-Workspace/Outputs/laikina-letena/lab1-completion-2026-12-17/working-db-audit.txt): 5/10/5; nėra nutrūkusių ryšių; tik SELECT |
| Tikras vietinis /health/ready ir OpenAPI / Swagger HTTP | Readiness 200; gyvas 13 kelių kontraktas; Swagger puslapis / asset / saugos testai sėkmingi. Laikinas API procesas sustabdytas |
| Node vm.Script visiems collection / request event skriptams | Sintaksė galiojanti; **tai nevykdo Postman pm API ar JS scenarijų** |
| Tikras Postman JS / Newman / Postman GUI | **Patvirtinta vartotojos Postman Desktop 12.41.3**: visas rinkinys 283/283; DEMO 132/132, 15430 ms; žr. naujausią rezultatų įrašą |
| Vartotojos rankinis priėmimas ir ekranvaizdžiai | **Pending**, parengta detali lietuviška instrukcija; rezultatai neišgalvoti |

Matavimo ribos: Stopwatch pradėtas prieš pirmą DEMO užklausą, sustabdytas po paskutinės DEMO patikros. 850 ms tarpai yra sąmoningas stebimos demonstracijos tempas, įtrauktas į 14933,4 ms; tai ne API našumo etalonas. Login / diagnostika į setup_ms, testinės schemos paruošimas / seed / pašalinimas ir pirminis gyvo kontrakto gavimas už abiejų intervalų. DELETE kūrinių sutvarkymas įeina į DEMO. Bendra dotnet / xUnit trukmė nėra šis matavimas. Postman vykdymas gali užtrukti kitaip; tikras laikas turi būti pateiktas po jo paleidimo.

Baigiamojoje peržiūroje --inspect-db auditas papildytas esamų trijų lentelių buvimo patikra: prieš pirmą inicializaciją tik duomenų auditas praleidžiamas, pirminė ryšio / lentelių apžiūra išlieka. Šaka su esama lab1 schema pakartotinai įvykdyta; tuščios DB šaka peržiūrėta statiškai, nauja DB tam nekurta. Po šio tik skaitymo patikslinimo Release build ir formato patikra pakartoti.

NU1903: NuGet aptiko esamą Microsoft.Bcl.Cryptography 10.0.2; [Microsoft saugos pranešimas](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) apima ir įdiegtą .NET 10.0.14 runtime, pataisyta 10.0.16. Platus SDK / runtime / priklausomybių saugos atnaujinimas šiame siaurame L1 pavedime neatliktas; įspėjimas neužslopintas. Tai likęs aplinkos ribojimas, ne sėkmingos saugumo patikros deklaracija.

## Priėmimas ir Git

[Rankinė instrukcija](C:/AI-Workspace/Outputs/laikina-letena/L1_Patikra_ir_ekranvaizdziu_instrukcija.md) nurodo 15 pagrindinių operacijų įvestis, rolių keitimą, visas hierarchijos 200/404 grandis, teisių / būsenų klaidas, 44 ekranvaizdžių kontrolines vietas, Postman pasirinkimus ir tik naujų įrašų sutvarkymą. Server response atskirtas nuo Example Value. Specifikacija pateikta struktūriniu YAML / JSON; Swagger kadrai jos nepakeičia.

Šaka lab1, HEAD 6451c467b59e8ec746b96f10ffd9233ed69540c2. Pradiniai neįrašyti Swagger / dokumentacijos pakeitimai integruoti; Swagger UI paketas ir ankstesni SwaggerTests išlaikyti. Iki 2026-12-17 galutinio išsaugojimo leidimo Git rašymo nebuvo. Šis L1 snapshot parengtas vienam autorizuotam vietiniam commit; push neautorizuotas.

LAB 2, React, Docker, deployment ir galutinė akademinė ataskaita nepradėti. Word / PDF ataskaitos nekeistos. Kol nėra vartotojos rezultatų, etapas nežymimas galutinai priimtu.

## Ankstesnių patikrų istorija

Žemiau išsaugoti ankstesni faktai su jų datomis. Senesni 47/49 testų ir 40 užklausų skaičiai nėra dabartinė būsena; dabartinė matrica ir rezultatai pateikti aukščiau.

## Tarpinės patikros

- Health endpoint testas pirmiausia grąžino 404; po realizacijos 1/1 testas sėkmingas.
- Modelio kūrimo, FK apsaugos aprašo, prasmingo seed ir tikro PostgreSQL unikalaus patvirtinimo apribojimo patikros: 4/4 testai sėkmingi.
- Autentifikuotas ryšys su vietine `laikina_letena` baze patvirtintas kaip `laikina_letena_app`; iki migracijos naudotojo lentelių nerasta.
- Pirminė migracija pritaikyta tik naujai `lab1` schemai. Parengta 5 prieglaudos, 10 gyvūnų, 5 paraiškos ir 5 sintetinės paskyros.
- Integraciniai DB testai kiekvienam bandymui kuria atskirą `lab1_test_<GUID>` schemą tik patikrintoje vietinėje projekto DB. Baigus šalinama tik tam bandymui sukurta schema; `lab1` ir kiti duomenys neliečiami.
- User Secrets raktų buvimas patvirtintas; slaptos reikšmės į dokumentaciją ir Git neįtrauktos.

- Bazinio JWT login testai pirmiausia grąžino 404; po realizacijos bendras patikrų rezultatas 7/7 sėkmingas. Patikrintas prisijungimas, neteisingi duomenys ir neleistino role lauko atmetimas. Tokenų atnaujinimas ir logout šiame etape neįgyvendinti.

- Prieglaudų CRUD / LIST: šešios patikros pirmiausia grąžino 404. Po realizacijos bendras rezultatas 13/13 sėkmingas: miesto filtras, puslapiai, hypermedia self, kūrimas / dalinis keitimas / šalinimas, 401, svetimos prieglaudos 403, FK konfliktas 409 ir 404.

- Gyvūnų devynios HTTP patikros pirmiausia grąžino 404. Po realizacijos bendras rezultatas 22/22 sėkmingas: CRUD, visų filtrų derinys, sudėtinis atsakymas, nuorodų tikslai, prieglaudos sąrašas, teisių / FK ribos, PATCH null ir validavimas.

- Paraiškų septynios HTTP patikros pirmiausia grąžino 404. Po realizacijos bendras rezultatas 29/29 sėkmingas: CRUD, savininko / prieglaudos apimtis, visi trys hierarchinio URL ID, datos, būsenos, priežastys, rankinis priėmimo atidarymas ir konkuruojantys patvirtinimai. Dviem HTTP užklausoms gauta viena 200 ir viena 409; DB liko viena approved ir viena pending paraiška.
- Visos paraiškų mutacijos užrakina tą pačią gyvūno eilutę; FK ir dalinis unikalus indeksas lieka papildoma DB apsauga.

## Vykdytos patikros

Komandos vykdytos iš `C:\AI-Workspace\Projects\laikina-letena-saitynai` su SDK 10.0.403 ir PostgreSQL 18.6. Sesijoje naudotas atskiras DOTNET_CLI_HOME po Outputs, nekeičiant globalių nustatymų.

| Komanda / bandymas | Tikras rezultatas |
|---|---|
| `dotnet test LaikinaLetena.slnx --no-restore --logger 'console;verbosity=minimal'` | 47/47 sėkmingi, 0 praleistų; tikra PostgreSQL |
| `dotnet test LaikinaLetena.slnx --no-restore --filter FullyQualifiedName~ApiCollectionTests` | 40/40 HTTP užklausų tikrame Kestrel, visos OpenAPI operacijos padengtos |
| `dotnet build LaikinaLetena.slnx --configuration Release --no-restore` | Sėkminga, 0 klaidų ir 0 įspėjimų |
| `dotnet format LaikinaLetena.slnx --no-restore` | C# formatas suvienodintas; migracijos pakeitimai tik formato / namespace stiliaus |
| `dotnet format LaikinaLetena.slnx --no-restore --verify-no-changes` | Sėkminga, exit code 0 |
| `dotnet run --project backend/LaikinaLetena.Api --no-build --launch-profile http` | API realiai klausė localhost:5123; po patikros sustabdytas Ctrl+C |
| GET `/health`, `/health/ready`, `/api/shelters?pageSize=1`, `/api/animals/1` prieš darbinę lab1 DB | Visi 200 |
| GET `/openapi/v1.json` iš to paties proceso | Tikras OpenAPI 3.1.1 eksportas `docs/openapi/lab1.openapi.json`: 13 kelių ir 22 operacijos; POST 201 ir DELETE 204 papildomai tikrinami testu |

Pradinės migracijos bandymas pirmiausia parodė tuščią migracijų istoriją, nes ankstesnis testų įrankis kūrė modelio lenteles. Testų schema dabar ruošiama iš tikro migracijos SQL, pakeičiant tik fiksuotą lab1 vardų sritį į tam bandymui sugeneruotą vardą. Tikrinama viena pritaikyta migracija ir nepritaikytų migracijų nebuvimas. Darbinė schema neliečiama.

OpenAPI statusų testas aptiko, kad IActionResult metodams trūko 201 / 204 metaduomenų, nors HTTP statusai jau buvo teisingi. Pridėjus ProducesResponseType visų trijų objektų kūrimui ir šalinimui, bendra 39 testų patikra sėkminga.

## Galutinė kodo peržiūra

Atskira visos L1 šakos read-only peržiūra nustatė du P2 defektus: U+0000 teksto laukuose / filtruose pasiekdavo PostgreSQL ir sukeldavo 500, o konkuruojantys tuščios prieglaudos šalinimai galėjo sukelti EF concurrency išimtį ir 500. `InputBoundaryTests` visi 8 bandymai pirmiausia nesėkmingai pakartojo šiuos atvejus.

Pataisos: bendras tekstų validavimas prieš DB, taip pat ir sąrašams / login; prieglaudos PATCH / DELETE dabar vykdomi transakcijoje su tos eilutės FOR UPDATE užraktu. Testas laiko valdomą DB užraktą, sulaukia dviejų tikrų užblokuotų HTTP užklausų ir jį atleidžia – todėl lenktynė nėra grindžiama vien laiko spėjimu. Po pataisų gauti 400 tekstams ir viena 204 / viena 404 šalinimui; visas rinkinys 47/47 sėkmingas. Kritinių ar svarbių neištaisytų peržiūros radinių neliko.

Peržiūroje nevertintas Postman JavaScript variklis, produkcinė autentifikacija, viešas publikavimas ar atidėti L2 / L3 darbai – šios ribos aiškiai paliktos už dabartinio vietinio L1 etapo.

## Versijos išsaugojimas

Saugykla `Akva170/laikina-letena-saitynai` skirta dabartinei parengtai L1 būsenai. Pradinė main ir lab1 šakų būsena išsaugoma vienu bendru pradiniu commit be ankstesnės istorijos. Tikras SHA ir nuotolinio išsaugojimo rezultatas pateikiami užbaigimo santraukoje po push.

Vieno vykdymo prompto metu tarpiniai commit ir push nekuriami. Užbaigus bei patikrinus visą to prompto apimtį leidžiamas ne daugiau kaip vienas galutinis commit / push, jeigu tam suteikta atitinkama autorizacija. Laboratorinių šakos išlaiko jų etapų būsenas.

## Ribos ir likę etapai

- Temos patvirtinimas su dėstytoju negautas; L0-02 ir atsiskaitymas atskiri nuo techninės L1 patikros.
- L1 vietinis: JWT login ir trys rolės veikia, bet registracija, refresh, logout / atšaukimas ir darbuotojų priskyrimo API yra L2 darbai. Pasirašymo raktas atmintyje; kitu nei Development režimu paleidimas sustabdomas.
- React UI, vaizdų failai, talpinimas ir debesijos paskyros nekurti. Tiekėjas dar nepasirinktas.
- Postman grafinė programa nevykdyta; tas pats HTTP rinkinys patikrintas .NET vykdytoju. Postman JavaScript variklis nepaleistas.
- Ilgo `_CSharp.docx` maketo / turinio puslapių patikra ir L1-11 gynimo mokymas neįtraukti į šį etapą.

## Swagger papildymas, 2026-11-09

Pridėtas vietinis Swagger UI adresu `http://localhost:5123/swagger`, naudojantis esamą `/openapi/v1.json`. Naudojamas tik UI paketas 10.3.1; atskiras SwaggerGen dokumentas nekuriamas. OpenAPI apraše Bearer JWT schema taikoma metodams su autorizacijos metaduomenimis. Vieši metodai ir login išlieka vieši.

- Prieš realizaciją abu nauji `SwaggerTests` nesėkmingai atkartojo trūkstamą puslapį (404) ir Bearer aprašą.
- Po realizacijos visame rinkinyje **49/49 testai sėkmingi**, 0 praleistų; išlieka ir 40 HTTP užklausų tikrame Kestrel bei PostgreSQL patikra. TRX išsaugotas vietiniame Outputs aplanke `laikina-letena/lab1-swagger-2026-11-09`.
- Release build: **0 klaidų / 0 įspėjimų**. `dotnet format --verify-no-changes`: exit code 0.
- Naršyklėje per Swagger **Try it out → Execute** įvykdyta GET `/api/shelters?PageSize=1`: **200**, gautas tikras darbinės DB JSON su puslapių ir navigacijos duomenimis. Ekranvaizdis išsaugotas vietiniame Outputs aplanke `laikina-letena/lab1-swagger-2026-11-09/swagger-get-shelters.png`.
- Authorize laukas ir tokeno pašalinimas perkrovus puslapį patikrinti su neslaptu negaliojančiu bandomuoju tekstu. Naršyklės nustatymai: `persistAuthorization=false`, `validatorUrl=null`. Galiojantis login ir apsaugotų metodų veikimas tikrinti integraciniais testais; tikro slaptažodžio į naršyklės automatiką neįvesta.
- Įprastu `localhost:5123` adresu atskirai patikrinta `/health/ready`: **200**. OpenAPI eksportas atnaujintas iš šio adreso; laikinas patikros `5124` procesas sustabdytas.
- Atskira kodo peržiūra parodė laikiną eksporto serverio adresą; eksportas pataisytas. Kitų svarbių kodo radinių nenustatyta. Nepriklausomas pakartotinis Swagger testų paleidimas peržiūros metu rezultato negrąžino ir nutrauktas; jis nelaikomas papildomu sėkmingu bandymu.

Postman rinkinys nekeistas. Importo, vietinio slaptažodžio ir vykdymo žingsniai papildyti `tests/api/README.md`. Postman grafinė programa ir jos JavaScript variklis šio papildymo metu nepaleisti. Swagger demonstracija ir ekranvaizdžių nurodymai pateikti `docs/openapi/README.md`. React UI, LAB 2 funkcijos ir publikavimas šiuo papildymu nepradėti.

## Pakartotinė patikra ir ataskaita, 2026-11-12

Pakartotinai paleistas visas rinkinys: **49/49 testai sėkmingi**, 0 nesėkmingų ir 0 praleistų. TRX: `C:\AI-Workspace\Outputs\laikina-letena\lab1-report-update-2026-11-12\lab1-final.trx`. Release surinkimas: 0 klaidų, 0 įspėjimų. Formato patikra su `--verify-no-changes` baigėsi exit code 0.

L0–L1 Word ataskaita aplanke `C:\AI-Workspace\Outputs\laikina-letena` atnaujinta: Swagger UI aprašas, nauja testų grupė, 49 testų suma, lapkričio 12 d. patikros data ir faktas, kad naujausi vietiniai pakeitimai dar neįtraukti į commit / push. Išlaikyti ankstesni stiliai, 14 puslapių ir 19 turinio pozicijų puslapiai. Darbinės DB kiekių lentelė išlaiko savo tikrą lapkričio 9 d. patikros datą.

Atnaujinta `C:\AI-Workspace\Outputs\laikina-letena\L1_Patikra_ir_ekranvaizdziu_instrukcija.md`: bendra Swagger / Postman rankinė seka, visų 40 užklausų laukiami statusai, ekranvaizdžių vietos ir trijų objektų hierarchijos 200 / 404 demonstracija. Tai veiksmų instrukcija, o ne atliktos rankinės patikros protokolas. Rankiniai rezultatai bei nauji vartotojos ekranvaizdžiai iš anksto neįrašyti; Postman grafinės programos vykdymas tebėra nepatvirtintas.


## Vartotojos Postman rezultatai, 2026-12-17

Tikras Postman Desktop 12.41.3 JavaScript / GUI vykdymas patvirtintas vartotojos pateiktais ekranvaizdžiais. Visas L1 rinkinys: 283/283 assertions sėkmingi, Failed=0, Errors=0, Skipped=0, bendra Runner trukmė 10,985 s. Trumpas 5 SETUP + 17 DEMO pasirinkimas: 132/132 assertions sėkmingi, Failed=0, Errors=0, Skipped=0; bendra Runner trukmė 22,179 s. Paskutinio DEMO testo parodyta matuojamos dalies trukmė **15430 ms (15,430 s)**, setup/login neįeina; Delay=850 ms. Tai tikras Postman matavimas, atskiras nuo ankstesnio .NET Stopwatch 14933,4 ms rezultato. Apytikslės 15 s demonstracijos reikalavimas patvirtintas.

Ankstesni nepilni pasirinkimai su praleistomis priklausomomis užklausomis buvo nesėkmingi; jų 400/405 ir 401 rezultatai nelaikomi sėkme. Galutinis teisingas pasirinkimas praėjo visas patikras. Paskutinės sukurtos demonstracijos prieglaudos DELETE /api/shelters/10 grąžino 204, patikrintas tuščias kūnas ir Content-Type nebuvimas. Tai nepatvirtina atskirai Swagger sukurtų rankinių įrašų sutvarkymo.

Ekranvaizdžiai (vartotojos pateikti, ne sugeneruoti): [42-postman-full-run.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/42-postman-full-run.png), [43-postman-demo-run.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/43-postman-demo-run.png), [44-postman-demo-time.png](C:/AI-Workspace/Outputs/laikina-letena/L1-ekranvaizdziai/44-postman-demo-time.png).

Postman vykdymo ir demonstracijos spraga uždaryta. Rankinių Swagger bandymų įrašų sutvarkymas, bendras vartotojos L1 priėmimas, temos patvirtinimas / gynimas / pateikimas ir atskirai autorizuojamas Git išsaugojimas lieka atskiri punktai. Kodas, Word/PDF, L2 ir Git istorija šiuo rezultatų įrašu nekeičiami.


## Patikra prieš autorizuotą commit, 2026-12-17

Pakartoti Release konfigūracijos testai: **52/52 sėkmingi**, 0 praleistų. TRX: C:/AI-Workspace/Outputs/laikina-letena/lab1-completion-2026-12-17/lab1-precommit.trx. Išlieka esami NU1903 įspėjimai. Peržiūrėti 22 failai, tikrų sukonfigūruotų paslapčių ar JWT nerasta; kolekcijos tokenų reikšmės ir aplinkos šablono demoPassword tušti. Vartotoja leido vieną galutinį vietinį commit; push neatliekamas.
