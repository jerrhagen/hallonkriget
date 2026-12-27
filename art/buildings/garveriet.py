"""Garveriet, 2×2: skinnen på spännramar, lädret i torkloftets öppning, och kar med brun lut."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def _loft(c, s, u0, u1, v0, v1):
    """Torkloftet: lädret på tork över en slana, ett för varje i utlagret."""
    h = v1 - v0
    a, b = s.at(u0, v1 - 4), s.at(u1, v1 - 4)
    ribbon(c, [a, b], 3, "#a57c48")
    n = 5
    for i in range(n):
        x, y = s.at(u0 + (u1 - u0) * (i + 0.5) / n, v1 - 3)
        with c.vara("lader", "ut", i + 1), c.part(f"hud_{i}", (x, a[1]), "hang", styrka=0.45, clip=True):
            p = props.Pen(c, x, y)
            k = c.rng.uniform(0.92, 1.12)
            q = [(-8, 0), (8, 0), (9, h * 0.42), (6, h * 0.40), (6.6, h * 0.74 * k), (2.6, h * 0.60), (0, h * 0.84 * k), (-3.4, h * 0.60), (-6.6, h * 0.72 * k), (-6, h * 0.38), (-9, h * 0.40)]
            p.fill(q, ("#8d5f3f", "#7d5236", "#9a6a48")[i % 3], width=1.0)
            p.ink([(0, 3), (0.4, h * 0.6)], width=0.6, opacity=0.6)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=76, seed=690, faction=faction, frame=frame)
    b = c.height
    y = b - 66
    c.ground(130, y + 16, 122, 44)
    house = House(x=92, y=y, w=112, d=84, wall=100, rise=44, form="gavel", walls={"torpet": "gles", "storgarden": "panel"},
                  wall_color={"torpet": "#7d5f47", "storgarden": None}, wall_dark={"torpet": "#5b4535", "storgarden": None},
                  roof={"torpet": "brader", "storgarden": "plat"}, overhang=9,
                  openings=[Gate(56, 98, 46, v=57, leaves=0, inside=_loft), Door(84, w=26, h=46, color={"torpet": "gron_farg", "storgarden": None}),
                            Window(42, 20, 34, 20, panes=(2, 2), wall="side")])
    house.render(c)
    if frame:
        site_clutter(c)
        g.hide_frame(c, 60, y - 4, w=50, h=70, antal=1)          # så att man ser vad det blir
        return c
    if c.torpet:
        props.patch(c, house.slopes()[0][1], 34, 28, 24, 17, "rost", 0.1)
        props.ladder(c, 106, y + 5, h=62, w=12, lean=4, s=0.95)
        props.weeds(c, 206, y + 7, n=5)
    # Spännramarna till vänster, karen framför och till höger
    g.hide_frame(c, 60, y - 4, w=50, h=70, color="#d9a98a", antal=2)
    g.hide_frame(c, 36, y + 28, s=1.08, w=50, h=66, color="#dfb092", antal=1)
    g.vat(c, 228, y + 22, r=20, h=19, paddle=True, flip=-1)      # skaftet lutar mot den som rör
    g.vat(c, 116, b - 16, s=1.05, r=23, h=18, liquid="#8d5a30")
    g.bark_heap(c, 234, b - 12, r=14)
    if c.torpet:
        props.bucket(c, 66, b - 8, s=0.85)
    return c


def build() -> dict[str, str]:
    return variants("garveriet", draw)
