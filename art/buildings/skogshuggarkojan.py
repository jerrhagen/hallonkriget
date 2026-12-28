"""Skogshuggarkojan, 1×1: en koja som nästan är bara tak, stocksågen över dörren och grova stockar intill."""
from husdelar_g3a import deep_logs, spruce_plant
from kit import *

ONLY_2X = True


@props.prop
def two_man_saw(p, w=44):
    """Stocksåg för två: bågat blad med grova tänder och handtag i var ände."""
    n = 14
    top = [(-w / 2 + w * i / 6, 0.8 * (i % 2)) for i in range(7)]
    teeth = []
    for i in range(n * 2, -1, -1):
        t = i / (n * 2)
        teeth.append((-w / 2 + w * t, 5.0 + 4.0 * (1 - (2 * t - 1) ** 2) + (2.4 if i % 2 else 0)))
    p.fill(top + teeth, "#b4bcba", width=0.95)
    for a in (-w / 2, w / 2):
        p.stick((a, 6), (a, -7), 3.0, "#a87d45", ink=0.8)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=62, seed=914, faction=faction, frame=frame)
    b = c.height
    y = b - 44
    c.ground(62, y + 10, 58, 25)
    hut = House(x=15, y=y, w=74, d=50, wall=13, rise=66, form="gavel", walls="panel",
                roof={"torpet": "torv", "storgarden": "span"}, base=3, overhang=6, lean=0.04, corners=False,
                openings=[Door(37, w=23, h=39, step=False)],
                chimneys=[Chimney(0.62, w=8, h=17, d=8, kind="sten", lean={"torpet": 3, "storgarden": 0}, drop=0.18)])
    hut.render(c)
    if frame:
        site_clutter(c)
        return c
    # Granplantorna som ska ut där han har fällt
    props.crate(c, 21, b - 14, s=0.85, w=26, h=9)
    for i, h in enumerate((19, 23, 18)):
        spruce_plant(c, 14 + i * 8, b - 22 + (i % 2), h=h)
    # Stocksågen hänger på väggen, och stockarna som är fällda ligger intill
    two_man_saw(c, *hut.front().at(37, 53), s=0.8)
    with c.bit("sak", (78, b - 13), (117, b - 13), namn="stockar"):
        deep_logs(c, 85, b - 13, (3, 2), 6.6, 34, lager="ut")
    if c.torpet:
        props.weeds(c, 118, b - 8, n=3, h=9)
    return c


def build() -> dict[str, str]:
    return variants("skogshuggarkojan", draw)
