"""Generate editable, static SVG wireframes. No React client or live API calls."""
from pathlib import Path
from html import escape
import json

ROOT = Path(__file__).resolve().parents[1] / "docs" / "wireframes" / "lab3"
ROOT.mkdir(parents=True, exist_ok=True)
INK, MUTED, GREEN, CREAM, LINE, RUST = "#213c35", "#62716a", "#244e40", "#f6f3eb", "#dedfd5", "#b44c32"
parts = []


def rect(x, y, w, h, fill="white", radius=12, stroke="none"):
    parts.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{radius}" fill="{fill}" stroke="{stroke}"/>')


def text(x, y, value, size=17, fill=INK, weight=400):
    parts.append(f'<text x="{x}" y="{y}" font-size="{size}" fill="{fill}" font-weight="{weight}">{escape(value)}</text>')


def lines(x, y, values, size=17, fill=MUTED, gap=26):
    for i, value in enumerate(values):
        text(x, y + i * gap, value, size, fill)


def button(x, y, w, label, primary=True, danger=False):
    color = RUST if danger else GREEN
    rect(x, y, w, 46, color if primary else "white", 9, "none" if primary else LINE)
    text(x + 16, y + 29, label, 16, "white" if primary else color, 600)


def field(x, y, w, label, placeholder, h=46):
    text(x, y, label, 14, INK, 600)
    rect(x, y + 11, w, h, "white", 8, LINE)
    text(x + 13, y + 39, placeholder, 16, MUTED)


def badge(x, y, label, w=130, fill="#e6eee0", color=GREEN):
    rect(x, y, w, 28, fill, 14)
    text(x + 12, y + 19, label, 13, color, 600)


def paw(x, y, scale=1, color=GREEN):
    parts.append(f'<g transform="translate({x} {y}) scale({scale})" fill="{color}">'
                 '<ellipse cx="13" cy="20" rx="10" ry="8"/><ellipse cx="3" cy="9" rx="4" ry="5"/>'
                 '<ellipse cx="12" cy="4" rx="4" ry="5"/><ellipse cx="22" cy="8" rx="4" ry="5"/></g>')


def icon(x, y, kind, color=GREEN):
    shapes = {
        "home": '<path d="M2 12 12 3l10 9M5 10v12h14V10M10 22v-8h5v8"/>',
        "list": '<rect x="4" y="3" width="17" height="20" rx="2"/><path d="M8 9h9M8 14h9M8 19h6"/>',
        "user": '<circle cx="12" cy="7" r="4"/><path d="M3 23c0-11 18-11 18 0"/>',
        "menu": '<path d="M2 5h20M2 12h20M2 19h20"/>',
    }
    if kind == "paw":
        paw(x, y, .75, color)
    else:
        parts.append(f'<g transform="translate({x} {y})" fill="none" stroke="{color}" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round">{shapes[kind]}</g>')


def animal(x, y, w, h, cat=False):
    rect(x, y, w, h, "#e8e4d6", 12)
    parts.append(f'<g transform="translate({x + w / 2} {y + h / 2}) scale({min(w / 330, h / 220)})">')
    parts.append('<ellipse cx="0" cy="70" rx="94" ry="10" fill="#d5d2c3"/>')
    parts.append('<path d="M-48 61 Q-67-36 0-40 Q63-34 45 64Z" fill="#c39b70"/>')
    if cat:
        parts.append('<path d="M-52-12-47-79-14-43M14-43 50-79 54-8" fill="#9c7658"/>')
    else:
        parts.append('<path d="M-35-43Q-92-51-72 27Q-49 37-35-18M35-43Q92-51 72 27Q49 37 35-18" fill="#8b6a51"/>')
    parts.append('<ellipse cx="0" cy="-7" rx="48" ry="46" fill="#c39b70"/><ellipse cx="0" cy="17" rx="27" ry="21" fill="#ede0c9"/>')
    parts.append('<g fill="#34443b"><circle cx="-18" cy="-10" r="4"/><circle cx="18" cy="-10" r="4"/><path d="M-7 9Q0 3 7 9L0 16Z"/></g>')
    parts.append('<path d="M-28 37Q0 49 29 36" stroke="#638575" stroke-width="10" fill="none"/><circle cx="0" cy="47" r="6" fill="#b44c32"/></g>')


