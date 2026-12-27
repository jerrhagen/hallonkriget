"""
Bilderna till förslaget om platserna och gubbarna (docs/forslag/platserna-och-gubbarna.md). Ingenting av det finns i spelet.

    python3 art/forslag/platserna.py        # skriver docs/forslag/grannarna.png och docs/forslag/gubbarna.png

Kartan kommer ur sim.cli, som i handboken, och får platserna, vägen dit och texten ovanpå. Symbolerna är ritade med samma
pensel som gränssnittets. Allt sätts ihop som en SVG och renderas med resvg.
"""
from __future__ import annotations

import base64
import io
import json
import subprocess
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
ROOT = ART.parent
sys.path.insert(0, str(ART))

import resvg_py  # noqa: E402
from PIL import Image  # noqa: E402

from goods import varor  # noqa: E402
from goods.pensel import STRECK, Ikon, bana, oval, stav  # noqa: E402
from handbok import kartor  # noqa: E402
from handbok.figurer import klipp  # noqa: E402
from svglib import col  # noqa: E402

UT = ROOT / "docs" / "forslag"
TYPSNITT = ROOT / "game" / "Ui" / "typsnitt"
BLACK, PAPPER, ROTT = col("blck"), "#f7f0de", "#a3341f"


# --- symbolerna ---------------------------------------------------------------------------------


def skolklocka(c: Ikon) -> None:
    # Handklockan från småskolan: mässing och svarvat skaft, mitt i ett slag.
    with c.group("rotate(28 64 64)"):
        c.form("M56,6 C52,18 54,28 57,40 L71,40 C74,28 76,18 72,6 Z", "#8a5230", skugga=(-6, 0))
        c.form(oval(64, 104, 9, 9), "#6b5330", 3.0, skugga=None)
        c.form("M50,40 L78,40 C82,62 88,80 102,96 C78,106 50,106 26,96 C40,80 46,62 50,40 Z", "#d8a83e", skugga=(-10, -5))
        c.streck("M32,92 Q64,102 96,92", STRECK)
    for d in ("M10,52 Q4,68 12,84", "M110,22 Q122,30 124,46"):
        c.streck(d, 5)


def vedslunga(c: Ikon) -> None:
    # En klyka av två störar, en cykelslang och ett vedträ på väg.
    c.form(stav((50, 122), (50, 74), 13), "#8a5230", skugga=(-4, 0))
    c.form(stav((50, 80), (22, 34), 11), "#8a5230", skugga=(-3, -3))
    c.form(stav((50, 80), (78, 34), 11), "#8a5230", skugga=(-3, -3))
    c.streck([(22, 40), (50, 62), (78, 40)], 6, "#5b3c36")
    with c.group("rotate(-24 96 26)"):
        c.form("M76,14 L112,14 L112,36 L76,36 Z", "kluven_ved", 3.2, skugga=(0, -6))
        c.form(oval(112, 25, 6, 11), "nytt_tra", 3.0, skugga=None)
    c.streck([(66, 60), (76, 50)], 4)
    c.streck([(78, 66), (90, 54)], 4)


def visselpipa(c: Ikon) -> None:
    # En pipa av plåt i en rem, och ljudet ur den.
    c.streck("M30,60 C6,30 40,4 70,14 C92,20 88,40 74,44", 5, "#7d2b1e")
    c.form("M46,48 L116,48 L116,68 L84,70 C84,96 70,112 48,112 C26,112 14,98 14,80 C14,62 28,48 46,48 Z", "plat", skugga=(-9, -8))
    c.form(oval(48, 80, 13, 13), "#5a5f60", 3.0, skugga=None)
    c.form("M80,48 L94,48 L90,58 L80,58 Z", "morker", 2.4, skugga=None)
    for a, b in (((92, 36), (98, 22)), ((108, 38), (120, 26))):
        c.streck([a, b], 5)


def termos(c: Ikon) -> None:
    # Den rutiga termosen, med muggen bredvid.
    c.form("M22,30 L64,30 L66,114 L20,114 Z", "falurott", skugga=(-10, 0))
    for y in (48, 72, 96):
        c.streck([(22, y), (64, y)], 3.4, "halmgult_ljus", spets=False)
    for x in (34, 50):
        c.streck([(x, 32), (x, 113)], 3.0, "#5b2018", spets=False)
    c.form("M28,10 L58,10 L61,30 L25,30 Z", "prastkrage", skugga=(-7, 0))
    c.form("M78,78 L116,78 L112,114 L82,114 Z", "prastkrage", skugga=(-7, -3))
    c.form(oval(97, 78, 19, 6), "#5b3524", 3.0, skugga=None)
    for x in (90, 104):
        c.streck(f"M{x},66 Q{x - 7},58 {x},50 Q{x + 6},42 {x},34", 3.4, "gratt_tra")


