"""Kvarnen, 2×2: en hemsnickrad stubbkvarn på bockar, med vingar av lakan och bolstervar, och mjölboden intill."""
from husdelar_g3b import kvarnsten, kvarnvingar
from kit import *
from kit import building

ONLY_2X = True


def _mjol(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 5)
    for dx, dy, f in ((-10, -5, 1), (9, -6, -1), (-1, 1, 1)):
        props.sack(c, x + dx, y + dy, s=0.92, flip=f, color="#ece3cd")


def _foten(c, x, y, w, d, h):
    """Stubben och bockarna som kvarnhuset vilar på, på fyra stenar."""
    P = lambda a, q, v: c.warp(x + a + 0.342 * q, y - 0.94 * q - v)  # noqa: E731
    ny = c.frame
    tra = lambda bak: ("nytt_tra_mork" if bak else "nytt_tra") if ny else ("#6b5a45" if bak else "#8a7355") if c.torpet else ("#8b867b" if bak else "#b3ada0")  # noqa: E731
    c.glaze([P(-8, -2, 0), P(w + 26, 0, 0), P(w + 34, d, 0), P(0, d, 0)], "skugga", opacity=0.5, blur=5)
    if not ny:
        c.path([P(4, 4, h), P(w - 2, 4, h), P(w - 10, d * 0.5, 0), P(12, d * 0.5, 0)], "#4a3f33", 0.75)
    for a, q in ((-4, d), (w + 6, d)):
        props.stone(c, *P(a, q, -2), s=1.1)
        ribbon(c, [P(a, q, 0), P(w / 2, d / 2, h * 0.95)], 6, tra(True), ink=1.0)
    ribbon(c, [P(w / 2, d / 2, 0), P(w / 2, d / 2, h + 4)], 13, tra(False), ink=1.3)
    for a, q in ((-6, 0), (w + 6, 0)):
        props.stone(c, *P(a, q, -4), s=1.4)
        ribbon(c, [P(a, q, 0), P(w / 2, d / 2 - 6, h * 0.98)], 7.5, tra(False), ink=1.2)
    ribbon(c, [P(0, 0, 7), P(w, 0, 7)], 5, tra(False), ink=1.0)


VINGLANGD = 92


def draw(faction: str, frame: bool, vingar: bool = True):
    c = Sheet(2, 2, over=62, seed=707, faction=faction, frame=frame)
    b = c.height
    y = b - 58
    c.ground(130, y + 14, 120, 38)
    # Mjölboden till höger, där dörren är
    bod = House(x=158, y=y - 2, w=62, d=62, wall=50, rise=26, form="halvtak_h", walls={"torpet": "gles", "storgarden": "panel"},
                roof={"torpet": "brader", "storgarden": "plat"}, base=4, overhang=7, seed="mjolbod",
                openings=[Gate(31, 38, 41, leaves=3, inside=_mjol)])
    # Kvarnhuset uppe på foten
    lyft, w, d = 38, 80, 66
    x = 66
    _foten(c, x, y - 8, w, d, lyft)
    hus = House(x=x, y=y - 8 - lyft, w=w, d=d, wall=98, rise=40, form="gavel", walls="panel",
                roof={"torpet": "span", "storgarden": "tegel"}, base=0, overhang=7, shadow=False, seed="kvarnhus",
                openings=[Window(40, 14, 17, 18, panes=(2, 2)), Window(34, 40, 34, 20, panes=(2, 2), wall="side")])
    hus.render(c)
    if not frame:
        ribbon(c, hus.front().line((-3, 0), (w + 3, 0)), 6.0, c.f.trim, ink=1.1)
    bod.render(c)
    nx, ny = hus.front().at(w / 2, 92)
    c.nav = (nx - 1, ny)
    c.kalla("mjol", (190, y - 24))
    if vingar:
        kvarnvingar(c, *c.nav, VINGLANGD, vinkel=0.38)
    else:                                   # axeln sticker ut och väntar på vingarna
        c.fill(ellipse_points(*c.nav, 7, 7, n=14), "#5d4a36", width=1.2)
    if frame:
        site_clutter(c)
        return c
    kvarnsten(c, 32, y + 13)
    props.sack(c, 226, y + 16, s=1.0, color="#ece3cd")
    props.sack(c, 238, y + 23, s=0.86, flip=-1, color="#ece3cd")
    if c.torpet:
        props.weeds(c, 66, y + 6, n=5)
        props.wheelbarrow(c, 74, b - 14, load="#ece3cd", s=0.95)
        props.ladder(c, 108, y + 4, h=56, lean=6, w=12)
    else:
        props.crate(c, 70, b - 20, contents="halmgult_ljus")
    with c.own_rng("mjol"):
        for _ in range(46):
            c.dot(c.rng.gauss(196, 14), c.rng.gauss(y + 10, 4), c.rng.uniform(0.4, 1.0), color="papper", opacity=0.9)
    return c


def draw_vingar(faction: str):
    """Vingarna för sig, med axeln mitt i bilden och samma vinkel som på det färdiga huset."""
    c = Sheet(2, 2, over=0, seed=707, faction=faction)
    kvarnvingar(c, 128, 128, VINGLANGD, vinkel=0.38, skugga=False)
    return c


def build() -> dict[str, str]:
    """kvarnen_<läger> har vingarna på och används i menyn och medan huset byggs. I spelet ritas _hus med _vingar ovanpå."""
    ut = variants("kvarnen", draw)
    for f in ("torpet", "storgarden"):
        for i, look in enumerate(building.looks("kvarnen")):
            ut[f"kvarnen_{f}{look}_hus"] = building.dressed(lambda laget, _: draw(laget, False, vingar=False), f, i).to_svg()
        ut[f"kvarnen_{f}_vingar"] = draw_vingar(f).to_svg()
    return ut
