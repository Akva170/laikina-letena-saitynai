# LAB 2 autentifikavimo ir autorizacijos sutartis

**L3 vietinis pataisymas, 2026-12-18:** po teisingo slaptažodžio patikros kiekvienas login transakcijoje užrakina ir iš naujo perskaito Actor, net jei ankstesnė 2FA būsena buvo false. Užraktas laikomas iki naujos sesijos įrašymo / commit; 2FA ir JWT rolė imami iš šio perskaitymo. Jei enable pirmas – login be faktoriaus nekuria sesijos; jei login pirmas – enable atšaukia tą naują sesiją. Trys valdomos tikros PostgreSQL regresijos tai patvirtina; neteisingo slaptažodžio vienodas 401 ir 2FA kodų apsaugos išlieka. Pataisa dar neįdiegta viešajame API. Kliento atminties / refresh politika: [frontend/README.md](../../frontend/README.md).

Versija: 2026-12-18 (papildyta 2FA). Sprendimai suderinti prieš realizaciją; vykdomas šaltinis – `Controllers/AuthController.cs`, `Controllers/UsersController.cs`, `Services/AuthService.cs`, `Services/TokenService.cs`, `Services/TwoFactorService.cs`, `Services/Totp.cs`, `Services/UserService.cs` ir `Infrastructure/AuthOpenApiTransformer.cs`. Eksportai: [api-spec.yaml](../../api-spec.yaml), [JSON](../openapi/lab1.openapi.json).

## Žetonai

| Žetonas | Forma | Galiojimas | Transportas | Saugojimas serveryje |
|---|---|---|---|---|
| Access | JWT, HS256 | 15 min. (`ClockSkew = 0`) | `Authorization: Bearer <token>` | nesaugomas; tikrinama sesija |
| Refresh | neskaidrus 256 bitų atsitiktinis, base64url (43 simb.) | 7 d. nuo išdavimo | JSON kūnas `refreshToken` | tik SHA-256 hash, `lab1.refresh_tokens` |

Access JWT claims: `sub` (naudotojo ID), `role` (`administrator`, `shelterStaff`, `caregiver`), `sid` (sesijos ID), `jti`, `iat`, `nbf`, `exp`, `iss = laikina-letena.local`, `aud = laikina-letena.local-client`. Žetone nėra slaptažodžių ar kitų asmens duomenų. Pasirašoma `TokenService.IssueAccess`; tikrinama `Program.cs` JwtBearer parametrais: parašas, tik HS256, išdavėjas, auditorija, galiojimas. Po parašo patikros `OnTokenValidated` tikrina, ar `sid` sesija aktyvi ir priklauso `sub` naudotojui; kitaip 401.

Pasirašymo raktas: `Jwt:SigningKey`, base64, ne trumpesnis nei 256 bitai (vietoje – 512 bitų). Vietoje laikomas User Secrets `laikina-letena-local`, vėliau – aplinkos kintamajame `Jwt__SigningKey`. Į Git nepatenka. Trūkstant ar esant per trumpam raktui API nepasileidžia. Testai naudoja atsitiktinį kiekvieno paleidimo raktą per aplinkos kintamąjį.

Teisės nustatomos serveryje iš DB naudotojo įrašo (`CurrentActor`), o ne iš kliento siunčiamų laukų. Rolė žetone naudojama kaip informacija klientui ir gynimo reikalavimui; pakeitus rolę senos sesijos atšaukiamos, todėl žetono ir DB rolės nesutapimas neišlieka.

## Operacijos

| Operacija | Prieiga | Sėkmė | Klaidos |
|---|---|---|---|
| `POST /api/auth/register` `{name, email, password}` | vieša | 201, `Location: /api/auth/me`, naudotojo resursas | 400 (laukai, `role` / `shelterId` / kiti nenumatyti laukai), 409 (el. paštas jau yra), 415 |
| `POST /api/auth/login` `{email, password, twoFactorCode?, recoveryCode?}` | vieša | 200 `{accessToken, tokenType, expiresAt, refreshToken, refreshTokenExpiresAt}`, `Cache-Control: no-store` | 400, 401 (įskaitant `twoFactorRequired: true`), 415, 429 |
| `POST /api/auth/refresh` `{refreshToken}` | vieša | 200, nauja pora, ta pati sesija | 400, 401, 415 |
| `POST /api/auth/logout` | Bearer | 204 be kūno | 401 |
| `GET /api/auth/me` | Bearer, bet kuri rolė | 200 `{id, name, email, role, shelterId, createdAt, updatedAt, links.self}` | 401 |
| `GET /api/users?role&shelterId&page&pageSize` | Bearer, administrator | 200 puslapis | 400, 401, 403 |
| `PATCH /api/users/{id}/role` `{role, shelterId}` | Bearer, administrator | 200 naudotojo resursas | 400, 401, 403, 404, 409, 415 |
| `POST /api/auth/two-factor/setup` | Bearer, bet kuri rolė | 200 `{secret, otpauthUri, algorithm, digits, period}`, `no-store` | 401, 409 |
| `POST /api/auth/two-factor/enable` `{code}` | Bearer | 200 `{recoveryCodes[10]}`, `no-store` | 400, 401, 409, 415 |
| `POST /api/auth/two-factor/disable` `{password, twoFactorCode \| recoveryCode}` | Bearer | 204 be kūno | 400, 401, 409, 415, 429 |