def start(title, route, width=1440, height=1060):
    parts.clear()
    parts.append(f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}" role="img" aria-labelledby="title desc">'
                 f'<title id="title">{escape(title)}</title><desc id="desc">Vielinis maketas. Pavyzdiniai duomenys, ne veikianti programa. Planuojamas kelias {route}.</desc>'
                 '<g font-family="Segoe UI, sans-serif">')
    rect(0, 0, width, height, CREAM, 0)
    rect(0, 0, width, 38, GREEN, 0)
    text(32 if width > 500 else 16, 25, title + " · MAKETAS", 13, "white", 600)
    if width > 500:
        text(1000, 25, route, 13, "#d8e2d9")


def header(active="Gyvūnai", signed=False):
    rect(0, 38, 1440, 88, "#fffdf7", 0)
    paw(52, 69, 1.1)
    text(100, 91, "laikina letena", 26, INK, 700)
    for x, label, kind in [(540, "Gyvūnai", "paw"), (700, "Prieglaudos", "home"), (894, "Paraiškos", "list")]:
        icon(x, 71, kind)
        text(x + 32, 90, label, 16, GREEN if label == active else MUTED, 700 if label == active else 400)
        if label == active:
            rect(x, 109, 128, 3, GREEN, 1)
    button(1190, 60, 195, "Paskyra" if signed else "Prisijungti", False)


def footer(y=962):
    rect(0, y, 1440, 98, GREEN, 0)
    text(54, y + 37, "laikina letena", 22, "white", 700)
    text(54, y + 66, "Gyvūnai ir laikinos globos paraiškos", 14, "#e0e6db")
    text(690, y + 38, "Gyvūnų katalogas     Prieglaudos     Mano paskyra", 15, "white")
    text(1050, y + 69, "SAITYNAI · Mokomasis projektas", 13, "#e0e6db")


def save(name):
    parts.append('</g></svg>')
    (ROOT / name).write_text("\n".join(parts), encoding="utf-8")


start("01 / Gyvūnų katalogas", "/animals")
header()
text(54, 177, "LAIKINA GLOBA", 13, RUST, 700)
text(54, 238, "Vieta namuose. Laikas kartu.", 44, INK, 700)
lines(56, 277, ["Raskite gyvūną, kuriam galite suteikti laikiną globą.", "Susipažinkite su juo ir pateikite paraišką prieglaudai."], 18)
badge(1132, 182, "Viešas katalogas", 190)
rect(54, 342, 1330, 105, "#fffdf7", 14, LINE)
field(76, 369, 400, "Paieška", "Gyvūno vardas arba aprašymas")
field(497, 369, 230, "Rūšis", "Visos rūšys   ▾")
field(748, 369, 300, "Prieglauda", "Visos prieglaudos   ▾")
button(1070, 380, 145, "Ieškoti")
text(1236, 410, "Išvalyti", 15, GREEN)
text(55, 490, "Gyvūnai", 25, INK, 700)
text(1200, 490, "1 puslapis iš 2", 14, MUTED)
for i, (name, place, kind) in enumerate([("Mila", "Kauno prieglauda", "Šuo · Patelė"), ("Pupa", "Vilniaus prieglauda", "Katė · Patelė"), ("Rikis", "Kauno prieglauda", "Šuo · Patinas")]):
    x = 54 + i * 454
    rect(x, 516, 423, 338, "white", 14, LINE)
    animal(x + 12, 528, 399, 174, i == 1)
    text(x + 22, 742, name, 25, INK, 700)
    badge(x + 205, 718, "Ieško globos", 190)
    text(x + 22, 773, kind, 15, MUTED)
    text(x + 22, 808, place, 15, MUTED)
    text(x + 273, 822, "Susipažinti →", 16, GREEN, 600)
button(567, 884, 140, "Ankstesnis", False)
button(722, 884, 140, "Kitas →", False)
footer()
save("01-animals.svg")

