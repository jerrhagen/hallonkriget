"""
Kampanjens kartbord: köksbordet, kartan över gårdarna, kaffekoppen, knappnålen och träfigurerna, sett uppifrån.

    python art/render.py ui.kartbord

Skriver till game/art/ui/, allt i 2× (en enhet i gränssnittet är två bildpunkter):

    kartbord_bord.png        bordsskivan, 640 × 720 enheter, upprepar sig i sidled
    kartbord_karta.png       kartan, 820 × 640 enheter med skugga runt om. Pappret börjar i PAPPER
    kartbord_kopp.png        kaffekoppen, 170 × 170
    kartbord_penna.png       en snickarpenna, 190 × 60
    kartbord_nal.png         knappnålen, 40 × 44, med spetsen i NAL
    kartbord_torpet.png      träfigurerna, 54 × 76, med foten i FOT
    kartbord_storgarden.png
    papper_dagbok.png        det som ligger på bordet efter ett uppdrag, 480 × 330: en sida ur Sixtens dagbok,
    papper_brev.png          ett brev och ett urklipp. Dagbokens första linje och radavståndet står i kartbord.json
    papper_tidning.png
    kartbord.json            måtten ovan

Husen på kartan är spelets egna bilder, så husen ska vara ritade först. Var nålarna sitter står i uppdragens
filer (pin), i tusendelar av pappret, så ortsnamn och kullar här ska stämma med dem.
"""
from __future__ import annotations

import json
import math
from pathlib import Path

from PIL import Image

from goods.pensel import Ikon, blanda, ljus, oval, stav
from svglib import Canvas, densify, ellipse_points, smooth_path

ZOOM = 2
HUS = Path(__file__).resolve().parents[2] / "game" / "art" / "buildings"

BORD = (640, 720)
KARTA = (820, 640)
PAPPER = (14, 12, 786, 606)     # x, y, bredd och höjd för pappret i kartbilden
NAL = (12, 38)
FOT = (27, 68)

BLACK = "#4a3a2c"               # kartans bläck är brunare än spelets
PAPP = "#eadcb8"


def _bilden(svg: str) -> Image.Image:
    from render import render
    return render(svg, ZOOM)


# ---- Bordet ----------------------------------------------------------------------------------

def _bord() -> str:
    """Skurna furuplankor som ligger på längden, med ådring, kvistar och några märken efter knivar och koppar."""
    w, h = BORD
    c = Canvas(w, h, seed=31, fx=1.4)
    c.raw(f'<rect width="{w}" height="{h}" fill="#b98f5e"/>')
    r = c.rng
    rad = [0, 118, 246, 351, 487, 604, 720]
    with c.tiled(w, h * 3):
        for i in range(len(rad) - 1):
            y0, y1 = rad[i], rad[i + 1]
            ton = ["#bd9462", "#b48958", "#c29a69", "#b78d5b", "#ae8453", "#bb925f"][i]
            c.raw(f'<rect x="-2" y="{y0}" width="{w + 4}" height="{y1 - y0}" fill="{ton}"/>')
            # Ådringen: långa linjer som böjer av runt kvistarna. Samma höjd i båda ändar, så att skarven inte syns.
            kvistar = [(r.uniform(60, w - 60), r.uniform(y0 + 26, y1 - 26), r.uniform(5, 9)) for _ in range(r.choice([1, 1, 2]))]
            y = y0 + 5.0
            while y < y1 - 3:
                pts = []
                fas = r.uniform(0, 6.28)
                for k in range(0, 33):
                    x = k * w / 32
                    dy = 2.2 * math.sin(x / w * 2 * math.pi + fas) - 2.2 * math.sin(fas)
                    for kx, ky, kr in kvistar:
                        avst = (y - ky) or .1
                        kraft = math.exp(-((x - kx) / (kr * 4.5)) ** 2) * math.exp(-(avst / (kr * 3)) ** 2)
                        dy += math.copysign(kr * 1.5, avst) * kraft
                    pts.append((x, y + dy))
                c.ink(pts, width=r.choice([.7, .9, 1.3]), color=r.choice(["#8a6238", "#94693d", "#a67a4a"]), opacity=r.uniform(.28, .55), amp=.5, taper=False, jitter=.7)
                y += r.uniform(5, 11)
            for kx, ky, kr in kvistar:
                for s, f in ((1.0, "#8a5c33"), (.6, "#6d4526")):
                    c.wash(ellipse_points(kx, ky, kr * s * 1.3, kr * s), f, opacity=.8, wet=.4, solid=False)
                c.ink(ellipse_points(kx, ky, kr * 1.3, kr), closed=True, width=1, color="#6d4526", opacity=.7)
            # Springan mellan plankorna.
            c.ink([(k * w / 16, y0 + .8 * math.sin(k * math.pi / 8 * 3)) for k in range(17)], width=3.2, color="#4d3520", opacity=.85, amp=.4, taper=False)
            c.ink([(k * w / 16, y0 + 3.4 + .8 * math.sin(k * math.pi / 8 * 3)) for k in range(17)], width=1.1, color="#d9b887", opacity=.6, amp=.3, taper=False)
        for x, y, l, a in ((92, 300, 34, .3), (110, 306, 22, .42), (470, 560, 40, -.2), (380, 70, 26, .1)):
            c.line((x, y), (x + l * math.cos(a), y + l * math.sin(a)), width=1.1, color="#7a5530", opacity=.6)
    return c.to_svg()


