"""
Träpjäserna på kampanjens kartbord, utom de två gubbarna som står i art/ui/kartbord.py: utsågade ur en bräda, målade
för hand och ställda på en fot. 54 × 76 enheter, 2×, med foten i (27, 68) som gubbarna.

    python art/render.py berattelse.pjaser      ->  game/art/berattelse/pjas_<namn>.png

Var de står efter varje uppdrag står i data/campaign/kampanj.json.
"""
from __future__ import annotations

import io
from pathlib import Path

from PIL import Image

from goods.pensel import Ikon, oval, stav
from svglib import smooth_path

X, Y = 27, 68
K = .92
TRA = "nytt_tra"


def _fot(c: Ikon, rx: float = 17) -> None:
    c.raw(f'<path d="{smooth_path(oval(X + 4, Y, min(rx + 3, 24.5), 6), True)}" fill="#3a2818" opacity=".42"/>')
    c.form([(X - rx, Y - 3), (X - rx + 1, Y + 2), (X, Y + 5), (X + rx - 1, Y + 2), (X + rx, Y - 3)], "#c99a5c", 1.5, skugga=None)
    c.form(oval(X, Y - 3, rx, 4.6), TRA, 1.6, skugga=None)


def _bit(c: Ikon, pts: list, farg: str, ink: float = 1.8) -> None:
    """En utsågad bit: brädans tjocklek syns till höger, och en täljd kant till vänster."""
    c.form([(x + 2.6, y - .6, *skarp) for x, y, *skarp in pts], "#a87c48", ink * .8, skugga=None)
    c.form(pts, farg, ink, skugga=(-3, -2), djup=.28)


def _sixten(c: Ikon) -> None:
    _fot(c)
    _bit(c, [(X + 12, Y - 4), (X + 19, Y - 14), (X + 18, Y - 26), (X + 22, Y - 30), (X + 23, Y - 14), (X + 16, Y - 2)], "katt_gra", 1.5)
    _bit(c, [(X - 11, Y - 4), (X - 10, Y - 22), (X - 13, Y - 32), (X - 12, Y - 45), (X - 6, Y - 39), (X + 1, Y - 45), (X + 3, Y - 31), (X + 10, Y - 18), (X + 13, Y - 4)], "katt_gra")
    for y in (12, 18, 24):
        c.line((X + 3, Y - y), (X + 10, Y - y + 3), 1.8, "katt_rand")
    c.form([(X - 11, Y - 27), (X, Y - 24), (X + 3, Y - 29), (X + 1, Y - 31), (X - 11, Y - 31)], "mossgront", 1.3, skugga=None)
    c.dot(X - 8, Y - 36, 1.2)
    c.dot(X - 2, Y - 36, 1.2)
    c.dot(X - 6, Y - 33, 1.2, "hud_rod", 1)


def _major(c: Ikon) -> None:
    _fot(c)
    _bit(c, [(X + 11, Y - 12), (X + 18, Y - 26), (X + 22, Y - 27), (X + 17, Y - 9)], "hund_brun", 1.5)
    _bit(c, [(X - 12, Y - 4), (X - 9, Y - 20), (X - 18, Y - 26), (X - 18, Y - 33), (X - 8, Y - 42), (X + 2, Y - 40), (X + 4, Y - 27), (X + 13, Y - 14), (X + 14, Y - 4)], "hund_brun")
    c.form([(X - 18, Y - 26), (X - 18, Y - 33), (X - 12, Y - 35), (X - 9, Y - 29), (X - 10, Y - 24)], "katt_vit", 1.2, skugga=None)
    c.dot(X - 17.4, Y - 33, 2.2)
    c.dot(X - 8, Y - 36, 1.3)
    c.form([(X - 3, Y - 39), (X + 4, Y - 38), (X + 5, Y - 26), (X, Y - 25)], "hund_mork", 1.4, skugga=None)
    c.line((X - 9, Y - 21), (X + 3, Y - 24), 3.6, "halsband")
    c.dot(X - 6, Y - 18.6, 2.1, "#e3b62f", 1)


def _prosten(c: Ikon) -> None:
    _fot(c)
    _bit(c, [(X - 12, Y - 4), (X - 9, Y - 24), (X - 4, Y - 31), (X + 4, Y - 31), (X + 9, Y - 24), (X + 12, Y - 4)], "#3b3a42")
    c.form([(X - 4, Y - 31), (X + 4, Y - 31), (X + 5, Y - 23), (X, Y - 21), (X - 5, Y - 23)], "#fbf6e6", 1.2, skugga=None)
    c.form(oval(X, Y - 38, 8, 8.4), TRA, 1.7, skugga=(-3, -2), djup=.25)
    c.dot(X - 3, Y - 38, 1.1)
    c.dot(X + 3, Y - 38, 1.1)
    c.form(oval(X, Y - 44, 15, 3.8), "#33323a", 1.5, skugga=None)
    c.form([(X - 7.5, Y - 45), (X - 7, Y - 53), (X + 7, Y - 53), (X + 7.5, Y - 45)], "#3b3a42", 1.6, skugga=(-3, 0))


