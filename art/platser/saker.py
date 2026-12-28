"""
Det lösa vid platserna: sakerna gubben har i handen, vedslungan, tecknen när något låter eller smäller, och bussen från alla håll
som landsvägen svänger åt.

    python art/render.py platser       # game/art/platser/saker@2x.png och buss@2x.png, med json
    python art/platser/saker.py        # art/out/platssaker.jpg, alla bilder på gräs

Samma format som effekternas ark (art/effekter/effekter.py). Spelet läser arken bara i en match med platser (game/View/PlaceArt.cs).
Bussen är ritad med mejeribilens modell (art/gomt/mejeribil.py) och har samma axlar, så att de kör på vägen på samma sätt.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from gomt.mejeribil import HJUL, PLAT, SVART, VINKLAR, Vy
from people.docka import packa, rendera_delar
from people.dockstil import Duk, morkare, oval, randigt
from people.gubbarna import SAKER

TAU = math.tau

# --- vedslungan -----------------------------------------------------------------


def _klyka(c: Duk) -> None:
    """Stommen: en grov klyka i backen med stag och två stenar vid foten. Origo mitt på marken under den."""
    c.band([(-26, 1), (-5, -26)], 5.0, "#8a6a44", 1.0)
    c.band([(24, 2), (4, -24)], 5.0, "#8a6a44", 1.0)
    c.band([(0, 4), (-1, -34), (-17, -58), (-21, -78)], 9.0, "#a07a4c", 1.3, rund=True)
    c.band([(-1, -32), (14, -56), (19, -78)], 7.5, "#a07a4c", 1.3, rund=True)
    for y in (-28, -32, -36):
        c.strek([(-6, y), (5, y - 1)], 1.8, "#d9c49a", spets=False)
    for x, y, r in ((-9, 4, 7), (8, 5, 8)):
        c.form(oval(x, y, r, r * 0.66), "#a9a294", 1.4, skugga=0.25)


def slunga_vilar(c: Duk) -> None:
    c.band([(-20, -72), (0, -60), (18, -72)], 3.2, "#3f3a36", 0.9)
    _klyka(c)


def slunga_spand(c: Duk) -> None:
    """Åt höger: gummit är draget bakåt och nedåt, med ett vedträ i lädret."""
    c.strek([(18, -73), (-44, -30)], 3.0, "#3f3a36", spets=False)
    _klyka(c)
    c.form([(-62, -33, 1), (-36, -45, 1), (-31, -34, 1), (-57, -22, 1)], "#8a6844", 1.5, monster=randigt("#5a4028", 6, 0.9, 0.5))
    c.form(oval(-33.5, -39.5, 3.6, 6), "kluven_ved", 1.2, skugga=0)
    c.strek([(-20, -73), (-46, -28)], 3.2, "#3f3a36", spets=False)
    c.form([(-52, -36, 1), (-42, -41, 1), (-37, -29, 1), (-47, -24, 1)], "#7a4a2c", 1.2, skugga=0.1)


def slunga_slapp(c: Duk) -> None:
    """Gummit slår framåt när vedträet har gått."""
    _klyka(c)
    c.band([(-20, -73), (18, -58), (34, -66)], 3.0, "#3f3a36", 0.8)
    c.band([(18, -73), (28, -70), (34, -66)], 2.6, "#3f3a36", 0.8)


# --- tecknen --------------------------------------------------------------------

def _bagar(c: Duk, farg: str, n: int, bredd: float) -> None:
    for i in range(n):
        r = 13 + i * 11
        pts = [(r * math.cos(a), r * math.sin(a)) for a in (math.radians(-38 + k * 9.5) for k in range(9))]
        c.strek(pts, bredd - i * 0.5, farg, 0.95 - i * 0.12)


def klang(c: Duk) -> None:
    """Ljudet ur skolklockan: tre bågar åt höger."""
    _bagar(c, "#a87414", 3, 3.4)


def visselton(c: Duk) -> None:
    """Visslingen: skarpa kilar åt höger."""
    for v, a, b in ((-26, 10, 34), (-9, 12, 44), (9, 12, 44), (26, 10, 34)):
        w = math.radians(v)
        c.strek([(a * math.cos(w), a * math.sin(w)), (b * math.cos(w), b * math.sin(w))], 3.2, "#2f4d70")


def small(c: Duk, i: int) -> None:
    """En smällare som går av: en taggig stjärna."""
    n = (9, 8, 10)[i]
    pts = []
    for k in range(n * 2):
        r = (24 if k % 2 == 0 else 10.5) * (1 + 0.16 * math.sin(k * 2.7 + i))
        a = TAU * k / (n * 2) + 0.3 * i
        pts.append((r * math.cos(a), r * math.sin(a), 1))
    c.form(pts, "#f2c14a", 1.6, skugga=0)
    c.form([(x * 0.5, y * 0.5, 1) for x, y, _ in pts], "#fff6d8", 0.6, skugga=0)


def papper(c: Duk, i: int) -> None:
    """Rött papper från smällarna."""
    c.form([(-5, -2, 1), (3, -4, 1), (5, 2, 1), (-3, 3.5, 1)], ("#c8452f", "#f3ead6")[i], 1.0, skugga=0.1)


BILDER: dict[str, tuple] = {"slunga_vilar": (slunga_vilar, 1.0), "slunga_spand": (slunga_spand, 1.0), "slunga_slapp": (slunga_slapp, 1.0), "klang": (klang, 0.6), "visselton": (visselton, 0.6)}
BILDER |= {f"small_{i}": (lambda c, i=i: small(c, i), 0.7) for i in range(3)}
BILDER |= {f"papper_{i}": (lambda c, i=i: papper(c, i), 0.6) for i in range(2)}
BILDER |= {f"hand_{n}": (f, 1.0) for n, f in SAKER.items()}


# --- bussen ---------------------------------------------------------------------

BLA, CREME, RUTA = "#4a6f9a", "#f1e8d2", "#bcd0d4"


def _ansikte(c: Duk, x: float, y: float, s: float, har: str, hatt: str | None) -> None:
    c.form(oval(x, y, 4.2 * s, 4.8), "hud", 1.0, skugga=0.1)
    c.form([(x - 4.6 * s, y - 0.5, 1), (x - 4 * s, y - 5), (x, y - 6.2), (x + 4 * s, y - 5), (x + 4.4 * s, y - 2, 1), (x, y - 3)], hatt or har, 0.9, skugga=0)


def _bussen(vinkel: int):
    def rita(c: Duk) -> None:
        v = Vy(c, vinkel)
        W = 27
        c.glaze([v.p(106 * math.cos(TAU * i / 30), 36 * math.sin(TAU * i / 30), 0) for i in range(30)], "skugga", opacity=0.42, blur=2.5)
        for x in (HJUL["bak"], HJUL["fram"]):
            v.dack(740, x, -HJUL["sida"], -17)
        v.kropp(3, [(-94, 11, 1), (-94, 20, 1), (92, 20, 1), (92, 11, 1)], -W + 2, W - 1, SVART, 1.2, tak=0.05)
        # Karossen: blå nertill, gräddvit upptill, med rund rygg och rund nos
        v.kropp(5, [(-96, 17, 1), (-99, 40), (-95, 66), (-84, 79), (-60, 82), (52, 82), (74, 79), (88, 66), (95, 44), (96, 17, 1)], -W, W, CREME, 2.0, tak=0.26)
        s = v.sida(W)
        v.fro(51)
        c.form(s([(-96, 17, 1), (-98.6, 43, 1), (95, 43, 1), (96, 17, 1)]), BLA, 1.5, skugga=0.2)
        c.band(s([(-98, 43.5), (95, 43.5)]), 2.6, PLAT, 0.8)
        # Rutorna, med dem som åker
        for i, x in enumerate((-86, -65, -44, -23, -2)):
            v.fro(520 + i)
            c.form(s([(x, 49, 1), (x + (3 if i == 0 else 0), 70, 1), (x + 17.5, 70, 1), (x + 17.5, 49, 1)]), RUTA, 1.3, skugga=0)
            if i in (1, 2, 4):
                hx, hy = s([(x + 9, 54.6)])[0][:2]
                _ansikte(c, hx, hy, max(0.7, v.cos), ("#6b4a30", "#8a8378", "#b98a4a")[i % 3], ("#b4473a", None, None, "#4a4541", "#5f7f5a")[i])
        # Dörren
        v.fro(530)
        c.form(s([(22, 18, 1), (22, 73, 1), (41, 73, 1), (41, 18, 1)]), morkare(CREME, 0.05), 1.6, skugga=0.1)
        for a, b in ((24, 30.6), (32.6, 39)):
            c.form(s([(a, 38, 1), (a, 69, 1), (b, 69, 1), (b, 38, 1)]), RUTA, 1.0, skugga=0)
        c.strek(s([(31.5, 19), (31.5, 72)]), 1.2, spets=False)
        # Föraren i skärmmössa
        v.fro(531)
        c.form(s([(46, 48, 1), (46, 70, 1), (70, 70), (80, 62), (86, 48, 1)]), RUTA, 1.4, skugga=0)
        hx, hy = s([(62, 55)])[0][:2]
        c.form(s([(54, 48, 1), (55, 52), (62, 53), (69, 51), (70, 48, 1)]), "#3f5674", 1.0, skugga=0.1)
        _ansikte(c, hx, hy, max(0.7, v.cos), "#33414f", "#33414f")
        # Vindrutan eller bakrutan, och nosen. Rutan lutar, så en smal remsa av den syns också rakt från sidan, och då hoppar det
        # inte när bussen börjar svänga
        framat = v.sin > 0.12
        if v.sin > -0.12:
            t = lambda pts: [v.p(94.5 - max(0, y - 44) * 0.30, z, y, *h) for z, y, *h in pts]
            v.fro(540)
            for a, b in ((-W + 4, -1.4), (1.4, W - 4)):
                c.form(t([(a, 47, 1), (a + 0.5, 68, 1), (b - 0.5, 68, 1), (b, 47, 1)]), RUTA, 1.3 if framat else 0.8, skugga=0)
            if framat:
                g = v.tvars(96)
                c.form(g([(-9, 21, 1), (-9, 36), (0, 39), (9, 36), (9, 21, 1)]), PLAT, 1.2, skugga=0.1)
                for z in (-5, 0, 5):
                    c.strek(g([(z, 23), (z, 35)]), 0.9, opacity=0.75)
            for z in (-18, 18):
                c.form(oval(*v.p(96, z, 28)[:2], 4.6 if framat else 2.6, 5.0), "#f4e3a4", 1.3, skugga=0)
            c.form(t([(-12, 71, 1), (-12, 77, 1), (12, 77, 1), (12, 71, 1)]), "#2f3b48", 1.0 if framat else 0.6, skugga=0)
        else:
            t = lambda pts: [v.p(-98.5 + max(0, y - 40) * 0.14, z, y, *h) for z, y, *h in pts]
            v.fro(541)
            c.form(t([(-W + 1, 18, 1), (-W + 1, 43, 1), (W - 1, 43, 1), (W - 1, 18, 1)]), BLA, 1.3, skugga=0.15)
            c.form(t([(-14, 50, 1), (-13, 67), (13, 67), (14, 50, 1)]), RUTA, 1.2, skugga=0)
            for z in (-20, 20):
                c.form(oval(*v.p(-99, z, 26)[:2], 2.4, 2.8), "#b4402e", 0.9, skugga=0)
        # Hjulhusen och de närmaste hjulen
        for x in (HJUL["bak"], HJUL["fram"]):
            v.fro(550)
            c.form(s([(x - 16, 14, 1), (x - 15, 22), (x - 8, 28), (x, 29.4), (x + 8, 28), (x + 15, 22), (x + 16, 14, 1)]), "#2f2b28", 1.2, skugga=0)
            v.dack(760, x, 17, HJUL["sida"])
        # Väskor på takräcket
        c.band(s([(-70, 86), (-14, 86)]), 1.8, SVART, 0.7)
        for x in (-70, -42, -14):
            c.strek(s([(x, 81), (x, 87)]), 1.6, spets=False)
    return rita


def _falg(c: Duk) -> None:
    c.form(oval(0, 0, 11, 11), "#38332f", 1.6, skugga=0.1)
    c.form(oval(0, 0, 6, 6), BLA, 1.1, skugga=0)
    c.dot(0, 0, 2.2, "#c3c9cb", 1)
    for a in range(4):
        c.dot(4 * math.cos(a * TAU / 4 + 0.4), 4 * math.sin(a * TAU / 4 + 0.4), 0.8)


def _buss() -> dict:
    return {**{f"buss_{v}": (_bussen(v), 60) for v in VINKLAR}, "busshjul": (_falg, 60)}


# --- arken ----------------------------------------------------------------------

def _skriv(mapp: Path, namn: str, delar: dict, skalor: dict, bredd: int) -> None:
    atlas, plats = packa(rendera_delar(delar), bredd)
    atlas.save(mapp / f"{namn}@2x.png", optimize=True)
    rader = [f' "{n}": {json.dumps([round(x) for x in p] + [skalor.get(n, 1.0)])}' for n, p in sorted(plats.items())]
    (mapp / f"{namn}.json").write_text("{\n" + ",\n".join(rader) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  {mapp.name}/{namn}@2x.png: {len(plats)} bilder, {atlas.width}×{atlas.height}")


def bygg(mapp: Path) -> None:
    _skriv(mapp, "saker", {n: (f, 100) for n, (f, _) in BILDER.items()}, {n: s for n, (_, s) in BILDER.items()}, 512)
    _skriv(mapp, "buss", _buss(), {}, 2048)


def ark(ut: Path) -> None:
    from PIL import Image
    alla = rendera_delar({n: (f, 100) for n, (f, _) in BILDER.items()}) | rendera_delar({k: x for k, x in _buss().items() if k in ("buss_-36", "buss_-12", "buss_0", "buss_12", "buss_36", "busshjul")})
    im = Image.new("RGBA", (6 * 420, 5 * 260), "#96a45f")
    x = y = 0
    for img, _, _ in alla.values():
        if x + img.width > im.width:
            x, y = 0, y + 250
        im.alpha_composite(img, (x, y))
        x += img.width + 16
    ut.parent.mkdir(exist_ok=True)
    im.convert("RGB").save(ut, quality=92)


if __name__ == "__main__":
    ark(Path(__file__).resolve().parent.parent / "out" / "platssaker.jpg")
