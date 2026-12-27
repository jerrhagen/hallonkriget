"""Lillstugan, 2×2: skolstugan med klockstapel på nocken, kaffebordet dukat och en rad verktyg att välja på."""
from husdelar_g3a import bell_turret, coffee_pot, cup, plate, stool, tiny_door
from kit import *

ONLY_2X = True


@props.prop
def coffee_table(p, w=62):
    """Ett litet bord med duk och en rad koppar som väntar på dem som ska börja, och pannan när det finns kaffe."""
    c = p.c
    p.shadow(w * 0.6, 6)
    for a in (-w / 2 + 6, w / 2 - 5):
        p.stick((a, 0), (a, -20), 3.4, "gratt_tra" if p.torpet else "#c9a878")
    top = [(-w / 2, -20), (-w / 2 + 6, -34), (w / 2 + 6, -34), (w / 2, -20)]
    cloth = "#f6efdf" if p.torpet else "#fbf8f0"
    p.fill([(-w / 2, -20), (w / 2, -20), (w / 2 + 1, -9), (w * 0.3, -11.5), (w * 0.08, -8.5), (-w * 0.18, -11.5), (-w * 0.36, -8.8), (-w / 2 - 1, -10.5)], cloth, width=1.1)
    band = "mossa_rod" if p.torpet else "emalj_bla"
    p.ink([(-w / 2, -12.6), (-w * 0.18, -13.6), (w * 0.08, -11), (w * 0.3, -13.6), (w / 2, -11.6)], width=1.5, color=band, opacity=0.9)
    p.fill(top, cloth, width=1.15)
    x = lambda a, b: p.m([(a, b)])[0]  # noqa: E731
    for i in range(3):
        cup(c, *x(-w * 0.32 + i * 13, -30 + (i % 2)), s=0.86, color="#fbf6ea", band=band, coffee=False)
    plate(c, *x(-w * 0.22, -23), s=0.8, kind="tomt")
    cup(c, *x(w * 0.06, -23), s=0.9, band=band, coffee=False)
    # Kaffet som lektionerna betalas med
    with c.vara("kaffe", "in"):
        coffee_pot(c, *x(w * 0.35, -23.5), s=1.05, color="#b9703f" if p.torpet else "emalj_bla")


def _pegs(c, s, u0, u1, v):
    """Verktygen på sin list: ett åt var och en som blir färdig."""
    ribbon(c, s.line((u0, v), (u1, v)), 4.2, c.f.raw if c.torpet else "#c9a878", ink=0.9)
    n = 5
    for i in range(n):
        x, y = s.at(u0 + (u1 - u0) * (i + 0.5) / n, v - 1)
        p = props.Pen(c, x, y)
        c.dot(x, y - 1, 1.1)
        c.shade([(x - 1, y + 3), (x + 5, y + 3), (x + 5, y + 26), (x + 1, y + 26)], opacity=0.35, blur=1.5)
        if i == 0:      # hammare
            p.stick((0, 3), (0.5, 25), 2.8, "#c79a5c")
            p.fill([(-6, 1), (-6, 7), (5, 7), (7, 4), (5, 1)], "#7f8785", width=1.0)
        elif i == 1:    # handsåg
            p.fill([(-3, 0), (4, 0), (5, 8), (-4, 8)], "tegel", width=0.95)
            p.fill([(-4, 8), (5, 8), (2, 29), (-1, 29)], "#b9c0bf", width=0.95)
        elif i == 2:    # murslev, trädgårdsspade
            p.stick((0, 0), (0, 12), 2.6, "#c79a5c")
            p.fill([(-5, 11), (5, 11), (4, 21), (0, 27), (-4, 21)], "#8e9796", width=1.0)
        elif i == 3:    # yxa
            p.stick((0, 1), (0, 27), 2.8, "#c79a5c")
            p.fill([(-1.5, 3), (8, 1), (10, 6), (8, 12), (-1.5, 9)], "#9aa3a3", width=1.0)
        else:           # slev: någon ska till köket
            p.stick((0, 0), (0, 18), 2.0, "#8e9796")
            p.ell(0, 21, 4.4, 4.8, "#aab3b1", width=1.0, n=11)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=66, seed=346, faction=faction, frame=frame)
    b = c.height
    y = b - 72
    c.ground(130, y + 20, 122, 44)
    house = House(x=32, y=y, w=172, d=78, wall=72, rise=56, form="langsida", walls="panel",
                  roof={"torpet": "span", "storgarden": "tegel"}, base=6, overhang=8, lean=0.03,
                  openings=[Window(30, 28, 26, 28, curtain="#efe6d2", panes=(2, 2)),
                            Door(152, w=27, h=54, style="delad", color={"torpet": "bla_farg", "storgarden": "gra_farg"}),
                            Window(40, 30, 36, 26, curtain="#efe6d2", wall="side")],
                  chimneys=[Chimney(0.82, w=15, h=26, d=12, lean={"torpet": 4, "storgarden": 0})])
    house.render(c)
    if frame:
        # Klockans plats på nocken är redan byggd
        with c.pa(house.front()):
            nx, ny = house.ridge(0.3)
            for a in (-11, 11):
                ribbon(c, [(nx + a, ny + 4), (nx + a, ny - 27)], 4.2, "nytt_tra", ink=1.0)
            ribbon(c, [(nx - 15, ny - 26), (nx + 1, ny - 43), (nx + 16, ny - 26)], 4.0, "nytt_tra", ink=1.0)
            ribbon(c, [(nx - 14, ny - 26), (nx + 14, ny - 26)], 4.0, "nytt_tra", ink=1.0)
        site_clutter(c)
        return c
    with c.pa(house.front()), c.skede(liv.SKORSTEN, 0.9):
        x, y0 = house.ridge(0.3)
        bell_turret(c, x, y0, w=27, h=31, roof="tegel" if c.torpet else "skiffer")
        c.kast_pa_taket(house, x - 13, x + 13, y0 - 31, djup=20)
        c.kast_pa_taket(house, x - 17, x + 17, y0 - 50, y0 - 31, (x - 2, x + 2), djup=14)
    front = house.front()
    _pegs(c, front, 53, 130, 55)
    if c.torpet:
        props.patch(c, house.slopes()[1][1], 118, 40, 24, 18, "gratt_tra", 0.1)
        props.climber(c, front, 4, 62, w=20, bloom="#e9d9a0")
        tiny_door(c, front, 30, w=14, h=19, color="gron_farg")
        props.weeds(c, 140, y + 6, n=4, h=9)
    # Skorna står i rad, från de minsta till de största
    for i, k in enumerate((0.62, 0.74, 0.9)):
        props.boots(c, 214 + i * 13, y + 5 + i * 5, s=k, color=("#7d5c30", "#5a4a3b", "#46413c")[i])
    # Bänken där de sitter och väntar, och kaffet
    coffee_table(c, 98, y + 36, w=78)
    stool(c, 34, y + 38, color="#a88960" if c.torpet else "#e6e2d6")
    stool(c, 46, y + 55, color="#9c8a6c" if c.torpet else "#e6e2d6")
    if c.torpet:
        stool(c, 124, y + 60, color="#b98d55")
    props.crate(c, 232, b - 22)
    props.tool(c, 236, b - 30, s=0.6, kind="spade", h=40, lean=6)
    return c


def build() -> dict[str, str]:
    return variants("lillstugan", draw)