def _ko(c: Ikon) -> None:
    _fot(c, 21)
    _bit(c, [(X - 17, Y - 4), (X - 16, Y - 20), (X - 24, Y - 22), (X - 25, Y - 30), (X - 17, Y - 36), (X - 9, Y - 33), (X + 17, Y - 33), (X + 20, Y - 26), (X + 18, Y - 4), (X + 11, Y - 4), (X + 10, Y - 13), (X - 8, Y - 13), (X - 10, Y - 4)], "#f1e6cf")
    for x, y, a, b in ((-2, -27, 6, 4.4), (12, -24, 4.6, 5), (-15, -32, 4, 3.4)):
        c.form(oval(X + x, Y + y, a, b), "#8a4a34", 1.0, skugga=None)
    c.form([(X - 25, Y - 23), (X - 25, Y - 29), (X - 20, Y - 28), (X - 20, Y - 23)], "#e2a99a", 1.0, skugga=None)
    c.dot(X - 18, Y - 31, 1.2)
    c.line((X - 19, Y - 35), (X - 22, Y - 40), 2.4, "#e9e0c8")
    c.line((X - 13, Y - 35), (X - 11, Y - 40), 2.4, "#e9e0c8")


def _gas(c: Ikon) -> None:
    _fot(c, 22)
    for dx, k in ((12, .84), (-9, 1.0)):
        x = X + dx
        _bit(c, [(x - 9 * k, Y - 5), (x - 11 * k, Y - 13 * k), (x - 8 * k, Y - 21 * k), (x - 9 * k, Y - 38 * k), (x - 5 * k, Y - 42 * k), (x - 1 * k, Y - 38 * k), (x - 2 * k, Y - 22 * k), (x + 8 * k, Y - 20 * k), (x + 14 * k, Y - 25 * k), (x + 9 * k, Y - 5)], "#f7f2e4", 1.6)
        c.form([(x - 9 * k, Y - 40 * k), (x - 16 * k, Y - 36 * k), (x - 8 * k, Y - 35 * k)], "#e08a34", 1.1, skugga=None)
        c.dot(x - 5.4 * k, Y - 39 * k, 1.1)


def _sugga(c: Ikon) -> None:
    _fot(c, 22)
    _bit(c, [(X - 16, Y - 4), (X - 17, Y - 12), (X - 25, Y - 14), (X - 26, Y - 21), (X - 18, Y - 27), (X, Y - 31), (X + 15, Y - 28), (X + 21, Y - 18), (X + 17, Y - 4), (X + 10, Y - 4), (X + 8, Y - 10), (X - 7, Y - 10), (X - 9, Y - 4)], "#e2a49a")
    c.form(oval(X - 25, Y - 17.5, 2.4, 3.8), "#c9786e", 1.0, skugga=None)
    c.form([(X - 16, Y - 26), (X - 9, Y - 27), (X - 12, Y - 18)], "#c9857a", 1.1, skugga=None)
    c.dot(X - 19, Y - 21, 1.1)
    c.form(oval(X + 8, Y - 21, 5, 4), "#8f6f66", .9, skugga=None)
    # Ryttaren är en pinne med mössa och lans
    c.line((X - 2, Y - 27), (X - 6, Y - 66), 2.6, "#8a6a42")
    c.form([(X - 6, Y - 66), (X - 19, Y - 61), (X - 5, Y - 56)], "#48688f", 1.1, skugga=None)
    c.form([(X - 1, Y - 29), (X, Y - 40), (X + 9, Y - 40), (X + 10, Y - 29)], "#48688f", 1.4, skugga=(-2, 0))
    c.form(oval(X + 4.5, Y - 45, 5, 5.2), TRA, 1.4, skugga=None)
    c.form([(X - .6, Y - 47), (X + 4.5, Y - 54), (X + 9.6, Y - 47)], "#6b6f72", 1.3, skugga=None)


def _hona(c: Ikon) -> None:
    _fot(c)
    _bit(c, [(X - 6, Y - 5), (X - 12, Y - 13), (X - 10, Y - 27), (X - 11, Y - 35), (X - 5, Y - 40), (X + 1, Y - 35), (X + 2, Y - 25), (X + 10, Y - 24), (X + 17, Y - 33), (X + 17, Y - 16), (X + 8, Y - 5)], "#f3ecd8")
    c.form([(X - 12, Y - 34), (X - 18, Y - 31), (X - 11, Y - 30)], "#e08a34", 1.1, skugga=None)
    c.form([(X - 11, Y - 29), (X - 13, Y - 24), (X - 8, Y - 25)], "#b8402f", 1.0, skugga=None)
    c.dot(X - 7, Y - 35, 1.2)
    # Fingerborgen
    c.form([(X - 11, Y - 39), (X - 9, Y - 50), (X, Y - 50), (X + 2, Y - 39), (X - 4, Y - 37)], "#c3cacf", 1.5, skugga=(-2, 0))
    for y in (42, 45.6):
        c.line((X - 8, Y - y), (X - 1, Y - y), .9, opacity=.6)


