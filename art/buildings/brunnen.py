"""Brunnen, 1×1: vippbrunnen. Den långa stången mot himlen syns över hela gården."""
import math

from husdelar_g3a import yoke
from kit import *

ONLY_2X = True
NER = 32            # så många grader går vippan ner när hinken är i vattnet och stången slutar nere i hålet
GUNG = 9            # och så mycket lutar stången då: hinken går rakt ner, fast vippans ände går i en båge


def _framkant(x, y, rx, ry, h):
    """Den halva av karet som är närmast oss, från mynningens främre kant och nedåt."""
    bage = [(x + (rx - 7) * math.cos(math.pi * i / 16), y - h - 0.7 + (ry - 4.5) * math.sin(math.pi * i / 16)) for i in range(17)]
    return [*bage, (x - rx - 8, y - h), (x - rx - 8, y + ry + 6), (x + rx + 8, y + ry + 6), (x + rx + 8, y - h)]


def _ring(c, x, y, rx, ry, h, fram=False):
    """Brunnskaret av sten: rundat, med mörker och en glimt av vatten. fram: en gång till, bara den främre halvan."""
    if fram:
        with c.clip(_framkant(x, y, rx, ry, h)):
            _kar(c, x, y, rx, ry, h)
        return
    with c.bit("mark"):
        c.glaze(ellipse_points(x + 6, y + 3, rx + 9, ry + 5, n=20), "skugga", opacity=0.45, blur=3)
    _kar(c, x, y, rx, ry, h)


def _kar(c, x, y, rx, ry, h):
    with c.own_rng("kar"):
        _stenar(c, x, y, rx, ry, h)


