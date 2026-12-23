"""Skrotboden, 1×1: ett skjul av gammal plåt som svämmar över av rostiga saker."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def _scrap(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 2)
    g.stovepipe(c, x - 16, y, h=34, lean=-3)
    g.stovepipe(c, x + 14, y, h=36, lean=4, r=4)
    g.scrap_pile(c, x, y + 1, w=u1 - u0 + 8, h=32, n=17)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=56, seed=655, faction=faction, frame=frame)
    b = c.height
    y = b - 44
    c.ground(64, y + 9, 60, 25)
    shed = House(x=12, y=y, w=78, d=46, wall=46, rise=17, form="halvtak_h", walls="gles", roof="plat", roof_color={"torpet": None, "storgarden": "#b0683f"}, base=3, overhang=7,
                 wall_color={"torpet": "#a06a4a", "storgarden": "#a7aeab"}, wall_dark={"torpet": "#744a36", "storgarden": "#858c8b"},
                 openings=[Gate(43, 58, 40, leaves=0, inside=_scrap)])
    if not frame and not c.torpet:
        for i in range(4):                       # sorterade rör, högre än taket
            g.stovepipe(c, 118 - i * 5, y - 20 + i * 4, h=(84, 70, 92, 62)[i], r=3.4, lean=-2, color=("#96633f", "#8b9496", "#a8623a", "#b8764a")[i])
    shed.render(c)
    if frame:
        site_clutter(c)
        g.gear(c, 101, y + 6, r=15)
        return c
    roof = shed.slopes()[0][1]
    if c.torpet:
        props.patch(c, roof, 14, 34, 18, 22, "rost", 0.1)
        g.bicycle(c, *roof.at(24, 50), s=0.92, rot=0.16)
        g.gear(c, 96, b - 14, r=17)
        g.old_kettle(c, 24, b - 11, s=0.95)
        g.coil(c, 38, b - 10)
        props.weeds(c, 118, y + 6, n=4)
    else:
        gx, gy = shed.slopes()[0][1].at(34, 40)
        with c.part("kugghjul", (gx, gy - 19), "vindsnurr", varv=9):      # skylten, uppställd på taket
            g.gear(c, gx, gy, r=19, color="#8b9496")
        g.gear(c, 96, b - 14, r=16, color="#96633f")
        g.bedstead(c, 27, b - 10, w=32, h=28)
    return c


def build() -> dict[str, str]:
    return variants("skrotboden", draw)
