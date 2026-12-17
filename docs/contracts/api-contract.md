# LAB 1–2 API sutartis

Versija: 2026-12-17 (LAB 2). API skirta vietiniams LAB 1–2 etapams. LAB 1 išteklių sutartis nepakeista; LAB 2 pridėjo registraciją, refresh rotaciją, logout / sesijų atšaukimą ir rolių priskyrimą. Visa auth sutartis – [auth-contract.md](auth-contract.md). Viešas publikavimas nevykdomas.

## Ištekliai ir operacijos

Visi keliai prasideda `/api`. ID yra teigiami `long`. Kiekvienam ištekliui teikiami POST kolekcijai, GET kolekcijai, GET pagal ID, PATCH pagal ID ir DELETE pagal ID.

| Išteklius | Kolekcijos kelias | Filtrai |
|---|---|---|
| Prieglauda | `/shelters` | `search`, `city` |
| Gyvūnas | `/animals` | `search`, `shelterId`, `species`, `sex`, `acceptingApplications` |
| Globos paraiška | `/foster-applications` | `animalId`, `shelterId`, `status` |

Papildomi keliai:
- GET `/shelters/{shelterId}/animals`: tos prieglaudos gyvūnai.
- GET `/shelters/{shelterId}/animals/{animalId}/foster-applications`: tik to gyvūno paraiškos; netinkama prieglaudos ir gyvūno pora grąžina 404.
- GET `/shelters/{shelterId}/animals/{animalId}/foster-applications/{id}`: tikrina visą trijų ID grandinę.
- PATCH `/foster-applications/{id}/status`: darbuotojo / administratoriaus sprendimas su `status` ir, kai būtina, `reason`.
- GET `/health`: proceso patikra; GET `/health/ready`: DB ryšio patikra be slaptos informacijos.

Vykdomos sutarties pirminis šaltinis – DTO / maršrutai ir Infrastructure/Lab1OpenApiTransformer.cs; [YAML](../../api-spec.yaml) ir [JSON](../openapi/lab1.openapi.json) yra tikrinami eksportai. POST grąžina 201, Location ir resursą; GET / PATCH – 200; DELETE – 204 be turinio. Neegzistuojantys ir nesusiję hierarchijos ID – 404; neteisinga įvestis / JSON – 400; būsenų, ryšių ar vienintelės patvirtintos globos konfliktas – 409. Paraiškų prieigai trūkstant galiojančio prisijungimo – 401, netinkamai rolei ar svetimiems duomenims – 403. Nepalaikomas kūno medijos tipas – 415; readiness DB / migracijų neparengties atsakas – 503. Programos grąžinamos netikėtos klaidos – 500 su saugiu ProblemDetails ir laikomos nepavykusia patikra. Netikėtos klaidos neatskleidžia DB detalių; numatyti klaidingi scenarijai neturi sukelti 500.

## Duomenų sutartys

Visi trys objektai turi `id`, `createdAt`, `updatedAt`; datos `YYYY-MM-DD`, laikai UTC ISO 8601. Įrašo sukūrimo / atnaujinimo laikas ir savininkas skaičiuojami serveryje. Užklausose nenumatyti laukai atmetami, o ne tyliai perimami.

- Shelter: `name` 2–120, `description` iki 2000, `city` 2–100, `address` 2–250, `email` tinkamas adresas iki 254, `phone` 7–30 simbolių. Visi šie laukai privalomi.
- Animal: `shelterId`, `name` 1–100, `species` (`dog`, `cat`, `other`), `sex` (`female`, `male`, `unknown`), neprivaloma `birthDate` ne ateityje, `description` iki 2000, neprivaloma `photoUrl` (http/https arba vietinis kelias nuo `/`, ne `//`), `acceptingApplications`.
- FosterApplication kūrimas: `animalId`, `startDate`, `endDate` (griežtai vėlesnė), `phone` 7–30, `conditions` 5–2000. `applicantId` ir `status` nepriimami iš kūrimo užklausos. Nauja paraiška visada `pending`.
- Paraiškos bendras PATCH keičia tik `startDate`, `endDate`, `phone`, `conditions`; globėjas keičia tik savo laukiančią paraišką, administratorius – bet kurią laukiančią paraišką pagal L0 valdymo taisyklę. Būsena keičiama atskiru sprendimo keliu. Paraišką sau pateikia tik globėjas; administravimo rolės naudojamos jos nagrinėjimui.

PATCH yra dalinis JSON objektas: nepateikti laukai išlieka, `null` gali panaikinti tik neprivalomą reikšmę. Nežinomi laukai, tuščias objektas ir netinkami tipai – 400. Privalomo lauko panaikinimas negalimas. `shelterId`, `animalId` ir savininkas redagavimu neperkeliami kitam tėvui.

Teksto laukuose ir tekstiniuose filtruose U+0000 nepriimamas – grąžinama 400 prieš DB užklausą. Prieglaudos PATCH ir DELETE serializuojami tos prieglaudos eilutės užraktu; po konkuruojančio pašalinimo antra užklausa gauna 404, o ne 500.

Sąrašų parametrai: `page` nuo 1, `pageSize` 1–100, numatyta 20. Rezultatas `{ items, page, pageSize, totalCount, totalPages, links }`; stabilus rūšiavimas pagal ID. Filtrai derinami AND; teksto paieška nejautri raidžių dydžiui. Klaidingi ID, enum, boolean ir puslapio parametrai – 400; puslapis už ribų – 200 su tuščiu items. `links` turi self / first / last ir galimus next / previous. Resursų nuorodos turi self ir tėvinių / vaikinių resursų ryšius. Gyvūno detalėse grąžinama ir prieglaudos santrauka: sudėtinis atsakymas iš dviejų esybių.

