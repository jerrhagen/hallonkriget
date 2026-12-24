"""
Skyltarna i filmen om spelet: berättarens remsa, journalens förstasida och namnskylten på slutet.

Samma papper, bläck och bokstäver som i spelet: remsan är berättarens (pratbubblan i ui/material.py), de målade
bokstäverna är huvudmenyns (ui/skylt.py) med resten av alfabetet till, och texten är satt med Alegreya, som berättaren
i spelet (game/Ui/typsnitt/). Allt räknas i bildpunkter för den storlek filmen har, så att inget förstoras.

    python art/film/skyltar.py     ritar ett provark i art/out/film.png
"""
from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ART = Path(__file__).resolve().parent.parent
if str(ART) not in sys.path:
    sys.path.insert(0, str(ART))

from goods.pensel import Ikon                                  # noqa: E402
from render import render                                      # noqa: E402
from svglib import col, densify, smooth_path                   # noqa: E402
from ui import skylt                                           # noqa: E402
from ui.material import PAPPER_LJUS                            # noqa: E402

# Bokstäverna som inte finns i spelets namn. Samma penseldrag och samma mått som i ui/skylt.py.
_O = skylt.BOKSTAVER["O"][1][0]
RESTEN: dict[str, tuple[float, list[list[tuple[float, float]]]]] = {
    "B": (.60, [[(.02, 0), (0, 1)], [(.02, .03), (.6, 0), (.9, .2), (.66, .44), (.04, .49)], [(.5, .47), (1, .7), (.72, .97), (0, .98)]]),
    "C": (.66, [[(1, .2), (.62, 0), (.18, .13), (0, .52), (.18, .88), (.62, 1), (1, .82)]]),
    "D": (.68, [[(.03, 0), (0, 1)], [(.02, .02), (.6, .06), (1, .46), (.68, .9), (0, .98)]]),
    "F": (.50, [[(.04, 0), (0, 1)], [(.03, .03), (1, 0)], [(.02, .5), (.8, .48)]]),
    "J": (.42, [[(1, 0), (.96, .72), (.7, .98), (.3, 1), (0, .84)]]),
    "M": (.84, [[(.03, 1), (.06, 0)], [(.06, .02), (.5, .7), (.94, .01)], [(.94, 0), (1, 1)]]),
    "P": (.58, [[(.02, 0), (0, 1)], [(.02, .03), (.66, 0), (1, .25), (.72, .52), (.04, .57)]]),
    "Q": (.76, [_O, [(.6, .72), (1, 1.06)]]),
    "S": (.56, [[(.94, .16), (.56, 0), (.1, .12), (.12, .38), (.84, .56), (.98, .82), (.54, 1), (0, .86)]]),
    "U": (.66, [[(.02, 0), (0, .66), (.2, .95), (.5, 1), (.82, .93), (1, .62), (.98, 0)]]),
    "V": (.66, [[(0, 0), (.5, 1)], [(.5, 1), (1, 0)]]),
    "W": (.94, [[(0, 0), (.27, 1)], [(.27, 1), (.5, .2)], [(.5, .2), (.74, 1)], [(.74, 1), (1, 0)]]),
    "X": (.64, [[(0, 0), (1, 1)], [(.98, 0), (.02, 1)]]),
    "Y": (.62, [[(0, 0), (.5, .52)], [(1, 0), (.5, .52), (.46, 1)]]),
    "Z": (.60, [[(.04, .02), (.98, 0)], [(.98, 0), (0, .98)], [(0, .98), (1, .96)]]),
    "Å": (.70, [*skylt.BOKSTAVER["A"][1], [(.5, -.3), (.36, -.2), (.5, -.1), (.64, -.2), (.5, -.3)]]),
    "Ä": (.70, [*skylt.BOKSTAVER["A"][1], [(.27, -.17), (.3, -.16)], [(.71, -.17), (.74, -.16)]]),
    "Ö": (.76, [_O, [(.27, -.17), (.3, -.16)], [(.71, -.17), (.74, -.16)]]),
    "0": (.58, [_O]),
    "1": (.26, [[(0, .22), (.8, 0)], [(.8, 0), (.76, 1)]]),
    "2": (.54, [[(.04, .22), (.4, 0), (.9, .14), (.86, .42), (0, .97)], [(0, .97), (1, .95)]]),
    "3": (.52, [[(.04, .08), (.6, 0), (.92, .2), (.62, .44), (.36, .46)], [(.6, .45), (1, .7), (.6, 1), (0, .9)]]),
    "4": (.58, [[(.62, 0), (0, .66)], [(0, .66), (1, .64)], [(.72, .36), (.7, 1)]]),
    "5": (.52, [[(.14, .02), (.92, 0)], [(.14, .02), (.08, .44)], [(.08, .44), (.62, .38), (1, .66), (.66, .98), (0, .92)]]),
    "6": (.54, [[(.8, 0), (.2, .36), (0, .7), (.3, 1), (.8, .96), (1, .7), (.66, .48), (.1, .58)]]),
    "7": (.52, [[(0, .03), (1, 0)], [(1, 0), (.34, 1)]]),
    "8": (.54, [[(.5, .46), (.1, .26), (.5, 0), (.92, .22), (.5, .46), (0, .74), (.5, 1), (1, .74), (.5, .46)]]),
    "9": (.54, [[(.94, .34), (.5, .52), (0, .3), (.4, 0), (.92, .12), (.96, .4), (.6, 1)]]),
    ".": (.08, [[(.3, .97), (.6, .97)]]),
    ",": (.10, [[(.7, .94), (.2, 1.16)]]),
    "-": (.34, [[(0, .54), (1, .52)]]),
    " ": (.36, []),
}