# ---- Kartan ----------------------------------------------------------------------------------

def _p(x: float, y: float) -> tuple[float, float]:
    """Från tusendelar av pappret till bilden."""
    x0, y0, w, h = PAPPER
    return x0 + x * w / 1000, y0 + y * h / 1000


def _yta(c: Canvas, pts: list, farg: str, opacity: float = .55, kontur: float = 0) -> None:
    c.wash(pts, farg, opacity=opacity, wet=1.1, grain=.8, solid=False, offset=.6)
    if kontur:
        c.ink(pts, closed=True, width=kontur, color=BLACK, opacity=.75)


def _gran(c: Canvas, x: float, y: float, h: float) -> None:
    pts = [(x - h * .3, y), (x - h * .12, y - h * .45), (x - h * .2, y - h * .42), (x, y - h), (x + h * .2, y - h * .42), (x + h * .12, y - h * .45), (x + h * .3, y)]
    c.wash(pts, "#6f8a5c", opacity=.8, wet=.4, solid=False, offset=.2)
    c.ink(pts, closed=True, width=.9, color=BLACK, opacity=.85)
    c.line((x, y), (x, y + h * .14), width=1.0, color=BLACK)


def _skog(c: Canvas, mitt: tuple[float, float], rx: float, ry: float, antal: int) -> None:
    r = c.rng
    cx, cy = _p(*mitt)
    _yta(c, ellipse_points(cx, cy, rx, ry), "#9bb07c", .45)
    trad = []
    for _ in range(antal * 6):
        a, d = r.uniform(0, 2 * math.pi), math.sqrt(r.random()) * .92
        x, y = cx + rx * d * math.cos(a), cy + ry * d * math.sin(a)
        if all(math.hypot(x - tx, (y - ty) * 1.5) > 13 for tx, ty in trad):
            trad.append((x, y))
        if len(trad) >= antal:
            break
    for x, y in sorted(trad, key=lambda t: t[1]):
        _gran(c, x, y + 5, r.uniform(14, 20))


def _aker(c: Canvas, horn: list[tuple[float, float]], farg: str, vinkel: float, tat: float = 7) -> None:
    pts = [_p(*h) for h in horn]
    _yta(c, pts, farg, .5, 1.1)
    c.hatch(pts, spacing=tat, angle=vinkel, width=.7, color=BLACK, opacity=.32)


def _vag(c: Canvas, punkter: list[tuple[float, float]], bredd: float) -> None:
    from svglib import wobble
    pts = [_p(*p) for p in punkter]
    d = smooth_path(pts, False)
    c.raw(f'<path d="{d}" fill="none" stroke="{BLACK}" stroke-width="{bredd + 2.2}" stroke-linecap="butt" opacity=".75"/>')
    c.raw(f'<path d="{d}" fill="none" stroke="#e6cf9c" stroke-width="{bredd}" stroke-linecap="butt"/>')