## Paraiškų vientisumas

`pending` → `approved` arba `rejected`; `approved` → `cancelled` arba `completed`. Atmetimas / atšaukimas reikalauja priežasties. Vienas gyvūnas turi daug paraiškų, tačiau vienu metu tik vieną `approved`; tai užtikrina ir PostgreSQL dalinis unikalus indeksas. Kuriant paraišką bei priimant sprendimą gyvūno eilutė užrakinama transakcijoje, kad patvirtinimas nekonkuruotų su paraiškos pateikimu ar priėmimo požymio keitimu. Patvirtinimas uždaro naujų paraiškų priėmimą; užbaigimas / atšaukimas jo automatiškai neatidaro. Kitos laukiančios paraiškos automatiškai neatmetamos.

Prieglauda su gyvūnais / darbuotojais ir gyvūnas su paraiškomis nešalinami. Globėjas šalina savo `pending`; administratorius gali šalinti kitas būsenas, išskyrus galiojančią `approved`. Susijusių įrašų apribojimai dubliuojami FK taisyklėmis, kad lenktynės nevirstų 500.

## Vietinis autentifikavimas

Auth keliai: POST `/api/auth/register` (201, tik `caregiver`), POST `/api/auth/login` ir POST `/api/auth/refresh` (200, `Cache-Control: no-store`), POST `/api/auth/logout` (204), GET `/api/auth/me` (200), administratoriui – GET `/api/users` ir PATCH `/api/users/{id}/role`. Access JWT (HS256, 15 min.) turi `sub`, `role`, `sid`, `jti`; refresh tokenas (7 d.) yra neskaidri 43 simbolių reikšmė, DB laikomas tik jos SHA-256. Kiekvienai užklausai tikrinamas parašas, `iss` / `aud`, galiojimas ir ar `sid` sesija neatšaukta – todėl logout, pakartotinis refresh tokeno panaudojimas ir rolės pakeitimas tokeną nutraukia iškart, nelaukiant 15 min.

Antraštė `Authorization: Bearer ...` patikrinama serveryje. Paraiškos savininkas gaunamas iš patikrinto tokeno, rolė nepriimama iš užklausos DTO. X-Lab-Actor-Id nenaudojama. Pradiniai vietiniai naudotojai paruošiami su slaptažodžių hash, naudodami tik lokaliai įvestą kūrimo slaptažodį iš User Secrets. Pasirašymo raktas `Jwt:SigningKey` (bent 256 bitai) laikomas User Secrets; jo nesant API nepasileidžia. Slaptažodžiai, raktas ir DB connection string į Git nepatenka. Paleidimas ne Development režimu draudžiamas iki publikavimo etapo. Visi 401 turi `WWW-Authenticate: Bearer`.

Administratorius valdo prieglaudas, gyvūnus, paraiškas ir naudotojų roles (išskyrus savo); darbuotojas tvarko tik priskirtos prieglaudos gyvūnus / paraiškas ir gali redaguoti jos informaciją; globėjas valdo tik savo laukiančias paraiškas. Vieši GET leidžiami prieglaudoms ir gyvūnams. Testinių naudotojų duomenyse nėra slaptažodžių ar realių asmens kontaktų.

## Patikros

Kiekvienam CRUD ir LIST – teigiamas scenarijus; papildomai neteisingi DTO, neegzistuojantys / nesusiję ID, FK konfliktai, datų ribos, PATCH išsaugojimas / null, puslapiavimo ribos, kombinaciniai filtrai, hypermedia tikslai, sudėtinis gyvūno atsakymas ir dviejų patvirtinimų lenktynės. Tikros PostgreSQL patikros atskiriamos nuo grynų validavimo testų. Testų DB / schemos neturi keisti kitų duomenų.

Techninis pagrindas: [ASP.NET Core integraciniai testai](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0), [PostgreSQL daliniai indeksai](https://www.postgresql.org/docs/18/indexes-partial.html), [Npgsql EF Core provider](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/10.0.3).


## Kontrakto patikslinimai

Animal kūrimui privalomi shelterId, name ir description. Nenurodžius species naudojama other, sex – unknown, acceptingApplications – true. PATCH turi atskiras schemas be privalomų atskirų laukų, su minProperties=1 ir additionalProperties=false. Nenurodytos reikšmės išlieka, null panaikina tik birthDate / photoUrl.

Update-OpenApi.ps1 atnaujina abu eksportus iš to paties gyvo generatoriaus TestServer aplinkoje, DB nereikia. Su -Check ar įprastu OpenApiContractTests vykdymu failai nekeičiami. Tikrinami 22 keliai / 31 operacija, JSON ir YAML sintaksė, OpenAPI taisyklės, lokalios nuorodos, media pavyzdžiai ir atitikimas. ContractAssertions tikrina šiame kontrakte naudojamus schemų raktažodžius; tai nėra bendros paskirties viso JSON Schema standarto validatorius.

92 užklausų Postman rinkinys (50 L1 + 28 `[L2]` + 14 `[2FA]`) apima visas 31 dokumentuotą API operacijas ir papildomą dokumento GET. ApiCollectionTests vykdo jo HTTP dalį tikrame Kestrel ir izoliuotose PostgreSQL schemose bei tikrina tikrus atsakymus pagal kontraktą. Postman skriptų sintaksės patikra nėra tikras Postman variklio paleidimas.

Gimimo ir globos datų tarpusavio sąlygos, nuotraukos URL, tekstų normalizavimas, teisės ir būsenų perėjimai taip pat aprašyti operacijų / schemų tekstuose ir tikrinami serverio paslaugose. Šių priklausomybių negalima pakeisti vien paprastu statiniu lauko tipu.