Naudotojo resursas (`me`, `users`) turi `twoFactorEnabled`.

Registracija: `name` 2–120, `email` tinkamas iki 254 (normalizuojamas į mažąsias raides), `password` 12–128 (tarpai išsaugomi), hash – ASP.NET Core `PasswordHasher` (PBKDF2). Rolė visada `caregiver`, `shelterId = null`; tokenai neišduodami. Lygiagretus dublikatas atmetamas unikaliu indeksu → 409.

Login: neteisingas el. paštas arba slaptažodis – tas pats 401 atsakymas; nežinomam el. paštui tikrinamas fiktyvus hash, kad atsakymo laikas nesiskirtų. Kiekvienas login sukuria naują sesiją (įrenginį).

## Atnaujinimas, pakartotinis panaudojimas ir konkurencija

1. Refresh tokenas suranda sesiją; sesijos eilutė užrakinama `SELECT … FOR UPDATE`, tokeno būsena perskaitoma po užrakto.
2. Jei sesija atšaukta, tokenas nežinomas ar pasibaigęs – 401.
3. Jei tokenas jau panaudotas – laikoma pakartotiniu panaudojimu: sesija atšaukiama (`refreshReuse`), 401. Taip pat atšaukiami visi tos sesijos access JWT ir naujausias refresh tokenas.
4. Kitaip senas tokenas pažymimas `UsedAt`, išduodama nauja access / refresh pora toje pačioje sesijoje.

Dvi ar daugiau lygiagrečių užklausų su tuo pačiu tokenu: užraktas jas serializuoja, lygiai viena gauna 200, kitos – 401. Kadangi lygiagretus dublikatas neatskiriamas nuo pavogto tokeno pakartojimo, sesija atšaukiama (griežta politika); klientas turi siųsti refresh nuosekliai. 5xx nenumatyta.

## Atsijungimas

`POST /api/auth/logout` atšaukia tik dabartinę `sid` sesiją (`logout`). Iškart po to: tos sesijos access JWT → 401 bet kuriame apsaugotame kelyje, nors jo `exp` dar nesuėjęs; refresh tokenas → 401; pakartotinis logout → 401. Kitos to paties naudotojo sesijos (kiti login) lieka galioti. Vien tokeno ištrynimas kliente nelaikomas atsijungimu.

Kaina: kiekviena autentifikuota užklausa atlieka vieną indeksuotą sesijos paiešką DB. Tai sąmoningas kompromisas dėl tikro atšaukimo.

## Dviejų faktorių autentifikavimas (2FA)

Neprivalomas; įjungia pats naudotojas. Antras faktorius – TOTP (RFC 6238: HMAC-SHA1, 6 skaitmenys, 30 s), suderinamas su Google / Microsoft Authenticator ir kitomis programėlėmis. Realizacija: `Services/Totp.cs` (algoritmas, patikrintas RFC 6238 B priedo vektoriais), `Services/TwoFactorService.cs`, `AuthService.LoginAsync`.

1. `setup` sugeneruoja 160 bitų atsitiktinę paslaptį ir grąžina ją base32 bei `otpauth://` URI (QR kodui LAB 3 sąsajoje; dabar paslaptis įvedama ranka). 2FA dar neįjungtas.
2. `enable` su pirmu programėlės kodu įjungia 2FA ir grąžina 10 vienkartinių atsarginių kodų (`XXXXX-XXXXX`). Jie rodomi tik kartą. Kitos naudotojo sesijos, atidarytos be antro faktoriaus, atšaukiamos (`twoFactorEnabled`); dabartinė lieka.
3. `login` paskyrai su 2FA: pirma tikrinamas slaptažodis. Teisingam slaptažodžiui be kodo → 401 su `twoFactorRequired: true`; su neteisingu ar jau panaudotu kodu → 401 (`twoFactorRequired: true`). Neteisingam slaptažodžiui atsakymas toks pat kaip be 2FA – neatskleidžiama, ar 2FA įjungtas.
4. `refresh` naujo kodo nereikalauja: sesija jau patvirtinta dviem faktoriais. Logout, rolės keitimas ir pakartotinis refresh naudojimas veikia kaip anksčiau.
5. `disable` reikalauja slaptažodžio ir lygiai vieno antro faktoriaus – vien pavogto access tokeno nepakanka.

