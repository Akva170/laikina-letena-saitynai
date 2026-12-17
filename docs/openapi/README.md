# LAB 1–2 REST API

Gyva specifikacija: `http://localhost:5123/openapi/v1.json`. [Eksportuota specifikacija](lab1.openapi.json) gaunama iš veikiančio API. [Pilna sutartis](../contracts/api-contract.md) aprašo laukų ribas ir verslo taisykles, [auth sutartis](../contracts/auth-contract.md) – tokenus, sesijas ir roles, [užklausų rinkinys](../../tests/api/README.md) pateikia kiekvienos operacijos pavyzdį.

## Swagger demonstracija

Vykdyti kiekvienam demonstravimui, jei API dar nepaleistas:

```powershell
Set-Location 'C:\AI-Workspace\Projects\laikina-letena-saitynai'
dotnet run --project backend/LaikinaLetena.Api --launch-profile http
```

1. Naršyklėje atidaryti **http://localhost:5123/swagger**. Jei jau buvo paleista ankstesnė API versija, ją sustabdyti Ctrl+C ir paleisti šia komanda iš naujo.
2. Skiltyje `Shelters` išskleisti **GET /api/shelters**, spausti **Try it out**, į `PageSize` įvesti `1` ir spausti **Execute**. Tikras rezultatas pateikiamas **Server response** dalyje: 200 ir JSON su `items`, puslapių duomenimis bei `links`.
3. Skiltyje `Animals` vykdyti **GET /api/animals/{id}**, `id` – `1`. Atsakyme matoma gyvūno informacija kartu su `shelter` ir navigacinėmis nuorodomis.
4. Skiltyje `Auth` išskleisti **POST /api/auth/login** → **Try it out**. Pakeisti visą `Request body` šiuo JSON, vietoje nurodyto teksto įrašant anksčiau nustatytą demonstracinių paskyrų slaptažodį:

```json
{
  "email": "admin@example.test",
  "password": "vietinis demonstracinių paskyrų slaptažodis"
}
```

5. Spausti **Execute**. Gavus 200 nukopijuoti tik `accessToken` reikšmę be kabučių. Viršuje **Authorize** → įklijuoti tokeną be `Bearer` → **Authorize** → **Close**. PostgreSQL paskyros slaptažodis login užklausai netinka.
6. Skiltyje `Applications` vykdyti **GET /api/foster-applications** → **Try it out** → **Execute**. Administratoriaus prisijungimui laukiama 200. Hierarchijai tikrinti galima **GET /api/shelters/{shelterId}/animals/{animalId}/foster-applications/{id}**, visus tris ID įvedant `1` (jei pradiniai įrašai nepakeisti).
7. Rolėms palyginti pakartoti login su `caregiver1@example.test`, per **Authorize** pasirinkti **Logout**, tada įvesti naują tokeną. Globėjo sąraše grąžinamos jo paraiškos. Vien login užklausa ankstesnio Authorize tokeno nepakeičia.

Tokenas galioja 15 minučių; paleidus API iš naujo ar perkrovus Swagger puslapį reikia autorizuoti iš naujo. **Authorize → Logout** pašalina tokeną tik iš Swagger; serverio sesiją atšaukia **POST /api/auth/logout** (204), po kurio tas pats tokenas gauna 401. Naujas access tokenas be slaptažodžio gaunamas per **POST /api/auth/refresh** su `{"refreshToken":"..."}`; senas refresh tokenas po to nebegalioja. Login ir refresh atsakymų ekranvaizdžiuose tokenų reikšmes uždengti. [L2 rankinė seka](C:/AI-Workspace/Outputs/laikina-letena/L2_Patikra_ir_ekranvaizdziu_instrukcija.md).

Kūrimui ir šalinimui naudoti atskirus demonstracinius įrašus. Visą su kūrimu / keitimu / šalinimu susijusį scenarijų patogiau vykdyti parengtu Postman rinkiniu, kuris pabaigoje pašalina savo sukurtus įrašus. PATCH kūno lauke įvesti konkretų dalinį JSON, pvz. `{"conditions":"Saugi namų aplinka ir kasdienė priežiūra."}`; Swagger pateikia atskiras ShelterPatch, AnimalPatch ir ApplicationPatch schemas bei netuščius dalinio keitimo pavyzdžius. Atskiri laukai neprivalomi, bet būtinas bent vienas leidžiamas laukas. Laukai ir apribojimai pateikti [API sutartyje](../contracts/api-contract.md).

Ekranvaizdžiams pakanka GET prieglaudų sąrašo, GET gyvūno su `shelter` ir hierarchinės GET paraiškos rezultato. Palikti matomą metodą, URL, **Server response** statusą ir JSON. Prisijungus Swagger **Curl** dalyje gali rodyti Authorization antraštę su tokenu, todėl šią dalį iškirpti arba uždengti. Vien **Responses / Example Value** yra aprašo pavyzdys, ne įvykdytos užklausos įrodymas.

