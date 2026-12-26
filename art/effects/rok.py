"""
Röken: bolmar ur en bilderbok. Allt som ryker i spelet ritas ur det här arket (game/View/Smoke.cs och Effects.cs). Fyra gånger tre
rutor om 64×64 px, och varje bild har sin mitt i rutans mitt:

    rad 0   fyra målade klot. Konturen är samma bild i bläckfärg, lite större och under alla, så att den går runt hela molnet
    rad 1   tre färdiga små bolmar för det som ryker för sig (krutrök, pipan, en skorsten av plåt)
    rad 2   krumelurerna inne i molnen, tre

pelare() är samma rök i en stillbild, för handbokens figurer.
"""
from __future__ import annotations

import math

from svglib import Canvas

ZOOMS = (2,)

CELL, COLS, ROWS = 64, 4, 3
VARM = "#fdf8ec"
SEED = 3354


def _edge(r, lobes: int, reach: float, size: tuple[float, float], flat: float = 0.86) -> list[tuple[float, float]]:
    """Puffens ytterkant kring origo: längst ut av bollarna åt varje håll."""
    balls = [(0.0, 0.0, reach * 0.78)]
    turn = r.uniform(0, math.tau)
    for i in range(lobes):
        a = turn + i * math.tau / lobes + r.uniform(-0.35, 0.35)
        d = reach * r.uniform(0.46, 0.66)
        balls.append((d * math.cos(a), d * flat * math.sin(a), reach * r.uniform(*size)))
    edge = []
    for i in range(48):
        a = i * math.tau / 48
        dx, dy, far = math.cos(a), math.sin(a), 0.0
        for x, y, q in balls:
            along = x * dx + y * dy
            off = q * q - (x * x + y * y - along * along)
            if off > 0:
                far = max(far, along + math.sqrt(off))
        edge.append((dx * far, dy * far))
    return edge


def _at(points, x, y, sx=1.0, sy=None):
    return [(x + p * sx, y + q * (sx if sy is None else sy)) for p, q in points]


def _billow(c: Canvas, x, y, e, shade=0.62) -> None:
    c.wash(_at(e, x, y), "#f4ecdc", wet=0.35, grain=0.45, offset=0.2, wobble_amp=0.5)
    # Skuggsidan är en form med kant, som när en lavering har torkat, och inte en toning
    under = _at(e, 4, 5.5, 0.74, 0.66)
    c.wash(_at(under, x, y), "#c9bfb2", opacity=shade, wet=0.5, grain=0.8, offset=0.3, solid=False)
    c.glaze(_at(e, x - 5, y - 6, 0.44, 0.36), VARM, opacity=0.9, blur=1.6)


def _curl(c: Canvas, x, y, size, turn, width=1.5) -> None:
    """En krumelur: ett varv och lite till, som man ritar ett moln."""
    pts = []
    for i in range(15):
        t = i / 14
        a = turn + t * 5.0
        q = size * (1.0 - 0.72 * t)
        pts.append((x + q * math.cos(a), y + q * 0.9 * math.sin(a)))
    c.ink(pts, width=width, opacity=0.72, amp=0.4)


def _draw(seed: int = SEED) -> str:
    c = Canvas(CELL * COLS, CELL * ROWS, seed)
    r = c.rng
    for i in range(4):
        _billow(c, 32 + i * CELL, 32, _edge(r, 5, 25, (0.36, 0.52), 0.95))
    for i in range(3):
        x, y = 32 + i * CELL, 32 + CELL
        e = _edge(r, 5, 23, (0.42, 0.60), 0.92)
        _billow(c, x, y, e)
        c.ink(_at(e, x, y), closed=True, width=2.2, opacity=0.86, amp=0.4)
        _curl(c, x + 1, y - 1, 9, r.uniform(2.4, 3.6))
    for i, (turn, size) in enumerate(((2.6, 13), (3.4, 11), (1.9, 14))):
        _curl(c, 32 + i * CELL, 32 + 2 * CELL, size, turn, 2.0)
    return c.to_svg()


def pelare(ut, mynning: tuple[float, float], stor: float, sot: float, zoom: float, puffar: int = 7) -> None:
    """Ritar en pelare ur ett rör, bakom det som ryker, så som Smoke._Draw gör i spelet: den driver bakåt för farten."""
    from PIL import Image

    from render import render
    ark = render(_draw(), 4).convert("RGBA")
    ton = [1 - 0.52 * sot, 1 - 0.56 * sot, 1 - 0.58 * sot]
    klot = []
    for i in range(puffar):
        t, sida = (puffar - i - 0.7) / puffar * 0.92, 1 if i % 2 == 0 else -1
        bred = (17 + 33 * math.sqrt(t)) * (1 - 0.62 * max(0, (t - 0.66) / 0.34)) * stor
        klot.append((mynning[0] - 74 * t * t * (0.6 + stor) - 6 * t + sida * 5 * t * stor, mynning[1] - 4 - 62 * t * (0.6 + stor), bred, sida * 20 * t, i))
    for lager in ("kontur", "klot", "krumelur"):
        for x, y, bred, vriden, i in klot:
            if lager == "krumelur" and (i % 2 == 0 or bred < 15):
                continue
            rad, sida = (2, i % 3) if lager == "krumelur" else (0, i % 4)
            ruta = ark.crop((sida * CELL * 4, rad * CELL * 4, (sida + 1) * CELL * 4, (rad + 1) * CELL * 4))
            if lager == "kontur":
                ruta = Image.merge("RGBA", [Image.new("L", ruta.size, v) for v in (48, 38, 31)] + [ruta.getchannel("A")])
            elif lager == "klot":
                ruta = Image.merge("RGBA", [k.point(lambda v, q=q: int(v * q)) for k, q in zip(ruta.split(), ton)] + [ruta.getchannel("A")])
            matt = max(1, round((bred + (3 if lager == "kontur" else 0)) * zoom))
            ruta = ruta.rotate(-vriden, Image.BICUBIC).resize((matt, matt), Image.LANCZOS)
            ut.alpha_composite(ruta, (round(x * zoom - matt / 2), round(y * zoom - matt / 2)))


def build() -> dict[str, str]:
    return {"rok": _draw()}
