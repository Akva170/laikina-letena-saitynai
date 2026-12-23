# Laikina letena

Gyvūnų prieglaudų ir laikinos globos sistema, skirta SAITYNŲ modulio projektui. Prieglaudos skelbia gyvūnus, globėjai teikia paraiškas, o darbuotojai jas nagrinėja.

[Sistema](https://laikina-letena-api-svn45.azurewebsites.net/animals) · [Swagger](https://laikina-letena-api-svn45.azurewebsites.net/swagger) · [Projekto ataskaita](https://github.com/Akva170/laikina-letena-saitynai/wiki)

## Galimybės

- Prieglaudų ir gyvūnų katalogai su paieška, filtrais ir puslapiavimu.
- Prieglaudų, gyvūnų ir globos paraiškų kūrimas, peržiūra, redagavimas bei šalinimas.
- Globos paraiškų tvirtinimas, atmetimas, atšaukimas ir užbaigimas.
- Registracija, prisijungimas, atsijungimas ir žetonų atnaujinimas.
- Neprivalomas dviejų faktorių autentifikavimas ir vienkartiniai atsarginiai kodai.

Pagrindiniai objektai: **Shelter → Animal → FosterApplication**. Viena prieglauda turi daug gyvūnų, vienas gyvūnas gali turėti daug globos paraiškų. Naudotojas yra atskira paskyros esybė.

| Rolė | Veiksmai |
|---|---|
| Svečias | Peržiūri prieglaudas ir gyvūnus, registruojasi |
| Globėjas (`caregiver`) | Teikia ir peržiūri savo paraiškas; redaguoja bei šalina savo laukiančias paraiškas |
| Darbuotojas (`shelterStaff`) | Redaguoja savo prieglaudos informaciją, valdo jos gyvūnus ir nagrinėja paraiškas |
| Administratorius (`administrator`) | Valdo visas prieglaudas ir gyvūnus, nagrinėja paraiškas, priskiria naudotojų roles |

## Technologijos ir struktūra

API sukurta su C# ir ASP.NET Core 10, duomenims naudojami Entity Framework Core ir PostgreSQL 18. Klientas sukurtas su React 19, TypeScript, Vite ir React Router. React failai ir API talpinami viename Azure App Service, duomenų bazė – Azure PostgreSQL Flexible Server.

| Katalogas | Paskirtis |
|---|---|
| `backend/LaikinaLetena.Api` | Controllers, paslaugos, DTO, duomenų modeliai ir migracijos |
| `frontend` | React puslapiai, komponentai, stiliai ir API klientas |
| `tests` | Backend testai, naršyklės testų serveris ir Postman rinkinys |
| `scripts` | Aplinkos patikra, OpenAPI atnaujinimas ir diegimas |
| `docs` | API sutartys, diegimo aprašas, UML diagrama ir sąsajos maketai |

## Vietinis paleidimas

Reikia .NET SDK, nurodyto `global.json`, Node.js 24 ir PostgreSQL 18. Vietinė DB `laikina_letena` ir jos naudotojas `laikina_letena_app` turi būti sukurti iš anksto. Toliau pateiktos komandos vykdomos PowerShell iš saugyklos šaknies.

**Vykdyti vieną kartą naujoje aplinkoje:**

```powershell
dotnet restore LaikinaLetena.slnx --locked-mode
npm --prefix frontend ci
& .\scripts\Set-LocalDatabaseConnection.ps1
```

Skriptas paprašo DB slaptažodžio ir atskiro demonstracinių paskyrų slaptažodžio. Jie saugomi .NET User Secrets. JWT raktą paruošti pagal [autentifikavimo aprašą](docs/contracts/auth-contract.md#vietinis-raktas).

**Vykdyti vieną kartą, paruošus vietinį ryšį:**

```powershell
dotnet run --project backend/LaikinaLetena.Api --launch-profile http -- --initialize-db
```

Komanda pritaiko migracijas ir tuščiai schemai įkelia 5 prieglaudas, 10 gyvūnų, 5 paraiškas bei 5 paskyras. Ji veikia tik su vietine projekto DB; esamų paskyrų slaptažodžių nekeičia.

**Vykdyti paleidžiant**, dviejuose languose:

```powershell
dotnet run --project backend/LaikinaLetena.Api --launch-profile http
```

```powershell
npm --prefix frontend run dev
```

Sąsaja: `http://127.0.0.1:5173/animals`. Swagger: `http://localhost:5123/swagger`. DB parengtis: `http://localhost:5123/health/ready`.

## API ir testai

[OpenAPI YAML](api-spec.yaml) · [API sutartis](docs/contracts/api-contract.md) · [Autentifikavimas](docs/contracts/auth-contract.md) · [Postman naudojimas](tests/api/README.md)

**Vykdyti pakeitus kodą:**

```powershell
dotnet test LaikinaLetena.slnx --no-restore
npm --prefix frontend test
npm --prefix frontend run lint
npm --prefix frontend run build
```

Backend integraciniams testams reikia vietinės PostgreSQL prieigos per User Secrets ir teisės kurti testines schemas. Jie naudoja atskiras schemas, darbinės `lab1` schemos nekeičia. Naršyklės testų paleidimas aprašytas [frontend README](frontend/README.md#naršyklės-testai).

Access JWT galioja 15 minučių, refresh žetonas – 7 dienas. Klientas atnaujina žetonus automatiškai, tačiau laiko juos tik atmintyje: perkrovus puslapį reikia prisijungti iš naujo.

## Dokumentacija

- [Galutinė ataskaita](https://github.com/Akva170/laikina-letena-saitynai/wiki)
- [Sąsajos maketai](docs/wireframes/lab3/index.html)
- [Diegimas į Azure](docs/deployment/azure.md)
- Laboratorinių darbų versijos išsaugotos `lab1`, `lab2` ir `lab3` šakose.

![Sistemos diegimo diagrama](docs/architecture/deployment.png)
