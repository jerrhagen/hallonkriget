"""Boden, 2×2: gårdens förråd på höga stenar, med loft som skjuter ut och hissbom. Säckarna väller ut genom dörren."""
from svglib import densify

from kit import *

ONLY_2X = True


def _stock(c, s, u0, u1, v0, v1):
    """Det man ser innanför dörren: hyllor och säckar ända upp."""
    x, y = s.at((u0 + u1) / 2, v0)
    w = u1 - u0
    for v in (0.42, 0.72):
        ribbon(c, [s.at(u0, v0 + (v1 - v0) * v), s.at(u1, v0 + (v1 - v0) * v)], 2.6, "gratt_tra", ink=0.8)
    for i, k in enumerate(("#c39a58", "#e9e2d0", "tegel", "#8e9796", "halmgult")):
        a = u0 + 6 + i * w / 5
        px, py = s.at(a, v0 + (v1 - v0) * 0.72 + 1.5)
        c.fill([(px - 3.4, py), (px - 3.8, py - 7), (px + 3.8, py - 7.6), (px + 3.4, py)], k, width=0.8)
        px, py = s.at(a + 2, v0 + (v1 - v0) * 0.42 + 1.5)
        c.fill(ellipse_points(px, py - 3.4, 4.2, 3.6, n=9), ("agg", "#b9684a", "agg", "#c39a58", "#b9684a")[i], width=0.8)
    props.sack(c, x - w * 0.24, y - 2, s=0.92)
    props.sack(c, x + w * 0.24, y - 3, s=0.86, flip=-1)
    props.sack(c, x, y + 1, s=0.95)


@props.prop
def pillar(p, h=17):
    """Stolpsten: smal stubbe med en flat häll ovanpå, så att råttorna inte kommer upp."""
    p.shadow(12, 4)
    p.fill([(-8, 1), (-6, -h + 5), (6, -h + 5), (8, 1), (0, 3)], "granit", width=1.2, dark="granit_mork")
    p.fill([(-12, -h + 5), (-11, -h), (11, -h), (12.5, -h + 5), (0, -h + 6.5)], "#b5aca0", width=1.2)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=104, seed=555, faction=faction, frame=frame)
    b = c.height
    y = b - 60
    c.ground(130, y + 14, 122, 40)
    lift = 16
    x, w, d = 70, 120, 80
    # Pelarna och mörkret under golvet
    pelare = ((x + w + 24, y - 66), (x + w + 13, y - 34), (x + 8, y + 1), (x + w * 0.42, y + 2), (x + w - 7, y + 1))
    with c.hus("bod", fot=[((a - 9, q), (a + 9, q)) for a, q in pelare]):
        c.shade([(x - 2, y - lift), (x + w, y - lift), (x + w + 30, y - lift - 78), (x + w + 34, y - 62), (x + w + 10, y + 5), (x - 4, y + 5)], opacity=0.62, blur=3)
        for a, q in pelare:
            pillar(c, a, q)
    low = House(x=x, y=y - lift, w=w, d=d, wall=58, rise=20, form="gavel", walls={"torpet": "timmer", "storgarden": "panel"}, base=0, shadow=False, seed="nere",
                corners=False if c.torpet else None, lean=0.02,
                openings=[Gate(90, 46, 47, leaves=2, inside=_stock), Window(26, 20, 18, 18, panes=(2, 2))])
    # Loftet skjuter ut åt alla håll
    o = 9
    up = House(x=x - o - 0.342 * o + 1, y=y - lift - 57 + 0.94 * o, w=w + 2 * o, d=d + 2 * o, wall=38, rise=66, form="gavel", walls="panel",
               roof={"torpet": "torv", "storgarden": "tegel"}, base=0, overhang=9, shadow=False, seed="loft", lean=0.02,
               openings=[Hatch(w / 2 + o, 26, 34, 34)])
    if frame:
        with c.hus("bod"):
            low.draw_frame(c, battens=False)
            up.draw_frame(c)
        site_clutter(c)
        return c
    with c.hus("bod"):
        low.draw(c)
        f = low.front()
        c.shade(f.path([(-2, 40), (w + 2, 40), (w + 2, 62), (-2, 62)]), opacity=0.7, blur=4)
        up.draw(c)
        front = up.front()
        # Bjälklagets ändar under loftet
        for i in range(7):
            px, py = front.at(8 + i * (w + 2 * o - 16) / 6, 0)
            c.fill([(px - 3.6, py - 2), (px + 3.6, py - 2), (px + 3.4, py + 5), (px - 3.4, py + 5)], "#c3ae88" if c.torpet else "#c9b48c", width=0.95)
        # Hissbommen med säcken i luften
        m = w / 2 + o
        bx, by = front.at(m, 84)
        ex, ey = bx - 8, by + 21
        ribbon(c, [(bx + 3, by - 6), (ex, ey - 8)], 6, "nytt_tra_mork" if not c.torpet else "gratt_tra", ink=1.2)
        c.ink(ellipse_points(ex + 1, ey, 4.6, 5, n=12), width=1.6, closed=True)
        c.path(ellipse_points(ex + 1, ey, 4, 4.4, n=12), "#7b6146", 1.0)
        sx, sy = ex + 1, y - 66
        with c.part("hisssack", (ex + 2, ey + 4), "pendel", grader=5):
            c.ink([(ex + 2, ey + 4), (sx, sy - 26)], width=1.5, color="#7d5c30", opacity=1)
            props.sack(c, sx, sy, s=1.0)
        # Trappan av kluvna stockar upp till dörren
        dx, dy = low.front().at(90, 0)
        for i, (v, k) in enumerate(((3, 25), (11, 28))):
            q = [(dx - k, dy + v), (dx + k, dy + v), (dx + k + 1, dy + v + 7.5), (dx - k - 1, dy + v + 7.5)]
            c.shade([(a + 2, e + 4) for a, e in q], opacity=0.4, blur=2)
            c.fill(densify(q, True, 7), "#a08f74" if c.torpet else "#c9b48c", width=1.1)
        c.i_hus().steg.append(((dx, dy + 18), 28, 0))
    # Varorna som inte får plats
    props.barrel(c, 36, y + 4, lid=True)
    props.barrel(c, 54, y + 13, lid=True, s=0.92)
    props.crate(c, 28, y + 30, contents="#b9684a", s=1.05)
    props.sack(c, 56, y + 38, s=1.0)
    props.sack(c, 74, y + 42, s=0.88, flip=-1)
    props.sack(c, 218, y + 22, s=1.05)
    props.milk_can(c, 236, y + 10, s=0.95)
    props.basket(c, 238, y + 38, fill_color="agg", s=0.95)
    if c.torpet:
        props.weeds(c, 100, y + 8, n=5, h=10)
        props.lumber(c, 122, b - 12, w=52, n=2, s=0.9)
    return c


def build() -> dict[str, str]:
    return variants("boden", draw)
