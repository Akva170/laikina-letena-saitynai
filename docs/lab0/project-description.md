# Laikina letena

SAITYNŲ modulio LAB 0 projekto aprašas. Tai numatomos sistemos projektas; programos funkcijos dar neįgyvendintos. Tema ir trys dalykinės srities objektai su dėstytoju dar nesuderinti. Vartotoja pasirinko tęsti pasiruošimą.

## Sprendžiamas uždavinys ir paskirtis

Prieglaudai reikia pateikti informaciją apie laikinų globėjų ieškančius gyvūnus ir nuosekliai nagrinėti žmonių paraiškas. Žmogui reikia rasti tinkamą gyvūną, pateikti savo galimybes jį globoti ir matyti prieglaudos sprendimą. Projektuojama sistema šiuos veiksmus sujungia vienoje vietoje: gyvūno įrašas susiejamas su prieglauda ir jo globos paraiškomis.

Sistemos paskirtis - palengvinti laikinos globos paiešką ir paraiškų administravimą. Lankytojas gali peržiūrėti viešą katalogą, o prisijungęs naudotojas veikia pagal globėjo, prieglaudos darbuotojo arba administratoriaus teises. Vieša prieiga nėra ketvirta registruoto naudotojo rolė.

## Dalykinės srities objektai

- **Prieglauda (Shelter):** pavadinimas, aprašymas, miestas, adresas, el. paštas ir telefonas.
- **Gyvūnas (Animal):** prieglauda, vardas, rūšis, lytis, apytikslė gimimo data, aprašymas, nuotrauka ir požymis, ar priimamos globos paraiškos.
- **Globos paraiška (FosterApplication):** gyvūnas, globėjas, pageidaujama globos pradžia ir pabaiga, telefonas, globos sąlygų aprašymas, būsena ir darbuotojo sprendimo pastaba.

Visi trys objektai turi ID, sukūrimo ir atnaujinimo laiką. Ryšiai: Shelter → Animal → FosterApplication, 1:N → 1:N. Gyvūnas priklauso vienai prieglaudai, paraiška - vienam gyvūnui ir vienam globėjui. Naudotojas yra atskira tapatybės esybė ir neįskaičiuojamas į šį trejetą.

## Funkciniai reikalavimai

1. **Vieša prieiga ir paskyros.** Lankytojas peržiūri prieglaudų bei gyvūnų sąrašus ir detales. Gyvūnų kataloge numatomas filtravimas ir puslapiavimas. Vieša registracija suteikia globėjo rolę; sistema turi leisti prisijungti, atsijungti ir atnaujinti prieigos žetonus.
2. **Globėjas.** Prisijungęs globėjas pateikia paraišką gyvūnui, kuriam priimamos paraiškos, peržiūri savo paraiškas ir jų būsenas. Jis gali redaguoti arba ištrinti tik savo laukiančią paraišką; svetimų įrašų ir darbuotojo sprendimų nevaldo.
3. **Prieglaudos darbuotojas.** Darbuotojas redaguoja savo prieglaudos informaciją, kuria, peržiūri, keičia ir leidžiamomis sąlygomis šalina jos gyvūnus. Jis nagrinėja tik savo prieglaudos gyvūnams gautas paraiškas. Vienas darbuotojas priskirtas vienai prieglaudai; prieglauda gali turėti kelis darbuotojus.
4. **Administratorius.** Administratorius kuria ir šalina prieglaudas, valdo visų trijų objektų įrašus bei priskiria darbuotojus prieglaudoms. Jam taip pat taikomi duomenų vientisumo ir paraiškos būsenų apribojimai.
5. **Paraiškos eiga.** Laukianti paraiška gali būti patvirtinta arba atmesta. Patvirtinta gali būti atšaukta arba užbaigta. Atmetant ir atšaukiant būtina priežastis. Globėjas pats sprendimo ir būsenos nekeičia. Globos pabaiga turi būti vėlesnė už pradžią.
6. **Globos vientisumas.** Vienas gyvūnas vienu metu gali turėti tik vieną galiojančią patvirtintą paraišką, nepriklausomai nuo kitų pageidaujamų datų. Kol ji galioja, naujos paraiškos nepriimamos; kitos laukiančios automatiškai neatmetamos. Užbaigus arba atšaukus globą, darbuotojas gali vėl atverti gyvūną paraiškoms.
7. **Šalinimas.** Prieglaudos negalima šalinti, kol ji turi gyvūnų arba darbuotojų; gyvūno - kol jis turi paraiškų. Globėjas šalina tik savo laukiančią paraišką. Administratorius galiojančią patvirtintą paraišką gali pašalinti tik prieš tai atšaukus arba užbaigus globą. Ryšių ar būsenų konfliktas grąžina 409; tai nepakeičia prieigos kontrolės.
8. **API ir klientas.** Visiems trims objektams numatomi CRUD ir LIST, filtravimas, puslapiavimas, esminės hypermedia nuorodos ir bent vienas kelių esybių atsakymas. Bent vienas hierarchinis API kelias apims visą objektų grandinę. Teisės ir objektų priklausomybė tikrinamos serveryje. React sąsaja leis atlikti rolės leidžiamus veiksmus.

