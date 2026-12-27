"""Slakteriet, 2×2: ett högt rökhus av sten med rökhuv, och korv på tork i långa rader framför."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def _shop(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 4)
    p = props.Pen(c, x, y)
    w, h = u1 - u0, v1 - v0
    p.stick((-w / 2, -h + 12), (w / 2, -h + 12), 3, "#a57c48")
    for a in (-w * 0.32, -w * 0.08, w * 0.15, w * 0.36):              # krokarna. Korven hänger på ställningen
        p.ink([(a, -h + 11), (a, -h + 17), (a + 2.4, -h + 19), (a + 3.4, -h + 16.5)], width=1.3, color="#4a5154", opacity=1)
    g.cleaver_block(c, x + 1, y, s=0.95)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=74, seed=640, faction=faction, frame=frame)
    b = c.height
    y = b - 62
    c.ground(130, y + 14, 122, 40)
    # Rökhuset: högt och smalt, med huv på nocken
    tower = House(x=24, y=y - 8, w=62, d=54, wall=112, rise=34, form="gavel", walls={"torpet": "sten", "storgarden": "puts"},
                  roof={"torpet": "tegel", "storgarden": "plat"}, overhang=7, seed="rokhus", lean=0.012,
                  openings=[Door(31, w=24, h=40, color={"torpet": "rost", "storgarden": "gra_farg"}, step=False)])
    tower.render(c)
    if not frame:
        # Sotet ovanför luckan och glipan där röken går ut
        f = tower.front()
        for u, v, r in ((31, 52, 11), (33, 62, 9), (30, 72, 6)):
            c.glaze(ellipse_points(*f.at(u, v), r, r * 0.9, n=12), "#2e2621", opacity=0.42, blur=4)
        for u in (22, 31, 40):
            c.fill(f.path([(u - 2.4, 88), (u + 2.4, 88), (u + 2.4, 103), (u - 2.4, 103)]), "morker", width=1.0)
        rx, ry = tower.ridge(0.5)
        cowl = House(x=rx - 14, y=ry + 13, w=22, d=20, wall=20, rise=13, form="gavel", walls="gles", wall_color="#6d5a4c", roof={"torpet": "plat", "storgarden": "plat"},
                     base=0, overhang=5, shadow=False, seed="huv")
        cowl.render(c)
        with c.pa(tower.front()):
            c.kast_pa_taket(tower, rx - 14, rx + 10, ry - 14, topp=(rx - 7, rx + 6), djup=18)
    shop = House(x=98, y=y, w=108, d=78, wall=66, rise=44, form="gavel", walls="panel", roof={"torpet": "papp", "storgarden": "tegel"}, overhang=8,
                 openings=[Gate(66, 54, 54, leaves=2, inside=_shop), Window(48, 28, 34, 20, panes=(2, 2), wall="side")])
    shop.render(c)
    if frame:
        site_clutter(c)
        return c
    front = shop.front()
    g.apron(c, *front.at(20, 50), s=0.92)
    if c.torpet:
        props.patch(c, shop.slopes()[1][1], 34, 30, 24, 18, "rost", -0.12)
        props.weeds(c, 214, y + 5, n=5)
    # Korven på tork mellan ställningen och väggen, och röktunnan
    g.sausage_rack(c, 60, b - 14, w=84, h=68)
    g.smoke_barrel(c, 226, y + 24, s=1.0)
    if c.torpet:
        props.bucket(c, 116, y + 22, s=0.85)
        props.pan(c, 116, b - 8, s=1.1)
    return c


def build() -> dict[str, str]:
    return variants("slakteriet", draw)
