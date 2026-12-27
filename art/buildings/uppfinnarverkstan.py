"""Uppfinnarverkstan, 2×2, bara Torpets: tak av gamla fönster, och katapultens arm som sticker upp ur det."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def _build(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 5)
    c.path(s.path([(u0, v0 + 14), (u1, v0 + 14), (u1, v1), (u0, v1)]), "#6d5a49", 1.0)
    for i, (kind, h) in enumerate((("spade", 40), ("kvast", 40))):
        props.tool(c, x - 34 + i * 62, y - 4, s=0.8, kind=kind, h=h, lean=3)
    # Det han håller på med, så länge han gör det
    with c.vara("vedkatapult", "arbete"):
        g.catapult_body(c, x, y + 1, s=0.98)
    with c.vara("angpiska", "arbete"):
        g.steam_body(c, x, y + 1, s=0.98)


def draw(faction: str = "torpet", frame: bool = False):
    c = Sheet(2, 2, over=92, seed=707, faction=faction, frame=frame)
    b = c.height
    y = b - 62
    c.ground(130, y + 14, 122, 40)
    # Tillbygget: ett skåp av bräder där uppfinnaren har sitt förråd
    shed = House(x=20, y=y - 8, w=50, d=58, wall=62, rise=24, form="halvtak_v", walls="gles", roof="plat", base=4, overhang=6, seed="forrad",
                 openings=[Window(24, 34, 19, 18, panes=(2, 2), broken=True)])
    shed.render(c)
    if not frame:
        with c.skede(liv.SKORSTEN, 0.8):
            x, y0 = shed.slopes()[0][1].at(26, 22)
            g.bent_pipe(c, x, y0, s=0.82)
            with c.pa(shed.front()):
                c.kast_pa_taket(shed, x - 12, x - 3, y0 - 80, djup=8)
    house = House(x=70, y=y, w=138, d=72, wall=76, rise=42, form="pulpet", walls="panel", roof="brader", overhang=8,
                  openings=[Gate(82, 80, 57, leaves=2, color="bla_farg", inside=_build), Window(20, 32, 19, 25, panes=(2, 2)),
                            Window(40, 40, 36, 30, panes=(2, 2), wall="side")])
    house.render(c)
    roof = house.slopes()[0][1]
    if frame:
        site_clutter(c)
        g.catapult_arm(c, *roof.at(50, roof.h * 0.72), ln=104, tilt=0.30)
        return c
    with c.own_rng("glastak"):
        x0, x1, v0 = g.glass_roof(c, roof, 5, 3, hole=(1, 2))
    g.catapult_arm(c, *roof.at(50, v0 + 1), ln=104, tilt=0.30)
    x, y0 = roof.at(50, v0 + 1)
    with c.pa(house.front()):
        c.kast_pa_taket(house, x - 5, x + 5, y0 - 88, topp=(x - 34, x - 24), djup=8)
        c.kast_pa_taket(house, x - 44, x - 18, y0 - 112, y0 - 90, djup=14)
    # Karmen i hålets framkant: armen går ner innanför den
    with c.own_rng("karm"):
        ribbon(c, roof.line((x0 - 2, v0), (x1 + 2, v0)), 6, "gratt_tra", ink=1.1)
    front = house.front()
    with c.pa(shed.front()):
        g.small_door(c, *shed.front().at(25, 0), s=0.95, color="mossa_rod")
    props.ladder(c, 84, y + 6, h=40, w=9, lean=3, s=0.85)
    g.bench_grinder(c, 52, b - 16, s=1.05)
    g.gear(c, 224, y + 10, r=14, color="#8b9496")
    g.coil(c, 236, b - 24, h=22)
    g.old_kettle(c, 218, b - 14, s=0.95)
    props.weeds(c, 22, y + 2, n=5)
    return c


def build() -> dict[str, str]:
    return variants("uppfinnarverkstan", draw, factions=("torpet",))
