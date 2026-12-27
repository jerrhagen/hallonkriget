"""Mangårdsbyggnaden, 3×3, bara Storgårdens: vit och i två våningar, med balkong på pelare och flaggstång på gårdsplanen."""
import math

from husdelar_g3a import gable_front, plane
from kit import *

ONLY_2X = True


def _portico(c, house, u, w=78, d=32, h=70, frame=False):
    """Förstukvisten med balkong: två pelare, golv av sten, bröstning med spjälor."""
    P = lambda a, q, v: house.P(u - w / 2 + a, -q, v)  # noqa: E731
    white = "nytt_tra" if frame else "#fbf8f0"
    a0, a1 = P(-3, d + 4, 0), P(w + 3, d + 4, 0)
    with c.bit("mark"):
        c.glaze([(a0[0] - 2, a0[1] - 3), (a1[0] + 14, a1[1] - 8), (a1[0] + 18, a1[1] + 6), (a0[0] + 2, a0[1] + 7)], "skugga", opacity=0.42, blur=3)
    c.i_hus().sten += [(P(-3, d + 3, 0), P(w + 3, d + 3, 0), "fram"), (P(w + 3, d + 3, 0), P(w + 3, 0, 0), "sida")]
    c.i_hus().steg.append((P(w / 2, d + 28, -4), 27, 0))
    f = 9
    if not frame:
        c.fill([P(w + 3, d + 3, 0), P(w + 3, 0, 0), P(w + 3, 0, f), P(w + 3, d + 3, f)], "granit_mork", width=1.0)
        plane(c, [P(-3, d + 3, f), P(w + 3, d + 3, f), P(w + 3, 0, f), P(-3, 0, f)], "#c2bbb0", blots=("#a9a298", "#d5cfc4"))
        c.fill([P(-3, d + 3, 0), P(w + 3, d + 3, 0), P(w + 3, d + 3, f), P(-3, d + 3, f)], "granit", width=1.2)
        c.shade([P(-3, d * 0.6, f), P(w + 3, d * 0.6, f), P(w + 3, 0, f), P(-3, 0, f)], opacity=0.45, blur=3)
        # Väggen under balkongen ligger i skugga
        c.shade([P(0, 0, f), P(w, 0, f), P(w, 0, h - 4), P(0, 0, h - 4)], opacity=0.30, blur=4)
    for x in (5, w - 5):
        ribbon(c, [P(x, d, f if not frame else 0), P(x, d, h)], 7.5, white, ink=1.2)
        if not frame:
            for v in (f + 2, h - 3):
                q = P(x, d, v)
                c.fill([(q[0] - 6, q[1] + 2), (q[0] + 6, q[1] + 2), (q[0] + 5.4, q[1] - 2), (q[0] - 5.4, q[1] - 2)], white, width=0.95)
            top, foot = P(x + 1.6, d, h - 6), P(x + 1.6, d, f + 4)
            c.ink([top, foot], width=0.6, opacity=0.4)
    # Bjälklaget och bröstningen
    deck = "nytt_tra" if frame else "#d9d6cc"
    c.fill([P(w + 3, d + 3, h), P(w + 3, 0, h), P(w + 3, 0, h + 6), P(w + 3, d + 3, h + 6)], "skiffer_ljus" if not frame else "nytt_tra_mork", width=1.0)
    plane(c, [P(-3, d + 3, h + 6), P(w + 3, d + 3, h + 6), P(w + 3, 0, h + 6), P(-3, 0, h + 6)], deck)
    c.fill([P(-3, d + 3, h), P(w + 3, d + 3, h), P(w + 3, d + 3, h + 6), P(-3, d + 3, h + 6)], white, width=1.15)
    r0, r1 = h + 6, h + 25
    if frame:
        return
    for q in (0.33, 0.66):
        ribbon(c, [P(w + 1, d * q, r0), P(w + 1, d * q, r1)], 2.0, "skiffer_ljus", ink=0.65)
    ribbon(c, [P(w + 1, d, r1), P(w + 1, 0, r1)], 3.2, white, ink=0.9)
    ribbon(c, [P(-1, d, r1), P(-1, 0, r1)], 3.2, white, ink=0.9)
    n = 13
    for i in range(n + 1):
        x = -1 + (w + 2) * i / n
        ribbon(c, [P(x, d + 1, r0), P(x, d + 1, r1)], 4.0 if i in (0, n) else 2.3, white, ink=0.7)
    ribbon(c, [P(-3, d + 1, r1), P(w + 3, d + 1, r1)], 4.0, white, ink=1.0)
    # Blomlådan på räcket
    a, b = P(18, d + 2, r1 - 2), P(w - 18, d + 2, r1 - 2)
    c.fill([(a[0], a[1]), (b[0], b[1]), (b[0] - 1, b[1] + 7), (a[0] + 1, a[1] + 7)], "skiffer", width=0.95)
    with c.own_rng("balkonglada"):
        r = c.rng
        for k in range(46):
            x, y = r.uniform(a[0], b[0]), a[1] + r.uniform(-8, 3)
            c.path(ellipse_points(x, y, 2.8, 2.1, n=7, rot=r.uniform(0, 3)), r.choice(["mossgront", "gron_farg", "mossgront_mork"]) if k < 28 else "pelargon", 0.95)
    # Trappan, bred och låg
    m = w / 2
    for i, v in enumerate((6, 3, 0)):
        e0, e1 = d + 3 + i * 8, d + 12 + i * 8
        k = 21 + i * 3
        t = [P(m - k, e0, v), P(m + k, e0, v), P(m + k + 1, e1, v), P(m - k - 1, e1, v)]
        c.fill([t[3], t[2], (t[2][0], t[2][1] + 4), (t[3][0], t[3][1] + 4)], "granit_mork", width=1.0)
        c.fill(t, "#c2bbb0", width=1.05)


