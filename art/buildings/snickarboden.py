"""Snickarboden, 2×2: gavel med vidöppna portar, hyvelbänk i mörkret, spån som rinner ut och ett brädskjul."""
from kit import *

ONLY_2X = True


def _workshop(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 5)
    # Räfsorna som är klara står mot bakväggen
    for i, u in enumerate((6, 46)):
        with c.vara("rafsa", "ut", i + 1):
            props.tool(c, s.at(u0 + u, 0)[0], y - 14, s=0.66, kind="rafsa", h=46, lean=2)
    props.workbench(c, x + 1, y, s=0.92, w=46, h=20)
    # Hyveln går fram och tillbaka på bänken
    hx, hy = x - 8, y - 27.4
    with c.part("hyvel", (hx, hy), "skjut", "arbete", dx=17, takt=1.4):
        c.fill([(hx - 7, hy - 1), (hx - 6.4, hy - 6), (hx - 3.6, hy - 6.4), (hx - 3.4, hy - 1)], "#c79a5c", width=0.9)
        c.line((hx + 0.5, hy - 0.5), (hx - 1.4, hy - 6.4), width=1.7, color="#7f8785")
        c.fill([(hx + 5, hy - 1), (hx + 5, hy - 4.4), (hx + 8, hy - 4.4), (hx + 8, hy - 1)], "#c79a5c", width=0.9)
        c.fill([(hx - 9, hy + 3), (hx - 9, hy - 1.4), (hx - 8, hy - 1.6), (hx + 9, hy - 1.6), (hx + 10, hy - 1), (hx + 10, hy + 3)], "#8d5b36", width=1.0)
    c.kalla("span", (hx + 12, hy))


def _boards(c, s, u0, u1, v0, v1):
    x, y = s.at(u0 + 1, v0)
    props.leaning_boards(c, x + 6, y - 1, n=5, h=(v1 - v0) * 0.92, lean=7, lager="in")


def _stol(c, x, y, s=1.0):
    """Skylten: en jättestor stol på nocken, som syns över hela gården. (x, y) är mitt mellan frambenen."""
    farg, mork = ("bla_farg", "#46688c") if c.torpet else ("#d9a441", "#a87a2c")
    if c.frame:
        farg, mork = "nytt_tra", "nytt_tra_mork"
    P = lambda a, h, d=0.0: (x + (a + 0.45 * d) * s, y - (h + 0.55 * d) * s)  # noqa: E731
    for a in (-13, 13):                                     # bakben och ryggstolpar i ett
        ribbon(c, [P(a, 0, 14), P(a - 1, 34, 14), P(a - 2, 68, 14)], 4.6 * s, mork, ink=1.2)
    for h in (42, 52, 62):
        ribbon(c, [P(-14, h, 14), P(12, h + 1, 14)], 5.0 * s, farg, ink=1.1)
    c.fill([P(-17, 28), P(17, 28), P(16, 28, 15), P(-16, 28, 15)], farg, width=1.4)
    c.fill([P(-17, 28), P(17, 28), P(17, 23), P(-17, 23)], mork, width=1.2)
    for a in (-14, 14):
        ribbon(c, [P(a, 24), P(a, -3)], 5.0 * s, farg, ink=1.2)
    ribbon(c, [P(-13, 10), P(13, 10)], 3.4 * s, mork, ink=0.9)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=78, seed=231, faction=faction, frame=frame)
    b = c.height
    y = b - 60
    c.ground(128, y + 12, 124, 38)
    shed = House(x=18, y=y - 4, w=66, d=74, wall=42, rise=24, form="halvtak_v", walls="gles",
                 roof={"torpet": "brader", "storgarden": "plat"}, base=3, overhang=6, seed="skjul",
                 openings=[Gate(33, 54, 38, leaves=0, inside=_boards)])
    shed.render(c)
    # Omålat, nysågat virke: snickaren har inte hunnit måla sitt eget hus
    house = House(x=84, y=y, w=116, d=92, wall=72, rise=50, form="gavel", walls="panel", wall_color="#d2ab6b", wall_dark="#a37f48",
                  roof={"torpet": "tegel", "storgarden": "tegel"},
                  openings=[Gate(62, 58, 58, leaves=2, inside=_workshop),
                            Window(58, 84, 22, 19, panes=(2, 2)),
                            Window(46, 26, 34, 24, panes=(2, 2), wall="side")],
                  chimneys=[Chimney(0.90, w=11, h=20, d=12, lean={"torpet": 3, "storgarden": 0}, drop=0.25)])
    house.render(c)
    with c.pa(house.front()):
        x, y0 = house.ridge(0.30)
        _stol(c, x, y0, s=1.0)
        for x0, x1, upp, ner in ((-17, -11, 28, 0), (11, 17, 28, 0), (-17, 20, 34, 22), (-10, 18, 76, 34)):     # benen, sitsen och ryggen
            c.kast_pa_taket(house, x + x0, x + x1, y0 - upp, y0 - ner if ner else None, djup=12)
    if frame:
        site_clutter(c)
        return c
    if c.torpet:
        right = house.slopes()[1][1]
        props.patch(c, right, 40, 34, 24, 20, "rost", -0.12)
        props.weeds(c, 92, y + 5, n=5)
        props.grass_edge(c, 22, y + 1, w=40)
    with c.bit("mark"):                       # i en backe går trappan ner över spånen, och de får inte ligga utanpå stegen
        props.shavings(c, 150, b - 34, n=26, spread=26)
    props.sawhorse(c, 214, b - 17, s=0.86, sagar=True)
    props.bucket(c, 214, y + 2, s=0.8, water=False)
    return c


def build() -> dict[str, str]:
    return variants("snickarboden", draw)
