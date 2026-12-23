# REST API

API grąžina JSON. Išsami metodų, laukų, atsakymų ir pavyzdžių specifikacija pateikta [api-spec.yaml](../../api-spec.yaml), o užklausas galima išbandyti per [Swagger](https://laikina-letena-api-svn45.azurewebsites.net/swagger).

## Ištekliai

| Išteklius | Kolekcija | Filtrai |
|---|---|---|
| Prieglauda | `/api/shelters` | `search`, `city` |
| Gyvūnas | `/api/animals` | `search`, `shelterId`, `species`, `sex`, `acceptingApplications` |
| Globos paraiška | `/api/foster-applications` | `animalId`, `shelterId`, `status` |

Kiekvienas išteklius turi POST ir GET kolekcijai bei GET, PATCH ir DELETE pagal ID. Visi ID yra teigiami `long`.

Hierarchiniai keliai:

```text
GET /api/shelters/{shelterId}/animals
GET /api/shelters/{shelterId}/animals/{animalId}/foster-applications
GET /api/shelters/{shelterId}/animals/{animalId}/foster-applications/{id}
```

Serveris tikrina visų kelio ID tarpusavio ryšį. Neegzistuojantis arba netinkamam tėviniam objektui priklausantis įrašas grąžina 404.

## Sąrašai ir redagavimas

Sąrašo parametrai: `page` nuo 1, `pageSize` nuo 1 iki 100, numatyta 20. Rezultatas: `{items, page, pageSize, totalCount, totalPages, links}`. Filtrai derinami AND, rezultatai rūšiuojami pagal ID. Puslapis už sąrašo ribų grąžina 200 ir tuščią `items`.

`links` pateikia resurso, tėvinių bei vaikinių objektų arba gretimų puslapių nuorodas. Gyvūno atsakyme taip pat pateikiama jo prieglaudos santrauka.

PATCH yra dalinis JSON objektas. Nepateikti laukai nekeičiami, `null` leidžiamas tik neprivalomiems laukams. Tuščias objektas, nežinomi laukai, netinkami tipai ir neleistinos reikšmės atmetami. Redagavimas negali pakeisti prieglaudos, gyvūno ar paraiškos savininko ryšio.

## Paraiškų taisyklės

Paraišką teikia globėjas; jos savininką serveris nustato pagal prisijungimą. Nauja būsena yra `pending`. Globėjas gali redaguoti ir šalinti tik savo laukiančias paraiškas.

Sprendimui naudojamas `PATCH /api/foster-applications/{id}/status`:

- `pending` → `approved` arba `rejected`;
- `approved` → `cancelled` arba `completed`.

Atmetant ar atšaukiant reikia priežasties. Vienam gyvūnui vienu metu leidžiama viena patvirtinta paraiška. Tai užtikrina transakcijos ir dalinis unikalus indeksas DB. Patvirtinimas uždaro naujų paraiškų priėmimą; užbaigus globą priėmimas automatiškai neatidaromas.

Prieglaudos su gyvūnais ar darbuotojais ir gyvūno su paraiškomis pašalinti negalima. Administratorius negali pašalinti galiojančios patvirtintos globos paraiškos.

## Atsakymai

POST grąžina 201 su resursu ir `Location`; GET ir PATCH – 200; DELETE – 204 be kūno. Klaidos pateikiamos kaip `application/problem+json`.

| Kodas | Atvejis |
|---|---|
| 400 | Netinkama įvestis, parametrai arba JSON |
| 401 | Nėra galiojančio prisijungimo |
| 403 | Neužtenka rolės ar savininko teisių |
| 404 | Resursas nerastas arba neatitinka hierarchijos |
| 409 | Esamas įrašas, neleistina būsena ar susiję duomenys |
| 415 | Nepalaikomas užklausos turinio tipas |
| 429 | Viršytas 2FA bandymų limitas |
| 500 | Nenumatyta serverio klaida; detalės rašomos tik į serverio žurnalą |
| 503 | `/health/ready` nustatė DB ar migracijų neparengtį |

Autentifikavimo ir rolių taisyklės aprašytos [auth-contract.md](auth-contract.md).
