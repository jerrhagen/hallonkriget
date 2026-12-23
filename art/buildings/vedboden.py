"""Vedboden, 1×1: ett öppet skjul fullt av vedändar, och huggkubben framför."""
from kit import *

ONLY_2X = True


def _wood(c, s, u0, u1, v0, v1):
    """Veden inne i skjulet: travad till höger, urplockad till vänster."""
    x, y = s.at(u0, v0)
    p = props.Pen(c, x, y - 3)
    w, h = u1 - u0, v1 - v0
    p.flat([(-3, 4), (w + 3, 4), (w + 3, -h), (-3, -h)], "morker", 1.0)
    k = 0.30 if c.torpet else 0.06
    props.wood_wall(p, w * k, w + 2, 0, -h * 0.94, r=4.7, ragged=5 if c.torpet else 0)
    if c.torpet:
        props.wood_wall(p, -2, w * k, 0, -h * 0.42, r=4.4, ragged=5)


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
        props.woodpile(c, 100, y + 8, w=28, h=18, r=3.9)
        return c
    if c.torpet:
        s = shed.slopes()[0][1]
        props.patch(c, s, 27, 34, 21, 15, "takpapp", 0.15)
        props.stone(c, *s.at(70, 40), s=0.8)            # stenen som håller taket på plats
        props.weeds(c, 107, y + 4, n=5, h=10)
    props.woodpile(c, 101, b - 13, w=28, h=18, r=3.9)
    props.chopping_block(c, 42, b - 12, s=0.92)
    c.kalla("flis", (42, b - 24))
    props.split_wood(c, 72, b - 7, n=4, spread=9, s=0.8)
    return c


def build() -> dict[str, str]:
    return variants("vedboden", draw)
