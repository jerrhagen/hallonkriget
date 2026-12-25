"""
Röken: allt som ryker i spelet ritas ur det här arket (game/View/Smoke.cs och Effects.cs). Åtta gånger fyra rutor om 64×64 px,
och varje bild har sin mitt i rutans mitt. Fyra utföranden att välja mellan, --rok=a till d:

    rad 0   a  puffarna: tre täta med bläck på skuggsidan, tre som har börjat lösa upp sig, och två slöjor utan bläck
    rad 1   b  bolmarna: fyra målade klot. Konturen är samma bild i bläckfärg, lite större och under alla, så att den går runt hela
               molnet. Sedan tre färdiga små bolmar för det som ryker för sig (avgaser, krutrök)
    rad 2   c  laveringen: tre fläckar för det som ryker för sig. Pelaren ur en skorsten målas av rok.gdshader
            d  penseldragen: tre snirklar, likadant
    rad 3      krumelurerna inne i bolmarna, tre
"""
from __future__ import annotations

import math

from svglib import Canvas

ZOOMS = (2,)

CELL, COLS, ROWS = 64, 8, 4
LJUS, SKUGGA, VARM = "#f1eadb", "#a49c98", "#fdf8ec"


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


def _arcs(c: Canvas, edge, x, y, spans, width, opacity):
    for start, n in spans:
        k = start + c.rng.randrange(3)
        c.ink(_at([edge[(k + j) % 48] for j in range(n)], x, y), width=width, opacity=opacity, amp=0.5)


def _puffs(c: Canvas, y: float) -> None:
    """a: dagens puffar, men de börjar täta och löser upp sig i tre steg."""
    r = c.rng
    for i in range(3):
        x = 32 + i * CELL
        e = _edge(r, 6, 22, (0.40, 0.60))
        c.wash(_at(e, x, y), LJUS, opacity=0.97, wet=0.7, grain=0.7, offset=0.6)
        c.glaze(_at(e, x + 4, y + 6, 0.60, 0.46), SKUGGA, opacity=0.55, blur=2.6)
        c.glaze(_at(e, x - 5, y - 6, 0.36, 0.28), VARM, opacity=0.8, blur=2.2)
        _arcs(c, e, x, y, ((0, 14), (20, 7), (36, 5)), 1.5, 0.62)
    for i in range(3, 6):
        x = 32 + i * CELL
        e = _edge(r, 7, 21, (0.44, 0.72), 0.8)
        c.wash(_at(e, x, y), LJUS, opacity=0.95, wet=1.5, grain=1.0, offset=0.9)
        c.glaze(_at(e, x + 4, y + 5, 0.62, 0.44), SKUGGA, opacity=0.40, blur=3.0)
        _arcs(c, e, x, y, ((2, 9), (24, 5)), 1.1, 0.42)
    for i in range(6, 8):
        x = 32 + i * CELL
        # Det sista: puffen har spruckit i flagor, som var och en är lika mycket färg. En genomskinlig puff ser ut som glas.
        turn = r.uniform(0, math.tau)
        for j, (far, size) in enumerate(((6, 11), (14, 8), (16, 6), (18, 4.5), (20, 3))):
            a = turn + j * 2.3
            e = _edge(r, 5, size, (0.5, 0.8), 0.7)
            c.wash(_at(e, x + far * math.cos(a), y + far * 0.72 * math.sin(a)), LJUS, opacity=0.90, wet=1.6, grain=1.4, offset=0.8)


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


def _billows(c: Canvas, y: float) -> None:
    r = c.rng
    for i in range(4):
        _billow(c, 32 + i * CELL, y, _edge(r, 5, 25, (0.36, 0.52), 0.95))
    for i in range(4, 7):
        x = 32 + i * CELL
        e = _edge(r, 5, 23, (0.42, 0.60), 0.92)
        _billow(c, x, y, e)
        c.ink(_at(e, x, y), closed=True, width=2.2, opacity=0.86, amp=0.4)
        _curl(c, x + 1, y - 1, 9, r.uniform(2.4, 3.6))


def _blots(c: Canvas, y: float) -> None:
    r = c.rng
    for i in range(3):
        x = 32 + i * CELL
        e = _edge(r, 7, 21, (0.4, 0.8), 0.85)
        c.wash(_at(e, x, y), "#e9e1d2", opacity=0.80, wet=2.6, grain=1.6, offset=0.8, solid=False)
        c.wash(_at(e, x + 2, y + 2, 0.66), "#b9b0a8", opacity=0.42, wet=3.0, grain=1.6, solid=False)
        c.wash(_at(e, x - 5, y - 5, 0.36), VARM, opacity=0.75, wet=2.2, grain=0.8, solid=False)


def _swirls(c: Canvas, y: float) -> None:
    r = c.rng
    for i in range(3):
        x = 32 + (3 + i) * CELL
        way = 1 if i % 2 == 0 else -1
        # En svans som svänger upp i en snirkel, som när man skriver ett stort S och inte vill sluta
        pts = [(x - way * (19 - 15 * t), y + 22 - 9 * t - 5 * math.sin(t * math.pi)) for t in (0.0, 0.25, 0.5, 0.75)]
        turn = r.uniform(4.6, 5.6)
        for j in range(17):
            t = j / 16
            a = 1.75 - t * turn
            q = 15.5 * (1 - 0.72 * t)
            pts.append((x + way * (q * math.cos(a) + 1), y - 2 + q * 0.95 * math.sin(a)))
        c.ink(pts, width=8.0, color=LJUS, opacity=0.92, amp=0.8, jitter=0.5)
        c.ink([(p + 1.2, q + 1.8) for p, q in pts[2:]], width=1.9, color="#8c8480", opacity=0.70, amp=0.6, jitter=0.7)


def _draw() -> str:
    c = Canvas(CELL * COLS, CELL * ROWS, 1958)
    _puffs(c, 32)
    _billows(c, 32 + CELL)
    _blots(c, 32 + 2 * CELL)
    _swirls(c, 32 + 2 * CELL)
    for i, (turn, size) in enumerate(((2.6, 13), (3.4, 11), (1.9, 14))):
        _curl(c, 32 + i * CELL, 32 + 3 * CELL, size, turn, 2.0)
    return c.to_svg()


def build() -> dict[str, str]:
    return {"rok": _draw()}