def kikare(c: Ikon) -> None:
    for x in (36, 92):
        c.form([(x - 12, 26), (x + 12, 26), (x + 24, 100), (x - 24, 100)], "#4c4640", skugga=(-8, -4))
        c.form(oval(x, 101, 24, 10), "bla_farg", 3.4, skugga=None)
        c.form([(x - 15, 16), (x + 15, 16), (x + 13, 30), (x - 13, 30)], "#cfa246", 3.2, skugga=(-4, 0))
    c.form("M46,48 L82,48 L82,64 L46,64 Z", "#6b5330", 3.2, skugga=(0, -4))


def hallplats(c: Ikon) -> None:
    # Stolpen vid vägen, med mjölkpallens krukor under.
    c.form(stav((34, 122), (34, 14), 9), "gratt_tra", skugga=(-3, 0))
    c.form("M34,10 L112,10 L112,50 L34,50 Z", "halmgult", skugga=(-6, -6))
    c.form("M50,24 L94,24 L100,32 L100,42 L50,42 Z", "bla_farg", 2.8, skugga=None)
    for x in (62, 88):
        c.form(oval(x, 42, 5.5), "morker", 2.0, skugga=None)
    for x in (70, 98):
        c.form(f"M{x - 12},122 L{x - 12},92 L{x - 6},80 L{x + 6},80 L{x + 12},92 L{x + 12},122 Z", "plat", 3.2, skugga=(-6, 0))


def dansbana(c: Ikon) -> None:
    # Dragspelet, för en dansbana i 40 bildpunkter är bara brädor.
    c.form("M8,34 L38,26 L38,110 L8,102 Z", "falurott", skugga=(-6, -4))
    c.form("M90,26 L120,34 L120,102 L90,110 Z", "falurott", skugga=(-8, -4))
    for i, x in enumerate(range(38, 90, 13)):
        c.form([(x, 28 if i % 2 else 34), (x + 13, 34 if i % 2 else 28), (x + 13, 102 if i % 2 else 108), (x, 108 if i % 2 else 102)],
               "knutvirke" if i % 2 else "bjorkvitt", 2.8, skugga=(-4, 0))
    for y in (48, 64, 80):
        c.prick(22, y, 5)
        c.prick(106, y, 5)


def jakttorn(c: Ikon) -> None:
    for a, b in (((36, 60), (20, 122)), ((92, 60), (108, 122))):
        c.form(stav(a, b, 9), "#8a5230", skugga=(-3, 0))
    c.streck([(30, 86), (102, 112)], 5)
    c.streck([(98, 86), (26, 112)], 5)
    c.form("M28,38 L100,38 L98,68 L30,68 Z", "gratt_tra", skugga=(-6, -4))
    c.form("M46,44 L82,44 L82,56 L46,56 Z", "morker", 2.6, skugga=None)
    c.form("M16,40 L64,8 L112,40 Z", "takpapp", skugga=(-6, -5))


SYMBOLER = [skolklocka, vedslunga, visselpipa, termos, kikare, hallplats, dansbana, jakttorn]


def _uri(png: bytes, slag: str = "png") -> str:
    return f"data:image/{slag};base64," + base64.b64encode(png).decode()


def _bild(im: Image.Image) -> str:
    ut = io.BytesIO()
    im.save(ut, "PNG")
    return _uri(ut.getvalue())


def symbol(funktion, sida: int = 256) -> str:
    svg = varor.rita(funktion, 5300 + 17 * SYMBOLER.index(funktion))
    return _uri(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=sida)))


def spelets(fil: str) -> str:
    return _uri((ROOT / "game" / "art" / fil).read_bytes())


# --- papperet -----------------------------------------------------------------------------------


