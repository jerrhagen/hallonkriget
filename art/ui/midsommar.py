"""
Bilden bredvid Sixtens dagbok efter uppdrag 1: midsommarbordet på Torpet. Tolv ägg och sex knäckebröd, Algot med
fiolen, och Holger som går förbi på vägen och ser in över grinden.

    python art/render.py ui.midsommar

    efter_midsommar.png    380 × 330 enheter, 2×

En bild som heter efter_<uppdragets id>.png visas av sig själv på sidan efter det uppdraget (game/Ui/MissionEnd.cs).
Folket är klippdockorna ur art/people/ och husen spelets egna, så de ska vara ritade först.
"""
from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw

from goods.pensel import Ikon, oval, stav
from svglib import Canvas, ellipse_points
from ui import slutscen
from ui.slutscen import HUS, ZOOM, _bilden, _gras, _kopp, _sitter, _utklippt, _yta

W, H = 380, 330
BORD_Y, FRAMKANT, DUK_NER = 234, 249, 288
STANG = 226

# (figur, x, fot, skala, spegelvänd): de som står på bänken bakom bordet.
FOLK = [("t_honsvakterska", 112, 268, .92, False), ("t_barare_3", 156, 270, .92, False), ("t_kokerska", 198, 268, .92, False),
        ("t_barare", 246, 270, .92, True), ("t_barare_2", 290, 268, .92, True)]


def _bakom() -> Image.Image:
    """Himlen, skogen, stugan och majstången."""
    c = Canvas(W, H, seed=624, fx=1.2)
    c.raw('<defs><linearGradient id="kvall" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#bccfcd"/><stop offset=".6" stop-color="#ecdcb0"/>'
          f'<stop offset="1" stop-color="#f3cf94"/></linearGradient></defs><rect width="{W}" height="180" fill="url(#kvall)"/>')
    for x, y, s in ((70, 30, .8), (300, 22, 1.0)):
        for dx, dy, rx, ry in ((-26, 3, 22, 5), (4, -3, 30, 8), (34, 4, 20, 4)):
            c.wash(ellipse_points(x + dx * s, y + dy * s, rx * s, ry * s), "#fbecc8", opacity=.8, wet=.9, solid=False)
    slutscen._granar(c, 128)
    _yta(c, [(x, 134 - 5 * math.sin(x / 90)) for x in range(-20, W + 21, 20)] + [(W + 20, H + 20), (-20, H + 20)], "#a9b566")
    # Vägen utanför gärdsgården, där Holger går.
    _yta(c, [(150, 176), (250, 170), (W + 20, 168), (W + 20, 190), (250, 190), (150, 188)], "#d3bd8c")
    bild = _bilden(c.to_svg())
    hus = Image.open(HUS / "stugan_torpet.png").convert("RGBA")
    hus = hus.crop(hus.getbbox())
    bredd = 142
    hus = hus.resize((bredd * ZOOM, round(hus.height * bredd * ZOOM / hus.width)), Image.Resampling.LANCZOS)
    bild.alpha_composite(hus, (4 * ZOOM, 208 * ZOOM - hus.height))
    return bild