def _sten(c: Canvas, x: float, y: float, s: float) -> None:
    pts = [(x - s, y), (x - s * .7, y - s * .8), (x + s * .1, y - s), (x + s * .9, y - s * .5), (x + s, y + s * .1), (x + s * .3, y + s * .4), (x - s * .6, y + s * .35)]
    c.wash(pts, "#a7a196", wet=.4, solid=False, offset=.2)
    c.ink(pts, closed=True, width=1.0, color=BLACK)


def _kyrka(c: Canvas, x: float, y: float) -> None:
    kropp = [(x - 8, y), (x - 8, y - 17), (x + 30, y - 17), (x + 30, y)]
    tak = [(x - 10, y - 16), (x - 4, y - 29), (x + 26, y - 29), (x + 32, y - 16)]
    torn = [(x - 24, y), (x - 24, y - 36), (x - 8, y - 36), (x - 8, y)]
    spira = [(x - 26, y - 35), (x - 16, y - 66), (x - 6, y - 35)]
    for pts, farg in ((kropp, "#f3ead6"), (tak, "#8d8a84"), (torn, "#f3ead6"), (spira, "#77787a")):
        c.wash(pts, farg, wet=.4, offset=.2)
        c.ink(pts, closed=True, width=1.2, color=BLACK)
    c.line((x - 16, y - 66), (x - 16, y - 75), width=1.2, color=BLACK)
    c.line((x - 19, y - 71), (x - 13, y - 71), width=1.2, color=BLACK)
    for fx in (0, 10, 20):
        c.raw(f'<path d="M{x + fx - 2},{y - 4} v-6 a2.5,3 0 0 1 5,0 v6 z" fill="{BLACK}" opacity=".7"/>')


def _papper(c: Canvas) -> list[tuple[float, float]]:
    x0, y0, w, h = PAPPER
    kant = [(x0 + 3, y0 + 2), (x0 + w * .5, y0), (x0 + w - 2, y0 + 3), (x0 + w, y0 + h * .5), (x0 + w - 3, y0 + h - 1), (x0 + w * .48, y0 + h), (x0 + 1, y0 + h - 3), (x0, y0 + h * .5)]
    # Pappret ligger på bordet: skuggan är ett par streck nere till höger, ingen dimma.
    c.raw(f'<path d="{smooth_path(densify([(x + 5, y + 6) for x, y in kant], True, 14), True)}" fill="#3a2818" opacity=".38"/>')
    c.raw(f'<path d="{smooth_path(densify(kant, True, 14), True)}" fill="{PAPP}"/>')
    c.wash(kant, "#dcc794", opacity=.5, wet=1.2, grain=.7, solid=False, offset=.2)
    c.ink(kant, closed=True, width=1.5, color=BLACK)
    return kant


