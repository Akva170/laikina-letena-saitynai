# LAB 0 patikra

Parengtas „Laikina letena“ SAITYNŲ projekto aprašas ir numatoma UML diegimo diagrama. Šioje saugykloje dokumentai pateikiami kartu su dabartiniu L1 rezultatu.

## L0-01 įrodymai

Šaltinis: ApieModuli2026.pptx fizinė 11 skaidrė (spausdintas numeris 12); UML kriterijus taip pat pateiktas Kriterijai (1).pdf 9 psl.

| Reikalavimas | Artefaktas / patikra |
|---|---|
| Pavadinimas, uždavinys ir paskirtis | [Projekto aprašas](../lab0/project-description.md) |
| Funkciniai reikalavimai ir technologijos | Aprašo atitinkami skyriai: C# / ASP.NET Core, EF Core, PostgreSQL, numatomas React / TypeScript klientas |
| 1–3 psl. apimtis | [3 A4 puslapių PDF](../lab0/project-description.pdf); puslapiai atvaizduoti ir vizualiai patikrinti rengiant L0 |
| UML deployment | [diagrams.net modelis](../architecture/deployment.drawio) ir [SVG eksportas](../architecture/deployment.svg); PlantUML nenaudojamas |
| Pateikimas saugykloje | [README](../../README.md) pateikia uždavinį bei nuorodas į dokumentus |

Diagrama vaizduoja numatomą, tiekėjui nepririštą diegimą: naršyklė / React klientas, ASP.NET Core API ir PostgreSQL. Naršyklė tiesiogiai prie DB nesijungia. Debesijos mazgai yra planuojami; tiekėjas, domenai ar viešas veikimas nepatvirtinti. Modelis saugomas nesuspaustu diagrams.net XML formatu; SVG ir PDF yra skaitomi eksportai. L0 originalių artefaktų turinys perkeliant saugyklą nekeistas.

## Likę punktai

- L0-02: dėstytojo temos ir trijų objektų patvirtinimas negautas.
- Ilgesnio CSharp DOCX maketo patikra nėra šio L1 etapo dalis.
- Aktuali vietinės programos patikra pateikta [LAB 1 dokumente](lab1.md), komandos – README.