Apsaugos:
- **Pakartotinis kodo panaudojimas:** priimamas dabartinis ir gretimas (±30 s) laiko žingsnis, bet saugomas paskutinis priimtas žingsnis – tas pats ar senesnis kodas antrą kartą atmetamas. Lygiagretūs prisijungimai su tuo pačiu kodu serializuojami naudotojo eilutės užraktu: lygiai vienas sėkmingas.
- **Spėliojimas:** po 5 neteisingų antro faktoriaus bandymų (login arba disable) 2FA tikrinimas užrakinamas 5 min. → 429 su `Retry-After`. 6 skaitmenų kodui tai riboja spėjimų skaičių. Kompromisas: slaptažodį žinantis asmuo gali laikinai užblokuoti 2FA prisijungimą (DoS) – priimta mokomajam projektui.
- **Saugojimas:** TOTP paslaptis DB laikoma užšifruota ASP.NET Core Data Protection (`LaikinaLetena.TwoFactor.Secret.v1`); atsarginiai kodai – tik SHA-256 hash, sunaudojami atominiu `UPDATE … WHERE UsedAt IS NULL`. Kodai lyginami pastovaus laiko funkcija.
- **Data Protection raktai:** vietoje – naudotojo profilyje (Windows DPAPI); Azure App Service juos išsaugo `%HOME%` aplanke. Praradus raktus TOTP paslaptys neiššifruojamos – lieka atsarginiai kodai.

## Rolės ir administravimas

Esami L1 apribojimai nekeisti: administrator valdo visus objektus; shelterStaff – tik priskirtos prieglaudos informaciją, gyvūnus ir paraiškų sprendimus; caregiver – tik savo paraiškas. Vieša registracija neleidžia pasirinkti rolės.

`PATCH /api/users/{id}/role`: `shelterStaff` reikalauja esamos `shelterId` (nesanti → 404, trūkstama → 400); `administrator` ir `caregiver` – be `shelterId` (400, jei nurodyta). Administratorius negali keisti savo rolės (409). Prieglaudos eilutė užrakinama, kad priskyrimas nesikirstų su jos šalinimu; prieglauda su darbuotojais nešalinama (409). Pasikeitus rolei ar prieglaudai, visos tikslinio naudotojo sesijos atšaukiamos (`roleChange`); vienodas pakartotinis priskyrimas sesijų neatšaukia. Pradinis administratorius – esamas `admin@example.test`; papildomas seed nevykdomas.

## Klaidos

Visos klaidos – `application/problem+json`. Kiekvienas 401 turi `WWW-Authenticate: Bearer`. JWT middleware atmetimo atveju `detail` nėra (priežastis neatskleidžiama); neteisingi login / refresh duomenys turi trumpą `detail`.

## Duomenų bazė

Papildoma migracija `AddAuthSessions` sukuria `lab1.auth_sessions` (`Id uuid`, `ActorId`, `CreatedAt`, `RevokedAt`, `RevokedReason`) ir `lab1.refresh_tokens` (`Id`, `SessionId`, `TokenHash bytea` unikalus, `CreatedAt`, `ExpiresAt`, `UsedAt`). FK – `Restrict`, cascade nenaudojamas. Esamos lentelės ir duomenys nekeičiami. Atstatymas: `Down` šalina tik šias dvi lenteles; prieš taikymą padaryta `lab1` schemos `pg_dump` kopija už repository ribų.

Papildoma migracija `AddTwoFactor` prideda `actors` stulpelius `TwoFactorEnabled` (numatyta `false`), `TwoFactorSecret`, `TwoFactorPendingSecret`, `TwoFactorLastStep`, `TwoFactorFailures` (numatyta 0), `TwoFactorLockedUntil` ir sukuria `lab1.recovery_codes` (`ActorId`, `CodeHash bytea`, unikalus su `ActorId`, `CreatedAt`, `UsedAt`), FK `Restrict`. Esamoms paskyroms 2FA lieka išjungtas.

## Ribos

Cookie transportas, CORS / CSRF, išoriniai tiekėjai, 2FA el. paštu / SMS, administratoriaus atliekamas 2FA atstatymas, užklausų dažnio ribojimas, „logout visur“ ir viešas publikavimas šiame etape nerealizuoti. Būsimas React klientas access tokeną turėtų laikyti atmintyje, refresh – pagal L3 sprendimą.
