"""Ängen, 1×1: slåtterkarlens bod, där höet ligger i lager, med hässja bredvid och lien mot väggen."""
from husdelar_g3b import hassja, hotapp, lie
from kit import *

ONLY_2X = True


def _ho(c, s, u0, u1, v0, v1):
    """Höet i boden, i tre lager: de tre första i utlagret. Resten hänger på hässjan."""
    x, y = s.at((u0 + u1) / 2, v0)
    w = u1 - u0
    for i, (dx, bred, h) in enumerate(((7, 0.80, 0.30), (-2, 1.00, 0.55), (3, 1.25, 0.80))):
        with c.vara("ho", "ut", i + 1):
            hotapp(c, x + dx, y, w=w * bred, h=(v1 - v0) * h)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=52, seed=133, faction=faction, frame=frame)
    b = c.height
    y = b - 38
    c.ground(66, y + 7, 58, 22)
    bod = House(x=47, y=y, w=52, d=42, wall=48, rise=36, form="gavel", walls="gles",
                roof={"torpet": "brader", "storgarden": "plat"}, base=3, overhang=6,
                openings=[Gate(25, 28, 36, leaves=0, inside=_ho)])
    bod.render(c)
    if frame:
        site_clutter(c)
        lie(c, 103, y + 7, s=1.0, h=60)
        return c
    c.kalla("fjaril", (30, b - 60), "alltid")
    lie(c, 103, y + 7, s=1.0, h=60)
    hassja(c, 33, b - 13, s=0.95, w=41, h=50, rows=4)
    return c


def build() -> dict[str, str]:
    return variants("angen", draw)
