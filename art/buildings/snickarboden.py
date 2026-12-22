"""Snickarboden, 2×2: gavel med vidöppna portar, hyvelbänk i mörkret, spån som rinner ut och ett brädskjul."""
from kit import *

ONLY_2X = True


def _workshop(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 5)
    # Verktyg på bakväggen
    for i, kind in enumerate(("spade", "rafsa")):
        props.tool(c, s.at(u0 + 7 + i * 34, 0)[0], y - 16, s=0.62, kind=kind, h=44, lean=3)
    props.workbench(c, x + 1, y, s=0.92, w=46, h=20)


def _boards(c, s, u0, u1, v0, v1):
    x, y = s.at(u0 + 1, v0)
    props.leaning_boards(c, x, y - 1, n=6, h=(v1 - v0) * 0.92, lean=7)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=64, seed=231, faction=faction, frame=frame)
    b = c.height
    y = b - 60
    c.ground(128, y + 12, 124, 38)
    shed = House(x=18, y=y - 4, w=66, d=74, wall=42, rise=24, form="halvtak_v", walls="gles",
                 roof={"torpet": "brader", "storgarden": "plat"}, base=3, overhang=6, seed="skjul",
                 openings=[Gate(33, 54, 38, leaves=0, inside=_boards)])
    shed.render(c, clad=0)
    house = House(x=84, y=y, w=116, d=92, wall=72, rise=62, form="gavel",
                  roof={"torpet": "span", "storgarden": "tegel"},
                  openings=[Gate(62, 58, 58, leaves=2, inside=_workshop),
                            Window(58, 84, 22, 19, panes=(2, 2)),
                            Window(46, 26, 34, 24, panes=(2, 2), wall="side")],
                  chimneys=[Chimney(0.72, w=11, h=20, d=12, lean={"torpet": 3, "storgarden": 0}, drop=0.25)])
    house.render(c)
    if frame:
        site_clutter(c)
        return c
    if c.torpet:
        right = house.slopes()[1][1]
        props.patch(c, right, 40, 34, 24, 20, "rost", -0.12)
        props.weeds(c, 92, y + 5, n=5)
        props.grass_edge(c, 22, y + 1, w=40)
    props.lumber(c, 54, b - 20, w=78, n=5)
    props.shavings(c, 150, b - 34, n=26, spread=26)
    props.sawhorse(c, 214, b - 17, s=0.86)
    props.bucket(c, 214, y + 2, s=0.8, water=False)
    return c


def build() -> dict[str, str]:
    return variants("snickarboden", draw)