def _karta() -> Image.Image:
    w, h = KARTA
    c = Ikon(1889, w, h, fx=1.0)
    r = c.rng
    kant = _papper(c)
    klipp = c.klipp(kant)
    c.raw(f'<g clip-path="url(#{klipp})">')

    # Marken: skiftena i lavyr, sjön, vägen.
    _aker(c, [(95, 300), (290, 285), (300, 400), (110, 420)], "#c9c877", .5)
    _aker(c, [(70, 640), (190, 650), (180, 760), (60, 740)], "#d9bf6d", -.9)
    _aker(c, [(330, 560), (440, 575), (430, 680), (320, 670)], "#d9bf6d", .15, 6)
    _aker(c, [(620, 160), (800, 140), (810, 290), (640, 310)], "#bccb86", -.4, 9)
    _aker(c, [(640, 430), (760, 420), (770, 520), (650, 530)], "#d9bf6d", .7, 6)
    _aker(c, [(900, 420), (985, 415), (985, 560), (905, 560)], "#c9c877", -.6)
    _aker(c, [(610, 800), (760, 780), (780, 930), (630, 940)], "#bccb86", .3, 9)
    sjo = [_p(*p) for p in ((428, 836), (462, 812), (505, 806), (540, 822), (562, 858), (556, 905), (528, 942), (482, 962), (440, 950), (410, 918), (406, 872))]
    _yta(c, sjo, "vatten", .85, 1.4)
    for i in range(1, 4):
        cx, cy = _p(485, 880)
        c.ink([(cx + (x - cx) * (1 - i * .16), cy + (y - cy) * (1 - i * .18)) for x, y in sjo], closed=True, width=.8, color="vatten_mork", opacity=.6)
    _vag(c, [(-40, 800), (120, 790), (300, 800), (440, 770), (600, 735), (780, 640), (900, 640), (1050, 660)], 8)
    _vag(c, [(205, 610), (215, 700), (250, 795)], 4)
    _vag(c, [(845, 420), (830, 530), (800, 636)], 4)
    _vag(c, [(205, 610), (320, 520), (430, 400), (430, 330)], 3)

    # Tomtgränsen från laga skiftet, streckad, rakt genom snåret.
    grans = [_p(*p) for p in ((560, -20), (545, 150), (530, 330), (515, 500), (520, 700), (560, 1020))]
    c.raw(f'<path d="{smooth_path(grans, False)}" fill="none" stroke="#8a2f20" stroke-width="2.4" stroke-dasharray="12 6 2 6" opacity=".85"/>')

    # Höjden i norr med höjdstreck.
    cx, cy = _p(380, 170)
    for i in range(26):
        a = i / 26 * 2 * math.pi
        for d0, d1 in ((44, 56), (24, 34)):
            c.line((cx + 1.5 * d0 * math.cos(a), cy + .72 * d0 * math.sin(a)), (cx + 1.5 * d1 * math.cos(a), cy + .72 * d1 * math.sin(a)), width=.9, color=BLACK, opacity=.6)
    _skog(c, (120, 130), 86, 56, 24)
    _skog(c, (40, 480), 38, 82, 14)
    _skog(c, (720, 60), 100, 26, 16)
    _skog(c, (945, 120), 40, 60, 12)
    _skog(c, (900, 860), 78, 48, 20)
    _skog(c, (300, 930), 70, 28, 11)
    for x, y, s in ((405, 335, 8), (430, 320, 10), (455, 340, 8), (418, 362, 9), (446, 366, 7), (470, 318, 6), (395, 308, 6)):
        _sten(c, *_p(x, y), s)
    # Skrothögen: ett hjul, en spis och resten.
    sx, sy = _p(585, 655)
    c.ink(ellipse_points(sx - 13, sy - 2, 9, 9), closed=True, width=1.6, color=BLACK)
    for i in range(6):
        a = i * math.pi / 3
        c.line((sx - 13, sy - 2), (sx - 13 + 8 * math.cos(a), sy - 2 + 8 * math.sin(a)), width=.8, color=BLACK)
    for pts, farg in (([(sx - 2, sy + 7), (sx, sy - 11), (sx + 14, sy - 12), (sx + 15, sy + 7)], "rost"), ([(sx - 20, sy + 10), (sx - 6, sy + 3), (sx + 22, sy + 9), (sx + 24, sy + 13), (sx - 20, sy + 14)], "#9a8f86")):
        c.wash(pts, farg, wet=.5, solid=False)
        c.ink(pts, closed=True, width=1.2, color=BLACK)
    c.line((sx + 5, sy - 12), (sx + 6, sy - 21), width=2.4, color=BLACK)
    # Hallonsnåret, det enda på kartan som är ifyllt i färg.
    hx, hy = _p(515, 500)
    _yta(c, ellipse_points(hx, hy, 34, 22), "#7f9a4e", .8)
    for _ in range(34):
        a, d = r.uniform(0, 2 * math.pi), math.sqrt(r.random())
        x, y = hx + 31 * d * math.cos(a), hy + 19 * d * math.sin(a)
        c.ink([(x - 3, y + 2), (x, y - 3), (x + 3, y + 2)], width=.9, color=BLACK, opacity=.7)
    for _ in range(20):
        a, d = r.uniform(0, 2 * math.pi), math.sqrt(r.random())
        c.dot(hx + 29 * d * math.cos(a), hy + 17 * d * math.sin(a), 2.5, "hallon", 1)
    _kyrka(c, *_p(345, 775))
    c.raw("</g>")
    bild = _bilden(c.to_svg())

    # Gårdarna: spelets egna hus, små och lite blekta, som om de var tecknade på pappret.
    for namn, x, y, bredd in (("stugan_torpet", 195, 600, 74), ("honshuset_torpet", 118, 592, 40), ("vedboden_torpet", 268, 590, 26), ("kvarnen_torpet", 300, 505, 38),
                              ("mangardsbyggnaden_storgarden", 850, 425, 92), ("ladugarden_storgarden", 945, 400, 66), ("boden_storgarden", 772, 398, 44),
                              ("mjolkpallen_storgarden", 822, 628, 24), ("lanthandeln_storgarden", 455, 748, 44)):
        hus = Image.open(HUS / f"{namn}.png").convert("RGBA")
        hus = hus.crop(hus.getbbox())
        hus = hus.resize((bredd * ZOOM, round(hus.height * bredd * ZOOM / hus.width)), Image.Resampling.LANCZOS)
        papper = Image.new("RGBA", hus.size, PAPP)
        papper.putalpha(hus.getchannel("A").point(lambda a: int(a * .24)))
        hus.alpha_composite(papper)
        px, py = _p(x, y)
        bild.alpha_composite(hus, (round(px * ZOOM - hus.width / 2), round(py * ZOOM - hus.height)))

    # Ramen, kompassen, vecken och ringen efter koppen ligger överst.
    c = Ikon(1890, w, h, fx=1.0)
    x0, y0, pw, ph = PAPPER
    for m, b in ((15, 1.8), (20, .8)):
        c.ink([(x0 + m, y0 + m), (x0 + pw - m, y0 + m), (x0 + pw - m, y0 + ph - m), (x0 + m, y0 + ph - m)], closed=True, width=b, color=BLACK, amp=.4)
    kx, ky = _p(930, 725)
    for i in range(8):
        a = i * math.pi / 4 - math.pi / 2
        lang = 25 if i % 2 == 0 else 13
        spets = (kx + lang * math.cos(a), ky + lang * math.sin(a))
        sida = [(kx + 5 * math.cos(a + s), ky + 5 * math.sin(a + s)) for s in (-.8, .8)]
        c.raw(f'<path d="M{kx},{ky} L{sida[0][0]:.1f},{sida[0][1]:.1f} L{spets[0]:.1f},{spets[1]:.1f} Z" fill="{BLACK}" opacity=".85"/>')
        c.ink([sida[0], spets, sida[1]], width=.9, color=BLACK)
    c.ink(ellipse_points(kx, ky, 17, 17), closed=True, width=.9, color=BLACK, opacity=.7)
    c.ink([(kx - 4, ky - 30), (kx - 4, ky - 38), (kx + 4, ky - 30), (kx + 4, ky - 38)], width=1.5, color=BLACK, taper=False, amp=.2)
    # Vecken: en ljus och en mörk linje bredvid varandra.
    for i in (1, 2, 3):
        x = x0 + pw * i / 4
        c.ink([(x, y0 + 4), (x + 1.5, y0 + ph * .5), (x, y0 + ph - 4)], width=1.6, color="#a98f5f", opacity=.55, taper=False)
        c.ink([(x + 2, y0 + 4), (x + 3.5, y0 + ph * .5), (x + 2, y0 + ph - 4)], width=1.3, color="#fbf5e6", opacity=.6, taper=False)
    y = y0 + ph / 2
    c.ink([(x0 + 4, y), (x0 + pw * .5, y + 1.5), (x0 + pw - 4, y)], width=1.6, color="#a98f5f", opacity=.55, taper=False)
    c.ink([(x0 + 4, y + 2), (x0 + pw * .5, y + 3.5), (x0 + pw - 4, y + 2)], width=1.3, color="#fbf5e6", opacity=.6, taper=False)
    rx, ry = _p(700, 905)
    for rr, o in ((38, .34), (36, .16)):
        c.ink(ellipse_points(rx, ry, rr, rr * .98, n=44), closed=True, width=3 if o > .2 else 1.2, color="#8a5a34", opacity=o, jitter=1.0)
    bild.alpha_composite(_bilden(c.to_svg()))
    return bild


