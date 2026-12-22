"""
Epilogens bild: skördefesten, båda gårdarna vid samma långbord med snåret bakom, och Sixten och Major i samma korg.

    python art/render.py ui.skordefest

    skordefest.png    800 × 400 enheter, 2×

Folket är klippdockorna ur art/people/ och maten är varornas ikoner, så varorna och husen ska vara ritade först.
"""
from __future__ import annotations

import math
from pathlib import Path

from PIL import Image

from goods.pensel import Ikon, oval, stav
from svglib import Canvas, ellipse_points
from ui.slutscen import H, HUS, W, ZOOM, _bilden, _granar, _gras, _hallon, _kopp, _kulle, _yta

VAROR = Path(__file__).resolve().parents[2] / "game" / "art" / "goods"
BORD_Y = 268        # bordsskivans bakre kant
FRAMKANT = 284
DUK_NER = 326

# (figur, x, fot, skala, spegelvänd): de som sitter bakom bordet, från vänster. Pysslingarna står på bänken.
FOLK = [
    ("s_barare", 112, 332, 1.25, False), ("t_bonde", 162, 306, 1.35, False), ("s_kokerska", 214, 332, 1.22, False), ("t_barare", 262, 306, 1.35, True),
    ("t_honsvakterska", 304, 306, 1.35, False), ("t_gubben", 362, 334, 1.34, False), ("s_gubben", 442, 336, 1.32, True), ("t_kokerska", 500, 306, 1.35, True),
    ("s_ladugardspiga", 548, 332, 1.22, True), ("t_barare_3", 598, 306, 1.35, True), ("s_bonde", 646, 332, 1.25, True), ("t_smed", 694, 306, 1.35, True),
]
MAT = [("kaffe", 402, 40), ("pannkakor", 318, 38), ("pannkakor", 474, 38), ("sylt", 362, 27), ("sylt", 520, 27), ("knackebrod", 236, 34), ("korv", 560, 34),
       ("agg", 442, 26), ("svagdricka", 186, 30), ("agg", 280, 26), ("svagdricka", 616, 30), ("knackebrod", 660, 32), ("abborre", 140, 32)]
KOPPAR = [120, 166, 212, 258, 300, 342, 384, 424, 462, 500, 544, 588, 640, 688]


def _bakgrund() -> Image.Image:
    c = Canvas(W, H, seed=2009, fx=1.5)
    c.raw('<defs><linearGradient id="kvall" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#a9b9bd"/><stop offset=".5" stop-color="#e4cfa6"/>'
          f'<stop offset="1" stop-color="#f0bd7c"/></linearGradient></defs><rect width="{W}" height="190" fill="url(#kvall)"/>')
    for x, y, s in ((150, 44, 1.2), (420, 26, 1.0), (660, 56, 1.3)):
        for dx, dy, rx, ry in ((-30, 3, 26, 5), (4, -3, 38, 7), (40, 4, 24, 4)):
            c.wash(ellipse_points(x + dx * s, y + dy * s, rx * s, ry * s), "#f7dfb4", opacity=.8, wet=.9, solid=False)
    _granar(c, 170)
    _kulle(c, 178, 9, "#b3b36e", .4)
    bild = _bilden(c.to_svg())
    for namn, x, y, bredd in (("stugan_torpet", 24, 226, 96), ("mangardsbyggnaden_storgarden", 676, 226, 118)):
        hus = Image.open(HUS / f"{namn}.png").convert("RGBA")
        hus = hus.crop(hus.getbbox())
        hus = hus.resize((bredd * ZOOM, round(hus.height * bredd * ZOOM / hus.width)), Image.Resampling.LANCZOS)
        dis = Image.new("RGBA", hus.size, "#efcf98")
        dis.putalpha(hus.getchannel("A").point(lambda a: int(a * .22)))
        hus.alpha_composite(dis)
        bild.alpha_composite(hus, (x * ZOOM, y * ZOOM - hus.height))

    c = Ikon(78, W, H, fx=.9)
    _kulle(c, 232, 5, "#9fab5f", 2.4)
    _hallon(c, 744, 836, 306)
    # Lyktorna på ett snöre mellan två störar.
    for x in (74, 732):
        c.form(stav((x, 300), (x + 2, 88), 6, 5), "gratt_tra", 1.5, skugga=(-2, 0))
    lina = [(76, 92), (190, 124), (300, 134), (404, 136), (510, 133), (620, 122), (734, 92)]
    c.ink(lina, width=1.3, taper=False)
    for i, (x, y) in enumerate(((132, 109), (190, 124), (246, 131), (300, 134), (352, 136), (404, 136), (458, 135), (510, 133), (566, 129), (620, 122), (678, 109))):
        farg = ("#c8472f", "#e3b04a", "#7d9a5a", "#5d7ea6")[i % 4]
        c.line((x, y), (x, y + 6), width=1)
        c.form(oval(x, y + 16, 9.5, 10.5), farg, 1.5, skugga=(-3, -2), djup=.25)
        for d in (-4, 0, 4):
            c.ink([(x + d, y + 7), (x + d * 1.5, y + 16), (x + d, y + 25)], width=.7, opacity=.5)
        c.form([(x - 4, y + 4), (x + 4, y + 4), (x + 4, y + 7), (x - 4, y + 7)], "#5a4a3b", 1.0, skugga=None)
    bild.alpha_composite(_bilden(c.to_svg()))
    return bild