def _staketet() -> str:
    """Staketet och grinden mot vägen, och majstången innanför."""
    c = Ikon(625, W, H, fx=.8)
    r = c.rng
    for y in (178, 192):
        c.form(stav((150, y), (W + 6, y - 2), 4.5), "#eee6d2", 1.2, skugga=None)
    for i in range(17):
        x = 154 + i * 14.4
        h = 32 + r.uniform(-2, 2)
        c.form([(x - 3.6, 202), (x - 3.4, 202 - h + 5), (x, 202 - h), (x + 3.6, 202 - h + 5), (x + 3.6, 202)], "#eee6d2", 1.2, skugga=(-2, 0))
    # Stången, klädd med löv, med två kransar i korset.
    c.form(stav((STANG, 226), (STANG, 26), 7, 5), "#7d9a4e", 1.5, skugga=(-2, 0))
    c.form(stav((STANG - 48, 66), (STANG + 48, 66), 6), "#7d9a4e", 1.4, skugga=None)
    lov = [(STANG + r.uniform(-4, 4), r.uniform(28, 222)) for _ in range(64)] + [(r.uniform(STANG - 48, STANG + 48), 66 + r.uniform(-3, 3)) for _ in range(34)]
    for sida in (-1, 1):
        mx, my = STANG + sida * 38, 90
        c.ink([(mx, 68), (mx, 74)], width=1.2, taper=False)
        c.ink(ellipse_points(mx, my, 14, 15, n=30), closed=True, width=6.4, color="blck")
        c.ink(ellipse_points(mx, my, 14, 15, n=30), closed=True, width=4.4, color="#7d9a4e")
        lov += [(mx + 14 * math.cos(a * .42), my + 15 * math.sin(a * .42)) for a in range(15)]
    for i, (x, y) in enumerate(lov):
        a = r.uniform(0, math.tau)
        c.form([(x, y), (x + 5 * math.cos(a) - 2 * math.sin(a), y + 5 * math.sin(a) + 2 * math.cos(a)), (x + 8 * math.cos(a), y + 8 * math.sin(a)),
                (x + 5 * math.cos(a) + 2 * math.sin(a), y + 5 * math.sin(a) - 2 * math.cos(a))], "mossgront" if i % 3 else "#93a356", .7, skugga=None)
    for i, (x, y) in enumerate(lov):
        if i % 6 == 0:
            for k in range(5):
                c.dot(x + 2.3 * math.cos(k * 1.257), y + 2.3 * math.sin(k * 1.257), 1.6, "prastkrage" if i % 12 else "blaklocka", 1)
            c.dot(x, y, 1.3, "smorblomma", 1)
    return c.to_svg()


def _bordet() -> str:
    c = Ikon(626, W, H, fx=.8)
    r = c.rng
    for x in (100, 304):
        c.form(stav((x, 284), (x - 3, 308), 6), "gratt_tra", 1.4, skugga=(-3, 0))
    fall = [(78, FRAMKANT), (326, FRAMKANT)] + [(326 - i * 248 / 10, DUK_NER + (3 if i % 2 else -1)) for i in range(11)]
    c.form(fall, "#efe6d2", 1.5, skugga=None, wet=.5)
    c.form([(88, BORD_Y), (316, BORD_Y), (326, FRAMKANT), (78, FRAMKANT)], "#f7f1e2", 1.5, skugga=None, wet=.4)
    c.ink([(79 + i * 246 / 24, DUK_NER - 8 + (1.2 if i % 2 else -1)) for i in range(25)], width=2.6, color="#48688f", opacity=.85, taper=False)
    for i in range(1, 8):
        x = 78 + i * 31
        c.ink([(x, FRAMKANT + 2), (x + r.uniform(-3, 3), DUK_NER - 12)], width=.9, opacity=.35)
    # Tolv ägg på två fat och sex knäckebröd på en bräda.
    for fx in (134, 270):
        c.form(oval(fx, 244, 25, 5), "#e4ebee", 1.2, skugga=None)
        for i, (dx, dy) in enumerate(((-12, -4), (-4, -4.6), (4, -4.6), (12, -4), (-7, -11), (7, -11))):
            c.form(oval(fx + dx * 1.25, 243 + dy, 5.4, 6.6), "agg" if i % 3 else "#efe3cf", 1.2, skugga=(-2, -2))
    c.form([(176, 246), (178, 242), (228, 242), (230, 246), (228, 249), (178, 249)], "#b98b54", 1.2, skugga=None)
    # Runda kakor med hål i mitten, lutade mot varandra.
    for i in range(6):
        x, y = 184 + i * 7.6, 232.5
        c.form(oval(x, y, 8.6, 11.4, 9), "#c9a066" if i % 2 else "#bd9158", 1.2, skugga=None)
        c.form(oval(x + .6, y - .4, 2.0, 2.7, 9), "#6d4a2c", .8, skugga=None)
        for k in range(8):
            c.dot(x + 5.6 * math.cos(k * .8 + i), y + 7.6 * math.sin(k * .8 + i), .75, "#80592f", 1)
    return c.to_svg()


def _framfor() -> str:
    c = Ikon(627, W, H, fx=.6)
    for _ in range(44):
        _gras(c, c.rng.uniform(0, W), c.rng.uniform(306, 330), c.rng.uniform(7, 14))
    for _ in range(18):
        fx, fy = c.rng.uniform(6, W - 6), c.rng.uniform(300, 326)
        farg = c.rng.choice(["prastkrage", "blaklocka", "klover"])
        for k in range(5):
            c.dot(fx + 2.4 * math.cos(k * 1.257), fy + 2 * math.sin(k * 1.257), 1.7, farg, 1)
        c.dot(fx, fy, 1.3, "smorblomma", 1)
    return c.to_svg()


