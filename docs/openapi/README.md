# OpenAPI specifikacija

- [api-spec.yaml](../../api-spec.yaml) – OpenAPI 3.1.1 specifikacija.
- [lab1.openapi.json](lab1.openapi.json) – tos pačios specifikacijos JSON eksportas; failo vardas paliktas dėl testų nuorodų.
- [Swagger](https://laikina-letena-api-svn45.azurewebsites.net/swagger) – peržiūra ir užklausų vykdymas.

Specifikacija gaunama iš API maršrutų, DTO ir `Infrastructure` OpenAPI transformerių. Kiekvienai operacijai pateikiami parametrai, atsako kodai ir naudojimo pavyzdžiai. Eksportų atitiktį tikrina `OpenApiContractTests`.

**Vykdyti pakeitus API sutartį**, iš saugyklos šaknies:

```powershell
& .\scripts\Update-OpenApi.ps1
```

**Vykdyti tik patikrai**, neatnaujinant failų:

```powershell
& .\scripts\Update-OpenApi.ps1 -Check
```

Testams reikia vietinės PostgreSQL prieigos per User Secrets.