def _folket(bild: Image.Image) -> None:
    from people import docka, folk
    zoom, enstaka = docka.ZOOM, folk.RIGG._enstaka
    docka.ZOOM, folk.RIGG._enstaka = 4, {"skugga": (Image.new("RGBA", (1, 1)), 0, 0)}
    # Ingen har med sig något till bordet: samma rörelse utan verktyg.
    vila = [(ror, ror["vila_fri"].verktyg) for ror in folk.RIGG.rorelser.values()]
    for ror, _ in vila:
        ror["vila_fri"].verktyg = ""
    try:
        for i, (figur, x, fot, skala, spegel) in enumerate(FOLK):
            docka.satt_ihop(folk.RIGG, figur, "fram", "vila_fri", i * 5 % 24, zoom=skala * ZOOM, fot=(x / skala, fot / skala), spegel=spegel, bakgrund=bild)
    finally:
        docka.ZOOM, folk.RIGG._enstaka = zoom, enstaka
        for ror, verktyg in vila:
            ror["vila_fri"].verktyg = verktyg


def _bordet() -> str:
    c = Ikon(79, W, H, fx=.9)
    r = c.rng
    # Gräset framför, så att bordsbenen står i det.
    _yta(c, [(x, 322 + 3 * math.sin(x / 47)) for x in range(-20, W + 21, 20)] + [(W + 20, H + 20), (-20, H + 20)], "#98a758")
    for x in (118, 300, 500, 684):
        c.form(stav((x, 318), (x - 5, 352), 7), "gratt_tra", 1.5, skugga=(-3, 0))
    # Duken: skivan sedd lite ovanifrån och fallet framåt, med veck och en röd bård.
    skiva = [(88, BORD_Y), (714, BORD_Y), (730, FRAMKANT), (72, FRAMKANT)]
    fall = [(72, FRAMKANT)] + [(730, FRAMKANT)] + [(730 - i * 658 / 14, DUK_NER + (4 if i % 2 else -1)) for i in range(15)]
    c.form(fall, "#efe6d2", 1.7, skugga=None, wet=.5)
    c.form(skiva, "#f7f1e2", 1.7, skugga=None, wet=.4)
    c.ink([(72 + i * 658 / 40, DUK_NER - 9 + (1.5 if i % 2 else -1)) for i in range(41)], width=3, color="#a8402c", opacity=.85, taper=False)
    for i in range(1, 14):
        x = 72 + i * 47
        c.ink([(x, FRAMKANT + 2), (x + r.uniform(-3, 3), DUK_NER - 13)], width=1.0, opacity=.35)
    return c.to_svg()


