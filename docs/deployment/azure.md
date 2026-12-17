# Diegimas į Azure (Azure for Students)

Atnaujinta 2026-12-18. API ir duomenų bazė talpinami Microsoft Azure, prenumerata **Azure for Students**, regionas **Denmark East** (`denmarkeast`). Prenumeratos politika leidžia tik `spaincentral`, `austriaeast`, `belgiumcentral`, `germanywestcentral`, `denmarkeast`; Germany West Central PostgreSQL serverių kūrimą blokuoja („Provisioning is restricted in this region“), todėl pasirinktas geografiškai artimiausias likęs regionas. Resource group metaduomenys liko `germanywestcentral` – tai įtakos ištekliams neturi.

## Ištekliai

| Išteklius | Pavadinimas | Konfigūracija |
|---|---|---|
| Resource group | `rg-laikina-letena` | – |
| Azure Database for PostgreSQL Flexible Server | `laikina-letena-pg-svn45` | PostgreSQL 18, Burstable **B1ms**, 32 GB, be HA, atsarginės kopijos 7 d., TLS privalomas |
| Duomenų bazė | `laikina_letena`, schema `lab1` | Nukopijuota iš vietinės DB (`pg_dump -n lab1` → `pg_restore`), įskaitant `__EFMigrationsHistory` |
| DB rolės | `llAdmin` (serverio administratorius, migracijoms), `laikina_letena_app` (programai) | Programos rolė: tik `SELECT/INSERT/UPDATE/DELETE` ir sekos `lab1` schemoje, be DDL |
| App Service planas | `plan-laikina-letena` | Linux, **F1** (nemokamas; 60 CPU min./parą, be „Always On“ – po neveiklos pirmas atsakymas lėtesnis) |
| Web App | `laikina-letena-api-svn45` | `DOTNETCORE:10.0`, tik HTTPS, TLS ≥ 1.2, FTPS išjungtas, sveikatos patikra `/health/ready` |

Adresai: API `https://laikina-letena-api-svn45.azurewebsites.net`, Swagger `…/swagger`, OpenAPI `…/openapi/v1.json`.

## Konfigūracija ir paslaptys

Web App nustatymai (App Service → Environment variables): `ASPNETCORE_ENVIRONMENT=Production`, `PublicBaseUrl`, `Jwt__SigningKey` (atskiras, ne vietinis 512 bitų raktas), `ConnectionStrings__ShelterDatabase` (programos rolė, `SSL Mode=Require`). Repozitorijoje paslapčių nėra. Vietinė kopija – tik `.local\azure.secrets.xml` (Windows DPAPI, iššifruoja tik ta pati Windows paskyra; `.local` – `.gitignore`).

Ne Development aplinkoje API be `ConnectionStrings:ShelterDatabase` nepasileidžia. App Service TLS baigia priekiniame sluoksnyje, todėl įjungti `X-Forwarded-For/Proto` antraščių apdorojimas. Data Protection raktai (2FA paslapčių šifravimui) saugomi bendrame nuolatiniame `%HOME%/ASP.NET/DataProtection-Keys` aplanke. Kadangi raktai kiti nei vietiniai, iš vietinės DB nukopijuotos 2FA paslaptys Azure neiššifruojamos: tokiai paskyrai programėlės kodai atmetami, veikia atsarginiai kodai (arba 2FA išjungti ir įjungti iš naujo).

## Tinklas

DB turi viešą galinį tašką, bet užkarda leidžia tik Azure paslaugas (`AllowAzureServices`, 0.0.0.0 – tai App Service išeinantis srautas) ir diegimui naudotą kliento IP (`ClientDeployIp`). Ryšys tik per TLS, su slaptažodžiu. Privatus VNet ryšys F1 plane negalimas (reikia bent Basic plano ir VNet integracijos), todėl pasirinkta užkarda. `ClientDeployIp` taisyklę po diegimo galima pašalinti:

```powershell
az postgres flexible-server firewall-rule delete -g rg-laikina-letena --server-name laikina-letena-pg-svn45 --name ClientDeployIp --yes
```

## Kodo diegimas – GitHub Actions

`.github/workflows/azure-api.yml`: kiekvienam push į `main` / `lab2` (backend, testų ar įrankių pakeitimai) – `restore --locked-mode`, Release build, visi testai su vienkartiniu `postgres:18` konteineriu, `dotnet publish`. Į Azure diegiama iš `main` ir `lab2` (aktyvi laboratorinio darbo šaka) arba rankiniu „Run workflow“ (`workflow_dispatch`; mygtukas GitHub rodomas tik kai workflow failas yra numatytojoje šakoje). Diegimas vyksta tik jei visi testai sėkmingi.

Vienkartinis GitHub nustatymas (Settings → Secrets and variables → Actions):

1. **Secrets → New repository secret**: `AZURE_WEBAPP_PUBLISH_PROFILE`, reikšmė – viso failo `.local\publish-profile.xml` turinys (slapta, neįkelti į Git ir nerodyti ekranvaizdžiuose).
2. **Variables → New repository variable**: `AZURE_WEBAPP_NAME` = `laikina-letena-api-svn45`.

Publish profile naudoja App Service SCM „basic“ prisijungimą (įjungtas tik SCM, FTP išjungtas). Profilį galima atnaujinti (senas nustoja galioti) Azure Portal → Web App → Overview → **Reset publish profile**.

## Duomenų bazės migracijos

Programa migracijų nevykdo (jos rolė neturi DDL teisių). Nauja migracija Azure DB taikoma administratoriaus vardu idempotentiniu SQL, tuo pačiu būdu kaip vietinėje DB:

```powershell
dotnet tool run dotnet-ef migrations script <PaskutinėPritaikyta> <Nauja> --idempotent --project backend/LaikinaLetena.Api --output migracija.sql
```

Į SQL po `START TRANSACTION;` įterpiamas `SET LOCAL search_path TO lab1;` ir failas paleidžiamas `psql` su `PGSSLMODE=require`. Prieš tai – `pg_dump -n lab1 -Fc` atsarginė kopija. `/health/ready` grąžina 503, kol yra nepritaikytų migracijų.

## Pakartotinis išteklių diegimas

`scripts/azure/Deploy-Azure.ps1 -Location denmarkeast -Suffix svn45 -PostgresVersion 18 -AppSku F1` – idempotentiškas: esamus išteklius palieka, paslaptis ima iš `.local\azure.secrets.xml`, duomenų nekopijuoja, jei Azure DB jau turi `lab1` schemą.

## Kaina

App Service F1 – nemokamas. PostgreSQL Flexible Server B1ms + 32 GB – Microsoft nemokamų paslaugų sąraše (750 val./mėn., 12 mėn., naujiems klientams); jei ši nuolaida prenumeratai netaikoma, mokama iš Azure for Students kredito. Faktines išlaidas tikrinti Azure Portal → Cost Management. Nebenaudojant viską pašalina:

```powershell
az group delete --name rg-laikina-letena
```