start("02 / Prieglaudos informacija ir valdymas", "/shelters/:id")
header("Prieglaudos", True)
text(54, 168, "Prieglaudos / Kauno prieglauda", 15, MUTED)
text(54, 228, "Kauno prieglauda", 40, INK, 700)
text(56, 268, "Kaunas · Gyvūnų priežiūra ir laikinos globos koordinavimas", 18, MUTED)
button(1070, 198, 155, "Redaguoti", False)
button(1240, 198, 144, "Pašalinti", False, True)
rect(54, 309, 399, 555, "#fffdf7", 14, LINE)
text(80, 352, "Apie prieglaudą", 24, INK, 700)
lines(80, 392, ["Prieglaudos pateiktas aprašymas.", "Globos sąlygas aptarkite su", "atsakingu darbuotoju."], 16)
text(80, 512, "Kontaktai", 21, INK, 600)
lines(80, 551, ["Kaunas", "Pavyzdžio g. 12", "prieglauda@example.test", "+370 600 00000"], 16, gap=34)
rect(80, 712, 348, 119, "#e8eee1", 10)
lines(98, 743, ["Darbuotojo veiksmai matomi tik", "priskirtai prieglaudai. Šalinimas", "skirtas administratoriui."], 15, GREEN)
text(486, 345, "Prieglaudos gyvūnai", 26, INK, 700)
button(1189, 315, 195, "+ Pridėti gyvūną")
field(486, 391, 436, "Paieška", "Vardas arba aprašymas")
field(945, 391, 230, "Rūšis", "Visos   ▾")
button(1196, 402, 188, "Filtruoti", False)
for i, name in enumerate(["Mila", "Rikis"]):
    x = 486 + i * 461
    rect(x, 486, 437, 341, "white", 14, LINE)
    animal(x + 12, 498, 413, 176)
    text(x + 22, 715, name, 25, INK, 700)
    text(x + 22, 750, "Priimamos globos paraiškos", 16, MUTED)
    text(x + 22, 793, "Peržiūrėti →", 16, GREEN, 600)
button(950, 884, 180, "Ankstesnis", False)
button(1145, 884, 180, "Kitas →", False)
footer()
save("02-shelter.svg")

start("03 / Gyvūno detalė ir paraiškos modalas", "/animals/:id")
header("Gyvūnai", True)
text(54, 171, "Prieglaudos / Kauno prieglauda / Mila", 15, MUTED)
animal(54, 203, 622, 410)
text(714, 244, "Mila", 44, INK, 700)
badge(714, 269, "Ieško globos", 165)
lines(714, 337, ["Šuo · Patelė", "Kauno prieglauda", "Rami ir smalsi. Prieglaudos pateiktas", "aprašymas ir informacija globėjui."], 18, gap=32)
button(714, 494, 285, "Pateikti globos paraišką")
text(54, 673, "Apie gyvūną", 26, INK, 700)
lines(54, 717, ["Čia pateikiamas visas gyvūno aprašymas, gimimo data ir prieglaudos kontaktai.", "Darbuotojui: redaguoti, pašalinti, peržiūrėti šio gyvūno paraiškas."], 18)
footer()
# Visible modal wireframe. Background is intentionally dimmed, like the planned dialog.
rect(0, 126, 1440, 934, "#213c3566", 0)
rect(719, 160, 665, 754, "#fffdf7", 18)
text(751, 204, "PARAIŠKA LAIKINAI GLOBAI", 13, RUST, 700)
text(751, 249, "Laikina globa Milai", 31, INK, 700)
text(1330, 201, "×", 28, INK)
text(751, 287, "Kauno prieglauda · Paraišką pateikiate savo vardu", 15, MUTED)
field(751, 331, 281, "Globos pradžia", "2027-01-05     ▦")
field(1053, 331, 298, "Globos pabaiga", "2027-02-05     ▦")
field(751, 426, 600, "Telefono numeris", "+370 600 00000")
field(751, 520, 600, "Globos sąlygos", "Aprašykite aplinką ir galimybę pasirūpinti gyvūnu.", 140)
rect(751, 702, 600, 70, "#e9eee2", 10)
lines(768, 728, ["Pateiktą paraišką nagrinės prieglauda.", "Jos būseną matysite skiltyje „Paraiškos“."], 15, GREEN, 23)
button(1028, 820, 132, "Atšaukti", False)
button(1176, 820, 175, "Pateikti paraišką")
save("03-animal-application.svg")

