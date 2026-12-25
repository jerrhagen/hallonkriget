"""Gåshagen, 2×2: tät flätad risgård, ett lågt gåshus med välvda hål och en stor balja att bada i."""
from husdelar_g3b import balja, fjadrar, grind, mark, matta, stangsel, stolpe, tuvor
from kit import *

ONLY_2X = True


def _halm(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0)
    props.hay_heap(c, x, y, r=11)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=14, seed=1021, faction=faction, frame=frame)
    b = c.height
    y, d = b - 34, 146
    x0, x1 = 12, 194
    fl, fr = (x0, y), (x1, y)
    bl, br = mark(x0, y, d), mark(x1, y, d)
    matta(c, [fl, fr, br, bl], "ang_mork", 0.40, key="gras")
    c.ground(176, y - 16, 62, 34)
    stangsel(c, bl, br, "ris", 22)
    stangsel(c, bl, fl, "ris", 22)
    # Gåshuset: lågt och brett, taket nästan ner till marken
    hus = House(x=48, y=y - 82, w=84, d=54, wall=30, rise=46, form="gavel", walls="panel",
                roof={"torpet": "span", "storgarden": "tegel"}, base=3, overhang=8,
                openings=[Gate(25, 21, 23, leaves=0, inside=_halm), Gate(57, 21, 23, leaves=0, inside=_halm), Window(42, 40, 14, 12, panes=(2, 1))])
    hus.render(c)
    if frame:
        balja_plats = mark(62, y - 22)
        props.lumber(c, balja_plats[0] + 34, balja_plats[1], w=62, n=4)
    else:
        tuvor(c, [mark(x0, y, 12), mark(x1 - 50, y, 12), mark(x1 - 20, y, d - 8), mark(x0, y, 60)], 24, "g")
        balja(c, 88, y - 32, r=40, h=13, plank=False)
        c.kalla("ringar", (88, y - 44), "alltid")
        props.basket(c, 166, y - 74, fill_color="agg", s=0.85)
        props.sack(c, 148, y - 80, s=0.85)
        props.pan(c, 150, y - 40, r=6)
        fjadrar(c, ((140, y - 28), (38, y - 60), (158, y - 14), (196, y - 60), (132, y - 60)))
        with c.bit("mark"), c.own_rng("sad"):
            for _ in range(24):
                c.dot(c.rng.gauss(172, 12), c.rng.gauss(y - 44, 5), 0.9, color="halmgult_ljus", opacity=1)
    stangsel(c, fr, br, "ris", 22)
    g0, g1 = 148, x1
    stangsel(c, fl, (g0, y), "ris", 19)
    grind(c, (g0 + 2, y), w=32, h=23, sgn=-1)
    stolpe(c, (g0, y))
    stolpe(c, (g1, y))
    if frame:
        props.bucket(c, 214, b - 10, s=0.8)
    elif c.torpet:
        props.weeds(c, 30, y + 6, n=5)
        props.weeds(c, 212, y + 5, n=5)
    return c


def build() -> dict[str, str]:
    return variants("gashagen", draw)
