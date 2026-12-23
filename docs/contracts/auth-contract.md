# Autentifikavimas ir autorizacija

## Žetonai ir sesija

| Žetonas | Galiojimas | Perdavimas | Saugojimas serveryje |
|---|---|---|---|
| Access JWT, HS256 | 15 min. | `Authorization: Bearer <token>` | Tikrinamas su juo susietos sesijos įrašas |
| Refresh, atsitiktinė 43 simbolių reikšmė | 7 d. | JSON laukas `refreshToken` | Tik SHA-256 maiša |

JWT turi `sub` (naudotojo ID), `role`, `sid` (sesijos ID), `jti`, `iat`, `nbf`, `exp`, `iss` ir `aud`. Jį sukuria `TokenService.IssueAccess`. `Program.cs` tikrina parašą, HS256 algoritmą, išdavėją, auditoriją, galiojimą ir sesijos būseną. Slaptažodžių žetone nėra.

Kiekvienas login sukuria atskirą sesiją. Sėkmingas refresh pažymi seną žetoną panaudotu ir išduoda naują access bei refresh porą. Pakartotinai pateikus jau panaudotą refresh žetoną, visa tos sesijos grandinė atšaukiama. Užraktas DB neleidžia dviem užklausoms sėkmingai panaudoti to paties žetono.

Logout atšaukia dabartinę sesiją. Jos access ir refresh žetonai iškart nebegalioja, kitos to paties naudotojo sesijos lieka aktyvios. Pakeitus naudotojo rolę jo ankstesnės sesijos atšaukiamos.

React laiko žetonus atmintyje ir atnaujina juos prieš apsaugotą užklausą. Perkrovus puslapį reikia prisijungti iš naujo.

## Prieigos taškai

| Metodas | Prieiga | Sėkmė |
|---|---|---|
| `POST /api/auth/register` | Vieša | 201 |
| `POST /api/auth/login` | Vieša | 200 |
| `POST /api/auth/refresh` | Galiojantis refresh žetonas | 200 |
| `POST /api/auth/logout` | Prisijungęs naudotojas | 204 |
| `GET /api/auth/me` | Prisijungęs naudotojas | 200 |
| `GET /api/users` | Administratorius | 200 |
| `PATCH /api/users/{id}/role` | Administratorius | 200 |
| `POST /api/auth/two-factor/setup` | Prisijungęs naudotojas | 200 |
| `POST /api/auth/two-factor/enable` | Prisijungęs naudotojas | 200 |
| `POST /api/auth/two-factor/disable` | Prisijungęs naudotojas | 204 |

Registracija sukuria tik `caregiver` paskyrą. `role`, `shelterId` ir kiti nenumatyti laukai nepriimami. Slaptažodis turi būti 12–128 simbolių; DB saugoma ASP.NET Core `PasswordHasher` sukurta maiša. Neteisingas el. paštas ar slaptažodis grąžina tą patį 401 atsakymą.

## Rolės ir savininkas

- `administrator` valdo visas prieglaudas ir gyvūnus, nagrinėja paraiškas bei priskiria naudotojų roles. Savo rolės keisti negali.
- `shelterStaff` redaguoja tik priskirtos prieglaudos informaciją, valdo jos gyvūnus ir nagrinėja paraiškas.
- `caregiver` teikia paraiškas, mato savo duomenis, redaguoja ir šalina tik savo laukiančias paraiškas.

Prieglaudų ir gyvūnų GET yra vieši. Kitoms operacijoms tikrinamas prisijungimas, rolė ir, kai reikia, prieglaudos arba paraiškos savininko ID. Teisės nustatomos serveryje, ne pagal kliento pateiktus laukus.

## Dviejų faktorių autentifikavimas

Naudojamas TOTP: 6 skaitmenys, 30 sekundžių žingsnis, HMAC-SHA1. `setup` grąžina paslaptį, `enable` patvirtina ją programėlės kodu ir vieną kartą parodo 10 atsarginių kodų. Login su įjungtu 2FA reikia slaptažodžio ir programėlės arba atsarginio kodo.

Tas pats laiko žingsnis ar atsarginis kodas priimamas tik kartą. Po 5 neteisingų antro faktoriaus bandymų tikrinimas sustabdomas 5 minutėms, grąžinant 429 ir `Retry-After`. TOTP paslaptis saugoma su ASP.NET Core Data Protection, atsarginiai kodai – kaip maišos.

## Vietinis raktas

JWT pasirašymo raktas `Jwt:SigningKey` yra base64 formatu ir bent 256 bitų. Vietoje naudojami User Secrets, Azure – App Service nustatymas `Jwt__SigningKey`.

**Vykdyti vieną kartą naujoje vietinėje aplinkoje**, iš saugyklos šaknies, jei raktas dar nesukurtas:

```powershell
$keyBytes = New-Object byte[] 64
$keyGenerator = [Security.Cryptography.RandomNumberGenerator]::Create()
$keyGenerator.GetBytes($keyBytes)
$keyGenerator.Dispose()
dotnet user-secrets set 'Jwt:SigningKey' ([Convert]::ToBase64String($keyBytes)) --project backend/LaikinaLetena.Api | Out-Null
Remove-Variable keyBytes, keyGenerator
```

Rakto, DB ryšio ir slaptažodžių negalima kelti į Git. Esamo rakto pakeitimas panaikina anksčiau išduotų access JWT galiojimą.