# ---- Sakerna på bordet -----------------------------------------------------------------------

def _kopp() -> str:
    c = Ikon(12, 170, 170, fx=.9)
    c.raw(f'<path d="{smooth_path(oval(91, 93, 72, 71), True)}" fill="#3a2818" opacity=".38"/>')
    c.form(oval(84, 85, 72, 71, n=40), "#f4ecd9", 2.4, skugga=(-8, -8), djup=.16)
    c.ink(oval(84, 85, 65, 64, n=40), closed=True, width=2.6, color="emalj_bla")
    c.ink(oval(84, 85, 46, 45, n=36), closed=True, width=1.1, opacity=.5)
    c.form(stav((120, 66), (146, 50), 12, 10), "#f4ecd9", 2.2, skugga=None)
    c.ink([(122, 66), (142, 54)], width=4, color="#d8ccb2", opacity=.9)
    c.form(oval(82, 84, 41, 40, n=36), "#f7f1e2", 2.4, skugga=(-6, -6), djup=.2)
    c.form(oval(82, 84, 34, 33, n=36), "#5a3620", 1.8, skugga=(7, 7), djup=.4)
    c.ink([(60, 74), (66, 66), (76, 61)], width=3, color="#a87850", opacity=.8)
    # Skeden på fatet.
    c.streck([(28, 118), (62, 139)], 3.4, "#8d918f", spets=False)
    c.form(oval(24, 114, 9, 6, 32), "#b9beba", 1.7, skugga=None)
    return c.to_svg()


