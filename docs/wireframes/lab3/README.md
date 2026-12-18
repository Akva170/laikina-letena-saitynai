# LAB 3 maketai

2026-12-18 vartotoja patvirtino šiltą foną, žalią navigaciją, terakotos akcentus, korteles, vietines SVG iliustracijas ir modalų pateikimą. Patvirtinimas gautas prieš React kliento įgyvendinimą. Atskirai patvirtinti tik atmintyje laikomi žetonai ir vietinės iliustracijos.

Peržiūra: [index.html](index.html). Šie SVG yra redaguojami šaltiniai; pavyzdiniai vardai, datos ir įrašų skaičiai nėra DB matavimai. Juos generuoja `python scripts/New-Lab3Wireframes.py` (tik Python standartinė biblioteka). Originalūs maketai išsaugoti, nepakeisti tikro kliento ekranvaizdžiais. HTML maketų navigacija atveria atitinkamą ekraną; piešinio mygtukai nėra programa.

| Maketas | Planuotas / įgyvendintas maršrutas | Atitinkantis realus kadras |
|---|---|---|
| [01](01-animals.svg) | `/animals` | `01-animals-desktop.png` |
| [02](02-shelter.svg) | `/shelters/:id` | `02-shelter-desktop.png` |
| [03](03-animal-application.svg) | `/animals/:id`, paraiškos kūrimo modalas | `03-animal-application-desktop.png` |
| [04](04-applications.svg) | `/applications`, `/applications/:id`; taip pat hierarchiniai keliai | `04-applications-desktop.png` |
| [05](05-mobile-login.svg) | `/login` | `05-mobile-login.png` |

Realūs kadrai: `C:/AI-Workspace/Outputs/laikina-letena/lab3-2026-12-18/`. Jie gauti Chrome iš produkcinio React rinkinio su tikra vietine PostgreSQL testine schema. Maketo ir programos pavyzdinių duomenų kiekis skiriasi; realūs ID neperpiešti. Formos centre, tikri datos valdikliai ir papildomi sutarties filtrai pritaikyti įgyvendinimui. Paraiškų sąraše įgyvendinta pasirinktos paraiškos santrauka, o visas valdymas prieinamas atskirame detalių puslapyje.

Mobilus login kadras rodo pradinį slaptažodžio etapą; kodas pasirodo gavus tikrą serverio `twoFactorRequired`. Registracijos, paskyros / 2FA ir naudotojų administravimo ekranai įgyvendinti ta pačia patvirtinta kryptimi. Tikri kadrai su 2FA paslaptimis ar atsarginiais kodais sąmoningai nesaugomi.