# ---- Algot spelar ----


def _fiol(c) -> None:
    """Fiolen med halsen i handen och kroppen in mot hakan."""
    c.band([(0, 3), (0, 12)], 3, "#4a3020", 1.0)
    c.form([(-5, 12), (-7, 18), (-4.5, 23), (-8, 30), (-5, 36), (5, 36), (8, 30), (4.5, 23), (7, 18), (5, 12)], "#a8582c", 1.4)
    c.strek([(-1, -2), (-1, 32)], .7, "#f1e2bd", spets=False)
    c.strek([(1, -2), (1, 32)], .7, "#f1e2bd", spets=False)
    c.band([(0, 3), (-1, -6), (2, -9)], 2.6, "#4a3020", 1.0)


def _strake(c) -> None:
    c.band([(0, 6), (0, -44)], 1.5, "#7a4a2c", .8)
    c.strek([(3, 4), (2.4, -42)], .9, "#f1e2bd", spets=False)


def _spelar(p, t: float) -> None:
    from people.rorelser import na_rel, rikta, sta
    sta(p, 8, 2)
    p.vrid("kropp", 2)
    p.vrid("huvud", 9)
    na_rel(p, "B", .86, -.08)
    rikta(p, 82, "andra")
    na_rel(p, "F", .5, .3)
    rikta(p, 24)


def _folket(bild: Image.Image) -> None:
    from people import docka, folk
    from people.docka import Rorelse
    egna = {"slut_spelar": Rorelse(_spelar, 1, verktyg="strake", andra="fiol", vyer=("sida",))}
    gar = {"slut_gar": Rorelse(folk.RIGG.rorelser["holger"]["ga_fri"].rita, 8, verktyg="", vyer=("sida",))}
    with _utklippt(folk.RIGG, {"fiol": _fiol, "strake": _strake}, {"algot": egna, "holger": gar}):
        def stall(figur, vy, rorelse, i, x, fot, skala, spegel):
            docka.satt_ihop(folk.RIGG, figur, vy, rorelse, i, zoom=skala * ZOOM, fot=(x / skala, fot / skala), spegel=spegel, bakgrund=bild)
        # Han som går förbi, bakom staketet.
        stall("s_gubben", "sida", "slut_gar", 2, 326, 200, .74, True)
        bild.alpha_composite(_bilden(_staketet()))
        vila = folk.RIGG.rorelser["pyssling"]["vila_fri"]
        verktyg, vila.verktyg = vila.verktyg, ""
        try:
            for i, (figur, x, fot, skala, spegel) in enumerate(FOLK):
                stall(figur, "fram", "vila_fri", i * 7 % 24, x, fot, skala, spegel)
        finally:
            vila.verktyg = verktyg
        bild.alpha_composite(_bilden(_bordet()))
        stall("t_gubben", "sida", "slut_spelar", 0, 46, 312, 1.0, False)


def _djuren(bild: Image.Image) -> None:
    from animals import djur
    from people import docka
    from people.docka import Rorelse
    with _utklippt(djur.RIGG, {}, {"sixten": {"slut_sitter": Rorelse(_sitter, 1, vyer=("sida",))}}):
        for figur, rorelse, i, x, fot, skala, spegel in (("sixten", "slut_sitter", 0, 346, 308, 1.0, True), ("hona", "vila", 0, 150, 316, .8, False),
                                                        ("hona_brun", "ata", 8, 210, 322, .8, True), ("hona", "ata", 8, 262, 314, .8, False)):
            docka.satt_ihop(djur.RIGG, figur, "sida", rorelse, i, zoom=skala * ZOOM, fot=(x / skala, fot / skala), spegel=spegel, bakgrund=bild)


def bygg(mapp: Path) -> None:
    mapp.mkdir(parents=True, exist_ok=True)
    bild = _bakom()
    _folket(bild)
    kopp = _bilden(_kopp())
    for x in (100, 168, 238, 306):
        bild.alpha_composite(kopp, ((x - 10) * ZOOM, (FRAMKANT - 21) * ZOOM))
    _djuren(bild)
    bild.alpha_composite(_bilden(_framfor()))
    ImageDraw.Draw(bild).rectangle((0, 0, bild.width - 1, bild.height - 1), outline="#2b2119", width=3)
    bild.convert("RGB").save(mapp / "efter_midsommar.png", optimize=True)
    print("  ui/midsommar")