def _penna() -> str:
    c = Ikon(7, 190, 60, fx=.8)
    c.raw(f'<path d="{smooth_path(stav((18, 26), (178, 48), 13), True)}" fill="#3a2818" opacity=".35"/>')
    c.form(stav((38, 23), (176, 41), 13), "#a8402c", 2.0, skugga=(0, -5), djup=.35)
    c.ink([(40, 21), (176, 38)], width=1.2, opacity=.5)
    c.form([(38, 16.5), (37, 29.5), (18, 21.5)], "nytt_tra", 1.7, skugga=None)
    c.form([(24, 19), (23.6, 24), (15, 21)], "#33302e", 1.2, skugga=None)
    return c.to_svg()


def _nal() -> str:
    """Nålen lutar åt höger: spetsen i NAL, huvudet uppe till höger och skuggan på pappret."""
    c = Ikon(3, 40, 44, fx=.5)
    x, y = NAL
    c.ink([(x, y), (x + 16, y - 3)], width=2.2, color="#3a2818", opacity=.45, taper=True)
    c.ink([(x, y), (x + 12, y - 20)], width=2.2, color="#4a4a48", taper=False, amp=.1)
    c.form(oval(x + 14, y - 23, 8.6, 8.4), "#b8322a", 1.8, skugga=(-3, -3), djup=.35)
    c.dot(x + 11, y - 26, 2.2, "#f3c9b8", 1)
    return c.to_svg()


