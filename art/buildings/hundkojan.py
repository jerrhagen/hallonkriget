"""Hundkojan, 1×1: en rejäl koja, kedjan i sin ring och en rund nött fläck där hunden går. Hunden ritar spelet."""
import math

from husdelar_g3a import chain
from kit import *

ONLY_2X = True


@props.prop
def bone(p, w=15):
    p.shadow(w * 0.5, 2)
    a = w / 2
    pts = [(-a + 2, -1.6), (-a, -4.4), (-a - 3, -3), (-a - 2.4, 0), (-a - 3, 2.4), (-a, 3.4), (-a + 2, 1.2),
           (a - 2, 1.4), (a, 3.6), (a + 3, 2.2), (a + 2.2, -0.4), (a + 3, -3.2), (a, -4.2), (a - 2, -1.6)]
    p.fill(pts, "#f3ead4", width=1.0)


@props.prop
def bowl(p, color="emalj_bla"):
    p.shadow(9, 2.6)
    p.fill([(-9, 0), (-7, -6.5), (7, -6.5), (9, 0)], color, width=1.1)
    p.ell(0, -6.5, 7, 2.5, "#7b4a30", width=0.9)


@props.prop
def slipper(p):
    """Någons toffel."""
    p.shadow(8, 2)
    p.fill([(-8, 0), (-8, -3), (-1, -3.5), (3, -7), (8, -5), (9.5, 0)], "mossa_rod", width=1.0)
    p.ell(-4, -3, 3.6, 1.4, "#5a3a30", width=0.7, n=9)


def _arch(c, s, u, w, h):
    """Den rundade öppningen, med halm som sticker ut."""
    r = w / 2
    if b := c.pa_hus(s.at(u, h)):
        b.oppen += [s.at(u - r, 0), s.at(u + r, 0)]
    hole = [(u - r, 0), (u + r, 0), (u + r, h - r)] + [(u + r * math.cos(t), h - r + r * math.sin(t)) for t in [math.pi * i / 8 for i in range(1, 8)]] + [(u - r, h - r)]
    edge = [(u + (a - u) * 1.24, v * 1.09) for a, v in hole]
    c.fill(s.path(edge, step=6), c.f.trim if c.torpet else "#fbf8f0", width=1.15)
    q = s.path(hole, step=6)
    c.path(q, "morker", 1.0)
    with c.clip(q):
        x, y = s.at(u, 0)
        props.hay_heap(c, x + 1, y + 1, r=r * 0.95, s=1.0)
        c.shade(s.rect(u - r, h * 0.55, w, h * 0.5), opacity=0.6, blur=4)
    c.ink(q, closed=True, width=1.4)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=46, seed=733, faction=faction, frame=frame)
    b = c.height
    y = b - 62
    c.ground(64, b - 36, 60, 32, opacity=0.5)
    kennel = House(x=9, y=y, w=60, d=38, wall=33, rise=25, form="gavel", roof={"torpet": "papp", "storgarden": "tegel"}, base=3, overhang=6, lean=0.05,
                   openings=[Gate(30, 27, 30, leaves=0)] if frame else [])
    if not frame:
        # Den nötta ringen: så långt kedjan räcker
        with c.bit("mark"):
            c.wash(ellipse_points(80, b - 32, 40, 20, n=24), "jord_mork", opacity=0.42, wet=1.1, solid=False)
            c.wash(ellipse_points(80, b - 32, 26, 11, n=20), "jord", opacity=0.55, wet=1.0, solid=False)
    kennel.render(c)
    if frame:
        site_clutter(c)
        bone(c, 62, b - 20, rot=-0.3)
        return c
    _arch(c, kennel.front(), 30, 28, 33)
    # Stolpen med ringen, och kedjan som ligger i en båge ut på gården
    px, py = 112, b - 58
    ribbon(c, [(px, py + 2), (px + (2 if c.torpet else 0), py - 24)], 6.4, c.f.raw if c.torpet else "vitt_tra", ink=1.2)
    c.ink(ellipse_points(px - 3, py - 15, 3, 3.6, n=10), width=1.6, closed=True, color="#4a5154", opacity=1)
    chain(c, px - 4, py - 11, pts=[(0, 0), (-1, 9), (-4, 16), (-12, 21), (-24, 21), (-33, 25), (-35, 32), (-27, 37)])
    c.ink(ellipse_points(px - 28, py + 27, 4.6, 3.4, n=12), width=2.4, closed=True, color="halsband", opacity=1)
    bowl(c, 20, b - 32, color="emalj_bla" if c.torpet else "#d8dcd8")
    bone(c, 38, b - 14, rot=-0.3)
    if c.torpet:
        slipper(c, 110, b - 13)
        props.patch(c, kennel.slopes()[1][1], 22, 18, 17, 13, "rost", 0.12)
        props.weeds(c, 10, y + 6, n=4, h=10)
    else:
        bone(c, 108, b - 12, rot=0.4, s=0.8)
    return c


def build() -> dict[str, str]:
    return variants("hundkojan", draw)
