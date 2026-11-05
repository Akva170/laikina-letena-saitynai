# LAB 1 užklausų rinkinys

`lab1.postman_collection.json` – Postman Collection v2.1, 40 užklausų. `local.postman_environment.json` – aplinkos šablonas be slaptažodžio ir tokenų.

## Postman naudojimas

1. Paleisti API pagal repository README; `/health/ready` turi grąžinti 200. Reikia pradinių duomenų ir nepakeistų demonstracinių paskyrų.
2. Importuoti abu JSON failus ir pasirinkti vietinę aplinką.
3. Tik vietiniame `demoPassword` kintamajame įvesti demonstracinių paskyrų slaptažodį. `baseUrl` numatytas `http://localhost:5123`, be galinio `/`.
4. Collection Runner vykdyti visą rinkinį nurodyta tvarka, vieną iteraciją. Prisijungimo atsakymai užpildo tokenus, kūrimo atsakymai – naujų įrašų ID. Skirtingų rolių užklausos turi atskiras Authorization antraštes.
5. Sėkmingo scenarijaus pabaigoje nauja paraiška, gyvūnas ir prieglauda pašalinami; pradiniai penkių prieglaudų duomenys nekeičiami. Sustabdžius per vidurį sukurti įrašai gali likti. Jų ID matomi atitinkamuose kūrimo atsakymuose; prieš pakartojimą patikrinti būseną. Bendro duomenų trynimo nereikia.

Neeksportuoti užpildytų dabartinių slaptažodžio ar tokenų reikšmių į Git. Failuose laikomos tik tuščios reikšmės. Bendras pre-request skriptas JSON formatu užkoduoja slaptažodį, kad kabutės ar pasvirieji brūkšniai nesugadintų login užklausos.

## Pakartojama automatinė patikra

Vykdyti iš repository šaknies:

```powershell
dotnet test LaikinaLetena.slnx --no-restore --filter FullyQualifiedName~ApiCollectionTests --logger 'console;verbosity=normal'
```

`ApiCollectionTests` skaito tą patį rinkinį, pakeičia kintamuosius, tikrina `x-verification` statusus ir perima atsakymų laukus. Postman testų skriptai atitinka tuos statusus ir perėmimą. Vykdymas vyksta tikrame Kestrel serveryje ir atskiroje PostgreSQL schemoje; slaptažodis sukuriamas tik tam bandymui atmintyje. Šios patikros rezultatas nėra Postman grafinės programos paleidimo įrodymas.

Rinkinys apima visų trijų objektų CRUD / LIST, visus hierarchinius metodus, statuso keitimą, login, health, readiness ir OpenAPI. Testas papildomai palygina HTTP operacijas su gyvu OpenAPI, kad praleistas endpoint nebūtų palaikytas pilnu rinkiniu. Sudėtingi būsenų, savininkų ir vienalaikių sprendimų scenarijai išsamiau tikrinami `ApplicationTests`.