def _figur(torp: bool) -> str:
    """En täljd gubbe som en spelpjäs: kropp av trä, målad jacka, och en vante eller en hatt på huvudet."""
    c = Ikon(21 if torp else 22, 54, 76, fx=.5)
    x, y = FOT
    c.raw(f'<path d="{smooth_path(oval(x + 6, y - 1, 17, 6), True)}" fill="#3a2818" opacity=".42"/>')
    c.form(oval(x, y - 1, 14, 5.4), "nytt_tra", 1.7, skugga=None)
    jacka = "#a8402c" if torp else "#6b6f72"
    c.form([(x - 11, y - 3), (x - 9, y - 24), (x - 5, y - 32), (x + 5, y - 32), (x + 9, y - 24), (x + 11, y - 3), (x, y + 1)], jacka, 1.9, skugga=(-5, -2), djup=.35)
    c.ink([(x - .5, y - 30), (x, y - 2)], width=1.1, opacity=.6)
    # Täljspår.
    for dx, y0, y1 in ((-6, -21, -8), (5, -25, -13), (7, -12, -6)):
        c.line((x + dx, y + y0), (x + dx + .8, y + y1), width=.8, color=ljus(jacka, .5), opacity=.8)
    c.form(oval(x, y - 38, 8.4, 8.6), "nytt_tra", 1.8, skugga=(-3, -2), djup=.25)
    c.dot(x - 3, y - 38, 1.1)
    c.dot(x + 3, y - 38, 1.1)
    c.dot(x, y - 35, 1.7, "#c98a5c", 1)
    if torp:
        # Pysslingen: vanten med tummen rakt ut, och ett öra på var sida
        for s in (-1, 1):
            c.form(oval(x + s * 9.6, y - 38, 3.2, 3.4), "nytt_tra", 1.5, skugga=None)
        c.form([(x + 5, y - 50), (x + 10, y - 57), (x + 15, y - 58), (x + 15, y - 53), (x + 8, y - 46)], "#d9a83e", 1.7, skugga=(-2, 0), djup=.3)
        c.form([(x - 9, y - 43), (x - 9.6, y - 54), (x - 5, y - 63), (x + 3, y - 63), (x + 7, y - 54), (x + 9, y - 43), (x, y - 45)], "#d9a83e", 1.8, skugga=(-4, 0), djup=.3)
        c.form([(x - 10, y - 40), (x - 10, y - 46), (x, y - 48), (x + 10, y - 46), (x + 10, y - 40), (x, y - 43)], "#ecd08a", 1.6, skugga=None)
    else:
        c.form(oval(x, y - 43, 15, 4.2), "#4f4a46", 1.7, skugga=None)
        c.form([(x - 8.5, y - 44), (x - 7, y - 54), (x, y - 56), (x + 7, y - 54), (x + 8.5, y - 44)], "#5b5550", 1.8, skugga=(-3, 0), djup=.3)
    return c.to_svg()


# ---- Dagboken, brevet och urklippet -----------------------------------------------------------

ARK = (480, 330)
FORSTA, RAD = 86, 26            # dagbokens linjer


def _ark(c: Ikon, kant: list, farg: str, ton: str) -> str:
    c.raw(f'<path d="{smooth_path(densify([(x + 4, y + 5) for x, y in kant], True, 14), True)}" fill="#3a2818" opacity=".34"/>')
    d = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in densify(kant, True, 10)) + " Z"
    c.raw(f'<path d="{d}" fill="{farg}"/>')
    c.wash(kant, ton, opacity=.45, wet=.6, grain=.5, solid=False, offset=.2)
    c.ink(kant, closed=True, width=1.4)
    return c.klipp(kant)


def _dagboksblad() -> str:
    """En utriven sida: linjer, röd marginal och en fransig kant till vänster."""
    w, h = ARK
    c = Ikon(58, w, h, fx=1.0)
    r = c.rng
    kant = [(12 + r.uniform(-3, 3), y) for y in range(h - 12, 8, -9)] + [(w * .5, 9), (w - 12, 8), (w - 11, h * .5), (w - 13, h - 11), (w * .5, h - 12)]
    klipp = _ark(c, kant, "#fbf5e6", "#efe3c4")
    c.raw(f'<g clip-path="url(#{klipp})">')
    y = FORSTA
    while y < h - 14:
        c.ink([(6, y), (w * .5, y + r.uniform(-.5, .5)), (w - 6, y)], width=.9, color="#8fa3ad", amp=.3, taper=False, opacity=.65)
        y += RAD
    c.ink([(44, 4), (45, h - 6)], width=1.1, color="#b8604f", amp=.4, taper=False, opacity=.65)
    # Ett tassavtryck nere i hörnet.
    x, y = w - 48, h - 44
    c.dot(x, y, 6.4, "#6b5a49", .5)
    for dx, dy in ((-9, -7), (-3.4, -11.5), (3.6, -11.5), (9, -7)):
        c.dot(x + dx, y + dy, 2.9, "#6b5a49", .5)
    c.raw("</g>")
    return c.to_svg()


