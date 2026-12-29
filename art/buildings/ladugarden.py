"""Ladugården, 3×3: stenfot med stallfönster, panel ovanför, tornsilo, gödselstack och mjölkpall."""
import math

from husdelar_g3b import godselstack, hotapp, huv, mjolkpall, silo, vattenho
from kit import *

ONLY_2X = True


def _bas(c, s, u0, u1, v0, v1):
    """Båset innanför porten: krubba för höet och en bom."""
    x, y = s.at(u0, v0 + 6)
    w = u1 - u0
    for i, (u, bred, h) in enumerate(((0.30, 0.46, 13), (0.68, 0.48, 15))):
        with c.vara("ho", "in", i + 1):
            hotapp(c, x + w * u, y - 14, w=w * bred, h=h)
    p = props.Pen(c, x, y)
    p.fill([(2, -4), (w - 2, -4), (w - 2, -17), (2, -17)], "#8a7355", width=1.0)
    for u in (0.2, 0.5, 0.8):
        p.stick((w * u, 0), (w * u, -46), 3.0, "#8a7355")
    p.stick((0, -28), (w, -28), 2.6, "#8a7355")


def draw(faction: str, frame: bool):
    c = Sheet(3, 3, over=22, seed=1303, faction=faction, frame=frame)
    b = c.height
    y = b - 92
    c.ground(188, y + 24, 172, 58)
    bage = [(50 - 31 * math.cos(math.pi * i / 6), y - 26 + 10.5 * math.sin(math.pi * i / 6)) for i in range(7)]
    with c.hus("silo", fot=[(a, q, "sida" if i > 3 else "fram") for i, (a, q) in enumerate(zip(bage, bage[1:]))]), c.mura(liv.VAGG, y - 26, y - 194):
        silo(c, 50, y - 26, w=62, h=168)
    house = House(x=88, y=y, w=226, d=130, wall=96, rise=78, form="langsida", walls="g3b_sten_och_panel",
                  roof={"torpet": "plat", "storgarden": "tegel"}, base=6, overhang=10, corners=False,
                  openings=[Window(30, 22, 26, 20, panes=(2, 2)), Gate(98, 62, 64, leaves=2, inside=_bas),
                            Window(158, 22, 26, 20, panes=(2, 2)), Window(198, 22, 26, 20, panes=(2, 2)),
                            Hatch(179, 60, 26, 24, hay=("ho", "in", 3)), Hatch(30, 62, 20, 20, open=False),
                            Window(64, 24, 40, 20, panes=(2, 2), wall="side")])
    house.render(c)
    if frame:
        site_clutter(c)
        return c
    with c.pa(house.front()), c.skede(liv.SKORSTEN, 0.6):
        huv(c, house.ridge(0.28), s=1.0)
        huv(c, house.ridge(0.70), s=1.0)
        for x, y1 in (house.ridge(0.28), house.ridge(0.70)):
            c.kast_pa_taket(house, x - 9, x + 9, y1 - 26, djup=18)
    if c.torpet:
        fall = house.slopes()[1][1]
        props.patch(c, fall, 70, 40, 30, 24, "gratt_tra", 0.08)
        props.weeds(c, 102, y + 9, n=7)
        props.weeds(c, 296, y + 9, n=5)
        props.wheel(c, 366, y - 4, s=1.2)
        props.ladder(c, 259, y + 4, h=66, lean=4, w=13)     # upp till höluckan
    vattenho(c, 258, y + 25, w=54)
    mjolkpall(c, 74, b - 34, w=80)
    godselstack(c, 330, b - 22, w=74)
    c.kalla("flugor", (330, b - 58), "alltid")
    props.wheelbarrow(c, 258, b - 16, load="#6b4d30", s=0.95)
    props.tool(c, 112, y + 6, kind="hogaffel", h=58, lean=5)
    props.bucket(c, 136, b - 22)
    return c


def build() -> dict[str, str]:
    return variants("ladugarden", draw)
