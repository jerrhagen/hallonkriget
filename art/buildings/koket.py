"""Köket, 2×2: sommarköket med öppen lucka mot gården, järnspis, pannkakor på disken och syltkok på trefot."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def _kitchen(c, s, u0, u1, v0, v1):
    """Vitmurad spishäll med järnspisen, och kopparkastruller på rad."""
    w, h = u1 - u0, v1 - v0
    c.path(s.path([(u0, v0), (u1, v0), (u1, v1), (u0, v1)]), "#8d7a62", 1.0)
    c.shade(s.rect(u0, v0 + h * 0.5, w, h * 0.5), opacity=0.5, blur=5)
    x, y = s.at((u0 + u1) / 2 + 5, v0)
    c.fill([(x - 27, y + 2), (x - 27, y - h), (x + 40, y - h), (x + 40, y + 2)], "puts", width=1.0)
    c.shade([(x - 27, y - h * 0.45), (x - 27, y - h), (x + 40, y - h), (x + 40, y - h * 0.45)], opacity=0.35, blur=4)
    g.cooker(c, x + 8, y + 10, s=0.95)
    a, b = s.at(u0, v1 - 7), s.at(u1, v1 - 7)
    c.line(a, b, width=1.8)
    for t, r in ((0.12, 6.5), (0.31, 5.4), (0.48, 4.6)):
        px, py = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        c.line((px, py), (px, py + 6), width=1.4)
        c.fill(ellipse_points(px, py + 6 + r, r, r, n=14), g.KOPPAR, width=1.0)
        c.path(ellipse_points(px - r * 0.3, py + 5 + r * 0.7, r * 0.35, r * 0.25, n=8), g.KOPPAR_LJUS, 0.95)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=58, seed=611, faction=faction, frame=frame)
    b = c.height
    y = b - 62
    c.ground(130, y + 14, 122, 40)
    house = House(x=30, y=y, w=174, d=88, wall=76, rise=56, form="langsida", walls="panel", roof="tegel",
                  openings=[Gate(57, 88, 42, v=25, leaves=0, inside=_kitchen), Door(143, w=28, h=55, style="delad"),
                            Window(46, 34, 34, 24, panes=(2, 2), curtain="#efe6d2", wall="side")],
                  chimneys=[Chimney(0.36, w=28, h=34, d=18, kind="puts", lean={"torpet": -6, "storgarden": 0})])
    house.render(c)
    if frame:
        site_clutter(c)
        g.jam_pot(c, 112, b - 22, s=1.0)
        return c
    front = house.front()
    # Disken under luckan, med det som är färdigt
    q = front.path([(6, 21), (108, 21), (108, 26), (6, 26)])
    c.shade([(px, py + 6) for px, py in q], opacity=0.45, blur=2)
    top = [front.at(8, 25), front.at(106, 25), (front.at(109, 25)[0], front.at(109, 25)[1] + 7), (front.at(5, 25)[0], front.at(5, 25)[1] + 7)]
    c.fill(top, "#d9b684", width=1.3)
    c.fill([top[3], top[2], (top[2][0], top[2][1] + 4), (top[3][0], top[3][1] + 4)], "#b98d55", width=1.0)
    for u in (16, 98):
        px, py = front.at(u, 17)
        ribbon(c, [(px, py), front.at(u, 5)], 3, "#b98d55", ink=0.8)
    px, py = front.at(33, 21)
    g.pancakes(c, px, py, s=1.15, n=8)
    c.kalla("anga", (px, py - 14))
    for i, u in enumerate((66, 79, 92)):
        px, py = front.at(u, 21)
        g.jam_jar(c, px, py, s=1.05, cloth=("mossa_rod", "bla_farg", "#f1e9d6")[i] if c.torpet else "#f1e9d6")
    if c.torpet:
        roof = house.slopes()[1][1]
        props.patch(c, roof, 150, 40, 24, 19, "rost", 0.12)
        props.roof_ladder(c, roof, 76, 0, roof.h * 0.92, w=11)
        props.weeds(c, 42, y + 8, n=5)
        g.small_door(c, *front.at(118, 0), s=0.72)
    # Gården: syltkoket, hallonen, äggen och mjölken
    g.jam_pot(c, 62, b - 20, s=1.12)
    props.crate(c, 112, b - 14, contents="hallon", s=0.95)
    props.milk_can(c, 214, y + 8, s=0.95)
    props.basket(c, 236, b - 34, fill_color="agg", s=0.9)
    if c.torpet:
        props.split_wood(c, 26, b - 12, n=5, spread=10, s=0.9)
        props.bush(c, 226, y - 10, r=14, berries="hallon")
    else:
        props.flower_pot(c, 130, y + 9, s=0.8)
    return c


def build() -> dict[str, str]:
    return variants("koket", draw)
