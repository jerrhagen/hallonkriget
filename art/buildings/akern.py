"""Åkern, 2×2: bondens låga redskapsbod med halmtak, sädesskylar, plogen och fågelskrämman mot åkern."""
from husdelar_g3b import karve, plog, skramma, skyl
from kit import *

ONLY_2X = True


def _skord(c, s, u0, u1, v0, v1):
    """Inne i boden: kärvar mot bakväggen och säckar med utsäde."""
    x, y = s.at(u0, v0 + 4)
    for i in range(4):
        karve(c, x + 7 + i * 13, y - 7 - (i % 2) * 3, s=0.95, h=36, lean=(-2, 1, -1, 2)[i])
    props.sack(c, x + 12, y + 1, s=0.72)
    props.crate(c, x + 38, y + 2, s=0.72, contents="#c9a35e")


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=24, seed=619, faction=faction, frame=frame)
    b = c.height
    y = b - 64
    c.ground(124, y + 16, 118, 40)
    house = House(x=44, y=y, w=136, d=70, wall=70, rise=52, form="langsida", walls={"torpet": "timmer", "storgarden": "panel"},
                  roof={"torpet": "halm", "storgarden": "span"}, base=5, overhang=9,
                  openings=[Window(27, 28, 21, 21, panes=(2, 2)), Gate(97, 56, 52, leaves=2, inside=_skord),
                            Window(42, 24, 34, 20, panes=(2, 2), wall="side")])
    house.render(c)
    if frame:
        site_clutter(c)
        skramma(c, 219, b - 34, s=1.0)
        return c
    if c.torpet:
        props.weeds(c, 44, y + 6, n=5)
    else:
        props.tool(c, 88, y + 3, kind="spade", h=33, lean=3)
    skyl(c, 32, y + 14, s=0.98)
    if c.torpet:
        karve(c, 66, y + 27, s=0.85, lean=5)
    plog(c, 88, b - 13, s=1.0)
    c.kalla("fjaril", (40, y - 10), "alltid")
    skramma(c, 219, b - 28, s=1.0)
    return c


def build() -> dict[str, str]:
    return variants("akern", draw)
