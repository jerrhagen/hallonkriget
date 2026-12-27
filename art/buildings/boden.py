"""Boden, 2×2: gårdens förråd på höga stenar, med loft som skjuter ut och hissbom. Innanför dörren och på gården står det som finns i förrådet."""
from svglib import densify

from kit import *

ONLY_2X = True


def _stock(c, s, u0, u1, v0, v1):
    """Det man ser innanför dörren: hyllorna, och på dem en av varje vara som finns i förrådet. Säckarna står på golvet."""
    x, y = s.at((u0 + u1) / 2, v0)
    w = u1 - u0
    for v in (0.42, 0.72):
        ribbon(c, [s.at(u0, v0 + (v1 - v0) * v), s.at(u1, v0 + (v1 - v0) * v)], 2.6, "gratt_tra", ink=0.8)
    for i, (uppe, nere) in enumerate((("sylt", "jarn"), ("svagdricka", "skrot"), ("kaffe", "sten"), ("saft", "stickad_mossa"), ("surrogatkaffe", "ull"))):
        px, py = s.at(u0 + 6 + i * w / 5, v0 + (v1 - v0) * 0.72 + 1.5)
        with c.vara(uppe, "forrad"):
            _uppe(c, px, py, uppe)
        px, py = s.at(u0 + 7 + i * w / 5, v0 + (v1 - v0) * 0.42 + 1.5)
        with c.vara(nere, "forrad"):
            _nere(c, px, py, nere)
    for vara, dx, dy, storlek in (("mjol", -0.24, -2, 0.92), ("sad", 0.24, -3, 0.86), ("potatis", 0, 1, 0.95)):
        with c.vara(vara, "forrad"):
            _sack(c, x + w * dx, y + dy, vara, s=storlek)


def _sack(c, x, y, vara, **kw):
    """Säcken som varan bärs i: mjölet vitt med ränder, potatisen öppen, säden med ett ax på."""
    if vara == "mjol":
        props.sack(c, x, y, color="#f3ece0", rand="#5f86b3", **kw)
    elif vara == "potatis":
        props.potato_sack(c, x, y, **kw)
    else:
        props.sack(c, x, y, color="#d9bd7c", rand="#a87a2c", **kw)


def _uppe(c, x, y, vara):
    """Översta hyllan: burken, flaskan, kannan och påsen, med varans egen färg."""
    if vara in ("svagdricka", "saft"):
        c.fill([(x - 2.6, y), (x - 2.6, y - 6), (x - 1.1, y - 8.6), (x - 1.1, y - 11.4), (x + 1.1, y - 11.4), (x + 1.1, y - 8.6), (x + 2.6, y - 6), (x + 2.6, y)],
               "#6b4326" if vara == "svagdricka" else "#c5324c", width=0.8)
        return
    farg = {"sylt": "hallon", "kaffe": "#b9703f", "surrogatkaffe": "#c39a5e"}[vara]
    c.fill([(x - 3.4, y), (x - 3.8, y - 7), (x + 3.8, y - 7.6), (x + 3.4, y)], farg, width=0.8)
    if vara == "sylt":
        c.fill([(x - 4.2, y - 6.4), (x - 3.2, y - 9.4), (x + 3.2, y - 9.8), (x + 4.2, y - 6.8)], "#f1e9d6", width=0.7)
    elif vara == "kaffe":
        c.fill([(x - 2.4, y - 7), (x - 1.2, y - 9.8), (x + 1.2, y - 10), (x + 2.4, y - 7.3)], farg, width=0.7)


def _nere(c, x, y, vara):
    """Nedersta hyllan: det som är tungt eller mjukt."""
    if vara == "jarn":
        for a, b in ((-2.6, 0), (2.6, 0), (0, -3.2)):
            c.fill([(x + a - 2.8, y + b), (x + a - 2, y + b - 3), (x + a + 2, y + b - 3), (x + a + 2.8, y + b)], "#7d8688", width=0.7)
        return
    farg = {"skrot": "rost", "sten": "granit", "stickad_mossa": "bla_farg", "ull": "#efe8d8"}[vara]
    c.fill(ellipse_points(x, y - 3.4, 4.2, 3.6, n=9), farg, width=0.8)
    if vara == "stickad_mossa":
        c.fill([(x - 4.4, y), (x - 4.4, y - 2.4), (x + 4.4, y - 2.4), (x + 4.4, y)], "#f1e9d6", width=0.7)
    elif vara == "skrot":
        c.fill(ellipse_points(x - 0.6, y - 3.6, 1.9, 1.7, n=8), "#4a3a32", width=0.6)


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
    low = House(x=x, y=y - lift, w=w, d=d, wall=58, rise=20, form="gavel", walls={"torpet": "timmer", "storgarden": "panel"}, base=0, shadow=False, upp=lift, seed="nere",
                corners=False if c.torpet else None, lean=0.02,
                openings=[Gate(90, 46, 47, leaves=2, inside=_stock), Window(26, 20, 18, 18, panes=(2, 2))])
    # Loftet skjuter ut åt alla håll
    o = 9
    up = House(x=x - o - 0.342 * o + 1, y=y - lift - 57 + 0.94 * o, w=w + 2 * o, d=d + 2 * o, wall=38, rise=66, form="gavel", walls="panel",
               roof={"torpet": "torv", "storgarden": "tegel"}, base=0, overhang=9, shadow=False, upp=lift + 57, seed="loft", lean=0.02,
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
        with c.vara("mjol", "forrad", 5), c.part("hisssack", (ex + 2, ey + 4), "pendel", grader=5):
            c.ink([(ex + 2, ey + 4), (sx, sy - 26)], width=1.5, color="#7d5c30", opacity=1)
            _sack(c, sx, sy, "mjol", s=1.0)
        # Trappan av kluvna stockar upp till dörren
        dx, dy = low.front().at(90, 0)
        for i, (v, k) in enumerate(((3, 25), (11, 28))):
            q = [(dx - k, dy + v), (dx + k, dy + v), (dx + k + 1, dy + v + 7.5), (dx - k - 1, dy + v + 7.5)]
            c.shade([(a + 2, e + 4) for a, e in q], opacity=0.4, blur=2)
            c.fill(densify(q, True, 7), "#a08f74" if c.torpet else "#c9b48c", width=1.1)
        c.i_hus().steg.append(((dx, dy + 18), 28, 0))
    props.barrel(c, 36, y + 4, lid=True)
    props.barrel(c, 54, y + 13, lid=True, s=0.92)
    # Varorna som inte får plats, så länge de finns i förrådet
    for vara, antal, x, dy, storlek in (("potatis", 3, 28, 30, 1.0), ("mjol", 2, 56, 38, 1.0), ("mjol", 3, 74, 42, 0.88), ("sad", 3, 218, 22, 1.05)):
        with c.vara(vara, "forrad", antal):
            _sack(c, x, y + dy, vara, s=storlek)
    with c.vara("mjolk", "forrad"):
        props.milk_can(c, 236, y + 10, s=0.95)
    with c.vara("agg", "forrad"):
        props.basket(c, 238, y + 38, fill_color="agg", s=0.95)
    with c.vara("brador", "forrad"):
        props.lumber(c, 122, b - 12, w=52, n=2, s=0.9)
    if c.torpet:
        props.weeds(c, 100, y + 8, n=5, h=10)
    return c


def build() -> dict[str, str]:
    return variants("boden", draw)
