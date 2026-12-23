# Postman užklausos

`lab1.postman_collection.json` turi 92 užklausas: CRUD, hierarchiją, filtrus, puslapiavimą, prisijungimą, žetonų atnaujinimą, roles ir 2FA. Rinkinys apima visas 31 API operaciją bei OpenAPI dokumento gavimą.

## Paleidimas

1. Postman Desktop pasirinkti **Import** ir įkelti kolekcijos JSON bei `local.postman_environment.json`.
2. Pasirinkti aplinką **Laikina letena — vietinė aplinka**.
3. `baseUrl` palikti `http://localhost:5123` vietiniam API arba pakeisti į `https://laikina-letena-api-svn45.azurewebsites.net` viešam API.
4. `demoPassword` įvesti demonstracinių paskyrų slaptažodį. Tai ne DB slaptažodis. Užpildytos aplinkos neeksportuoti į Git.
5. Atverti **Run collection**, pasirinkti visas 92 užklausas pradine tvarka, **Iterations: 1**, **Delay: 0** ir paleisti.

4xx atsakymai kai kuriose užklausose yra numatyti. Vertinti **Test Results**, ne vien HTTP statusą. Rinkinys tikrina atsako kodus, JSON struktūrą, antraštes, ryšius, teises ir netikėtus 5xx.

Pradinės paskyros: `admin@example.test`, `kaunas@example.test`, `vilnius@example.test`, `caregiver1@example.test`, `caregiver2@example.test`. Slaptažodis nustatomas kuriant demonstracinius duomenis, faile jo nėra.

## Trumpa L1 demonstracija

Pasirinkti tik 5 `[SETUP]` ir 17 `[DEMO]` užklausų. Jose atliekama 15 pagrindinių operacijų ir parodomi 400 bei 404 atvejai. **Iterations: 1**, **Delay: 850 ms** leidžia stebėti eigą maždaug 15 sekundžių tempu.

Paskutinės `[DEMO]` užklausos **Test Results** rodo matuojamos dalies laiką. Prisijungimo laikas į jį neįtraukiamas. Pilno rinkinio vykdymas nėra trumpa demonstracija.

## L2 ir 2FA

`[L2]` užklausos tikrina registraciją, login, refresh rotaciją ir pakartotinį naudojimą, logout, roles bei savininko teises. `[2FA]` užklausos naudoja naujai registruotą paskyrą: paruošia ir įjungia antrą faktorių, tikrina programėlės bei atsarginius kodus ir išjungia 2FA.

2FA testų kodai apskaičiuojami vykdymo metu. Jiems naudojamas ankstesnio serverio atsakymo laikas, todėl rinkinį reikia vykdyti nuo pradžios. Tokenai, ID ir 2FA duomenys perduodami per laikinus vykdymo kintamuosius. Atskiri **Send** paspaudimai šios sekos neatstoja.

## Duomenų pakeitimai

Sėkmingai užbaigtas rinkinys pašalina sukurtas prieglaudas, gyvūnus ir paraiškas. Lieka viena nauja testinė globėjo paskyra bei sesijų įrašai, nes naudotojų šalinimo API nėra. Nutraukus vykdymą, naujus įrašus identifikuoti pagal 201 atsakymų ID ir šalinti vaikus prieš tėvinius įrašus.

## .NET patikra

**Vykdyti patikrai**, iš saugyklos šaknies:

```powershell
dotnet test LaikinaLetena.slnx --no-restore --filter FullyQualifiedName~ApiCollectionTests
```

Šie testai pakartoja kolekcijos HTTP užklausas su tikru Kestrel ir atskira PostgreSQL schema. Postman JavaScript variklis juose nevykdomas.

**Vykdyti matuojamai demonstracijai:**

```powershell
& .\scripts\Invoke-Lab1Demo.ps1 -DelayMs 850
```
