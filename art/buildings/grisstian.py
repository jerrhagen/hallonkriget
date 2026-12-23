"""Grisstian, 2×2: stenstian med två låga hål, ett stort lerpöl, tråget och ett plank som håller."""
from husdelar_g3b import grind, gyttja, mark, matta, stangsel, stolpe, trag
from kit import *

ONLY_2X = True


def _halm(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0)
    props.hay_heap(c, x + 1, y + 1, r=15)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=16, seed=1130, faction=faction, frame=frame)
    b = c.height
    y, d = b - 32, 118
    x0, x1 = 12, 200
    fl, fr = (x0, y), (x1, y)
    bl, br = mark(x0, y, d), mark(x1, y, d)
    matta(c, [fl, fr, br, bl], "jord", 0.75, key="jord")
    c.ground(176, y - 10, 62, 32)
    # Stian bakom: låg och lång, i sten
    hus = House(x=42, y=y - 96, w=136, d=54, wall=42, rise=34, form="langsida", walls={"torpet": "sten", "storgarden": "puts"},
                roof={"torpet": "brader", "storgarden": "tegel"}, base=3, overhang=9,
                openings=[Gate(32, 32, 28, leaves=0, inside=_halm), Gate(86, 32, 28, leaves=0, inside=_halm)])
    stangsel(c, bl, fl, "plank", 26)
    hus.render(c)
    stangsel(c, mark(x1 - 12, y, d), br, "plank", 26)
    if not frame:
        gyttja(c, 116, y - 60, 74, 24)
        c.kalla("bubblor", (112, y - 58), "alltid")
        c.kalla("flugor", (126, y - 78), "alltid")
        trag(c, 78, y - 22, w=78)
        props.bucket(c, 134, y - 20, s=0.95, water=False)
        with c.own_rng("stank"):              # stänk på väggen
            for _ in range(22):
                p = hus.front().at(c.rng.uniform(4, 130), abs(c.rng.gauss(0, 7)))
                c.path(ellipse_points(*p, c.rng.uniform(1, 2.6), c.rng.uniform(0.8, 1.8), n=7), "#5a4330", 0.75)
        if c.torpet:
            props.patch(c, hus.slopes()[1][1], 104, 32, 26, 19, "rost", 0.1)
    stangsel(c, fr, br, "plank", 26)
    g0 = 154
    stangsel(c, fl, (g0, y), "plank", 19, 2)
    grind(c, (g0 + 2, y), w=32, h=26, sgn=-1)
    stolpe(c, (g0, y), h=36)
    stolpe(c, (x1, y), h=36)
    if frame:
        props.lumber(c, 92, y - 34, w=72, n=4)
        props.bucket(c, 218, b - 12, s=0.85)
        return c
    props.crate(c, 226, y + 8, contents="#c9a35e")
    if c.torpet:
        props.weeds(c, 26, y + 7, n=5)
    return c


def build() -> dict[str, str]:
    return variants("grisstian", draw)