@props.prop
def flagpole(p, h=250):
    """Vit flaggstång med knopp och en vimpel som står ut i vinden."""
    p.shadow(9, 3)
    p.fill([(-7, 1), (-5, -9), (5, -9), (7, 1)], "granit", width=1.1)
    c = p.c
    a, b = p.m([(0, -8), (0, -h)])
    ribbon(c, [a, b], 4.6, "#fbf8f0", ink=1.05)
    p.ell(0, -h - 3, 4, 4, "#d9a53c", width=1.0, n=12)
    p.ink([(3.4, -h + 6), (4.2, -h * 0.5), (3.4, -26)], width=0.7, amp=0.4)
    # Vimpeln, blå med gult band, smalnar av mot spetsen. Den ritas åt vänster: där finns det plats i bilden,
    # och vyn spänner upp den åt det håll det blåser.
    with p.part("vimpel", (-2.5, -h + 16), "vaj", at_hall=-1):
        n = 9
        ov = [(-2.5 - 96 * i / n, -h + 7 + 8.0 * i / n) for i in range(n + 1)]
        un = [(-2.5 - 96 * i / n, -h + 27 - 9.0 * i / n) for i in range(n + 1)]
        p.fill(ov + un[::-1], "emalj_bla", width=1.2)
        p.flat([(x, y + 6.2 - 4.4 * i / n) for i, (x, y) in enumerate(ov)] + [(x, y - 6.2 + 4.4 * i / n) for i, (x, y) in reversed(list(enumerate(un)))], "smorblomma", 1.0)
        p.ink([(-26, -h + 9), (-27, -h + 25)], width=0.5, opacity=0.35)
        p.ink([(-56, -h + 12), (-57, -h + 22)], width=0.5, opacity=0.35)


@props.prop
def box_ball(p, r=13):
    """Klippt buxbomsklot i vit balja."""
    p.shadow(r, 4)
    p.fill([(-r * 0.62, 0), (-r * 0.75, -13), (r * 0.75, -13), (r * 0.62, 0)], "vitt_tra", width=1.1)
    p.ink([(-r * 0.7, -9.5), (r * 0.7, -9.5)], width=1.5, color="skiffer")
    props.bush(p.c, p.x, p.y - 12 * p.s, s=p.s, r=r)


@props.prop
def flower_ring(p, rx=30, ry=13):
    """Rundel med blommor och ett solur i mitten."""
    p.shadow(rx, ry)
    q = p.r
    p.fill(ellipse_points(0, 0, rx, ry, n=24), "jord_mork", width=1.1)
    for i in range(20):
        t = math.tau * i / 20
        if math.sin(t) < 0:
            props.stone(p.c, p.x + rx * math.cos(t), p.y + ry * math.sin(t) + 2, s=0.52, color="#c8c1b6")
    def flowers(lo, hi, n):
        for _ in range(n):
            t, k = q.uniform(lo, hi), q.uniform(0.35, 0.88)
            a, b = rx * k * math.cos(t), ry * k * math.sin(t)
            p.flat(ellipse_points(a, b - 3, 3.2, 2.2, n=7, rot=q.uniform(0, 3)), q.choice(["mossgront", "gron_farg", "mossgront_mork"]), 0.95)
            if q.random() < 0.62:
                p.dot(a + q.uniform(-1, 1), b - 7, q.uniform(1.7, 2.5), color=q.choice(["prastkrage", "pelargon", "klover", "smorblomma"]), opacity=1)
    flowers(math.pi, math.tau, 40)
    p.fill([(-5, 1), (-3.4, -20), (3.4, -20), (5, 1)], "#c8c1b6", width=1.1)
    p.ell(0, -21, 8.6, 3.4, "#d8d2c6", width=1.1)
    p.fill([(-2, -21), (4, -21), (4, -29)], "#b98a3a", width=0.9)
    flowers(0, math.pi, 40)
    for i in range(20):
        t = math.tau * i / 20
        if math.sin(t) >= 0:
            props.stone(p.c, p.x + rx * math.cos(t), p.y + ry * math.sin(t) + 2, s=0.56, color="#d3ccc1")


