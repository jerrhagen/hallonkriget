"""Vedboden, 1×1: ett öppet skjul som fylls av vedändar, och huggkubben framför."""
from kit import *

ONLY_2X = True


def _wood(c, s, u0, u1, v0, v1):
    """Veden inne i skjulet: fem travar från höger, en för varje ved i utlagret. Bakom dem är bakväggen."""
    x, y = s.at(u0, v0)
    p = props.Pen(c, x, y - 3)
    w, h = u1 - u0, v1 - v0
    p.flat([(-3, 4), (w + 3, 4), (w + 3, -h), (-3, -h)], "#4a3d33", 1.0)
    for i in range(9):
        a = -3 + (w + 6) * i / 9
        p.flat([(a + 0.8, -2), (a + (w + 6) / 9 - 0.8, -2), (a + (w + 6) / 9 - 0.8, -h), (a + 0.8, -h)], "#64544a" if i % 2 else "#5c4d42", 0.9)
    c.shade([(x - 3, y - 1), (x + w + 3, y - 1), (x + w + 3, y - h), (x - 3, y - h)], opacity=0.35, blur=5)
    b = (w + 4) / 5
    for i in range(5):
        with c.vara("ved", "ut", i + 1):
            a = w + 2 - b * (i + 1)
            props.wood_wall(p, a, a + b, 0, -h * ((0.94, 0.90, 0.94, 0.74, 0.62)[i] if c.torpet else 0.94), r=4.6, ragged=4 if c.torpet else 0)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=52, seed=112, faction=faction, frame=frame)
    b = c.height
    y = b - 42
    c.ground(64, y + 8, 60, 24)
    shed = House(x=13, y=y, w=84, d=46, wall=50, rise=14, form="pulpet",
                 walls="panel", roof={"torpet": "span", "storgarden": "plat"},
                 base=3, overhang=6, openings=[Gate(42, 69, 41, leaves=0, inside=_wood)])
    shed.render(c)
    if frame:
        site_clutter(c)
        return c
    if c.torpet:
        s = shed.slopes()[0][1]
        props.patch(c, s, 27, 34, 21, 15, "takpapp", 0.15)
        props.stone(c, *s.at(70, 40), s=0.8)            # stenen som håller taket på plats
        props.weeds(c, 107, y + 4, n=5, h=10)
    props.chopping_block(c, 42, b - 12, s=0.92)
    c.kalla("flis", (42, b - 24))
    return c


def build() -> dict[str, str]:
    return variants("vedboden", draw)