def _malat(c: Ikon, text: str, mitt: float, y: float, h: float, farg: str, penna: float = .145, mellan: float = .21) -> None:
    """Målade versaler, centrerade kring mitt. h är versalhöjden."""
    skylt.BOKSTAVER.update({k: v for k, v in RESTEN.items() if k not in skylt.BOKSTAVER})
    skylt._text(c, text, mitt - skylt.bredd_av(text, h, h * mellan) / 2, y, h, h * penna, h * mellan, farg)


def malad_bredd(text: str, h: float, mellan: float = .21) -> float:
    skylt.BOKSTAVER.update({k: v for k, v in RESTEN.items() if k not in skylt.BOKSTAVER})
    return skylt.bredd_av(text, h, h * mellan)


def _papper(c: Ikon, x0: float, y0: float, x1: float, y1: float, kontur: float) -> None:
    """Ett ark med lite sneda kanter och bläck runt om, som berättarens ruta i spelet."""
    r = c.rng
    horn = kontur * 2.4
    pts = [(x0 + horn, y0 + r.uniform(-.5, .5)), (x1 - horn, y0 + r.uniform(-.8, .8)), (x1, y0 + horn), (x1 + r.uniform(-.8, .8), y1 - horn),
           (x1 - horn, y1), (x0 + horn, y1 + r.uniform(-.8, .8)), (x0, y1 - horn), (x0 + r.uniform(-.8, .8), y0 + horn)]
    c.raw(f'<path d="{smooth_path(densify(pts, True, 12), True)}" fill="{PAPPER_LJUS}"/>')
    c.ink(pts, closed=True, width=kontur, amp=.7)


def _brutet(text: str, typsnitt: ImageFont.FreeTypeFont, bredd: float) -> list[str]:
    """Så få rader som möjligt, och så jämnt långa som möjligt."""
    if "\n" in text:
        return [rad for del_ in text.split("\n") for rad in _brutet(del_, typsnitt, bredd)]
    ord_ = text.split(" ")
    for antal in range(1, len(ord_) + 1):
        basta = None
        for snitt in _snitt(len(ord_), antal):
            rader = [" ".join(ord_[a:b]) for a, b in zip((0, *snitt), (*snitt, len(ord_)))]
            langst = max(typsnitt.getlength(r) for r in rader)
            if langst <= bredd and (basta is None or langst < basta[0]):
                basta = (langst, rader)
        if basta:
            return basta[1]
    return ord_


def _snitt(n: int, antal: int):
    from itertools import combinations
    return combinations(range(1, n), antal - 1)


def _alegreya(storlek: int) -> ImageFont.FreeTypeFont:
    f = ImageFont.truetype(str(ART.parent / "game" / "Ui" / "typsnitt" / "Alegreya.ttf"), storlek)
    f.set_variation_by_axes([620])
    return f