Swagger UI naudoja tą patį gyvą OpenAPI dokumentą; serverio teisės nekeičiamos. UI failai teikiami vietoje iš fiksuoto `Swashbuckle.AspNetCore.SwaggerUI` 10.3.1 paketo, tokenas neišsaugomas naršyklės saugykloje, išorinis specifikacijos validatorius išjungtas. Integracija remiasi [ASP.NET Core OpenAPI UI dokumentacija](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/using-openapi?view=aspnetcore-10.0) ir [OpenAPI keitimo dokumentacija](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0).

## Operacijos

| Kelias | Metodai ir sėkmingi statusai | Prieiga |
|---|---|---|
| `/api/shelters` | GET 200, POST 201 | GET viešas; kūrimas administratoriui |
| `/api/shelters/{id}` | GET 200, PATCH 200, DELETE 204 | GET viešas; PATCH administratoriui / savo darbuotojui; DELETE administratoriui |
| `/api/animals` | GET 200, POST 201 | GET viešas; kūrimas administratoriui / savo darbuotojui |
| `/api/animals/{id}` | GET 200, PATCH 200, DELETE 204 | GET viešas; rašymas administratoriui / savo darbuotojui |
| `/api/foster-applications` | GET 200, POST 201 | Prisijungus; globėjas pateikia sau |
| `/api/foster-applications/{id}` | GET 200, PATCH 200, DELETE 204 | Pagal savininką, rolę ir būseną |
| `/api/foster-applications/{id}/status` | PATCH 200 | Administratorius / savo prieglaudos darbuotojas |
| `/api/shelters/{shelterId}/animals` | GET 200 | Viešas; tik šios prieglaudos gyvūnai |
| `/api/shelters/{shelterId}/animals/{animalId}/foster-applications` | GET 200 | Pagal rolę / savininką; tikrinama prieglaudos ir gyvūno pora |
| Ankstesnis kelias + `/{id}` | GET 200 | Tikrinami visi trys susiję ID ir teisės |
| `/api/auth/register` | POST 201 | Viešas; sukuria tik globėją |
| `/api/auth/login` | POST 200 | El. paštas ir slaptažodis; access + refresh tokenai |
| `/api/auth/refresh` | POST 200 | Refresh tokenas; rotacija, pakartojimas atšaukia sesiją |
| `/api/auth/logout` | POST 204 | Prisijungus; atšaukia dabartinę sesiją |
| `/api/auth/me` | GET 200 | Prisijungus; savo profilis |
| `/api/users` | GET 200 | Administratorius; filtrai `role`, `shelterId` |
| `/api/users/{id}/role` | PATCH 200 | Administratorius; ne savo rolė; atšaukia naudotojo sesijas |
| `/health`, `/health/ready` | GET 200 | Proceso / DB parengtis; neparengta DB – 503 |

Sąrašai turi `page` (nuo 1), `pageSize` (1–100), `totalCount`, `totalPages`, `items`, `links`. Filtrai: prieglaudai `city`, `search`; gyvūnui `shelterId`, `species`, `sex`, `acceptingApplications`, `search`; paraiškai `animalId`, `shelterId`, `status`. Filtrai derinami AND. Kiekvienas puslapis stabiliai rūšiuojamas pagal ID.

## Užklausų ir atsakymų pavyzdžiai

Viešą sudėtinio resurso užklausą vykdyti Swagger: **GET /api/animals/{id}** → **Try it out** → `id = 1` → **Execute**. Ta pati operacija yra Postman rinkinyje.

Atsakymo struktūros pavyzdys (sutrumpintas, laiko reikšmės priklauso nuo seed vykdymo):

```json
{
  "id": 1,
  "shelterId": 1,
  "name": "Amsis",
  "species": "dog",
  "acceptingApplications": true,
  "shelter": { "id": 1, "name": "Kaunas globos namai", "city": "Kaunas" },
  "links": {
    "self": "/api/animals/1",
    "shelter": "/api/shelters/1",
    "applications": "/api/shelters/1/animals/1/foster-applications"
  }
}
```

Paraiškos kūrimas: POST `/api/foster-applications`, `Content-Type: application/json`, `Authorization: Bearer <accessToken>`. Globėjo ID gaunamas iš patikrinto tokeno.

```json
{
  "animalId": 1,
  "startDate": "2026-11-10",
  "endDate": "2026-11-24",
  "phone": "+37060012345",
  "conditions": "Atskiras kambarys ir kasdienė priežiūra."
}
```

Sėkmė – 201, `Location: /api/foster-applications/<id>`, paraiškos JSON su `status: pending`, savininku, datomis ir navigacinėmis nuorodomis. Nežinomi laukai, pavyzdžiui, klientui siunčiant `applicantId` ar `status`, atmetami 400.

Dalinis keitimas: PATCH `/api/foster-applications/<id>` su `{"conditions":"Saugi namų aplinka ir kasdienė priežiūra."}` nekeičia datų ar savininko. Būsena keičiama atskirai: PATCH `/api/foster-applications/<id>/status` su `{"status":"rejected","reason":"Laikinos globos sąlygos netinkamos."}`. Šiam veiksmui reikalingas administratoriaus arba atitinkamos prieglaudos darbuotojo tokenas.

