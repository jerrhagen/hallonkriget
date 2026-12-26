"""Bagarstugan, 2×2: den stora murade bakugnen utanpå gaveln och knäckebröden som hänger på sin stång."""
from husdelar_g3b import bakpall, brodstang, grissla, murstock, uppradda
from kit import *

ONLY_2X = True


def _bak(c, s, u0, u1, v0, v1):
    """Bakbordet i dörren, med bröd på stång ovanför."""
    x, y = s.at(u0, v0 + 3)
    w = u1 - u0
    p = props.Pen(c, x, y)
    with c.own_rng("brod"):
        p.stick((-2, -38), (w + 2, -38), 2.2, "#c79a5c")
        uppradda(p, [(7 + i * (w - 10) / 3, 6.2) for i in range(4)], -38, -2, 2.2)
    p.fill([(2, -14), (6, -21), (w + 4, -21), (w - 1, -14)], "#dcb67a", width=1.0)
    p.fill([(2, -14), (w - 1, -14), (w - 1, 0), (2, 0)], "#a57c48", width=1.0)
    for a in (12, 24, 35):
        p.ell(a, -20.5, 5.6, 3.8, "#d9b07a", width=0.8, n=10)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=48, seed=815, faction=faction, frame=frame)
    b = c.height
    y = b - 62
    c.ground(130, y + 14, 120, 40)
    house = House(x=74, y=y, w=134, d=84, wall=68, rise=60, form="langsida", walls="puts", roof="tegel",
                  openings=[Window(31, 27, 24, 26, curtain="#efe6d2", panes=(2, 2)), Gate(100, 42, 53, leaves=3, inside=_bak),
                            Window(42, 30, 36, 24, panes=(2, 2), wall="side")])
    house._bind(c)
    with c.hus("bak", fot=[((14, y + 3), (76, y + 3)), *house.foten()]):
        with c.mura(liv.SKORSTEN, y + 3, y - 209):
            murstock(c, 14, y + 3, 62, 212, w_top=36)
        house.render(c)
    if frame:
        site_clutter(c)
        return c
    # Brödspaden åker in i ugnen och ut igen när någon bakar
    grissla(c, 131, y + 7, h=54, lean=2, s=0.8)       # den som inte används: bagaren gräddar med sin egen
    props.sack(c, 218, y + 8, color="#ece3cd")
    props.sack(c, 232, y + 13, s=0.88, flip=-1, color="#ece3cd")
    props.woodpile(c, 27, b - 22, w=36, h=18)
    bakpall(c, 57, b - 43)
    brodstang(c, 142, b - 14, w=56, h=40, n=4, r=13.5)
    if c.torpet:
        props.weeds(c, 206, y + 9, n=5)
        props.bucket(c, 222, b - 18, s=0.9)
    else:
        props.bucket(c, 226, b - 20)
    return c


def build() -> dict[str, str]:
    return variants("bagarstugan", draw)
