"""Logen, 3×3: tröskladan med körbro och stora portar. Här samlas gårdens folk med räfsor och kastrullock."""
from kit import *

ONLY_2X = True


def _barn(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0)
    props.hay_heap(c, x - 20, y - 9, r=22)
    props.hay_heap(c, x + 24, y - 11, r=16)
    props.tool(c, x + 6, y - 9, s=0.9, kind="slaga", h=52, lean=6)


def draw(faction: str, frame: bool):
    c = Sheet(3, 3, over=62, seed=402, faction=faction, frame=frame)
    b = c.height
    y = b - 84
    c.ground(192, y + 18, 187, 54)
    # Halvtaket för redskapen till vänster
    shed = House(x=14, y=y - 4, w=72, d=104, wall=52, rise=34, form="halvtak_v", walls="gles",
                 roof={"torpet": "brader", "storgarden": "plat"}, base=4, overhang=7, seed="halvtak",
                 openings=[Gate(38, 58, 44, leaves=0, inside=_rack)])
    shed.render(c)
    barn = House(x=86, y=y, w=226, d=128, wall=104, rise=98, form="gavel",
                 walls="panel", roof={"torpet": "halm", "storgarden": "tegel"}, base=8, overhang=11,
                 openings=[Gate(106, 82, 84, leaves=2, inside=_barn, infart=True), Hatch(113, 128, 36, 34, hay=True),
                           Window(28, 52, 17, 19, panes=(2, 2)), Window(194, 52, 17, 19, panes=(2, 2)),
                           Window(70, 50, 34, 22, panes=(2, 2), wall="side")])
    barn.render(c)
    if frame:
        site_clutter(c)
        return c
    front = barn.front()
    # Kastrullocken på väggen är soldaternas sköldar: de som har kommit och ingen har hämtat
    for i, (u, v) in enumerate(((20, 88), (42, 92), (196, 90), (62, 90), (174, 92))):
        with c.vara("kastrullock", "in", i + 1):
            props.pot_lid(c, *front.at(u, v), s=0.85 + 0.08 * (i % 2))
    ramp = [(156, y + 5), (228, y + 5), (238, y + 26), (146, y + 27)]
    with c.bit("mark"):
        c.wash(ramp, "jord_mork", opacity=0.7, wet=0.9, solid=False)
    for x, dy in ((150, 10), (147, 22), (232, 9), (237, 21)):
        props.stone(c, x, y + dy, s=0.85)
    props.straw_dummy(c, 320, b - 24, s=1.05)
    if c.torpet:
        props.wheel(c, 96, y + 12, s=1.15)
        props.weeds(c, 118, y + 11, n=6, h=13)
        props.patch(c, barn.slopes()[1][1], 52, 60, 30, 26, "gratt_tra", 0.1)
    else:
        props.bucket(c, 104, y + 14)
        props.barrel(c, 74, y + 16, lid=True)
    return c


def _rack(c, s, u0, u1, v0, v1):
    x, y = s.at(u0, v0 + 3)
    # Räfsorna och högafflarna står i halvtaket tills någon hämtar dem
    for i, (k, n) in enumerate((("rafsa", 1), ("hogaffel", 1), ("rafsa", 2), ("hogaffel", 2), ("rafsa", 3), ("hogaffel", 3))):
        with c.vara(k, "in", n):
            props.tool(c, x + 5 + i * 9, y, s=0.76, kind=k, h=48, lean=3)


def build() -> dict[str, str]:
    return variants("logen", draw)
