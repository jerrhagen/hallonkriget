"""
Bilden medan spelet startar: skylten, muren mellan gårdarna med hallonsnåret bakom, och Sixten och Major på var sin sida.

    python art/render.py ui.startbild

    startbild.png    960 × 540 enheter, 2×

Bakgrunden är genomskinlig. Pappersfärgen runt om är boot_splash/bg_color i game/project.godot, så att bilden går ihop med
fönstret vilken form det än har. Bokstäverna är skyltens, och figurerna klippdockorna ur art/animals/.
"""
from __future__ import annotations

import math
from pathlib import Path

from PIL import Image

from goods.pensel import Ikon, ljus
from svglib import ellipse_points
from ui.skylt import skylt
from ui.slutscen import ZOOM, _ark, _bilden, _gras, _hallon, _sten, _utklippt, _yta

W, H = 960, 540
SKYLT = 2.1                      # skylten mot den i menyn
VANSTER, HOGER = 214, 746        # murens ändar
MUR, FOT = 372, 424              # murens krön och där den möter gräset
RUTA, SATE = (240, 210), (124, 160)
DJUR = 1.54                      # figurerna mot spelets storlek
SITTER = (290, 672)              # var Sixten och Major sitter
HALL = MUR - 4                   # ovansidan på hällarna de sitter på


def _snaret() -> str:
    c = Ikon(1958, W, H, fx=.9)
    _hallon(c, 312, 648, MUR + 4)
    _hallon(c, 336, 624, MUR + 4)
    return c.to_svg()


def _hall(c: Ikon, x0: float, x1: float, y: float, farg: str) -> None:
    """En flat häll överst på muren. Ovansidan syns, så att det som sitter där har något att sitta på: y är mitt på den."""
    r = c.rng
    fram = [(x0 - 3, y + 6), (x0 + (x1 - x0) * .3, y + 8.5), (x0 + (x1 - x0) * .7, y + 7.5), (x1 + 3, y + 5.5)]
    bak = [(x1 - 7, y - 5), (x0 + (x1 - x0) * .55, y - 6.5), (x0 + 8, y - 5.5)]
    ner = [(x1 + 1, y + 19), (x1 - 9, y + 23), (x0 + (x1 - x0) * .5, y + 24), (x0 + 8, y + 23), (x0 - 1, y + 18)]
    _yta(c, [*fram, *ner], farg, .6, 1.0)
    c.glaze([(x0 + 4, y + 15), (x1 - 2, y + 14), (x1 - 6, y + 23), (x0 + 6, y + 23)], "skugga", .4, 2.4)
    _yta(c, [*fram, *bak], ljus(farg, .42), .5, .9)
    c.ink([*fram, *bak], closed=True, width=1.4)
    c.ink([fram[0], (x0 - 1, y + 18), (x0 + 8, y + 23), (x0 + (x1 - x0) * .5, y + 24), (x1 - 9, y + 23), (x1 + 1, y + 19), fram[-1]], width=1.6)
    for _ in range(3):
        x = r.uniform(x0 + 12, x1 - 20)
        c.line((x, y + r.uniform(11, 18)), (x + r.uniform(5, 11), y + r.uniform(11, 18)), width=.7, opacity=.5)
    c.wash(ellipse_points(x0 + (x1 - x0) * .16, y + 7, 9, 3.4), "mossgront", opacity=.6, wet=.8, solid=False)