def _stenar(c, x, y, rx, ry, h):
    arc = [(x + rx * math.cos(t), y + ry * math.sin(t)) for t in [math.pi * i / 16 for i in range(17)]]
    top = [(a, q - h) for a, q in arc]
    face = arc + top[::-1]
    c.path(face, "granit", 1.0)
    with c.clip(face):
        s = Surface(lambda u, v: (x - rx * math.cos(math.pi * u / 100), y + ry * math.sin(math.pi * u / 100) - v), 100, h)
        WALLS["sten"](c, s, [(0, -2), (100, -2), (100, h), (0, h)])
        c.shade([(x + rx * 0.35, y - h), (x + rx + 4, y - h), (x + rx + 4, y + ry), (x + rx * 0.2, y + ry + 3)], opacity=0.35, blur=5)
        if c.torpet:
            c.wash(ellipse_points(x - rx * 0.6, y + ry * 0.6, 9, 5, n=9), "mossgront", opacity=0.8, wet=0.8, solid=False)
    c.ink(arc, width=1.6)
    # Trälocket runt mynningen
    wood = "gratt_tra" if c.torpet else "vitt_tra"
    rim = ellipse_points(x, y - h, rx + 3, ry + 2, n=26)
    c.fill([(a, q + 3.5) for a, q in rim], "gratt_tra_mork" if c.torpet else "vitt_tra_skugga", width=1.1)
    c.fill(rim, wood, width=1.3)
    for i in range(12):
        t = math.tau * i / 12 + 0.2
        c.ink([(x + (rx - 6) * math.cos(t), y - h + (ry - 4) * math.sin(t)), (x + (rx + 2.5) * math.cos(t), y - h + (ry + 1.5) * math.sin(t))], width=0.7, opacity=0.6)
    hole = ellipse_points(x, y - h, rx - 7, ry - 4.5, n=22)
    c.path(hole, "morker", 1.0)
    with c.clip(hole):
        c.path(ellipse_points(x - 2, y - h + ry * 0.62, rx * 0.62, ry * 0.42, n=14), "vatten_mork", 0.95)
        c.ink([(x - 9, y - h + ry * 0.42), (x + 3, y - h + ry * 0.40)], width=1.1, color="vatten_ljus", opacity=0.9)
    c.ink(hole, closed=True, width=1.2)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=62, seed=207, faction=faction, frame=frame)
    b = c.height
    y = b - 40
    c.ground(64, y + 4, 59, 29)
    wx, wy = 74, y - 12                      # brunnens mitt
    px, py = 27, y - 33                      # klykans fot, bakom och till vänster
    px2 = px + (3 if c.torpet else 0)
    fork = (px2, py - 82)
    lo, hi = (6, py - 41), (86, 13)
    # Vippan går genom klykan
    k = (fork[0] - lo[0]) / (hi[0] - lo[0])
    fork = (fork[0], lo[1] + (hi[1] - lo[1]) * k)
    wood = "nytt_tra" if frame else c.f.raw if c.torpet else "vitt_tra"
    pole = "nytt_tra" if frame else "#8c7a60" if c.torpet else "#c9a878"
    with c.bit("mark"):
        c.glaze([(px + 2, py + 2), (px + 46, py - 8), (px + 48, py - 3), (px + 6, py + 6)], "skugga", opacity=0.35, blur=2.5)
    bage = [(wx - 33 * math.cos(math.pi * i / 6), wy + 10 + 18 * math.sin(math.pi * i / 6)) for i in range(7)]
    fot = [((px - 7, py + 2), (px + 7, py + 2))] + [(a, q, "sida" if i > 3 else "fram") for i, (a, q) in enumerate(zip(bage, bage[1:]))]
    with c.hus("brunn", fot=fot):
        ribbon(c, [(px, py + 2), (fork[0], fork[1] + 5)], 8, wood, ink=1.3)
        ribbon(c, [(fork[0], fork[1] + 8), (fork[0] - 7, fork[1] - 11)], 5, wood, ink=1.1)
    if frame:
        with c.hus("brunn"):
            ribbon(c, [(fork[0], fork[1] + 8), (fork[0] + 7, fork[1] - 11)], 5, wood, ink=1.1)
            # Gropen är grävd och stenarna halvvägs lagda
            c.fill(ellipse_points(wx, wy, 33, 19, n=22), "jord_mork", width=1.2)
            c.path(ellipse_points(wx + 1, wy + 1, 25, 13, n=20), "morker", 1.0)
            with c.own_rng("ring"):
                for i in range(17):
                    t = math.tau * i / 17 - 0.9
                    props.stone(c, wx + 32 * math.cos(t), wy + 4 + 18 * math.sin(t), s=0.95)
                    if i in (3, 4, 5, 6, 7, 8):
                        props.stone(c, wx + 32 * math.cos(t + 0.18), wy - 3 + 18 * math.sin(t + 0.18), s=0.9)
        ribbon(c, [(20, b - 14), (118, b - 24)], 5, "nytt_tra", ink=1.0)
        props.bucket(c, 112, b - 9, s=0.8, water=False)
        props.lumber(c, 26, b - 7, s=0.5, w=62, n=2)
        return c
    with c.hus("brunn"):
        c.ink(ellipse_points(fork[0], fork[1], 2, 2, n=8), width=1.5, closed=True)
        # Vippan går upp och ner i klykan när någon hämtar vatten. Stången och hinken följer med i samma takt.
        with c.part("vippa", fork, "gung", "arbete", grader=NER, takt=3.8):
            ribbon(c, [lo, (fork[0], fork[1] - (0 if not c.torpet else 2)), hi], 5.4, pole, ink=1.2)
            # Motvikten: en sten fastkedjad i vippans tunga ände
            props.stone(c, lo[0] + 6, lo[1] + 13, s=1.15)
            c.ink([(lo[0] + 2, lo[1] - 3), (lo[0] + 5, lo[1] + 9)], width=1.8, color="#7d5c30", opacity=1)
            c.ink([(lo[0] + 8, lo[1] - 6), (lo[0] + 8, lo[1] + 9)], width=1.8, color="#7d5c30", opacity=1)
        ribbon(c, [(fork[0], fork[1] + 8), (fork[0] + 7, fork[1] - 11)], 5, wood, ink=1.1)
        _ring(c, wx, wy + 10, 33, 18, 20)
        # Stången med hinken hänger rakt över mynningen
        tip = (hi[0] - 3, hi[1] + 2)
        # Vippans ände går i en båge, och hinken ska nå ner till vattnet
        (ax, ay), v = (tip[0] - fork[0], tip[1] - fork[1]), math.radians(NER)
        ner = (ax * math.cos(v) - ay * math.sin(v) - ax, ax * math.sin(v) + ay * math.cos(v) - ay)
        with c.part("hink", tip, "folj", "arbete", dx=round(ner[0], 1), dy=round(ner[1], 1), grader=GUNG, takt=3.8):
            ribbon(c, [tip, (wx + 2, wy - 39)], 2.6, pole, ink=0.8)
            props.bucket(c, wx + 2, wy - 18, s=1.12, color="#a5835a")
        # Det som målas efter delen skymmer den: hinken går ner i brunnen, bakom karets främre kant
        _ring(c, wx, wy + 10, 33, 18, 20, fram=True)
    if c.torpet:
        props.weeds(c, 111, y + 12, n=5, h=11)
        props.weeds(c, 17, py + 6, n=4, h=9)
        props.bucket(c, 27, b - 14, s=0.95)
    else:
        props.bucket(c, 22, b - 16, s=0.95, color="emalj_bla")
        props.bucket(c, 40, b - 12, s=0.95, color="emalj_bla")
    yoke(c, 102, b - 14, w=36, rot=0.05)
    return c


def build() -> dict[str, str]:
    return variants("brunnen", draw)