def _korgen() -> str:
    """Korgen i gräset. Två huvuden på samma kant, en randig svans och en brun rygg."""
    c = Ikon(80, W, H, fx=.7)
    x, y = 402, 372
    c.raw(f'<ellipse cx="{x + 4}" cy="{y + 14}" rx="66" ry="9" fill="#3a3a20" opacity=".35"/>')
    c.form(oval(x, y - 10, 58, 15), "#7a5a38", 1.8, skugga=None)
    # Filten och ryggarna.
    c.form(oval(x, y - 13, 52, 13), "#8c9aa0", 1.4, skugga=None)
    c.form([(x + 2, y - 10), (x + 8, y - 27), (x + 26, y - 33), (x + 44, y - 26), (x + 51, y - 10), (x + 26, y - 5)], "hund_brun", 1.8, skugga=(-6, -3), djup=.3)
    c.form([(x - 50, y - 9), (x - 45, y - 24), (x - 27, y - 31), (x - 8, y - 25), (x + 2, y - 9), (x - 24, y - 4)], "katt_gra", 1.8, skugga=(-6, -3), djup=.25)
    for dx in (-38, -30, -22):
        c.ink([(x + dx, y - 28 + abs(dx + 30) * .2), (x + dx + 3, y - 19)], width=2.4, color="katt_rand", opacity=.85)
    # Major: hängande öra, nosen på korgkanten.
    c.form(oval(x + 17, y - 14, 14, 9.5, 8), "hund_brun", 1.8, skugga=(-3, -2), djup=.2)
    c.form(oval(x + 7, y - 10, 7.5, 5.4), "#e9dcc2", 1.4, skugga=None)
    c.dot(x + 1.5, y - 11.5, 2.4, "nos", 1)
    c.form([(x + 20, y - 23), (x + 31, y - 21), (x + 33, y - 9), (x + 26, y - 5), (x + 21, y - 12)], "hund_mork", 1.6, skugga=None)
    c.ink([(x + 11, y - 17), (x + 14, y - 15.5), (x + 17, y - 16.5)], width=1.4, taper=False)
    # Sixten: öronen, ränderna i pannan, halsduken.
    c.form([(x - 27, y - 21), (x - 25, y - 31), (x - 18, y - 24)], "katt_gra", 1.5, skugga=None)
    c.form([(x - 13, y - 24), (x - 6, y - 30), (x - 5, y - 20)], "katt_gra", 1.5, skugga=None)
    c.form(oval(x - 16, y - 15, 13, 10), "katt_gra", 1.8, skugga=(-3, -2), djup=.18)
    c.form(oval(x - 14, y - 10, 7, 4.4), "katt_vit", 1.2, skugga=None)
    c.dot(x - 14, y - 12.6, 1.6, "#b86a5c", 1)
    for dx in (-19, -16, -13):
        c.ink([(x + dx, y - 24), (x + dx, y - 19.5)], width=1.6, color="katt_rand")
    for a, b in ((-25, -19.5), (-11, -5.5)):
        c.ink([(x + a, y - 16), (x + (a + b) / 2, y - 14.2), (x + b, y - 16)], width=1.4, taper=False)
    c.form([(x - 31, y - 9), (x - 6, y - 5), (x - 4, y - 1), (x - 30, y - 3)], "mossgront", 1.4, skugga=None)
    # Korgens framsida ligger över dem.
    fram = [(x - 59, y - 9), (x - 30, y - 2), (x, y), (x + 30, y - 2), (x + 59, y - 9), (x + 51, y + 14), (x, y + 20), (x - 51, y + 14)]
    c.form(fram, "#b98b54", 1.9, skugga=(-5, -6), djup=.3)
    klipp = c.klipp(fram)
    c.raw(f'<g clip-path="url(#{klipp})">')
    for i in range(-10, 11):
        c.ink([(x + i * 6, y - 12), (x + i * 5.4, y + 22)], width=1.0, opacity=.55)
    for rad in (4, 10, 15):
        c.ink([(x - 60, y - 9 + rad), (x, y + rad), (x + 60, y - 9 + rad)], width=1.3, opacity=.6)
    c.raw("</g>")
    c.ink([(x - 59, y - 9), (x - 30, y - 2), (x, y), (x + 30, y - 2), (x + 59, y - 9)], width=4.4, color="#8d6538", taper=False)
    # Svansen hänger ut.
    c.streck([(x - 47, y - 11), (x - 63, y - 6), (x - 68, y + 5), (x - 62, y + 11)], 7.5, spets=False)
    c.streck([(x - 47, y - 11), (x - 63, y - 6), (x - 68, y + 5), (x - 62, y + 11)], 4.8, "katt_gra", spets=False)
    for p, q in (((x - 65, y - 4), (x - 60, y - 7)), ((x - 70, y + 2), (x - 65, y + 1)), ((x - 69, y + 8), (x - 64, y + 6))):
        c.line(p, q, width=1.8, color="katt_rand")
    for i in range(70):
        gx = i * W / 70 + c.rng.uniform(-5, 5)
        gy = c.rng.uniform(394, 402) if abs(gx - x) < 76 else c.rng.uniform(356, 400)
        _gras(c, gx, gy, c.rng.uniform(9, 17))
    for _ in range(20):
        fx, fy = c.rng.uniform(8, W - 8), c.rng.uniform(362, 394)
        if abs(fx - x) < 84:
            continue
        for k in range(5):
            a = k * 1.257
            c.dot(fx + 2.6 * math.cos(a), fy + 2.2 * math.sin(a), 1.8, "prastkrage", 1)
        c.dot(fx, fy, 1.5, "smorblomma", 1)
    return c.to_svg()


def bygg(mapp: Path) -> None:
    mapp.mkdir(parents=True, exist_ok=True)
    bild = _bakgrund()
    _folket(bild)
    bild.alpha_composite(_bilden(_bordet()))
    kopp = _bilden(_kopp())
    for x in KOPPAR:
        bild.alpha_composite(kopp, (x * ZOOM, (FRAMKANT - 20) * ZOOM))
    for vara, x, storlek in MAT:
        ikon = Image.open(VAROR / f"{vara}.png").convert("RGBA").resize((storlek * ZOOM, storlek * ZOOM), Image.Resampling.LANCZOS)
        bild.alpha_composite(ikon, (round((x - storlek / 2) * ZOOM), round((BORD_Y + 11 - storlek) * ZOOM)))
    bild.alpha_composite(_bilden(_korgen()))
    bild.convert("RGB").save(mapp / "skordefest.png", optimize=True)
    print("  ui/skordefest")