Apimtis neapima aukojimo, naujienų, renginių, savanorystės, socialinių valandų, ženklelių, mėgstamų gyvūnų ar sudėtingo rezervacijų kalendoriaus.

## Pasirinktos technologijos

Serveriui pasirinkta C# ir ASP.NET Core Web API. Viename backend projekte controllers priims HTTP užklausas, services vykdys verslo taisykles, o Entity Framework Core per Npgsql dirbs su PostgreSQL. Užklausoms ir atsakymams bus naudojami DTO. React su TypeScript ir Vite skirtas kliento sąsajai, CSS - jos išvaizdai. Šis atskyrimas leidžia tą pačią API tikrinti nepriklausomai nuo UI.

Vietoje jau yra SDK 10.0.403, Node.js 24.15.0, npm 11.12.1 ir PostgreSQL įrankiai 18.6. EF Core, Npgsql ir frontend paketų versijos aplinkos dokumente yra rekomendacijos; paketai dar neįdiegti, jų veikimas nepatikrintas. Kodo pavadinimai bus angliški, sąsaja ir paaiškinimai - lietuviški.

## Numatomas diegimas

![Numatoma UML deployment diagrama](../architecture/deployment.svg)

Naršyklė vykdys React klientą ir per HTTPS / JSON kreipsis į ASP.NET Core API. Kliento failus pateiks planuojamas statinio turinio mazgas. API per atskirą PostgreSQL protokolo ryšį pasieks DB; DB prievadas nebus viešai atveriamas internetui. Mazgų skaičius diagramoje nusako logines vykdymo vietas, ne įsigytų serverių skaičių.

LAB 1 vykdomas vietoje. Nuo LAB 2 numatomas backend ir DB debesijos parengimas bei, atskirai autorizavus, API publikavimas; LAB 3 pridedamas frontend. Tiekėjas, paskyra, kaina ir domenai dar nepasirinkti. Visi debesijos mazgai diagramoje planuojami; ši diagrama nepatvirtina veikiančio diegimo ar dabartinio DB ryšio. Redaguojamas modelis: [deployment.drawio](../architecture/deployment.drawio).

## Reikalavimų pagrindas

ApieModuli2026, fizinė 11 skaidrė (spausdintas numeris 12): LAB 0 dalys ir 1–3 psl. apimtis. Kriterijai (1), 1 psl.: trys objektai ir jų API; 4–5 psl.: rolės ir autentifikavimas; 7–8 psl.: viešas backend ir frontend; 9 psl.: UML deployment reikalavimai. LAB 0 atitiktis ir temos patvirtinimas atskirai įvertinti [patikros dokumente](../verification/lab0.md).
