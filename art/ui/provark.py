"""
Provarket: alla ikoner i 64 och 32 px på panelens papper, materialens lägen och en uppställd panel.

    python art/render.py goods. ui.
    python art/ui/provark.py [--typsnitt=sökväg]     # skriver art/ui/provark.png

Läser de renderade bilderna i game/art och sätter ihop niodelningen på samma sätt som Godots
StyleBoxTexture med AXIS_STRETCH_MODE_TILE_FIT. Panelen är ett förslag på hur delarna används,
inte spelets gränssnitt. Kartbilden i den är en attrapp.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(ROOT / "art"))

from goods import bars, varor  # noqa: E402
from ui import symboler  # noqa: E402

KONST = ROOT / "game" / "art"
MATT = json.loads((KONST / "ui" / "material.json").read_text(encoding="utf-8"))
BREDD = 972       # ikonarkens innermått
BLACK, BLEK, ROD = "#2b2119", "#5a4a3b", "#8a2f20"

NAMN = {v["id"]: v["name"] for v in json.loads((ROOT / "data" / "goods.json").read_text(encoding="utf-8"))["goods"]}


def bild(vag: str, storlek: int | None = None) -> Image.Image:
    fil = KONST / f"{vag}.png"
    if not fil.exists():
        # Materialen finns bara i fyrdubbel storlek.
        b = Image.open(KONST / f"{vag}@4x.png").convert("RGBA")
        b = b.resize((b.width // 4, b.height // 4), Image.LANCZOS)
    else:
        b = Image.open(fil).convert("RGBA")
    if storlek and b.width != storlek:
        b = b.resize((storlek, round(b.height * storlek / b.width)), Image.LANCZOS)
    return b


def typsnitt(storlek: int) -> ImageFont.FreeTypeFont:
    egna = [a.split("=", 1)[1] for a in sys.argv if a.startswith("--typsnitt=")]
    for namn in egna + [str(ROOT / "game/Ui/typsnitt/AlegreyaSans-Medium.ttf"), "DejaVuSans.ttf", "segoeui.ttf", "Arial.ttf"]:
        try:
            return ImageFont.truetype(namn, storlek)
        except OSError:
            continue
    return ImageFont.load_default(storlek)


def niodela(namn: str, w: int, h: int, mitt: bool = True) -> Image.Image:
    kalla = bild(f"ui/{namn}")
    v, u, r, n = MATT[namn]["texture_margins"]
    ut = Image.new("RGBA", (w, h))
    xs = [(0, v, 0, v), (v, kalla.width - r, v, w - r), (kalla.width - r, kalla.width, w - r, w)]
    ys = [(0, u, 0, u), (u, kalla.height - n, u, h - n), (kalla.height - n, kalla.height, h - n, h)]

    def led(k0, k1, m0, m1):
        """Upprepa med hela antal: varje kopia töjs lite så att det går jämnt upp."""
        if m1 <= m0 or k1 <= k0:
            return []
        antal = max(1, round((m1 - m0) / (k1 - k0)))
        g = [m0 + round((m1 - m0) * i / antal) for i in range(antal + 1)]
        return list(zip(g, g[1:]))
    for i, (kx0, kx1, mx0, mx1) in enumerate(xs):
        for j, (ky0, ky1, my0, my1) in enumerate(ys):
            if i == j == 1 and not mitt:
                continue
            for a0, a1 in led(kx0, kx1, mx0, mx1):
                for b0, b1 in led(ky0, ky1, my0, my1):
                    if a1 > a0 and b1 > b0:
                        ut.paste(kalla.crop((kx0, ky0, kx1, ky1)).resize((a1 - a0, b1 - b0), Image.BILINEAR), (a0, b0))
    return ut


class Ark:
    def __init__(self, w: int, h: int, farg: str):
        self.b = Image.new("RGBA", (w, h), farg)
        self.d = ImageDraw.Draw(self.b)

    def lagg(self, b: Image.Image, x: int, y: int, alfa: float = 1) -> None:
        if alfa < 1:
            b = b.copy()
            b.putalpha(b.getchannel("A").point(lambda a: int(a * alfa)))
        self.b.alpha_composite(b, (int(x), int(y)))

    def nio(self, namn: str, x: int, y: int, w: int, h: int) -> None:
        self.lagg(niodela(namn, w, h, namn != "ram_karta"), x, y)

    def text(self, x: int, y: int, t: str, s: int = 15, farg: str = BLACK, ankare: str = "la") -> None:
        self.d.text((x, y), t, font=typsnitt(s), fill=farg, anchor=ankare)

    def knapp(self, x, y, s, vag, lage="vanlig", stor=True) -> None:
        self.nio(f"knapp_{'stor' if stor else 'liten'}_{lage}", x, y, s, s)
        i = s - (14 if stor else 10)
        ned = (3 if stor else 2) if lage == "nedtryckt" else 0
        self.lagg(bild(vag, i), x + (s - i) // 2, y + (s - i) // 2 - (2 if stor else 1) + ned, .4 if lage == "avstangd" else 1)

    def matare(self, x, y, w, andel, farg) -> None:
        self.nio("matare_bakgrund", x, y, w, 14)
        self.lagg(niodela(f"matare_{farg}", w, 14).crop((0, 0, round(w * andel), 14)), x, y)
        self.nio("matare_ram", x, y, w, 14)

    def pris(self, x, y, delar) -> None:
        for vara, antal in delar:
            self.lagg(bild(f"goods/{vara}", 24), x, y)
            self.text(x + 28, y + 12, str(antal), 15, ankare="lm")
            x += 58


def rutnat(a: Ark, x: int, y: int, rubrik: str, vagar: list[str], kolumner: int, stor: int = 64) -> int:
    """Ikonerna i två storlekar, ram runt om. Svarar med höjden."""
    cw, ch = BREDD // kolumner, stor + 26
    h = 62 + ch * -(-len(vagar) // kolumner)
    a.nio("panel", x, y, 44 + BREDD, h)
    a.text(x + 24, y + 20, rubrik, 18)
    for i, v in enumerate(vagar):
        cx, cy = x + 24 + (i % kolumner) * cw, y + 48 + (i // kolumner) * ch
        a.lagg(bild(v, stor), cx, cy)
        a.lagg(bild(v, stor // 2), cx + stor, cy + stor // 2)
        a.text(cx, cy + stor + 2, v.split("/")[1].replace("_bars", ""), 11, BLEK)
    return h


def flikar(a: Ark, x: int, y: int, vald: int) -> None:
    for i, n in enumerate(("bygg", "forrad", "folk_torpet", "arme")):
        a.nio("flik_vald" if i == vald else "flik_vanlig", x + i * 63, y, 64, 52)
        a.lagg(bild(f"ui/{n}", 38), x + i * 63 + 13, y + (8 if i == vald else 11))


def karta(a: Ark, x: int, y: int) -> None:
    m = Image.new("RGBA", (264, 164), "#9fae66")
    d = ImageDraw.Draw(m)
    d.polygon([(0, 0), (90, 0), (70, 40), (20, 60), (0, 56)], fill="#4c6641")
    d.polygon([(180, 164), (200, 120), (264, 96), (264, 164)], fill="#86a5b8")
    d.line([(0, 120), (90, 108), (150, 60), (264, 40)], fill="#bfa77f", width=5)
    for px, py, f in ((96, 78, ROD), (112, 88, ROD), (104, 96, ROD), (222, 30, BLACK), (232, 22, BLACK)):
        d.rectangle([px, py, px + 6, py + 6], fill=f)
    d.rectangle([70, 58, 146, 118], outline="#f4ecd9", width=2)
    a.lagg(m, x + 12, y + 12)
    a.nio("ram_karta", x, y, 288, 188)


def panel_forrad(a: Ark, x: int, y: int) -> None:
    karta(a, x, y)
    a.nio("panel", x, y + 192, 288, 660)
    flikar(a, x + 17, y + 208, 0)
    yy = y + 272
    a.text(x + 20, yy, "Bygga", 16)
    for i, (n, l) in enumerate((("stig", "nedtryckt"), ("gardsgard", "vanlig"), ("staket", "pekad"), ("riv", "vanlig"))):
        a.knapp(x + 20 + i * 62, yy + 26, 58, f"ui/{n}", l)
    a.lagg(niodela("avdelare", 248, 6), x + 20, yy + 92)
    a.text(x + 20, yy + 104, "Staket", 16)
    a.text(x + 20, yy + 126, "Stänger ute fiender en stund.", 13, BLEK)
    a.pris(x + 20, yy + 146, [("brador", 1)])
    a.lagg(niodela("avdelare", 248, 6), x + 20, yy + 178)
    a.text(x + 20, yy + 190, "Förråd", 16)
    lager = [("timmer", 14), ("brador", 9), ("ved", 23), ("sten", 6), ("jarn", 2), ("sad", 11), ("potatis", 8), ("ho", 5),
             ("mjol", 4), ("agg", 7), ("mjolk", 3), ("hallon", 12), ("abborre", 2), ("knackebrod", 18), ("pannkakor", 1),
             ("korv", 5), ("sylt", 3), ("svagdricka", 2), ("kaffe", 6), ("verktyg", 0), ("rafsa", 1), ("hogaffel", 0),
             ("stickad_mossa", 4), ("lader", 2)]
    for i, (v, n) in enumerate(lager):
        cx, cy = x + 22 + (i % 4) * 60, yy + 216 + (i // 4) * 38
        a.lagg(bild(f"goods/{v}", 32), cx, cy, 1 if n else .4)
        a.text(cx + 36, cy + 17, str(n), 15, BLACK if n else BLEK, "lm")
    a.nio("rullist_spar", x + 258, yy + 214, 14, 340)
    a.nio("rullist_grepp_vanlig", x + 258, yy + 222, 14, 150)


def panel_byggnad(a: Ark, x: int, y: int) -> None:
    a.nio("panel", x, y, 288, 416)
    a.text(x + 22, y + 24, "Bagarstugan", 20)
    a.knapp(x + 234, y + 20, 34, "ui/stang", stor=False)
    a.text(x + 22, y + 54, "Bagaren arbetar", 13, BLEK)
    a.matare(x + 22, y + 76, 244, .62, "gul")
    a.text(x + 22, y + 104, "In", 15)
    for i, (v, n, s) in enumerate((("mjol", 3, False), ("vatten", 5, False), ("ved", 0, True))):
        yy = y + 126 + i * 40
        a.lagg(bild(f"goods/{v}", 32), x + 22, yy)
        a.text(x + 62, yy + 17, NAMN[v], 15, ankare="lm")
        a.text(x + 212, yy + 17, str(n), 15, ROD if n == 0 else BLACK, "rm")
        a.knapp(x + 232, yy, 32, "ui/sparra" if s else "ui/oppna", "nedtryckt" if s else "vanlig", stor=False)
    a.lagg(niodela("avdelare", 244, 6), x + 22, y + 250)
    a.text(x + 22, y + 262, "Ut", 15)
    a.lagg(bild("goods/knackebrod", 32), x + 22, y + 284)
    a.text(x + 62, y + 301, "Knäckebröd", 15, ankare="lm")
    a.text(x + 212, y + 301, "4", 15, ankare="rm")
    a.lagg(niodela("avdelare", 244, 6), x + 22, y + 326)
    for i, (n, l) in enumerate((("prioritet_2", "vanlig"), ("paus", "vanlig"), ("riv", "vanlig"))):
        a.knapp(x + 22 + i * 62, y + 340, 56, f"ui/{n}", l)


def panel_arme(a: Ark, x: int, y: int) -> None:
    a.nio("panel", x, y, 288, 300)
    a.text(x + 22, y + 22, "Räfsbrigaden, 9 man", 16)
    a.text(x + 22, y + 48, "Humör", 13, BLEK)
    for i, (n, f) in enumerate(((.8, "gron"), (.45, "gul"), (.15, "rod"))):
        a.matare(x + 80, y + 50 + i * 20, 186, n, f)
    order = ["anfall", "ga", "halt", "mata", "vand_vanster", "vand_hoger", "fler_rader", "farre_rader", "dela", "sla_ihop"]
    for i, n in enumerate(order):
        a.knapp(x + 20 + (i % 5) * 50, y + 126 + (i // 5) * 54, 48, f"ui/{n}", "avstangd" if n == "sla_ihop" else "vanlig")
    for i, n in enumerate(("paus", "hastighet_1", "hastighet_2", "spara", "ladda", "meny")):
        a.knapp(x + 22 + i * 40, y + 244, 36, f"ui/{n}", "nedtryckt" if n == "hastighet_1" else "vanlig", stor=False)


def lagen(a: Ark, x: int, y: int) -> None:
    a.nio("panel", x, y, 288, 252)
    for i, l in enumerate(("vanlig", "pekad", "nedtryckt", "avstangd")):
        a.knapp(x + 22 + i * 62, y + 22, 56, "goods/kaffe", l)
        a.knapp(x + 32 + i * 62, y + 86, 34, "ui/utbilda", l, stor=False)
        a.text(x + 50 + i * 62, y + 126, l, 11, BLEK, "ma")
    for i, l in enumerate(("vanlig", "pekad")):
        a.nio(f"knapp_liten_{l}", x + 22 + i * 124, y + 152, 118, 32)
        a.text(x + 81 + i * 124, y + 167, ("Fortsätt", "Nytt spel")[i], 15, ankare="mm")
    a.nio("knapp_stor_vanlig", x + 22, y + 192, 242, 42)
    a.lagg(bild("goods/verktyg", 28), x + 34, y + 197)
    a.text(x + 72, y + 211, "Köp för 3 ved", 15, ankare="lm")


def radgivare(a: Ark, x: int, y: int) -> None:
    a.nio("pratbubbla", x, y, 288, 92)
    a.lagg(bild("ui/pratbubbla_pil_ner"), x + 196, y + 88)
    a.lagg(bild("ui/varning", 28), x + 14, y + 14)
    a.text(x + 50, y + 12, "Vi har 2 kaffe kvar och det är", 14)
    a.text(x + 50, y + 32, "lördag. Jag säger inget mer.", 14)
    a.text(x + 50, y + 60, "Lanthandeln säljer för 2 ved.", 13, BLEK)
    a.nio("ram_radgivare", x + 160, y + 118, 128, 128)
    a.lagg(bild("ui/sixten", 100), x + 174, y + 132)


def main() -> None:
    a = Ark(1960, 1700, "#93a45c")
    x = 312
    y = 12
    y += rutnat(a, x, y, "Varor, 64 och 32 px", [f"goods/{f.__name__}" for f in varor.VAROR], 9) + 10
    symb = [f"ui/{n}" for n in symboler.build()]
    y += rutnat(a, x, y, "Symboler, 48 och 24 px", symb, 11, 48) + 10
    y += rutnat(a, x, y, "På ryggen (_bars), 56 och 28 px", [f"goods/{f.__name__}_bars" for f in bars.BARS], 10, 56) + 10
    panel_forrad(a, 12, 12)
    hx = 312 + 44 + BREDD + 12
    panel_byggnad(a, hx, 12)
    panel_arme(a, hx, 440)
    lagen(a, hx, 752)
    radgivare(a, hx, 1016)
    a.b.crop((0, 0, hx + 300, max(y + 2, 1274))).convert("RGB").save(ROOT / "art" / "ui" / "provark.png", optimize=True)


if __name__ == "__main__":
    main()
