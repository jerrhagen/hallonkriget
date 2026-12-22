"""
Slutscenen: gärdsgården mellan gårdarna, hallonsnåret bakom den och gubbarna på var sin sten.

    python art/render.py ui.slutscen

Skriver till game/art/ui/, allt i 2× (en enhet i gränssnittet är två bildpunkter):

    slutscen.png          bakgrunden, 800 × 400 enheter
    slutscen_algot.png    sex bilder bredvid varandra: håller koppen, lyfter den, dricker
    slutscen_holger.png   likadant, vänd åt vänster
    slutscen_kopp.png     en kopp. Spelet ställer ut en för varje soldat som vinnaren har kvar
    slutscen.json         var gubbarna sitter och var kopparna står, i den ordning de fylls på

Gubbarna är klippdockorna ur art/people/, ritade större än i spelets ark.
"""
from __future__ import annotations

import json
import math
from pathlib import Path

from PIL import Image

from goods.pensel import Ikon, blanda, ljus, oval
from svglib import Canvas, densify, ellipse_points, smooth_path

W, H = 800, 400
ZOOM = 2
HUS = Path(__file__).resolve().parents[2] / "game" / "art" / "buildings"

MUR = 292            # murens ovansida, där kopparna står
FOT = 352            # där muren möter gräset
SKALA = 1.62         # gubbarna, mot klippdockans egna mått
ALGOT = (182, 262)   # där de sitter
HOLGER = (622, 262)
RUTA = (200, 240)    # en bild i gubbarnas ark, i enheter, med sätet i SATE
SATE = (70, 200)
BILDER = (0, 10, 11, 12, 14, 18)


def _bilden(svg: str, zoom: float = ZOOM) -> Image.Image:
    from render import render
    return render(svg, zoom)


def _yta(c: Canvas, pts: list, farg: str, wet: float = .8, grain: float = .8, botten: float = .25) -> None:
    """Akvarell på en botten i samma färg, så att papperet inte lyser i kanterna på stora ytor."""
    c.raw(f'<path d="{smooth_path(densify(pts, True, 9), True)}" fill="{ljus(farg, botten)}"/>')
    c.wash(pts, farg, wet=wet, grain=grain, solid=False, offset=.4)


def _kulle(c: Canvas, y: float, buk: float, farg: str, fas: float, ner: float = H, kontur: float = 0.8) -> None:
    topp = [(x, y - buk * math.sin(x / W * 3.0 + fas) - 3 * math.sin(x / 41 + fas * 3)) for x in range(-20, W + 21, 20)]
    _yta(c, topp + [(W + 20, ner), (-20, ner)], farg)
    if kontur:
        c.ink(topp, width=kontur, opacity=0.55)


def _granar(c: Canvas, y0: float) -> None:
    """Skogsbrynet långt bort: toppar i två toner, tätt."""
    r = c.rng
    for ton, dy, farg in ((0, -7, "#8fa08a"), (1, 0, "#728a6a")):
        x = -14.0
        while x < W + 14:
            h = r.uniform(20, 40)
            b = h * r.uniform(.24, .32)
            y = y0 + dy - 9 * math.sin(x / W * 3.0 + .4)
            pts = [(x - b, y + 8), (x - b * .55, y - h * .35), (x - b * .62, y - h * .33), (x, y - h),
                   (x + b * .6, y - h * .35), (x + b * .5, y - h * .36), (x + b, y + 8)]
            _yta(c, pts, farg, .5, .6, .1)
            if ton:
                c.ink(pts, width=.7, opacity=.5)
            x += b * r.uniform(1.0, 1.7)


def _sten(c: Canvas, cx: float, cy: float, rx: float, ry: float, farg: str, ink: float = 1.5, kant: float = .18) -> None:
    """En fältsten: kantig rundning, ljus ovansida, skugga nertill och ibland mossa."""
    r = c.rng
    n = r.randint(8, 10)
    pts = []
    for i in range(n):
        a = 2 * math.pi * (i + r.uniform(-.25, .25)) / n
        k = 1 + r.uniform(-kant, kant * .5)
        # Fyrkantigare än en oval, så att stenarna går att stapla.
        ca, sa = math.cos(a), math.sin(a)
        p = (abs(ca) ** 3 + abs(sa) ** 3) ** (-1 / 3)
        pts.append((cx + rx * ca * p * k * .94, cy + ry * sa * p * k * .94))
    _yta(c, pts, farg, .6, 1.0)
    under = [(x, y) for x, y in pts if y > cy - ry * .1]
    if len(under) > 2:
        c.glaze([(cx - rx * .8, cy + ry * .25), (cx + rx * .85, cy + ry * .1), (cx + rx * .8, cy + ry * .85), (cx - rx * .7, cy + ry * .9)],
                "skugga", .34, 2.2)
    if r.random() < .3:
        c.wash(ellipse_points(cx - rx * .2, cy - ry * .55, rx * .5, ry * .3), "mossgront", opacity=.6, wet=.8, solid=False)
    c.ink(pts, closed=True, width=ink)
    for _ in range(r.randint(1, 3)):
        x, y = cx + r.uniform(-.5, .4) * rx, cy + r.uniform(-.3, .5) * ry
        c.line((x, y), (x + r.uniform(4, 9), y + r.uniform(-2, 3)), width=.7, opacity=.5)


