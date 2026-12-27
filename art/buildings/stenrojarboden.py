"""Stenröjarboden, 1×1: stenbocken med ett block i kedjan, och en liten bod av samma sten."""
from husdelar_g3a import boulder
from kit import *

ONLY_2X = True


def _legs(c, apex, feet, color, width=5.4):
    for f in feet:
        c.glaze(ellipse_points(f[0] + 3, f[1] + 1, 6, 2, n=10), "skugga", opacity=0.45, blur=1.4)
        ribbon(c, [(f[0], f[1] + 1), (apex[0] + (apex[0] - f[0]) * 0.06, apex[1] + (apex[1] - f[1]) * 0.06)], width, color, ink=1.15)


def _links(c, a, b, size=2.5):
    n = max(2, round(abs(b[1] - a[1]) / (size * 1.5)))
    for i in range(n + 1):
        t = i / n
        c.ink(ellipse_points(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, size * (0.65 if i % 2 else 0.35), size, n=8),
              width=1.2, closed=True, color="#4a5154", opacity=1, amp=0.1)


@props.prop
def pick(p, h=40):
    """Hacka lutad mot väggen."""
    p.shadow(4, 1.6)
    p.stick((0, 0), (8, -h), 2.8, "#c79a5c", ink=0.85)
    p.fill([(-7, -h + 9), (0, -h - 1), (8, -h - 4), (17, -h - 1), (25, -h + 8), (16, -h + 4.5), (8, -h + 2), (0, -h + 4.5)], "#7f8785", width=1.0)


@props.prop
def sledge(p):
    """Stensläde: två grova medar och ett par plank att lägga stenen på."""
    p.shadow(24, 4)
    p.fill([(-24, 1), (-29, -7), (-24, -8), (-20, -3), (22, -3), (22, 1)], "#8d6f49", width=1.1)
    for u in (-13, 2, 16):
        p.fill([(u - 4, -3), (u - 1, -9), (u + 6, -9), (u + 4, -3)], "gratt_tra" if p.torpet else "#c9a878", width=0.9)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=40, seed=640, faction=faction, frame=frame)
    b = c.height
    y = b - 46
    c.ground(64, y + 12, 60, 27)
    hut = House(x=9, y=y, w=60, d=42, wall=46, rise=12, form="pulpet", walls={"torpet": "sten", "storgarden": "puts"},
                roof={"torpet": "torv", "storgarden": "plat"}, base=0, overhang=5,
                openings=[Door(40, w=23, h=37, step=False, color={"torpet": "falurott", "storgarden": "gra_farg"})])
    hut.render(c)
    apex, feet = (97, 13), ((116, b - 54), (78, b - 27), (116, b - 24))
    wood = "nytt_tra" if frame else c.f.raw if c.torpet else "#c9a878"
    stativ = (74, b - 27), (118, b - 24)
    if frame:
        with c.bit("sak", *stativ, namn="stativ"):
            _legs(c, apex, feet, wood)
        site_clutter(c)
        return c
    with c.bit("sak", *stativ, namn="stativ"):
        _legs(c, apex, feet[:1], wood)
        # Blocket hänger i kedjan, en bit över marken
        c.glaze(ellipse_points(102, b - 31, 17, 5, n=14), "skugga", opacity=0.5, blur=2.5)
        with c.part("block", (apex[0], apex[1] + 15), "pendel", grader=2.4):
            _links(c, (apex[0], apex[1] + 15), (100, b - 81))
            boulder(c, 100, b - 41, r=17.5, moss=c.torpet)
            for q in ([(100, b - 82), (92, b - 62), (89, b - 43)], [(100, b - 82), (108, b - 62), (110, b - 43)]):
                c.ink(q, width=1.9, color="#4a5154", opacity=1)
        c.fill([(93, 20), (101, 20), (102, 31), (92, 31)], "#8d6f49", width=1.0)
        c.ink(ellipse_points(97, 25.5, 2.4, 2.6, n=9), width=1.0, closed=True)
        _legs(c, apex, feet[1:], wood)
        c.ink([(91, 16), (97, 19), (103, 15)], width=2.8, color="#7d5c30", opacity=1)
    # Stenen som redan är uppbruten
    pick(c, 13, y + 4, s=0.95, h=36)
    sledge(c, 36, b - 9, s=0.86)
    for i, (x, dy, r) in enumerate(((23, 15, 9), (41, 15, 8.5), (31, 23, 8), (88, 8, 8), (103, 6, 9))):
        with c.vara("sten", "ut", i + 1):
            boulder(c, x, b - dy, r=r)
    if c.torpet:
        props.weeds(c, 114, b - 9, n=4, h=9)
    return c


def build() -> dict[str, str]:
    return variants("stenrojarboden", draw)
