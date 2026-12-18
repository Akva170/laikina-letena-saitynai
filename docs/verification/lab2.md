# LAB 2 patikra

Atnaujinta 2026-12-18. **Parengta rankinei patikrai.** Šaka `lab2` sukurta iš vietinio L1 commit `361f455`; L2, 2FA ir Azure darbas išsaugotas commit `515199f` ir išsiųstas į `origin/lab2`; API veikia Azure. Toliau nurodyti rezultatai yra techninio vykdymo rezultatai, ne dėstytojo įvertinimas. Vartotojos rankinis priėmimas ir tikras Postman JavaScript vykdymas dar laukia pagal [detalią instrukciją](C:/AI-Workspace/Outputs/laikina-letena/L2_Patikra_ir_ekranvaizdziu_instrukcija.md).

Šaltinis: Kriterijai (1).pdf 4–5 psl.; eilutės sekamos Obsidian 01-REQUIREMENTS. Sutartis: [auth-contract.md](../contracts/auth-contract.md).

## L2-01–L2-05 įrodymai

| ID | Realizacija | Patikra / faktinis įrodymas | 2026-12-17 rezultatas |
|---|---|---|---|
| L2-01 | JWT HS256 su `sub`, `role`, `sid`, `jti`, `iss`, `aud`; JwtBearer su ClockSkew 0, vien HS256; raktas `Jwt:SigningKey` iš User Secrets ([TokenService.cs](../../backend/LaikinaLetena.Api/Services/TokenService.cs), [Program.cs](../../backend/LaikinaLetena.Api/Program.cs)) | AuthTests: `Valid_credentials_issue_a_bearer_token`, `Missing_tampered_foreign_expired_and_sessionless_tokens_are_rejected` (12 atvejų: be tokeno, pakeistas parašas / payload, kitas raktas, `alg: none`, kitas iss / aud, pasibaigęs, be `sid`, nežinoma sesija ir kt.); SwaggerTests saugumo žymėjimas | Teisingas tokenas priimamas; visi 12 suklastotų / netinkamų – 401 su `WWW-Authenticate: Bearer` |
| L2-02 | Access 15 min.; neskaidrus 7 d. refresh tokenas, DB tik SHA-256; griežta rotacija su sesijos eilutės užraktu ([AuthService.cs](../../backend/LaikinaLetena.Api/Services/AuthService.cs)) | `Refresh_rotates_tokens_without_the_password`, `Reusing_a_rotated_refresh_token_revokes_the_whole_session`, `Concurrent_refreshes_with_one_token_have_exactly_one_winner_and_no_server_errors` (6 lygiagrečios užklausos), `Expired_unknown_and_malformed_refresh_tokens_are_rejected` | Rotacija veikia; pakartojimas atšaukia sesiją; lygiagrečiai – lygiai 1×200 ir 5×401, be 5xx |
| L2-03 | `register` (tik caregiver), `login`, `logout` (atšaukia sesiją), sesijos tikrinimas kiekvienai užklausai (`OnTokenValidated`) | `Registration_*` (3 testai), `Logout_immediately_invalidates_the_session_access_and_refresh_tokens_only` | Po logout tos sesijos access ir refresh – 401 iškart; kita to paties naudotojo sesija lieka galioti |
| L2-04 | Trys rolės; savininkas ir prieglauda iš patikrinto tokeno; administratoriaus `GET /api/users`, `PATCH /api/users/{id}/role` ([UserService.cs](../../backend/LaikinaLetena.Api/Services/UserService.cs)) | UserAdministrationTests (4 testai); L1 ApplicationTests / AnimalTests / ShelterTests svetimų objektų ir prieglaudos ribos | Rolės keitimas atšaukia naudotojo sesijas; savo rolės keitimas – 409; ne administratoriui – 403; L1 apsaugos nepakito |
| L2-03+ (papildomas balas) | Neprivalomas TOTP 2FA: `two-factor/setup`, `enable`, `disable`, login su `twoFactorCode` / `recoveryCode` ([TwoFactorService.cs](../../backend/LaikinaLetena.Api/Services/TwoFactorService.cs), [Totp.cs](../../backend/LaikinaLetena.Api/Services/Totp.cs)) | TwoFactorTests (11 testų): RFC 6238 vektoriai, įjungimas ir kitų sesijų atšaukimas, šifruota paslaptis / hash kodai DB, kodo pakartojimas, atsarginiai kodai, 5 lygiagretūs login su tuo pačiu kodu, blokavimas po 5 klaidų (429 + Retry-After), išjungimas | Visi sėkmingi; 1×200 / 4×401 lygiagrečiai; be 5xx. Ar dėstytojas įskaito kaip „2FA“ – sprendžia jis |
| L2-05 | Paaiškinimo medžiaga: [auth-contract.md](../contracts/auth-contract.md) | – | Gynimo punktas; vertina dėstytojas |