def _hallon(c: Canvas, x0: float, x1: float, y: float) -> None:
    """Snåret: bågar med blad, och bären som det hela handlar om."""
    r = c.rng
    for _ in range(30):
        x = r.uniform(x0, x1)
        mitt = 1 - abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2)) ** 2
        h = (30 + 52 * mitt) * r.uniform(.7, 1.05)
        lut = r.uniform(-24, 24)
        c.ink([(x, y), (x + lut * .3, y - h * .6), (x + lut, y - h)], width=1.3, color="#7a5a3a", opacity=.9)
    lov = sorted(((r.uniform(x0 - 6, x1 + 6), r.random()) for _ in range(190)), key=lambda p: p[1])
    for x, t in lov:
        mitt = max(0.0, 1 - abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2 + 8)) ** 2)
        by = y - 6 - (18 + 66 * mitt) * r.random()
        s = r.uniform(5, 8.5)
        rot = r.uniform(-.9, .9)
        blad = [(x + dx * math.cos(rot) - dy * math.sin(rot), by + dx * math.sin(rot) + dy * math.cos(rot))
                for dx, dy in ((-s, 0), (-s * .3, -s * .62), (s, -s * .1), (s * .1, s * .62))]
        _yta(c, blad, blanda("mossgront_mork", "#93a356", t), .3, .4, .12)
        c.ink(blad, closed=True, width=.75, opacity=.7)
    for _ in range(46):
        x = r.uniform(x0 + 4, x1 - 4)
        mitt = max(0.0, 1 - abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2)) ** 2)
        by = y - 8 - (14 + 62 * mitt) * r.random()
        # Ett hallon är en liten kägla av kulor.
        c.dot(x, by + .6, 4.0, "#6d1c2b", 1)
        for dx, dy in ((-1.9, -1.5), (.2, -2.2), (2.1, -1.3), (-1.3, .7), (1.2, .8), (0, 2.8)):
            c.dot(x + dx, by + dy, 1.55, "hallon", 1)
        c.dot(x - 1.2, by - 1.9, .7, "#eebcc0", .9)


def _gras(c: Canvas, x: float, y: float, h: float) -> None:
    r = c.rng
    for _ in range(r.randint(4, 7)):
        dx = r.uniform(-6, 6)
        c.ink([(x + dx * .4, y), (x + dx, y - h * .6), (x + dx * 1.8, y - h * r.uniform(.8, 1.1))], width=1.5,
              color=r.choice(["mossgront", "mossgront_mork", "ang_mork"]), opacity=.9)


def _termos(c: Ikon, x: float, y: float) -> None:
    """Rutig plåttermos med mugglocket avskruvat bredvid."""
    c.form([(x - 11, y), (x - 11, y - 50), (x - 7, y - 57), (x + 7, y - 57), (x + 11, y - 50), (x + 11, y)], "#b8402f", 1.7, skugga=(-6, 0))
    for yy in (12, 26, 40):
        c.streck([(x - 10, y - yy), (x + 10, y - yy)], 1.5, "#f1e2bd", spets=False)
    for xx in (-4, 4):
        c.streck([(x + xx, y - 2), (x + xx, y - 49)], 1.1, "#5f2018", spets=False)
    c.form([(x - 6, y - 56), (x - 5, y - 66), (x + 5, y - 66), (x + 6, y - 56)], "#c9a87a", 1.5, skugga=None)
    c.form([(x - 12, y + 1), (x - 12, y - 5), (x + 12, y - 5), (x + 12, y + 1)], "plat", 1.4, skugga=None)