LACE = "#f3eee0"


def _fasad(c, house, front, m):
    """Frontespisen med det runda fönstret, bandet mellan våningarna och förstukvisten."""
    bay = gable_front(c, house, m, 86, 46, openings=[Door(43, w=32, h=54, v=9, style="spegel", color="skiffer", step=False),
                                                      Door(43, w=24, h=40, v=78, color="#fbf8f0", window=True, step=False)])
    wx, wy = bay.front().at(43, 150)
    c.fill(ellipse_points(wx, wy, 10.5, 10.5, n=18), "#fbf8f0", width=1.15)
    c.fill(ellipse_points(wx, wy, 7.4, 7.4, n=16), "glas", width=0.95)
    c.path(ellipse_points(wx - 2, wy - 2.4, 3.4, 2.4, n=9, rot=-0.6), "#a9c4cf", 0.6)
    c.ink([(wx - 7, wy), (wx + 7, wy)], width=1.6, color="#fbf8f0", opacity=1, taper=False)
    c.ink([(wx, wy - 7), (wx, wy + 7)], width=1.6, color="#fbf8f0", opacity=1, taper=False)
    # Våningsbandet mellan raderna av fönster
    for u0, u1 in ((5, m - 44), (m + 44, house.w - 5)):
        ribbon(c, front.line((u0, 80), (u1, 80)), 4.6, "skiffer_ljus", ink=0.8)
    _portico(c, house, m)
    # Balkongen på sina pelare, frontespisen har spelet redan, och skorstenen som inte ryker
    a, b = house.P(m - 42, -36, 0), house.P(m + 42, -36, 0)
    for x in (a[0] + 4, b[0] - 12):
        c.kast(x, x + 8, a[1], 70, djup=8)
    c.kast(a[0], b[0], a[1], 95, 66, djup=34)
    x, y0 = house.ridge(0.22)
    c.kast_pa_taket(house, x - 12, x + 12, y0 - 34)


def draw(faction: str = "storgarden", frame: bool = False):
    c = Sheet(3, 3, over=62, seed=190, faction=faction, frame=frame)
    b = c.height
    y = b - 108
    c.ground(192, y + 32, 187, 68, color="grus", opacity=0.55)
    m = 132
    low, high = 27, 95
    house = House(x=60, y=y, w=264, d=94, wall=144, rise=56, form="langsida", walls="panel", roof="tegel", base=11, overhang=9,
                  openings=[Door(m, w=32, h=54, v=9, style="spegel", color="skiffer", step=False)]
                  + [Window(u, low, 25, 36, curtain=LACE) for u in (30, 72, 192, 234)]
                  + [Window(u, high, 23, 29, curtain=LACE, panes=(2, 2)) for u in (30, 72, 192, 234)]
                  + [Window(54, v, 38, h, curtain=LACE, panes=p, wall="side") for v, h, p in ((30, 34, (2, 3)), (97, 28, (2, 2)))],
                  chimneys=[Chimney(0.22, w=24, h=34, d=16), Chimney(0.77, w=24, h=34, d=16)])
    house.render(c)
    if frame:
        with c.pa(house.front()):
            gable_front(c, house, m, 86, 46)
            _portico(c, house, m, frame=True)
        site_clutter(c)
        return c
    front = house.front()
    # Frontespisen med det runda fönstret
    with c.pa(front):
        _fasad(c, house, front, m)
    flagpole(c, 358, b - 52, h=262)
    box_ball(c, 128, y + 38, r=12)
    box_ball(c, 236, y + 38, r=12)
    props.bench(c, 88, y + 24, w=48)
    props.barrel(c, 334, y + 4, lid=False)
    flower_ring(c, 76, b - 46, rx=34, ry=14)
    props.flower_pot(c, 276, y + 14, s=0.95)
    props.flower_pot(c, 294, y + 15, s=0.95)
    props.fence_line(c, (12, b - 9), (152, b - 9), h=18)
    props.fence_line(c, (232, b - 9), (372, b - 9), h=18)
    # Grindstolparna mot vägen
    for x in (157, 227):
        ribbon(c, [(x, b - 7), (x, b - 34)], 7.5, "#fbf8f0", ink=1.15)
        c.fill(ellipse_points(x, b - 38, 5, 5, n=12), "#fbf8f0", width=1.1)
    return c


def build() -> dict[str, str]:
    return variants("mangardsbyggnaden", draw, factions=("storgarden",))