## Automatinės patikros

| Patikra | Komanda / šaltinis | Rezultatas |
|---|---|---|
| Pažeidžiami paketai | `dotnet list package --vulnerable --include-transitive` | Nerasta; ankstesnis NU1903 pašalintas (SDK 10.0.405 / runtime 10.0.16, `Microsoft.Bcl.Cryptography` 10.0.16) |
| Restore | `dotnet restore --locked-mode` | Sėkmingas |
| Build | `dotnet build -c Release --no-restore` | 0 įspėjimų, 0 klaidų |
| Formatas | `dotnet format --verify-no-changes` | Sėkmingas (po migracijos failo sutvarkymo pagal .editorconfig) |
| Testai | `dotnet test` | 66/66 sėkmingi (L1 – 52, nauji / pakeisti L2) |
| OpenAPI | OpenApiContractTests, `Update-OpenApi.ps1` | 19 kelių / 28 operacijos; JSON ir YAML atitinka gyvą dokumentą |
| Postman rinkinys (.NET replay) | ApiCollectionTests, abu variantai | Visos 78 užklausos ir DEMO pasirinkimas sėkmingi tikrame Kestrel + PostgreSQL; **Postman JavaScript nevykdomas** |
| Postman skriptų sintaksė | Node `vm.Script` | Sintaksė tinkama; tai ne tikras Postman vykdymas |

## Darbinė DB ir tikras HTTP

- Prieš migraciją: `pg_dump -n lab1 -Fc` atsarginė kopija (`Outputs/laikina-letena/lab2-2026-12-17/db-backup`).
- `AddAuthSessions` pritaikyta peržiūrėtu idempotentiniu SQL; sukurtos tik `auth_sessions` ir `refresh_tokens`, FK `RESTRICT`.
- Po migracijos: 6 prieglaudos, 11 gyvūnų, 6 paraiškos, 5 paskyros – nepakitę; migracijų istorija `InitialSchema`, `AddAuthSessions`.
- Paleistas tikras API (`http://localhost:5123`, Development) su darbine DB: 28 HTTP scenarijai (login, claims, galiojimo laikai, `me`, naudotojų sąrašas, neteisingas slaptažodis, be tokeno, pakeistas parašas, suklastota rolė, 403 ribos, rotacija, pakartojimas, logout, registracijos klaidos, L1 viešas GET) – **28/28 atitiko lūkesčius, 0 klaidų API žurnale, 0 × 5xx**. Gyvas OpenAPI – 19 kelių, Swagger – 200. Tokenai ir slaptažodžiai neišvesti.
- Šis HTTP vykdymas darbinėje DB naujų naudotojų nekūrė; liko tik sesijų / refresh įrašai (atšaukti arba pasibaigsiantys).

## 2FA papildymas, 2026-12-18

| Patikra | Rezultatas |
|---|---|
| Release build / formatas | 0 įspėjimų, 0 klaidų / sėkmingas |
| Testai | 77/77 (66 ankstesni + 11 TwoFactorTests) |
| OpenAPI | 22 keliai / 31 operacija; eksportai atnaujinti, atitinka gyvą dokumentą |
| Postman (.NET replay) | 92 užklausos (+14 `[2FA]`) ir DEMO pasirinkimas sėkmingi; TOTP kodus replay skaičiuoja pagal `x-totp`. **Postman JavaScript nevykdomas** |
| Postman TOTP skriptas | Node `vm` su `node:crypto` pakaitalu vietoje `crypto-js`: 18/18 RFC 6238 atvejų teisingi; tikras `crypto-js` dar nepatikrintas Runner'yje |
| Darbinė DB | Prieš migraciją `pg_dump` (`lab1-before-AddTwoFactor.dump`); `AddTwoFactor` tik prideda stulpelius ir `recovery_codes`; 6 / 11 / 6 / 5 įrašai nepakito |
| Tikras HTTP darbinėje DB | 25/25 scenarijų: setup, enable (400 / 200), kitos sesijos atšaukimas, login be kodo / neteisingas / teisingas / pakartotas kodas, refresh be kodo, atsarginis kodas ir jo pakartojimas, neteisingas slaptažodis neatskleidžia 2FA, disable klaidos, užraktas po 5 klaidų (429), logout, L1 viešas GET. 0 × 5xx, 0 klaidų žurnale |