def _bil(c: Ikon) -> None:
    _fot(c, 23)
    _bit(c, [(X - 24, Y - 9), (X - 24, Y - 22), (X - 15, Y - 25), (X - 12, Y - 38), (X + 1, Y - 38), (X + 1, Y - 20), (X + 23, Y - 20), (X + 23, Y - 9)], "#5d7ea6")
    c.form([(X - 11, Y - 26), (X - 9, Y - 35), (X - 2, Y - 35), (X - 2, Y - 26)], "#e9efe9", 1.1, skugga=None)
    for x in (6, 13, 20):
        c.form([(X + x - 3, Y - 20), (X + x - 3, Y - 30), (X + x - 1.6, Y - 33), (X + x + 1.6, Y - 33), (X + x + 3, Y - 30), (X + x + 3, Y - 20)], "#c3cacf", 1.2, skugga=(-1.6, 0))
    for x in (-14, 13):
        c.form(oval(X + x, Y - 8, 6, 6), "#4a3c30", 1.5, skugga=None)
        c.form(oval(X + x, Y - 8, 2.4, 2.4), TRA, .9, skugga=None)


def _katapult(c: Ikon) -> None:
    _fot(c, 22)
    c.form(stav((X - 20, Y - 9), (X + 20, Y - 11), 5), "#b98b54", 1.5, skugga=None)
    c.form(stav((X - 6, Y - 10), (X + 4, Y - 34), 4.4), "#b98b54", 1.4, skugga=None)
    c.form(stav((X + 14, Y - 11), (X + 4, Y - 34), 4.4), "#a87c48", 1.4, skugga=None)
    c.form(stav((X + 19, Y - 18), (X - 13, Y - 52), 4.6), "#d8b073", 1.5, skugga=None)
    c.form([(X - 22, Y - 52), (X - 19, Y - 60), (X - 8, Y - 60), (X - 6, Y - 51), (X - 14, Y - 47)], "#94765a", 1.5, skugga=(-2, 0))
    c.form(oval(X - 14, Y - 61, 6, 5), "#c98f4a", 1.4, skugga=None)
    for x in (-13, 13):
        c.form(oval(X + x, Y - 7, 6.4, 6.4), "#8a6a42", 1.5, skugga=None)
        c.dot(X + x, Y - 7, 1.6)


def _sylt(c: Ikon) -> None:
    _fot(c)
    c.form([(X - 11, Y - 5), (X - 12, Y - 30), (X + 12, Y - 30), (X + 11, Y - 5), (X, Y - 2)], "#a8283c", 1.8, skugga=(-4, 0), djup=.3)
    c.line((X - 8, Y - 26), (X - 8, Y - 9), 2.2, "#e9a0a8", opacity=.8)
    c.form([(X - 13, Y - 30), (X - 15, Y - 38), (X, Y - 43), (X + 15, Y - 38), (X + 13, Y - 30), (X, Y - 28)], "#f3ead6", 1.6, skugga=(-3, 0))
    c.line((X - 13, Y - 32), (X + 13, Y - 32), 1.8, "#b8402f")
    c.form([(X - 7, Y - 22), (X + 7, Y - 22), (X + 7, Y - 11), (X - 7, Y - 11)], "#fbf6e6", 1.1, skugga=None)
    c.line((X - 4, Y - 17), (X + 4, Y - 17), 1.2, "#3f4f70")


PJASER = {"sixten": _sixten, "major": _major, "prosten": _prosten, "ko": _ko, "gass": _gas, "sugga": _sugga, "hona": _hona, "bil": _bil, "katapult": _katapult, "sylt": _sylt}


def bygg(mapp: Path) -> None:
    import resvg_py
    mapp.mkdir(parents=True, exist_ok=True)
    for i, (namn, rita) in enumerate(PJASER.items()):
        c = Ikon(300 + i, 54, 76, fx=.5)
        # Lite mindre än rutan, så att varken tryne, svans eller skugga tar slut i kanten
        with c.group(f"translate({X * (1 - K):.2f},{Y * (1 - K):.2f}) scale({K})"):
            rita(c)
        png = resvg_py.svg_to_bytes(svg_string=c.to_svg(), zoom=2)
        Image.open(io.BytesIO(bytes(png))).save(mapp / f"pjas_{namn}.png", optimize=True)
    print("  berattelse/pjaser")