Paraiškos ryšio pavyzdys: GET `/api/shelters/1/animals/1/foster-applications/1`. Pakeitus prieglaudos arba gyvūno ID į nesusijusį, grąžinama 404. Teisingas ryšys nesuteikia prieigos svetimam globėjui – tokiu atveju 403.

## Klaidos

| Statusas | Priežastis |
|---|---|
| 400 | Netinkami laukai / tipai, datos, filtrai, puslapiai arba privaloma priežastis |
| 401 | Nėra galiojančio Bearer JWT arba neteisingas prisijungimas |
| 403 | Svetima prieglauda / paraiška arba netinkama rolė |
| 404 | Išteklius neegzistuoja arba nesusiję hierarchijos ID |
| 409 | Draudžiamas būsenos perėjimas, galiojanti globa arba šalinimą blokuojantys ryšiai |
| 503 | Readiness patikroje DB nepasiekiama arba yra nepritaikytų migracijų |

Klaidos pateikiamos `application/problem+json`; laukų validavimo atsakymas gali papildomai turėti `errors`. Pavyzdžio struktūra:

```json
{
  "status": 409,
  "title": "Užklausa neįvykdyta",
  "detail": "Gyvūnas turi globos paraiškų.",
  "instance": "/api/animals/1"
}
```

## Realizacijos paaiškinimas

Controllers susieja HTTP su DTO ir statusais, services tikrina roles / būsenas, EF Core vykdo duomenų užklausas. Santykiai: Shelter 1:N Animal, Animal 1:N FosterApplication; Actor atskirai nurodo savininką. Duomenys negrąžinami tiesiogiai iš EF esybių – API naudoja atskirus resursų DTO.

Vienos patvirtintos globos taisyklė remiasi transakciniu gyvūno eilutės užraktu ir daliniu unikaliu PostgreSQL indeksu. Patvirtinimas uždaro naujų paraiškų priėmimą; užbaigimas ar atšaukimas jo automatiškai neatidaro. Kitos laukiančios paraiškos lieka nagrinėjimui. FK naudoja RESTRICT ir neleidžia tyliai ištrinti susijusių duomenų.

Testų HTTP aplinka remiasi [ASP.NET Core integraciniais testais](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0); rinkinio tikras serveris parenkamas per [WebApplicationFactory.UseKestrel](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1.usekestrel?view=aspnetcore-10.0). Papildomos programos šiai patikrai nereikia.


## Generavimo ir atitikimo tvarka, 2026-12-17

Vienas pirminis kontrakto šaltinis: ASP.NET Core DTO / kontrolerių / maršrutų metaduomenys ir Infrastructure/Lab1OpenApiTransformer.cs. Swagger skaito gyvą /openapi/v1.json; atskiro SwaggerGen kontrakto nėra. [Šaknies api-spec.yaml](../../api-spec.yaml) ir [JSON](lab1.openapi.json) gaunami iš to paties generatoriaus, nekeičiami rankomis.

**Vykdyti pakeitus sutartį** iš repository šaknies:

~~~powershell
& .\scripts\Update-OpenApi.ps1
~~~

**Vykdyti tik patikrai**:

~~~powershell
& .\scripts\Update-OpenApi.ps1 -Check
~~~

Abu režimai paleidžia OpenApiContractTests TestServer aplinkoje. Eksportui nereikia veikiančios DB ar atskiro API proceso. Tik atnaujinimo režimas su LAIKINA_UPDATE_OPENAPI=1 rašo abu failus. Check režimas ir įprasti testai praneša apie neatitiktį, jos automatiškai neužmaskuoja.

Patikra: JSON ir YAML parseriai, OpenAPI.NET taisyklės, visi lokalūs $ref, 22 keliai / 31 operacija, santraukos, parametrai, request/response schemos bei pavyzdžiai, daliniai PATCH ir eksporto semantinis palyginimas. Statiniam YAML skaitymui į testų projektą pridėtas Microsoft.OpenApi.YamlReader 2.12.2, atitinkantis jau naudotą OpenAPI.NET versiją; backend priklausomybės papildomai nekeistos.

ApiCollectionTests tikrina tikrų HTTP atsakymų media tipus ir kūnus pagal gyvas schemas, 201 Location ir tuščius 204. HealthTests atskirai imituoja nepasiekiamą DB (testinė Port=1 konfigūracija, tik tame testų procese): readiness 503, liveness 200. Darbinė DB dėl šio bandymo neatjungiama.

Dokumentuoti taikomi 200 / 201 / 204, 400 / 401 / 403 / 404 / 409 / 415, readiness 503 ir saugus netikėto serverio sutrikimo 500. 422 šis API nenaudoja. 204 neturi kūno pavyzdžio, nes kūnas negalimas. 500 aprašas nesuteikia leidimo laikyti tokį scenarijaus atsakymą sėkme.

Pavyzdžiai sintetiniai. Login pavyzdžio password ir JWT eilutė nėra veikiantys prisijungimo duomenys. [Tikslūs tikrų atsakymų ir ekranvaizdžių priėmimo žingsniai](C:/AI-Workspace/Outputs/laikina-letena/L1_Patikra_ir_ekranvaizdziu_instrukcija.md).
