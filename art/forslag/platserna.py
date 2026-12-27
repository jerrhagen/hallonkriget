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
from handbok import kartor  # noqa: E402
from handbok.figurer import klipp  # noqa: E402
from svglib import col  # noqa: E402
from ui.platstecken import dragspel as dansbana, hallplats, jakttorn, kvarndamm, skolklocka, termos, vedslunga, visselpipa  # noqa: E402

UT = ROOT / "docs" / "forslag"
TYPSNITT = ROOT / "game" / "Ui" / "typsnitt"
BLACK, PAPPER, ROTT = col("blck"), "#f7f0de", "#a3341f"


# --- symbolerna (ritade i ui/platstecken.py) -----------------------------------------------------

SYMBOLER = [skolklocka, vedslunga, visselpipa, termos, hallplats, dansbana, kvarndamm, jakttorn]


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

# (namn, symbol, rutorna, rubriken, vad gården får, vad gubben får). Rutorna är desamma som i sim.cli/Places.cs.
PLATSER = [
    ("Dansbanan", dansbana, [(36, 4)], "Dansbanan, klockan 19", "3 humör till alla på gården", "Gubben, om han är där: dragspelet"),
    ("Hållplatsen", hallplats, [(62, 42)], "Hållplatsen, klockan 9", "3 koppar kaffe", "Gubben, om han är där: en påse smällare"),
    ("Jakttornet", jakttorn, [(24, 36), (70, 14)], "Jakttornen, hela dygnet", "Vimpeln där uppe ser 14 rutor", "Gubben skjuter 8 rutor och laddar om där"),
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
    b = Blad(bredd, topp + hojd + 430)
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
    for namn, rita, rutor, *_ in PLATSER:
        for x, y in rutor:
            cx, cy = px(x, y)
            b.lagg(f'<circle cx="{cx}" cy="{cy}" r="36" fill="{PAPPER}" stroke="{ROTT}" stroke-width="6"/>')
            b.bild(symbol(rita), cx - 26, cy - 26, 52)
            b.lagg(f'<text x="{cx + 48}" y="{cy + 11}" font-family="Alegreya Sans" font-weight="700" font-size="34" fill="{BLACK}" stroke="{PAPPER}" stroke-width="7" paint-order="stroke">{namn}</text>')
    for i, (_, rita, _, rubrik, garden, gubben) in enumerate(PLATSER):
        y = topp + hojd + 26 + i * 134
        b.bild(symbol(rita), marginal, y + 10, 96)
        b.text(marginal + 122, y + 34, rubrik, 36, "700")
        b.text(marginal + 122, y + 74, garden, 34)
        b.text(marginal + 122, y + 112, gubben, 34)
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
        ("Algot", "t_gubben", (symbol(skolklocka), "Klockan", "gratis"), (symbol(vedslunga), "Slungan", "4 ved, 1 bräda"), (symbol(dansbana), "Dragspelet", "i fickan"),
         ("Klockan: fienderna ställer upp på led i 5 sekunder.", "Slungan: han bygger en där han står. Den kastar i en minut.", "Dragspelet: folket omkring går fort i 20 sekunder.")),
        ("Holger", "s_gubben", (symbol(visselpipa), "Visslan", "gratis"), (symbol(termos), "Termosen", "4 koppar kaffe"), (spelets("goods/abborre.png"), "Abborren", "i fickan"),
         ("Visslan: folket omkring stormar, och hundarna kommer.", "Termosen: folket omkring får 20 humör.", "Abborren: han äter den och får själv 60 humör.")),
    ]
    for i, (namn, figur, forsta, andra, ficka, rader) in enumerate(lagg):
        y = 92 + i * 452
        b.ruta(16, y, w - 32, 436)
        doll = klipp(figur, "skjut_bossa", 0)
        hojd = 250
        bredd = doll.width * hojd / doll.height
        b.bild(_bild(doll.resize((round(bredd * 2), hojd * 2), Image.LANCZOS)), 150 - bredd / 2, y + 34, bredd, hojd)
        b.text(150, y + 332, namn, 40, "700", "middle")
        b.text(150, y + 372, "humör 90 av 120", 28, "500", "middle", "#5a4a3b")
        s, x0 = 176, 306
        for k, (uri, ord_, under) in enumerate((forsta, andra, ficka)):
            knapp(b, x0 + k * 214, y + 24, s, uri, ord_, under)
        knapp(b, x0 + 3 * 214, y + 24, s, spelets("ui/stang.png"), "Släpp")
        for k, rad in enumerate(rader):
            b.text(x0 + 4, y + 306 + k * 46, rad, 33)
    b.spara("gubbarna.png")


if __name__ == "__main__":
    grannarna()
    gubbarna()