start("04 / Paraiškų valdymas", "/applications + /applications/:id")
header("Paraiškos", True)
text(54, 177, "PRIEGLAUDOS DARBUOTOJAS", 13, RUST, 700)
text(54, 236, "Globos paraiškos", 42, INK, 700)
text(54, 274, "Peržiūrėkite savo prieglaudos paraiškas ir priimkite sprendimus.", 18, MUTED)
rect(54, 310, 1330, 107, "#fffdf7", 12, LINE)
field(78, 340, 300, "Būsena", "Visos būsenos   ▾")
field(403, 340, 370, "Gyvūnas", "Visi gyvūnai   ▾")
button(799, 351, 150, "Filtruoti")
rect(54, 448, 804, 425, "white", 12, LINE)
rect(55, 449, 802, 58, "#e9eee2", 12)
for x, label in [(78, "Gyvūnas / globėjas"), (370, "Laikotarpis"), (590, "Būsena")]:
    text(x, 486, label, 15, GREEN, 600)
for i, (name, status, date) in enumerate([("Mila / Globėjas A", "Laukiama", "01-05 – 02-05"), ("Rikis / Globėjas B", "Patvirtinta", "01-10 – 02-10"), ("Mila / Globėjas C", "Atmesta", "01-07 – 02-07")]):
    y = 552 + i * 105
    text(78, y, name, 17, INK, 600)
    text(370, y, date, 16, MUTED)
    badge(586, y - 22, status, 150, "#f1e7d4" if i == 0 else "#e6eee0")
    text(78, y + 31, "Atverti paraišką →", 14, GREEN)
rect(886, 448, 498, 425, "#fffdf7", 12, LINE)
text(912, 491, "Paraiška #12 · Mila", 25, INK, 700)
badge(912, 514, "Laukiama", 145, "#f1e7d4")
lines(912, 577, ["Globėjas A · +370 600 00000", "2027-01-05 – 2027-02-05", "Sąlygos: ramus butas, kasdienė priežiūra.", "Prieglauda → Gyvūnas → Paraiška"], 16, gap=31)
button(912, 733, 199, "Priimti sprendimą")
text(912, 813, "Sprendimas atveria atskirą modalą.", 15, MUTED)
text(54, 913, "Globėjui: tik jo paraiškos; laukiančią galima redaguoti arba pašalinti modale.", 16, MUTED)
footer()
save("04-applications.svg")

start("05 / Mobilus prisijungimas", "/login", 390, 1000)
rect(0, 38, 390, 75, "#fffdf7", 0)
paw(20, 62, .85)
text(58, 84, "laikina letena", 22, INK, 700)
icon(343, 64, "menu")
text(24, 155, "PASKYRA", 12, RUST, 700)
text(24, 199, "Prisijungti", 33, INK, 700)
lines(24, 236, ["Tęskite globos paraiškos pildymą", "arba peržiūrėkite jos būseną."], 16)
rect(16, 291, 358, 548, "#fffdf7", 13, LINE)
field(36, 327, 318, "El. paštas", "vardas@example.test")
field(36, 422, 318, "Slaptažodis", "••••••••••••")
rect(36, 506, 318, 64, "#e9eee2", 8)
lines(49, 531, ["Įjungtas 2FA? Įveskite kodą iš", "autentifikavimo programėlės."], 14, GREEN, 21)
field(36, 609, 318, "Programėlės kodas", "000 000")
text(36, 698, "Naudoti atsarginį kodą", 15, GREEN, 600)
button(36, 730, 318, "Prisijungti")
text(36, 810, "Neturite paskyros? Registruotis →", 15, GREEN)
rect(0, 886, 390, 114, GREEN, 0)
text(24, 923, "laikina letena", 21, "white", 700)
text(24, 954, "Gyvūnai · Prieglaudos · Paskyra", 14, "#e0e6db")
text(24, 980, "SAITYNAI · Mokomasis projektas", 12, "#e0e6db")
save("05-mobile-login.svg")