def remsa(text: str, storlek: tuple[int, int], fro: int = 1, blek: str = "", uppe: bool = False) -> tuple[Image.Image, tuple[int, int]]:
    """Berättarens rad längst ner i bilden (eller uppe i himlen), och var den ska ligga. blek är en mindre rad under."""
    w, h = storlek
    staende = h > w
    px = round(w * .067) if staende else round(h * .066)
    vanlig, liten = (_alegreya(s) for s in (px, round(px * .80)))
    rader = [(r, vanlig, px) for r in _brutet(text, vanlig, w * (.80 if staende else .74))]
    if blek:
        rader += [(r, liten, round(px * .80)) for r in _brutet(blek, liten, w * (.80 if staende else .74))]
    kant_x, kant_y = px * .62, px * .34
    bredd = max(f.getlength(r) for r, f, _ in rader) + 2 * kant_x
    hojd = sum(s * 1.32 for *_, s in rader) + 2 * kant_y
    # Papperet ritas i spelets mått och förstoras, så att linjen darrar lika mycket som i panelen.
    z = (w if staende else h) / 480
    c = Ikon(fro * 131 + 58, round(bredd / z) + 8, round(hojd / z) + 8)
    _papper(c, 4, 4, c.width - 4, c.height - 4, 1.9)
    bild = render(c.to_svg(), z)
    marg = (bild.height - hojd) / 2
    rita = ImageDraw.Draw(bild)
    y = marg + kant_y
    for r, f, s in rader:
        rita.text((bild.width / 2, y + s * .66), r, font=f, fill=col("blck_ljus" if f is liten else "blck"), anchor="mm")
        y += s * 1.32
    if uppe:
        return bild, (round((w - bild.width) / 2), round(h * (.12 if staende else .055)))
    botten = h * (.80 if staende else .945)
    return bild, (round((w - bild.width) / 2), round(botten - bild.height))


def namn(storlek: tuple[int, int]) -> tuple[Image.Image, tuple[int, int]]:
    """Huvudmenyns skylt med spelets namn, strax ovanför textremsan så att husen syns ovanför den."""
    w, h = storlek
    staende = h > w
    bild = render(skylt.skylt(), w * (.86 if staende else .50) / 240)
    return bild, (round((w - bild.width) / 2), round(h * (.63 if staende else .73) - bild.height))


def journal(rubrik: str, under: str, storlek: tuple[int, int], fro: int = 29) -> tuple[Image.Image, tuple[int, int]]:
    """Journalens förstasida: hela bilden, målade bokstäver på papper och en ram av bläck."""
    w, h = storlek
    staende = h > w
    # Ritad i huvudmenyskyltens mått: 200 enheter på den korta sidan.
    z = min(w, h) / 200
    b, a = w / z, h / z
    c = Ikon(fro, round(b), round(a))
    c.raw(f'<rect width="{b:.0f}" height="{a:.0f}" fill="#e9dfc6"/>')
    c.wash([(-20, -20), (b + 20, -20), (b + 20, a + 20), (-20, a + 20)], "#d3c197", opacity=.6, wet=1.4, grain=.8, solid=False)
    for i, penna in ((8.5, 1.5), (12.2, .6)):
        c.ink([(i, i), (b - i, i), (b - i, a - i), (i, a - i)], closed=True, width=penna, amp=.6, taper=False)
    ord_ = rubrik.split()
    versal = min(38, *(b * .76 / malad_bredd(o, 1) for o in ord_))
    rad = versal * 1.36
    hojd = rad * len(ord_)
    y = a * .45 - hojd / 2
    liten = versal * .42
    for yy in (y - liten * .9, y + hojd + liten * .1):
        c.ink([(b / 2 - versal * 2.4, yy), (b / 2, yy + .5), (b / 2 + versal * 2.4, yy)], width=.9, amp=.5)
    for o in ord_:
        _malat(c, o, b / 2, y, versal, "blck")
        y += rad
    _malat(c, under, b / 2, y + liten * 1.0, liten, "blck_ljus", penna=.15, mellan=.30)
    return render(c.to_svg(), z).resize((w, h)), (0, 0)


def provark() -> Image.Image:
    ark = Image.new("RGBA", (1920, 2160), "#7d9149")
    for i, (bild, plats) in enumerate((journal("BYGDE- JOURNALEN", "VECKA 29. 1958", (1920, 1080)), namn((1920, 1080)))):
        ark.alpha_composite(bild, (plats[0], plats[1] + i * 1080))
    bild, plats = remsa("Den 14 juli plockas det hallon på fel sida om snåret.", (1920, 1080), blek="Åäö ÅÄÖ 0123456789")
    ark.alpha_composite(bild, (plats[0], plats[1] + 1080))
    c = Ikon(3, 1900, 150)
    _malat(c, "ABCDEFGHIJKLMNOPQRSTUVWXYZ", 950, 20, 44, "blck")
    _malat(c, "ÅÄÖ 0123456789.,-", 950, 95, 44, "blck")
    ark.alpha_composite(render(c.to_svg(), 1), (10, 1080 + 480))
    return ark


if __name__ == "__main__":
    ut = ART / "out"
    ut.mkdir(exist_ok=True)
    provark().convert("RGB").save(ut / "film.png")
    print(ut / "film.png")