class Blad:
    def __init__(self, w: int, h: int, botten: str = PAPPER):
        self.w, self.h = w, h
        self.delar = [f'<rect width="{w}" height="{h}" fill="{botten}"/>']

    def lagg(self, svg: str) -> None:
        self.delar.append(svg)

    def text(self, x: float, y: float, s: str, stor: float = 30, vikt: str = "500", ankare: str = "start", farg: str = BLACK, serif: bool = False) -> None:
        familj = "Alegreya" if serif else "Alegreya Sans"
        s = s.replace("&", "&amp;").replace("<", "&lt;")
        self.lagg(f'<text x="{x}" y="{y}" font-family="{familj}" font-weight="{vikt}" font-size="{stor}" text-anchor="{ankare}" fill="{farg}">{s}</text>')

    def bild(self, uri: str, x: float, y: float, w: float, h: float | None = None, dov: float = 1) -> None:
        self.lagg(f'<image href="{uri}" x="{x}" y="{y}" width="{w}" height="{h or w}" opacity="{dov}"/>')

    def ruta(self, x: float, y: float, w: float, h: float, fyll: str = "#fbf6e6", kant: float = 3, r: float = 12, streckad: bool = False, dov: float = 1) -> None:
        streck = ' stroke-dasharray="10 8"' if streckad else ""
        self.lagg(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fyll}" stroke="{BLACK}" stroke-width="{kant}" opacity="{dov}"{streck}/>')

    def spara(self, namn: str) -> None:
        svg = (f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="0 0 {self.w} {self.h}" width="{self.w}" height="{self.h}">'
               + "".join(self.delar) + "</svg>")
        png = bytes(resvg_py.svg_to_bytes(svg_string=svg, width=self.w, font_dirs=[str(TYPSNITT)], font_family="Alegreya Sans"))
        im = Image.open(io.BytesIO(png)).convert("RGB")
        UT.mkdir(parents=True, exist_ok=True)
        im.quantize(256, dither=Image.Dither.NONE).save(UT / namn, optimize=True)
        print(f"docs/forslag/{namn}: {self.w}×{self.h}, {(UT / namn).stat().st_size // 1024} kB")


# --- kartan -------------------------------------------------------------------------------------

# (namn, symbol, rutan, vad den ger, när). Rutorna är desamma som i sim.cli/Places.cs.
PLATSER = [
    ("Dansbanan", dansbana, (47, 6), "humör till alla", "varje kväll klockan 19"),
    ("Jakttornet", jakttorn, (47, 31), "salthagel och lång sikt", "så länge man har det"),
    ("Hållplatsen", hallplats, (47, 41), "3 koppar kaffe", "när bussen kommer klockan 9"),
]


def innehall() -> dict:
    svar = subprocess.run(["dotnet", "run", "--project", str(ROOT / "sim.cli"), "-c", "Release", "--", "handbok"], capture_output=True, text=True, encoding="utf-8", cwd=ROOT, check=True)
    return json.loads(svar.stdout.split("\n", 1)[1])


def grannarna() -> None:
    karta = next(k for k in innehall()["maps"] if k["id"] == "grannarna")
    bredd, marginal = 1200, 24
    per = (bredd - 2 * marginal) / karta["width"]
    hojd = round(karta["height"] * per)
    topp = 86
    b = Blad(bredd, topp + hojd + 300)
    b.text(marginal, 60, "Platserna på Grannarna", 48, "700", serif=True)
    b.bild(_bild(kartor.rita(karta["rows"], karta["starts"], 2 * (bredd - 2 * marginal), karta["thicket"], karta["heights"])), marginal, topp, bredd - 2 * marginal, hojd)
    def px(x, y):
        return marginal + (x + .5) * per, topp + (y + .5) * per
    for namn, fil, x in (("Algot", "t_gubben", 11), ("Holger", "s_gubben", 82)):
        cx, cy = px(x + 1, 24)
        b.lagg(f'<text x="{cx}" y="{cy + 58}" font-family="Alegreya Sans" font-weight="700" font-size="32" text-anchor="middle" fill="{BLACK}" stroke="{PAPPER}" stroke-width="7" paint-order="stroke">{namn}</text>')
    s = karta["thicket"]
    cx, cy = px((s["x0"] + s["x1"]) / 2, (s["y0"] + s["y1"]) / 2)
    b.lagg(f'<text x="{cx}" y="{cy + 10}" font-family="Alegreya Sans" font-weight="700" font-size="32" text-anchor="middle" fill="{BLACK}" stroke="{PAPPER}" stroke-width="7" paint-order="stroke">Snåret</text>')
    for i, (namn, rita, (x, y), _, _) in enumerate(PLATSER):
        cx, cy = px(x, y)
        b.lagg(f'<circle cx="{cx}" cy="{cy}" r="38" fill="{PAPPER}" stroke="{ROTT}" stroke-width="6"/>')
        b.bild(symbol(rita), cx - 27, cy - 27, 54)
        b.lagg(f'<text x="{cx + 50}" y="{cy + 11}" font-family="Alegreya Sans" font-weight="700" font-size="34" fill="{BLACK}" stroke="{PAPPER}" stroke-width="7" paint-order="stroke">{namn}</text>')
    for i, (namn, rita, _, ger, nar) in enumerate(PLATSER):
        y = topp + hojd + 26 + i * 88
        b.bild(symbol(rita), marginal, y, 76)
        b.text(marginal + 96, y + 34, f"{namn}: {ger}", 36, "700")
        b.text(marginal + 96, y + 70, nar, 32)
    b.spara("grannarna.png")


