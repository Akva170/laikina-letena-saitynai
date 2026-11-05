# LAB 1 patikra

Patikra: 2026-11-05. Vietinis LAB 1 realizuotas ir patikrintas. Saugykla pradėta nuo parengtos L1 failų būsenos; ankstesnė Git istorija neimportuojama. Atsiskaitymas su dėstytoju vertinamas atskirai.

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

## L1-01–L1-10 įrodymai

ID atitinka SAITYNŲ kriterijų analizę (Kriterijai (1).pdf, 1–3 psl.).

| ID | Realizacija ir įrodymas | Rezultatas |
|---|---|---|
| L1-01 | `Models/Entities.cs`: prasmingi Shelter, Animal, FosterApplication laukai; Actor atskira tapatybė | Patikrinta |
| L1-02 | Kiekvienam objektui POST, GET LIST, GET ID, PATCH, DELETE. `ShelterTests`, `AnimalTests`, `ApplicationTests`, 40 užklausų rinkinys | Patikrinta |
| L1-03 | Filtrai ir puslapiai visiems sąrašams; `NavigationTests` seka next nuorodas, tikrina nesidubliuojančius ID, tuščius rezultatus ir didelį puslapį | Patikrinta |
| L1-04 | Resursų self ir ryšių nuorodos; puslapių first / last / next / previous. GET nuorodų tikslai tikrinami `NavigationTests`; status nuorodai naudojamas PATCH | Patikrinta |
| L1-05 | AnimalResource kartu pateikia ShelterSummary; `AnimalTests` tikrina prieglaudos ID ir miestą | Patikrinta |
| L1-06 | Shelter 1:N Animal 1:N FosterApplication; migracija, RESTRICT FK. Seed turi po du gyvūnus prieglaudai, testai pateikia kelias paraiškas tam pačiam gyvūnui | Patikrinta |
| L1-07 | GET `/api/shelters/{shelterId}/animals/{animalId}/foster-applications/{id}`; nesusiję pirmas / antras / trečias ID atmetami 404 | Patikrinta |
| L1-08 | `tests/api/lab1.postman_collection.json`, tuščias aplinkos šablonas, naudojimo aprašas ir `ApiCollectionTests`: tikras Kestrel HTTP, 40 užklausų, palyginimas su visomis OpenAPI operacijomis | Patikrinta lygiaverčiu .NET vykdytoju; Postman GUI nevykdyta |
| L1-09 | Darbinės lab1 schemos seed: 5 prieglaudos, 10 gyvūnų, 5 paraiškos, 5 paskyros; `DatabaseTests` tikrina kiekius, turinį ir pakartojimą | Patikrinta |
| L1-10 | Tikri 200 / 201 + Location / 204 be turinio / 400 / 401 / 403 / 404 / 409; datos, rolės, FK, netinkamas JSON, hierarchija ir konkurencija | Patikrinta; galutiniame bandyme 500 negauta |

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
