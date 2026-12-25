"""Hönshuset, 2×2, omritat med byggkitet: hönslucka med trappa, värpreden innanför och höns överallt."""
from animals.hona import BODY, COMB, draw_hen
from kit import *

ONLY_2X = True


def _nests(c, s, u0, u1, v0, v1):
    """Mörkret innanför luckan, och en höna som ligger på rede."""
    x, y = s.at((u0 + u1) / 2, v0)
    props.hay_heap(c, x, y - 1, r=10)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=74, seed=77, faction=faction, frame=frame)
    b = c.height
    y = b - 62
    c.ground(130, y + 14, 122, 40)
    house = House(x=52, y=y, w=130, d=84, wall=74, rise=62, form="gavel", walls="panel",
                  roof={"torpet": "span", "storgarden": "plat"}, lean=0.045,
                  openings=[Gate(33, 24, 25, v=12, leaves=0, inside=_nests), Door(94, w=26, h=50),
                            Window(66, 80, 24, 20, panes=(2, 2)), Window(44, 28, 32, 22, panes=(2, 2), wall="side")])
    house.render(c)
    if frame:
        site_clutter(c)
        # Hönsen har redan flyttat in
        rx, ry = house.ridge(0.36)
        with c.pa(house.front()):
            draw_hen(c, rx, ry + 1, scale=1.1, facing=1, color="hona_brun")
        draw_hen(c, 116, b - 30, scale=1.25, facing=-1, pecking=True)
        return c
    # Vindflöjeln: en tupp av plåt längst bak på nocken
    with c.pa(house.front()):
        vx, vy = house.ridge(0.93)
        c.line((vx, vy), (vx + 1, vy - 34), width=1.5)
        with c.part("flojel", (vx, vy - 18), "flojel"):
            c.line((vx - 11, vy - 21), (vx + 12, vy - 22), width=1.1)
            for part in (BODY, COMB):
                c.fill([(vx + a * 0.8, vy - 18 + q * 0.8) for a, q in part], "blck_ljus", width=0.8)
    front = house.front()
    if c.torpet:
        props.patch(c, house.slopes()[0][1], 46, 30, 26, 20, "takpapp", 0.15)
        props.patch(c, house.slopes()[1][1], 30, 26, 22, 17, "rost", -0.1)
        props.horseshoe(c, *front.at(94, 64))
        props.weeds(c, 58, y + 8, n=5)
        props.weeds(c, 184, y + 8, n=4)
    # Hönstrappan från luckan ner på gården
    x, ty = front.at(33, 12)
    a, d = (x - 9, ty + 1), (x + 9, ty + 1)
    e, f = (x - 5, y + 36), (x - 25, y + 34)
    c.glaze([(a[0] + 2, a[1] + 14), (d[0] + 6, d[1] + 10), (e[0] + 9, e[1] + 1), (f[0] + 6, f[1] + 3)], "skugga", opacity=0.4, blur=2)
    c.fill([a, d, e, f], c.f.raw, width=1.3)
    for i in range(1, 6):
        t = i / 6
        ribbon(c, [(a[0] + (f[0] - a[0]) * t, a[1] + (f[1] - a[1]) * t), (d[0] + (e[0] - d[0]) * t, d[1] + (e[1] - d[1]) * t)], 2.4, c.f.raw_dark, ink=0.7)
    props.barrel(c, 208, y + 4, s=0.95)
    props.basket(c, 112, y + 18, fill_color="agg", s=0.95)
    props.sack(c, 38, y + 6, s=0.9)
    # Säd på marken och höns som letar
    with c.bit("mark"), c.own_rng("sad"):
        for _ in range(26):
            c.dot(c.rng.gauss(126, 22), c.rng.gauss(b - 14, 4), 0.9, color="halmgult_ljus", opacity=1)
    with c.own_rng("hons"):
        draw_hen(c, x - 5, y + 9, scale=1.15, facing=1)
        draw_hen(c, 96, b - 12, scale=1.25, facing=1, color="hona_brun", pecking=True)
        draw_hen(c, 222, b - 18, scale=1.3, facing=-1)
        draw_hen(c, 24, b - 14, scale=1.15, facing=1)
        rx, ry = house.ridge(0.36)
        with c.pa(house.front()):
            draw_hen(c, rx, ry + 1, scale=1.0, facing=1, color="hona_brun")
    return c


def build() -> dict[str, str]:
    return variants("honshuset", draw)