def bakgrund() -> Image.Image:
    # Himlen och gårdarna på håll. Husen är spelets egna bilder, förminskade.
    c = Canvas(W, H, seed=1958, fx=1.5)
    c.raw('<defs><linearGradient id="himmel" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#c9d8d3"/><stop offset=".55" stop-color="#dfe2cf"/>'
          f'<stop offset="1" stop-color="#f0dfae"/></linearGradient></defs><rect width="{W}" height="190" fill="url(#himmel)"/>')
    for x, y, s in ((110, 60, 1.0), (366, 34, 1.3), (560, 74, .9), (724, 40, 1.1)):
        for dx, dy, rx, ry in ((-26, 3, 22, 7), (4, -4, 30, 11), (34, 4, 20, 6)):
            c.wash(ellipse_points(x + dx * s, y + dy * s, rx * s, ry * s), "#fbf5e6", opacity=.8, wet=.9, solid=False)
    _granar(c, 168)
    _kulle(c, 176, 10, "#b7bf80", .4)
    bild = _bilden(c.to_svg())

    for namn, x, y, bredd in (("stugan_torpet", 60, 226, 104), ("honshuset_torpet", 2, 236, 52), ("mangardsbyggnaden_storgarden", 664, 226, 128),
                              ("kvarnen_storgarden", 588, 218, 54)):
        hus = Image.open(HUS / f"{namn}.png").convert("RGBA")
        hus = hus.crop(hus.getbbox())
        hus = hus.resize((bredd * ZOOM, round(hus.height * bredd * ZOOM / hus.width)), Image.Resampling.LANCZOS)
        # Luften emellan bleker dem lite.
        dis = Image.new("RGBA", hus.size, "#efe3c2")
        dis.putalpha(hus.getchannel("A").point(lambda a: int(a * .22)))
        hus.alpha_composite(dis)
        bild.alpha_composite(hus, (x * ZOOM, y * ZOOM - hus.height))

    # Ängen, snåret och muren.
    c = Ikon(77, W, H, fx=.9)
    _kulle(c, 246, 6, "ang", 2.4)
    for _ in range(70):
        x, y = c.rng.uniform(0, W), c.rng.uniform(248, 290)
        c.line((x, y), (x + c.rng.uniform(-2, 3), y - c.rng.uniform(4, 9)), width=1, color="ang_mork", opacity=.7)
    _hallon(c, 262, 540, 290)
    c.glaze([(-10, FOT - 6), (W + 10, FOT - 6), (W + 10, FOT + 16), (-10, FOT + 16)], "skugga", .5, 5)
    farger = ["granit", "#b0a89c", "#98938c", "#aaa08f", "#8f9290"]
    r = c.rng
    # Tre skift: det bakre krönet, sedan framsidan uppifrån och ner. Hällarna överst är platta.
    for y, ry, lo, hi in ((MUR - 6, 9, 26, 40), (FOT - 42, 15, 17, 27), (FOT - 15, 17, 19, 31)):
        x = -12.0
        while x < W + 12:
            rx = r.uniform(lo, hi)
            _sten(c, x + rx, y + r.uniform(-1.5, 1.5), rx * 1.05, ry, r.choice(farger))
            x += rx * 1.95
    _yta(c, [(-10, MUR - 7), (W + 10, MUR - 8), (W + 10, MUR + 8), (-10, MUR + 9)], "#c2b9aa", .6)
    topp = [(x, MUR + 9 + 1.6 * math.sin(x / 19)) for x in range(-10, W + 11, 12)]
    c.ink(topp, width=1.5)
    c.ink([(x, MUR - 7 + 1.2 * math.sin(x / 23 + 1)) for x in range(-10, W + 11, 12)], width=1.1, opacity=.7)
    x = 24.0
    while x < W:
        c.ink([(x, MUR - 7), (x + r.uniform(-7, 7), MUR + 9)], width=1.0, opacity=.65)
        x += r.uniform(44, 78)
    # Stenarna de sitter på.
    for (sx, sy), rx in ((ALGOT, 52), (HOLGER, 54)):
        c.glaze(ellipse_points(sx, MUR + 6, rx + 6, 7), "skugga", .4, 3)
        _sten(c, sx, (sy + MUR + 8) / 2 + 2, rx, (MUR + 10 - sy) / 2 + 3, "#a39c91", 1.8, kant=.1)
    _termos(c, 394, MUR + 2)
    # Gräset närmast.
    kant = [(x, FOT + 4 + 4 * math.sin(x / 33)) for x in range(-20, W + 21, 14)]
    _yta(c, kant + [(W + 20, H + 20), (-20, H + 20)], "ang")
    c.wash([(-20, H - 22), (W * .5, H - 14), (W + 20, H - 24), (W + 20, H + 20), (-20, H + 20)], "ang_mork", opacity=.4, wet=1.0, solid=False)
    for i in range(96):
        x = i * W / 96 + r.uniform(-5, 5)
        _gras(c, x, FOT + r.uniform(4, 12), r.uniform(11, 24))
    for i in range(34):
        _gras(c, r.uniform(0, W), r.uniform(372, 398), r.uniform(9, 17))
    for _ in range(26):
        x, y = r.uniform(8, W - 8), r.uniform(366, 394)
        farg, mitt = r.choice([("prastkrage", "smorblomma"), ("prastkrage", "smorblomma"), ("blaklocka", "#5c64a4"), ("klover", "#a9516e")])
        for k in range(5):
            a = k * 1.257 + r.random()
            c.dot(x + 2.7 * math.cos(a), y + 2.3 * math.sin(a), 1.9, farg, 1)
        c.dot(x, y, 1.5, mitt, 1)
    fram = _bilden(c.to_svg())
    bild.alpha_composite(fram)
    return bild


