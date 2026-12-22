"""Stickstugan, 1×1: en liten timrad stuga och en mösstork med en mössa på varje kvist."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=62, seed=671, faction=faction, frame=frame)
    b = c.height
    y = b - 44
    c.ground(66, y + 9, 59, 25)
    house = House(x=38, y=y, w=60, d=44, wall=48, rise=31, form="langsida", walls={"torpet": "timmer", "storgarden": "panel"},
                  roof={"torpet": "halm", "storgarden": "tegel"}, base=3, overhang=6,
                  openings=[Door(28, w=20, h=38, color={"torpet": "bla_farg", "storgarden": None}),
                            Window(49, 17, 14, 18, panes=(2, 2), curtain="mossa_rod")],
                  chimneys=[Chimney(0.72, w=12, h=18, d=11, kind="puts", lean={"torpet": 3, "storgarden": 0})])
    house.render(c)
    if frame:
        site_clutter(c)
        g.cap_tree(c, 28.5, b - 11, h=98, r=9.4)
        return c
    g.cap_tree(c, 28.5, b - 11, h=98, r=9.4)
    g.yarn_basket(c, 100, b - 12, s=1.05)
    if c.torpet:
        g.wool(c, 47, b - 6, r=8)
        props.weeds(c, 114, y + 5, n=4)
    return c


def build() -> dict[str, str]:
    return variants("stickstugan", draw)