Darbinėje DB liko dvi patikros paskyros: `l2-2fa-1797545171@example.test` (2FA neįjungtas – pirmas paleidimas sustojo dėl patikros skripto TOTP klaidos, ne API) ir `l2-2fa-1797545194@example.test` (2FA įjungtas). Slaptažodžiai atsitiktiniai ir niekur neišsaugoti.

## Azure diegimas, 2026-12-18

Aplinka ir konfigūracija – [docs/deployment/azure.md](../deployment/azure.md). Kodas į Azure įkeltas GitHub Actions eiga (`lab2` šaka, commit `515199f`).

| Patikra | Rezultatas |
|---|---|
| Azure DB kopija | Visos `lab1` lentelės (6 / 11 / 6 / 9 / 25 / 30 / 20) ir 3 migracijos sutampa su vietine DB; 0 našlaičių įrašų |
| Programos DB rolė | Skaito duomenis; `CREATE TABLE` atmetamas („permission denied“) |
| Paslaptys | Diegimo žurnale 0 sugeneruotų slaptų reikšmių; repozitorijoje 0 žinomų slaptų reikšmių |
| Viešas API | `/health`, `/health/ready`, `/swagger`, `/openapi/v1.json` (22 keliai, pirmas serveris – viešas adresas), L1 `GET /api/shelters` – 200 |
| HTTP | `http://` → 301 į `https://` |
| Tikras HTTP 2FA / auth | 25/25 tų pačių scenarijų kaip vietoje, 0 × 5xx |
| Perkrovimas | Po `az webapp restart`: senas access tokenas galioja (200), login su TOTP kodu – 200 (Data Protection raktai išlieka) |

Azure DB liko patikros paskyros `l2-2fa-1797548228@example.test` ir `l2-restart-1797548280@example.test` (atsitiktiniai slaptažodžiai, niekur neišsaugoti).

## Liekantys punktai

- Vartotojos rankinė Swagger / Postman patikra ir ekranvaizdžiai.
- Tikras Postman Runner 92 užklausų vykdymas (JS assertions, įskaitant `crypto-js` TOTP) – rezultatas dar neužfiksuotas.
- Rankinė 2FA patikra su tikra autentifikavimo programėle.
- Rankinė patikra viešame Azure Swagger (`https://laikina-letena-api-svn45.azurewebsites.net/swagger`).

## L3 pradžioje uždaryta login / 2FA peržiūros spraga, 2026-12-18

Vietinėje `lab3` šakoje pataisytas `AuthService.LoginAsync`: po teisingo slaptažodžio kiekvieną kartą transakcijoje užrakinamas ir perskaitomas Actor, tikrinama aktuali 2FA būsena ir naudojama aktuali rolė; užraktas laikomas iki sesijos sukūrimo. `LoginConcurrencyTests` valdo tikrų PostgreSQL komandų barjerus, o laukimą patvirtina `pg_blocking_pids`, ne atsitiktinis užklausų laikas.

Prieš pataisą 3/3 nauji testai nepraėjo: enable po login lookup paliko sesiją be faktoriaus, enable nelaukė login sesijos sukūrimo, JWT gavo seną rolę. Po pataisos 3/3 praėjo; bazinė eiga 77/77, su regresijomis 80/80, su L3 CORS 88/88. TRX yra `C:/AI-Workspace/Outputs/laikina-letena/lab3-2026-12-18/`: `baseline.trx`, `race-before.trx`, `race-after.trx`, `backend-after-fix.trx`, `backend-with-cors.trx`.

Pataisa vietinė, commit / push / diegimas neatlikti. Ši regresija ir React patikra nepakeičia aukščiau nurodyto vartotojos Swagger / Postman Runner / autentifikavimo programėlės priėmimo.