SCREENS = [
    ("01-animals.svg", "Gyvūnų katalogas", "/animals", "Vieša paieška, filtrai, gyvūnų kortelės ir puslapiai."),
    ("02-shelter.svg", "Prieglauda", "/shelters/:id", "Hierarchija ir darbuotojo / administratoriaus valdymas pagal serverio teises."),
    ("03-animal-application.svg", "Gyvūnas ir paraiška", "/animals/:id", "Globėjo kūrimo modalas, datos, telefonas ir globos sąlygos."),
    ("04-applications.svg", "Paraiškų valdymas", "/applications, /applications/:id", "Sąrašas, detalė, būsenos ir rolėms skirti veiksmai."),
    ("05-mobile-login.svg", "Mobilus prisijungimas", "/login", "Hamburger meniu ir neprivalomas 2FA / atsarginis kodas."),
]
(ROOT / "manifest.json").write_text(json.dumps({"status": "visual direction approved by user 2026-12-18", "screens": [dict(zip(["file", "title", "route", "purpose"], s)) for s in SCREENS]}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
sections = "\n".join(f'<section id="screen-{i}"><h2>{i:02} · {escape(title)}</h2><p><code>{escape(route)}</code> · {escape(purpose)}</p><a href="{file}"><img src="{file}" alt="{escape(title)}: vielinis maketas" {"class=mobile" if i == 5 else ""}></a></section>' for i, (file, title, route, purpose) in enumerate(SCREENS, 1))
(ROOT / "index.html").write_text('''<!doctype html><html lang="lt"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Laikina letena · L3 maketų peržiūra</title>
<style>*{box-sizing:border-box}body{margin:0;background:#f6f3eb;color:#213c35;font:17px/1.6 "Segoe UI",sans-serif}main{max-width:1450px;margin:auto;padding:32px}h1{font-size:clamp(28px,4vw,48px);line-height:1.15;margin-bottom:16px}h2{font-size:27px;margin-bottom:4px}p{max-width:1000px}nav{display:flex;flex-wrap:wrap;gap:12px;margin:24px 0}a{color:#244e40;text-underline-offset:4px}nav a{border:1px solid #bec6bb;padding:8px 14px;border-radius:8px;text-decoration:none;background:#fffdf7}nav a:focus-visible{outline:3px solid #b44c32}section{margin:48px 0}section img{display:block;width:100%;max-width:1440px;height:auto;margin-top:20px;border:1px solid #dedfd5;border-radius:12px}section img.mobile{max-width:390px}small{color:#62716a}.palette{display:flex;flex-wrap:wrap;gap:16px}.swatch{padding:10px 18px;border:1px solid #dedfd5;border-radius:10px}.note{border-left:4px solid #b44c32;padding:6px 20px;background:#fffdf7}code{font-size:15px}@media(max-width:600px){main{padding:18px}}</style>
<main><small>LAIKINA LETENA / LAB 3 / 2026-12-18</small><h1>Rami, aiški laikinos globos sąsaja</h1>
<p class="note"><strong>Vieliniai maketai vizualinės krypties patvirtinimui.</strong> Tai penki projektuojami ekranai su pavyzdiniais duomenimis. React klientas dar neįgyvendintas. Ekrano paspaudimas atveria redaguojamą SVG.</p>
<p>Šiltas fonas, žalia navigacija, terakotos akcentai, aiškios kortelės ir vietinės SVG iliustracijos. Galutinei sąsajai planuojamas vietinis Manrope šriftas su lietuviškais rašmenimis. Čia naudojamas sisteminis šriftas.</p>
<div class="palette"><span class="swatch" style="background:#244e40;color:white">Žalia #244E40</span><span class="swatch">Fonas #F6F3EB</span><span class="swatch" style="background:#b44c32;color:white">Akcentas #B44C32</span></div>
<nav aria-label="Maketai">''' + "".join(f'<a href="#screen-{i}">{i:02} {escape(s[1])}</a>' for i, s in enumerate(SCREENS, 1)) + '</nav>' + sections + '''<p class="note">Patvirtinama bendra vizualinė kryptis, išdėstymas, kortelės, iliustracijos ir modalų pateikimas. Mygtukai yra piešinio dalis. Serverio teisės ir būsenų taisyklės išlieka privalomos. Registracijos, paskyros / 2FA ir administratoriaus naudotojų puslapiai bus kuriami ta pačia kryptimi.</p></main></html>''', encoding="utf-8")
print(f"Generated {len(SCREENS)} editable wireframes and index.html in {ROOT}")
