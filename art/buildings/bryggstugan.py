"""Bryggstugan, 2×2: en jättetunna med tapp som halva huset, jäskaret på gården och humle på väggen."""
from husdelar_g3b import flaskback, jattetunna, kar
from kit import *

ONLY_2X = True


def _panna(c, s, u0, u1, v0, v1):
    """Kopparpannan på sin murade eldstad."""
    x, y = s.at((u0 + u1) / 2, v0 + 3)
    p = props.Pen(c, x, y)
    p.fill([(-19, 0), (-18, -17), (18, -17), (19, 0)], "#a5593d", width=1.1)
    for v in (-5.5, -11.5):
        p.ink([(-18, v), (18, v)], width=0.7)
    p.fill([(-6, 0), (-6, -8), (0, -11), (6, -8), (6, 0)], "morker", width=0.9)
    p.fill([(-16, -17), (-18, -30), (-14, -36), (14, -36), (18, -30), (16, -17)], "#c9854a", width=1.2)
    p.ell(0, -36, 14.5, 4, "#e6d2a2", width=1.0)
    p.ink([(-12, -22), (-13, -31)], width=1.6, color="#f0c79a", opacity=0.9)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=16, seed=904, faction=faction, frame=frame)
    b = c.height
    y = b - 62
    c.ground(130, y + 14, 120, 40)
    with c.mura(liv.VAGG, y + 10, y - 100):
        jattetunna(c, 57, y + 4, r=43, d=62)
    house = House(x=108, y=y, w=100, d=80, wall=72, rise=46, form="gavel", walls={"torpet": "g3b_timmer", "storgarden": "sten"},
                  roof={"torpet": "torv", "storgarden": "plat"}, base=5,
                  openings=[Gate(72, 44, 54, leaves=3, inside=_panna), Window(24, 30, 19, 21, panes=(2, 2)),
                            Window(40, 28, 34, 22, panes=(2, 2), wall="side")],
                  chimneys=[Chimney(0.62, w=17, h=26, kind="sten", lean={"torpet": 5, "storgarden": 0}, drop=0.2)])
    house.render(c)
    if frame:
        site_clutter(c)
        return c
    front = house.front()
    props.climber(c, front, 3, 74, w=20, color="#8fa04c", bloom="#d3d68a")
    if c.torpet:
        props.ladder(c, 14, y + 12, h=92, lean=12, w=13)     # småfolket kommer upp till sprundet
    props.bucket(c, 60, y + 14, s=0.9)
    kar(c, 104, b - 22, s=1.0)
    c.kalla("bubblor", (104, b - 50))
    props.barrel(c, 226, y + 10, s=0.95, lid=True)
    flaskback(c, 228, b - 24, s=1.0)
    if c.torpet:
        flaskback(c, 36, b - 16, s=0.95)
    else:
        props.barrel(c, 34, b - 18, s=0.95, lid=True)
    return c


def build() -> dict[str, str]:
    return variants("bryggstugan", draw)