def _muren() -> str:
    """Muren, med stenar som rasat ut i ändarna, två hällar att sitta på och gräset framför."""
    c = Ikon(23, W, H, fx=.9)
    r = c.rng
    mitt, halva = (VANSTER + HOGER) / 2, (HOGER - VANSTER) / 2
    c.wash(ellipse_points(mitt, FOT + 10, halva + 58, 21), "ang", opacity=.85, wet=1.0, solid=False)
    c.glaze(ellipse_points(mitt, FOT + 5, halva + 14, 9), "skugga", .4, 4)
    # Det mörka mellan stenarna.
    _yta(c, [(VANSTER + 40, MUR + 2), (HOGER - 40, MUR + 2), (HOGER - 16, FOT), (VANSTER + 12, FOT)], "#7d776d", .4)
    farger = ["granit", "#b0a89c", "#98938c", "#aaa08f", "#8f9290"]
    hallar = [(SITTER[0] - 44, SITTER[0] + 58), (SITTER[1] - 58, SITTER[1] + 78)]

    def skift(x0, x1, y, ry, lo, hi):
        x = x0
        while x < x1 - lo:
            rx = min(r.uniform(lo, hi), (x1 - x) / 2)
            if rx < 9:
                break
            _sten(c, x + rx, y + r.uniform(-1.5, 1.5), rx * 1.05, ry, r.choice(farger))
            x += rx * 1.95
    skift(hallar[0][1] - 1, hallar[1][0] + 4, MUR + 5, 12, 22, 33)
    skift(VANSTER + 12, HOGER - 12, MUR + 27, 13, 18, 28)
    skift(VANSTER, HOGER, FOT - 8, 15, 20, 31)
    _hall(c, *hallar[0], HALL, farger[1])
    _hall(c, *hallar[1], HALL, farger[3])
    # Skuggan under dem som sitter där, åt vänster som resten av ljuset faller
    for x, a, b in ((SITTER[0], -46, 44), (SITTER[1], -48, 40)):
        c.glaze([(x + a, HALL - 1), (x + b, HALL - 1), (x + b - 4, HALL + 4), (x + a + 4, HALL + 4)], "skugga", .55, 2.2)
    for x, y, rx, ry in ((VANSTER - 20, FOT + 1, 15, 9), (HOGER + 17, FOT + 2, 13, 8), (HOGER + 42, FOT + 5, 8, 5)):
        _sten(c, x, y, rx, ry, r.choice(farger), 1.3)
    for i in range(66):
        x = VANSTER - 44 + i * (HOGER - VANSTER + 88) / 65 + r.uniform(-4, 4)
        kant = min(1.0, (halva + 52 - abs(x - mitt)) / 60)
        _gras(c, x, FOT + r.uniform(4, 13), r.uniform(8, 19) * max(.45, kant))
    for _ in range(17):
        x, y = r.uniform(VANSTER - 20, HOGER + 20), r.uniform(FOT + 6, FOT + 20)
        farg, prick = r.choice([("prastkrage", "smorblomma"), ("blaklocka", "#5c64a4"), ("klover", "#a9516e")])
        for k in range(5):
            a = k * 1.257 + r.random()
            c.dot(x + 2.7 * math.cos(a), y + 2.3 * math.sin(a), 1.9, farg, 1)
        c.dot(x, y, 1.5, prick, 1)
    return c.to_svg()


def _djuren() -> Image.Image:
    from animals import djur, sittande
    sittande.samla()
    with _utklippt(djur.RIGG, {}, {}):
        return _ark(djur.RIGG, [("sixten_hanger", "vila", 0, False), ("major_stor", "vila", 0, True)], RUTA, SATE, DJUR)


def bilden() -> Image.Image:
    bild = Image.new("RGBA", (W * ZOOM, H * ZOOM))
    bradan = _bilden(skylt(), ZOOM * SKYLT)
    bild.alpha_composite(bradan, ((bild.width - bradan.width) // 2, 84 * ZOOM))
    bild.alpha_composite(_bilden(_snaret()))
    ark = _djuren()
    bild.alpha_composite(_bilden(_muren()))
    for i, x in enumerate(SITTER):
        ruta = ark.crop((i * RUTA[0] * ZOOM, 0, (i + 1) * RUTA[0] * ZOOM, ark.height))
        kant = SATE[0] if i == 0 else RUTA[0] - SATE[0]
        bild.alpha_composite(ruta, ((x - kant) * ZOOM, (HALL + 1 - SATE[1]) * ZOOM))
    return bild


def bygg(mapp: Path) -> None:
    mapp.mkdir(parents=True, exist_ok=True)
    bilden().save(mapp / "startbild.png", optimize=True)
    print("  ui/startbild")
