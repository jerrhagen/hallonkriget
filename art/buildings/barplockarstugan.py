"""Bärplockarstugan, 1×1: en liten timmerstuga med torvtak, korgar för bären och konten på väggen."""
from husdelar_g3b import barkorg, kont
from kit import *

ONLY_2X = True


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=56, seed=1511, faction=faction, frame=frame)
    b = c.height
    y = b - 42
    c.ground(64, y + 9, 58, 24)
    if not frame:
        props.bush(c, 107, y - 12, r=14, berries="hallon")
    hus = House(x=26, y=y, w=68, d=44, wall=48, rise=36, form="gavel", walls={"torpet": "g3b_timmer", "storgarden": "panel"},
                roof={"torpet": "torv", "storgarden": "tegel"}, base=3, overhang=7,
                openings=[Door(40, w=23, h=43, color={"torpet": "mossa_rod", "storgarden": "gra_farg"}), Window(34, 54, 13, 11, panes=(2, 1))])
    hus.render(c)
    if frame:
        site_clutter(c)
        barkorg(c, 100, y + 13, s=0.95, antal=0)
        return c
    c.kalla("bin", (14, y - 14), "alltid")
    kont(c, *hus.front().at(14, 12), s=0.8)
    props.bush(c, 14, y + 4, r=12, berries="hallon")
    # Två korgar för hallonen och en för karten, så mycket i dem som det finns i utlagret
    barkorg(c, 25, b - 9, s=0.98)
    barkorg(c, 100, y + 13, s=0.95, forst=4, antal=2)
    barkorg(c, 106, b - 7, s=0.85, vara="kart")
    return c


def build() -> dict[str, str]:
    return variants("barplockarstugan", draw)
