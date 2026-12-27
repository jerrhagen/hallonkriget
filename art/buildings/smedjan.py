"""Smedjan, 2×2: grästak och bred skorsten av sten, glöd i ässjan och ett stort städ på gården."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def _forge(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 6)
    h = v1 - v0
    for u in (u0 + 6, u0 + 14, u1 - 7):
        a = s.at(u, v1 - 8)
        c.line(a, (a[0], a[1] + 20), width=1.8, color="#8b9496")
        c.fill(ellipse_points(a[0], a[1] + 21, 2.6, 3.4, n=8), g.JARN, width=0.8)
    g.forge(c, x + 9, y, w=48, h=20, top=h)
    g.bellows(c, x - 21, y + 4, s=0.8)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=66, seed=512, faction=faction, frame=frame)
    b = c.height
    y = b - 64
    c.ground(130, y + 14, 122, 40)
    house = House(x=34, y=y, w=164, d=88, wall=82, rise=50, form="langsida", walls={"torpet": "sten", "storgarden": "puts"},
                  roof={"torpet": "torv", "storgarden": "plat"}, overhang=9,
                  openings=[Gate(120, 72, 56, leaves=2, inside=_forge), Window(38, 30, 26, 22, panes=(2, 2)),
                            Window(46, 26, 34, 22, panes=(2, 2), wall="side")],
                  )
    house.render(c)
    if frame:
        site_clutter(c)
        g.anvil(c, 112, b - 18, s=1.2)
        return c
    x, fy = house.slopes()[1][1].at(104, 62)
    with c.mura(liv.SKORSTEN, fy, fy - 90):
        g.forge_chimney(c, x, fy, lean=5 if c.torpet else 0)
    with c.pa(house.front()):
        c.kast_pa_taket(house, x - 22, x + 22, fy - 34, djup=22)
        c.kast_pa_taket(house, x - 14, x + 16, fy - 89, djup=20)
    front = house.front()
    for u, v, r in ((104, 68, 15), (124, 70, 17), (142, 67, 12)):       # sot över porten
        c.glaze(ellipse_points(*front.at(u, v), r, 7, n=12), "#2e2621", opacity=0.38, blur=4)
    for i, u in enumerate((12, 66)):
        props.horseshoe(c, *front.at(u, 40 + (i % 2) * 1.5), s=1.15, rot=0.1 * (i - 1) if c.torpet else 0)
    # Hjulringen som är klar, och högafflarna mot väggen så länge de är kvar
    g.tyre(c, 38, y + 7, s=1.05)
    for i, x in enumerate((84, 94)):
        with c.vara("hogaffel", "ut", i + 1):
            props.tool(c, x, y + 4, kind="hogaffel", h=46, lean=2)
    g.trough(c, 226, y + 14, s=0.95, w=36)
    g.anvil(c, 88, b - 13, s=1.3)
    c.kalla("gnistor", (88, b - 64))
    if c.torpet:
        props.weeds(c, 26, y + 6, n=5)
    props.grindstone(c, 226, b - 13, s=1.0)
    return c


def build() -> dict[str, str]:
    return variants("smedjan", draw)
