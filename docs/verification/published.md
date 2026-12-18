# Projekto parengtis po publikavimo

2026-12-18. Techninė kriterijų santrauka; ne galutinė akademinė ataskaita ir ne dėstytojo įvertinimas.

**Sistema:** https://laikina-letena-api-svn45.azurewebsites.net/animals

**Swagger:** https://laikina-letena-api-svn45.azurewebsites.net/swagger

| Kriterijų grupė | Būsena / įrodymas |
|---|---|
| L0: aprašas, technologijos, trys objektai, UML | Aprašas yra, tikro diegimo UML atnaujinta. Temos patvirtinimas nepatvirtintas; jo programa negali pakeisti. |
| L1: 15 CRUD / LIST, prasminė 1:N → 1:N hierarchija | Realizuota Shelter → Animal → FosterApplication; filtrai, puslapiai, hypermedia ir scoping tikrinami esamais integraciniais testais. |
| L1: DB, teisingi HTTP kodai, OpenAPI, testavimo rinkinys | PostgreSQL, prasmingi duomenys, 31 dabartinė API operacija su auth; `api-spec.yaml`, Swagger ir Postman yra. Ankstesnė tikra L1 Postman demonstracija užfiksuota. |
| L2: JWT, atnaujinimas, logout, rolės ir savininko kontrolė | Realizuota; 15 min. access / 7 d. refresh su rotacija, trys rolės, sesijų atšaukimas. 2FA konkurencijos pataisa su regresijomis įdiegta. |
| L3: UI naudoja API, CRUD ir bent keturi įvedimo tipai | React klientas realizuotas ir anksčiau patikrintas izoliuota browser / API eiga; viešas katalogas ir detalės patikrinti po diegimo. |
| L3: vaizdai, SVG, sritys, CRUD modalai | Yra prisitaikantys vaizdai, SVG meniu, header/main/footer, modalai; ankstesni 17 realių kadrų ir nauji vieši desktop/mobile kadrai. |
| L3: animacijos, spalvos, šriftas, feedback | CSS transitions, vientisas grid ir spalvos, Manrope, inline pranešimai be browser alert. |
| L3: responsive ir meniu | 1100 / 760 px breakpoint; desktop ir hamburger. Nauja 390 px vieša patikra: nėra horizontalaus overflow, vaizdai įkelti. |
| L3: frontend, backend ir DB debesyje | **Publikuota ir patikrinta** viename esamame Azure App Service F1 + esamas PostgreSQL. |
| Maketai ir būsimos ataskaitos medžiaga | Penki redaguojami maketai ir atitinkamos realios UI iškarpos yra. Galutinė ataskaita sąmoningai atidėta. |

Nauja automatinė patikra: 88/88 backend, 9/9 kliento testų; lint, formatas, TypeScript/build sėkmingi; 9 vietinio paketo maršrutai ir 10 viešų browser/HTTP patikrų. Viešame scenarijuje 0 netikėtų 5xx ir 0 JS klaidų. Tai nėra garantija, kad infrastruktūra niekada negali grąžinti 5xx; paruoštų scenarijų klaidos neslepiamos.

## Trumpa vartotojos patikra

Nereikia Docker, naujo serverio, vietinio PostgreSQL paleidimo ar naujų Azure prisijungimų vien sistemos naudojimui.

1. Atverti sistemos nuorodą; pasirinkti prieglaudą ir gyvūną. Patikrinti, kad katalogas / detalės atsiveria, o langą susiaurinus atsiranda mobilus meniu. Prireikus ataskaitai išsaugoti vieną darbalaukio ir vieną mobilaus vaizdo kadrą.
2. Prisijungti turima globėjo paskyra (arba registruotis, jei tokios nėra). Pasirinktam gyvūnui pateikti vieną prasmingą globos paraišką ir atverti ją „Paraiškos“. Kitų naudotojų paraiškos neturi būti matomos. Šiuo žingsniu sąmoningai sukuriamas viešos DB įrašas.
3. Atsijungti; prisijungti turima prieglaudos darbuotojo paskyra ir peržiūrėti / priimti arba atmesti šią paraišką savo prieglaudoje. Administratoriumi patikrinti, kad matomas naudotojų ir prieglaudų valdymas. Jei šių paskyrų duomenys nežinomi, jų nespėlioti ir nesiųsti slaptažodžių pokalbyje; paprašyti vietinio saugaus parengimo.
4. Jei naudojamas 2FA, su tikra autentifikavimo programėle patikrinti prisijungimą. Pasibaigus 15 min. access galiojimui, dar neperkrautame skirtuke atliekama saugi užklausa turi atsinaujinti be login. Po atsijungimo apsaugotos funkcijos neprieinamos. **Reload išvalo atminties sesiją ir login reikalauja naujo prisijungimo — tai sutartas elgesys.**
5. Postman atverti esamą 92 užklausų kolekciją, `baseUrl` nustatyti į `https://laikina-letena-api-svn45.azurewebsites.net`, savo bandomųjų paskyrų laukus įvesti tik vietoje. Paleisti pilną Runner; tikėtina Failed=0 ir Errors=0. Tai sukuria / šalina kolekcijos bandomuosius įrašus. Nei tokenų, nei 2FA paslapčių / atsarginių kodų nefotografuoti. Tikro Postman JS / autentifikavimo programėlės rezultatas dar nepatvirtintas; ankstesnis .NET replay jo nepakeičia.

## Git ir likusios ribos

Azure diegimas atliktas iš vietinio `lab3` varianto nuo `515199f`. Vartotoja 2026-12-18 atskirai patvirtino vieną galutinį L3 commit ir push į `origin/lab3`, be tarpinių commitų ir nekeičiant main / lab1 / lab2. Konkretus galutinis SHA matomas Git istorijoje; nuotolinis buvimas tikrinamas `git ls-remote origin refs/heads/lab3`. Naudotojos priėmimas, temos patvirtinimas, formalus atsiskaitymas ir galutinė ataskaita lieka atskiri punktai.

Techniniai rezultatai ir du vieši ekranvaizdžiai: `C:/AI-Workspace/Outputs/laikina-letena/publish-2026-12-18/`. Svetainė naudoja F1 su esamomis kvotomis; po neveiklos pirmas atidarymas gali užtrukti. Esamos DB išlaidos nekeičiamos ir nelaikomos savaime nulinėmis.
