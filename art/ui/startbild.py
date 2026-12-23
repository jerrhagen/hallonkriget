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

from goods.pensel import Ikon
from svglib import ellipse_points
from ui.skylt import skylt
from ui.slutscen import ZOOM, _ark, _bilden, _gras, _hallon, _sitter, _sten, _utklippt, _yta

W, H = 960, 540
SKYLT = 2.1                      # skylten mot den i menyn
VANSTER, HOGER = 214, 746        # murens ändar
MUR, FOT = 372, 424              # murens krön och där den möter gräset
RUTA, SATE = (220, 190), (110, 176)


def _snaret() -> str:
    c = Ikon(1958, W, H, fx=.9)
    _hallon(c, 312, 648, MUR + 4)
    _hallon(c, 336, 624, MUR + 4)
    return c.to_svg()


def _muren() -> str:
    """Muren, med stenar som rasat ut i ändarna, och gräset framför."""
    c = Ikon(23, W, H, fx=.9)
    r = c.rng
    mitt, halva = (VANSTER + HOGER) / 2, (HOGER - VANSTER) / 2
    c.wash(ellipse_points(mitt, FOT + 10, halva + 58, 21), "ang", opacity=.85, wet=1.0, solid=False)
    c.glaze(ellipse_points(mitt, FOT + 5, halva + 14, 9), "skugga", .4, 4)
    # Det mörka mellan stenarna.
    _yta(c, [(VANSTER + 40, MUR + 2), (HOGER - 40, MUR + 2), (HOGER - 16, FOT), (VANSTER + 12, FOT)], "#7d776d", .4)
    farger = ["granit", "#b0a89c", "#98938c", "#aaa08f", "#8f9290"]
    for y, ry, lo, hi, inat in ((MUR + 5, 12, 22, 33, 30), (MUR + 25, 14, 18, 28, 12), (FOT - 8, 15, 20, 31, 0)):
        x = VANSTER + inat
        while x < HOGER - inat - lo:
            rx = min(r.uniform(lo, hi), (HOGER - inat - x) / 2)
            if rx < 11:
                break
            _sten(c, x + rx, y + r.uniform(-1.5, 1.5), rx * 1.05, ry, r.choice(farger))
            x += rx * 1.95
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
    from animals import djur
    from people.docka import Rorelse
    with _utklippt(djur.RIGG, {}, {"sixten": {"slut_sitter": Rorelse(_sitter, 1, vyer=("sida",))}}):
        return _ark(djur.RIGG, [("sixten", "slut_sitter", 0, False), ("major", "sitta", 0, True)], RUTA, SATE, 1.5)


def bilden() -> Image.Image:
    bild = Image.new("RGBA", (W * ZOOM, H * ZOOM))
    bradan = _bilden(skylt(), ZOOM * SKYLT)
    bild.alpha_composite(bradan, ((bild.width - bradan.width) // 2, 92 * ZOOM))
    bild.alpha_composite(_bilden(_snaret()))
    ark = _djuren()
    bild.alpha_composite(_bilden(_muren()))
    for i, x in enumerate((VANSTER + 62, HOGER - 62)):
        ruta = ark.crop((i * RUTA[0] * ZOOM, 0, (i + 1) * RUTA[0] * ZOOM, ark.height))
        kant = SATE[0] if i == 0 else RUTA[0] - SATE[0]
        bild.alpha_composite(ruta, ((x - kant) * ZOOM, (MUR - 3 - SATE[1]) * ZOOM))
    return bild


def bygg(mapp: Path) -> None:
    mapp.mkdir(parents=True, exist_ok=True)
    bilden().save(mapp / "startbild.png", optimize=True)
    print("  ui/startbild")