# --- panelen ------------------------------------------------------------------------------------


def knapp(b: Blad, x: float, y: float, sida: float, uri: str, namn: str, under: str = "", dov: bool = False) -> None:
    b.bild(spelets(f"ui/knapp_liten_{'avstangd' if dov else 'vanlig'}@4x.png"), x, y, sida)
    b.bild(uri, x + sida * .23, y + sida * .09, sida * .54, dov=.45 if dov else 1)
    b.text(x + sida / 2, y + sida * .83, namn, sida * .19, "500", "middle")
    if under:
        b.text(x + sida / 2, y + sida + 34, under, 29, "500", "middle", "#5a4a3b")


def gubbarna() -> None:
    w, h = 1200, 1010
    b = Blad(w, h)
    b.text(24, 60, "Gubben vald, så som det kan se ut", 48, "700", serif=True)
    lagg = [
        ("Algot", "t_gubben", (skolklocka, "Klockan", "kostar inget"), (vedslunga, "Slungan", "4 ved, 1 bräda"),
         "de vuxna i närheten ställer upp på led.", "bygger en slunga där han står."),
        ("Holger", "s_gubben", (visselpipa, "Visslan", "kostar inget"), (termos, "Termosen", "4 koppar kaffe"),
         "Major och gårdens hundar rusar dit.", "bjuder folket i närheten på kaffe."),
    ]
    for i, (namn, figur, forsta, andra, text1, text2) in enumerate(lagg):
        y = 92 + i * 452
        b.ruta(16, y, w - 32, 436)
        doll = klipp(figur, "skjut_bossa", 0)
        hojd = 250
        bredd = doll.width * hojd / doll.height
        b.bild(_bild(doll.resize((round(bredd * 2), hojd * 2), Image.LANCZOS)), 150 - bredd / 2, y + 28, bredd, hojd)
        b.text(150, y + 318, namn, 40, "700", "middle")
        b.text(150, y + 356, "humör 90 av 120", 28, "500", "middle", "#5a4a3b")
        s = 172
        x0 = 306
        knapp(b, x0, y + 24, s, spelets("ui/anfall.png"), "Anfall")
        knapp(b, x0 + 196, y + 24, s, symbol(forsta[0]), forsta[1], forsta[2])
        knapp(b, x0 + 392, y + 24, s, symbol(andra[0]), andra[1], andra[2])
        knapp(b, x0 + 588, y + 24, s, spelets("ui/stang.png"), "Släpp")
        b.lagg(f'<rect x="{x0 + 188}" y="{y + 16}" width="384" height="224" rx="16" fill="none" stroke="{ROTT}" stroke-width="5"/>')
        b.text(x0 + 4, y + 284, f"{forsta[1]}: {text1}", 32)
        b.text(x0 + 4, y + 324, f"{andra[1]}: {text2}", 32)
        # Det han bär med sig, och de tomma platserna
        b.text(x0 + 4, y + 394, "Bär med sig:", 32, "700")
        saker = [symbol(kikare), spelets("goods/stickad_mossa.png")] if i == 0 else [spelets("goods/stickad_mossa.png")]
        for k in range(3):
            x = x0 + 196 + k * 92
            b.ruta(x, y + 344, 78, 78, "#efe5cb", 2.5, 10, streckad=k >= len(saker))
            if k < len(saker):
                b.bild(saker[k], x + 8, y + 352, 62)
    b.spara("gubbarna.png")


if __name__ == "__main__":
    grannarna()
    gubbarna()
