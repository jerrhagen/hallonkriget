"""Mjölkpallen, 1×1, bara Storgårdens: kannorna på sin pall vid landsvägen, i höjd med mejeribilens flak."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def draw(faction: str = "storgarden", frame: bool = False):
    c = Sheet(1, 1, over=20, seed=760, faction=faction, frame=frame)
    b = c.height
    y = b - 34
    w, d, h = 82, 44, 30
    c.ground(64, y + 4, 60, 26)
    deck = House(x=16, y=y, w=w, d=d, wall=h, rise=0.1, form="pulpet", seed="pall")
    deck._bind(c)
    P = deck.P
    wood = "nytt_tra" if frame else "#c3b596"
    dark = "nytt_tra_mork" if frame else "#8f836c"
    with c.bit("mark"):
        c.glaze([P(-2, 0, 0), P(w + 8, 0, 0), P(w + 6, d, 0), P(0, d, 0)], "skugga", opacity=0.5, blur=4)
    ben = [P(x, q, 0) for x, q in ((4, d - 3), (w / 2, d - 3), (w - 4, d - 3), (4, 2), (w / 2, 2), (w - 4, 2))]
    with c.hus("pall", fot=[((a - 7, q + 3), (a + 7, q + 3)) for a, q in ben]):
        # Stolparna på sina stenar, de bakre först
        for x, q in ((4, d - 3), (w / 2, d - 3), (w - 4, d - 3), (4, 2), (w / 2, 2), (w - 4, 2)):
            px, py = P(x, q, 0)
            props.stone(c, px, py + 3, s=0.85)
            ribbon(c, [(px, py), P(x, q, h - 2)], 6.5, dark if q > 5 else wood, ink=1.1)
        ribbon(c, [P(4, 2, 5), P(w / 2, 2, h - 5)], 3.6, wood)
        ribbon(c, [P(w - 4, 2, 5), P(w / 2, 2, h - 5)], 3.6, wood)
        ribbon(c, [P(-2, 0, h - 2), P(w + 2, 0, h - 2)], 5.0, wood, ink=1.0)
        ribbon(c, [P(w, 0, h - 2), P(w, d, h - 2)], 4.4, dark, ink=1.0)
        # Däcket: plank på längden bakåt, med glipor
        n = 8
        with c.own_rng("dack"):
            for i in range(n):
                if frame and i > 4:
                    continue
                a, e = -4 + (w + 8) * i / n, -4 + (w + 8) * (i + 1) / n - 1.0
                o = c.rng.uniform(-2, 2)
                q = [P(a, -5 + o, h), P(e, -5 + o, h), P(e, d + 4, h), P(a, d + 4, h)]
                c.fill(q, c.rng.choice([wood, wood, "#d3c7a9" if not frame else "#e8c792"]), width=1.1)
                c.fill([q[0], q[1], (q[1][0], q[1][1] + 4), (q[0][0], q[0][1] + 4)], dark, width=0.9)
                c.ink([P((a + e) / 2, 4, h), P((a + e) / 2 + 1, d * 0.7, h)], width=0.5, opacity=0.5)
    if frame:
        site_clutter(c)
        return c
    with c.hus("pall"):
        # Mjölken som väntar på bilen
        churns = [(16, 34), (38, 36), (60, 34), (26, 16), (50, 15)]
        for i, (x, q) in enumerate(churns):
            px, py = P(x, q, h)
            with c.vara("mjolk", "in", i + 1):
                g.churn(c, px, py, s=1.12)
        # Kaffet som mejeribilen lämnade
        for i, (x, q) in enumerate(((76, 24), (74, 8))):
            px, py = P(x, q, h)
            with c.vara("kaffe", "ut", i + 1):
                c.fill([(px - 7, py), (px - 7, py - 13), (px + 7, py - 13), (px + 7, py)], "mossa_rod", width=1.1)
                c.fill([(px - 7, py - 5), (px - 7, py - 9), (px + 7, py - 9), (px + 7, py - 5)], "halmgult_ljus", width=0.7)
                c.fill(ellipse_points(px, py - 13, 7, 2.5, n=12), "halmgult", width=0.9)
    # Pallen att kliva på, och hinken som kannorna sköljs med
    for i in (0, 1):
        ribbon(c, [(88 + i * 15, y + 16), (88 + i * 15, y + 7)], 3, dark, ink=0.9)
    c.fill([(84, y + 7), (89, y + 2), (110, y + 2), (107, y + 7)], wood, width=1.1)
    c.fill([(84, y + 7), (107, y + 7), (107, y + 10), (84, y + 10)], dark, width=0.9)
    props.bucket(c, 32, b - 13, s=0.95)
    c.kalla("fjaril", (30, y - 40), "alltid")
    props.weeds(c, 14, y + 7, n=5, h=12)
    props.weeds(c, 119, y - 2, n=4, h=12)
    return c


def build() -> dict[str, str]:
    return variants("mjolkpallen", draw, factions=("storgarden",))