def _gubbe(figur: str, spegel: bool) -> Image.Image:
    from people import docka, folk
    ark = Image.new("RGBA", (RUTA[0] * ZOOM * len(BILDER), RUTA[1] * ZOOM))
    # Delarna ritas om i dubbel storlek mot spelets ark. Skuggan under behövs inte på en sten.
    zoom, enstaka = docka.ZOOM, folk.RIGG._enstaka
    docka.ZOOM, folk.RIGG._enstaka = 4, {"skugga": (Image.new("RGBA", (1, 1)), 0, 0)}
    try:
        for i, bild in enumerate(BILDER):
            ruta = Image.new("RGBA", (RUTA[0] * ZOOM, RUTA[1] * ZOOM))
            x = RUTA[0] - SATE[0] if spegel else SATE[0]
            docka.satt_ihop(folk.RIGG, figur, "sida", "fika", bild, zoom=SKALA * ZOOM, fot=(x / SKALA, SATE[1] / SKALA), spegel=spegel, bakgrund=ruta)
            ark.paste(ruta, (i * ruta.width, 0))
    finally:
        docka.ZOOM, folk.RIGG._enstaka = zoom, enstaka
    return ark


def _kopp() -> str:
    """En emaljkopp med blå kant, 22 × 22 enheter med foten i (10, 20)."""
    c = Ikon(5, 22, 22, fx=.5)
    c.streck("M14,10 C21,8 21,17 13,16", 2.6, spets=False)
    c.streck("M14,10 C20,9 20,16 13,16", 1.0, "#f7f1e2", spets=False)
    c.form("M3,8 L16,8 L14.4,20 L5,20 Z", "#f7f1e2", 1.4, skugga=(-3, 0))
    c.form(oval(9.5, 8, 6.5, 2.1), "#6b4429", 1.1, skugga=None)
    c.streck([(4.4, 11.4), (14.8, 11.4)], 1.5, "emalj_bla", spets=False)
    return c.to_svg()


def platser() -> list[list[float]]:
    """Kopparna: först raden mellan gubbarna, från termosen och utåt, sedan bakom, och sist utanför dem."""
    ut = []
    for y, forskjut in ((MUR + 6, 0), (MUR - 3, 10)):
        rad = [394 + sida * (26 + forskjut + 20 * i) for i in range(6) for sida in (-1, 1)]
        ut += [[x, y] for x in rad if 274 < x < 500]
    ytter = [x for i in range(6) for x in (112 - 19 * i, 694 + 19 * i)]
    ut += [[x, MUR + 6] for x in ytter] + [[x, MUR - 3] for x in ytter]
    # Fler än så får stå i gräset framför muren.
    ut += [[394 + sida * (10 + 21 * i), FOT + 22] for i in range(17) for sida in (-1, 1)]
    return ut


def bygg(mapp: Path) -> None:
    mapp.mkdir(parents=True, exist_ok=True)
    bakgrund().convert("RGB").save(mapp / "slutscen.png", optimize=True)
    _gubbe("t_gubben", False).save(mapp / "slutscen_algot.png", optimize=True)
    _gubbe("s_gubben", True).save(mapp / "slutscen_holger.png", optimize=True)
    _bilden(_kopp()).save(mapp / "slutscen_kopp.png", optimize=True)
    data = {"storlek": [W, H], "ruta": list(RUTA), "bilder": len(BILDER),
            "algot": [ALGOT[0] - SATE[0], ALGOT[1] - SATE[1]], "holger": [HOLGER[0] - (RUTA[0] - SATE[0]), HOLGER[1] - SATE[1]],
            "koppar": platser()}
    (mapp / "slutscen.json").write_text(json.dumps(data) + "\n", encoding="utf-8", newline="\n")
    print("  ui/slutscen")
