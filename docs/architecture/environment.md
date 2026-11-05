# Vietinė aplinka

Atnaujinta: 2026-11-05. Etapas: vietinis LAB 1.

| Dalis | Patikrinta būsena |
|---|---|
| Darbo vieta | `C:\AI-Workspace\Projects\laikina-letena-saitynai` |
| Repository | Privatus `Akva170/laikina-letena-saitynai` |
| .NET SDK | 10.0.403; parenkamas global.json |
| Backend | net10.0, ASP.NET Core 10.0.14 |
| EF Core | 10.0.14; paketų lock failai sukurti |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 |
| PostgreSQL | 18.6, localhost:5432; tarnyba postgresql-x64-18 |
| Projekto DB / naudotojas | laikina_letena / laikina_letena_app; autentifikuotas ryšys patvirtintas |
| Darbinė schema | lab1; 5 prieglaudos, 10 gyvūnų, 5 paraiškos, 5 paskyros |
| Node.js / npm | v24.15.0 / 11.12.1; frontend šiame etape nesukurtas |
| Git | 2.54.0.windows.1 |

DB ryšys ir demonstracinių paskyrų kūrimo slaptažodis saugomi esamoje .NET User Secrets saugykloje `laikina-letena-local`. Kopija naudoja tą patį vietinį DB ryšį ir tą pačią schemą; naujos DB ar naudotojo nekuria. Paslaptys į repository neperkeliamos. Pakartotinai jų įvedinėti nereikia.

Paleidimo ir testų komandos yra [README](../../README.md), rezultatai – [LAB 1 patikroje](../verification/lab1.md). 47 testų rinkinys ir 40 HTTP užklausų patikra naudoja atskiras GUID testų schemas. Darbinė lab1 schema nešalinama.

Įprastas API adresas http://localhost:5123; health, readiness ir OpenAPI patikrinti. Viešas talpinimas neatliktas. Frontend paketai ir debesijos ištekliai nekurti. LAB 2 nepradėtas.
