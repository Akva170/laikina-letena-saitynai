# LAB 1 REST API

Gyva specifikacija: `http://localhost:5123/openapi/v1.json`. [Eksportuota specifikacija](lab1.openapi.json) gaunama iš veikiančio API. [Pilna sutartis](../contracts/api-contract.md) aprašo laukų ribas ir verslo taisykles, [užklausų rinkinys](../../tests/api/README.md) pateikia kiekvienos operacijos pavyzdį.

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
| `/api/auth/login` | POST 200 | El. paštas ir vietinis slaptažodis |
| `/health`, `/health/ready` | GET 200 | Proceso / DB parengtis; neparengta DB – 503 |

Sąrašai turi `page` (nuo 1), `pageSize` (1–100), `totalCount`, `totalPages`, `items`, `links`. Filtrai: prieglaudai `city`, `search`; gyvūnui `shelterId`, `species`, `sex`, `acceptingApplications`, `search`; paraiškai `animalId`, `shelterId`, `status`. Filtrai derinami AND. Kiekvienas puslapis stabiliai rūšiuojamas pagal ID.

## Užklausų ir atsakymų pavyzdžiai

Viešos sudėtinio resurso užklausos vykdymas PowerShell:

```powershell
Invoke-RestMethod 'http://localhost:5123/api/animals/1'
```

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
