"""Fiskeboden, 1×1: taket är en uppochnervänd eka. Nätet hänger på tork och årorna står mot väggen."""
from husdelar_g3b import aror, batskrov, fisklada, nat
from kit import *

ONLY_2X = True


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=26, seed=1408, faction=faction, frame=frame)
    b = c.height
    y = b - 42
    c.ground(64, y + 9, 58, 24)
    bod = House(x=20, y=y, w=76, d=40, wall=42, rise=1, form="langsida", walls={"torpet": "panel", "storgarden": "panel"},
                roof="brader", base=3, overhang=2, openings=[Door(44, w=23, h=36), Window(17, 15, 14, 13, panes=(2, 2))])
    bod.render(c, **({"battens": False} if frame else {}))
    with c.skede(liv.TAK, 0.9):
        batskrov(c, 9, 108, y - 39, 34, 40)
    if frame:
        site_clutter(c)
        return c
    aror(c, 99, y + 6, s=0.84)
    nat(c, 5, b - 12, s=0.78, w=46, h=42)
    fisklada(c, 97, b - 11, s=0.9)
    return c


def build() -> dict[str, str]:
    return variants("fiskeboden", draw)