def _brev() -> str:
    """Ett brevpapper som har varit vikt i fyra."""
    w, h = ARK
    c = Ikon(601, w, h, fx=1.0)
    kant = [(11, 13), (w * .5, 10), (w - 13, 12), (w - 11, h * .5), (w - 14, h - 12), (w * .5, h - 14), (12, h - 11), (13, h * .5)]
    klipp = _ark(c, kant, "#f3ead2", "#e6d6ae")
    c.raw(f'<g clip-path="url(#{klipp})">')
    for a, b in (((w * .5, 0), (w * .5 + 1, h)), ((0, h * .5), (w, h * .5 + 1))):
        c.ink([a, b], width=1.5, color="#b7a077", opacity=.5, taper=False)
        c.ink([(a[0] + 2, a[1] + 2), (b[0] + 2, b[1] + 2)], width=1.2, color="#fffaf0", opacity=.8, taper=False)
    # En pressad blåklocka i hörnet, som avsändaren har lagt med.
    x, y = w - 60, h - 26
    c.ink([(x, y), (x + 10, y - 22), (x + 6, y - 46)], width=1.6, color="mossgront_mork", opacity=.8)
    for bx, by, v in ((x + 4, y - 50, -.5), (x + 20, y - 30, .7)):
        c.ink([(x + 9, y - 26), (bx, by)], width=1.1, color="mossgront_mork", opacity=.7)
        pts = [(bx + px * math.cos(v) - py * math.sin(v), by + px * math.sin(v) + py * math.cos(v)) for px, py in ((-3, 0), (3, 0), (7, 13), (3, 10), (0, 14), (-3, 10), (-7, 13))]
        c.wash(pts, "blaklocka", opacity=.75, wet=.4, solid=False)
        c.ink(pts, closed=True, width=1.0, opacity=.6)
    c.raw("</g>")
    return c.to_svg()


def _urklipp() -> str:
    """Ett urklipp: grått papper, saxens kanter, dubbla linjer och början av annonserna runt omkring."""
    w, h = ARK
    c = Ikon(1958, w, h, fx=1.0)
    r = c.rng
    kant = [(14, 18), (170, 11), (330, 15), (w - 12, 10), (w - 17, 130), (w - 10, 262), (w - 15, h - 14), (300, h - 10), (150, h - 17), (10, h - 12), (16, 220), (11, 110)]
    klipp = _ark(c, kant, "#e9e4d6", "#d8d1bd")
    c.raw(f'<g clip-path="url(#{klipp})">')
    for y, b in ((32, 2.2), (36, .8)):
        c.ink([(30, y), (w - 30, y - 1)], width=b, taper=False, amp=.3)
    c.ink([(30, 76), (w - 30, 76)], width=.9, taper=False, amp=.3)
    # Grannspalten till höger och annonsen under: avklippta, så bara början av raderna syns.
    c.ink([(w - 26, 24), (w - 25, h - 40)], width=.8, taper=False, amp=.3, opacity=.8)
    y = 30.0
    while y < h - 44:
        c.ink([(w - 19, y), (w, y)], width=2.6, color="#8a857a", taper=False, amp=.3, opacity=.55, jitter=.9)
        y += 9 if r.random() > .12 else 17
    c.ink([(20, h - 34), (w - 20, h - 35)], width=1.4, taper=False, amp=.3)
    x = 32.0
    while x < w - 40:
        b = r.uniform(12, 38)
        c.ink([(x, h - 22), (x + b, h - 22)], width=5, color="#6f6a60", taper=False, amp=.4, opacity=.6, jitter=.8)
        x += b + 8
    c.raw("</g>")
    return c.to_svg()


def bygg(mapp: Path) -> None:
    mapp.mkdir(parents=True, exist_ok=True)
    _bilden(_bord()).convert("RGB").save(mapp / "kartbord_bord.png", optimize=True)
    _karta().save(mapp / "kartbord_karta.png", optimize=True)
    for namn, svg in (("kopp", _kopp()), ("penna", _penna()), ("nal", _nal()), ("torpet", _figur(True)), ("storgarden", _figur(False))):
        _bilden(svg).save(mapp / f"kartbord_{namn}.png", optimize=True)
    for namn, svg in (("dagbok", _dagboksblad()), ("brev", _brev()), ("tidning", _urklipp())):
        _bilden(svg).save(mapp / f"papper_{namn}.png", optimize=True)
    data = {"ark": list(ARK), "forsta_raden": FORSTA, "radavstand": RAD, "bord": list(BORD), "karta": list(KARTA), "papper": list(PAPPER), "nal": list(NAL), "fot": list(FOT)}
    (mapp / "kartbord.json").write_text(json.dumps(data) + "\n", encoding="utf-8", newline="\n")
    print("  ui/kartbord")
