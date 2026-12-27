"""Stugan, 3×3, bara Torpets: den lilla röda stugan med farstukvist och sned skorsten. Allt börjar här."""
from kit import *

ONLY_2X = True


def draw(faction: str = "torpet", frame: bool = False):
    c = Sheet(3, 3, over=36, seed=318, faction=faction, frame=frame)
    b = c.height
    y = b - 98
    c.ground(192, y + 24, 186, 58)
    # Tillbygget till vänster, i omålade bräder
    shed = House(x=34, y=y - 6, w=60, d=92, wall=48, rise=28, form="halvtak_v", walls="gles", roof="brader",
                 base=4, overhang=7, seed="tillbygge", lean=0.02,
                 openings=[Door(32, w=24, h=38, color="gratt_tra_mork", step=False)])
    shed.render(c)
    if not frame:
        props.tool(c, 84, y + 3, kind="kvast", h=44, lean=6)
    house = House(x=94, y=y, w=200, d=118, wall=88, rise=88, form="langsida", walls="panel", roof="tegel", base=9, lean=0.05,
                  openings=[Window(34, 32, 29, 35, curtain="#efe6d2", pot=True), Door(98, h=60, v=6, color="gron_farg", step=False),
                            Window(166, 32, 29, 35, curtain="#efe6d2", pot=True),
                            Window(62, 40, 38, 28, curtain="#efe6d2", wall="side")],
                  chimneys=[Chimney(0.27, w=23, h=42, d=15, kind="puts", lean=-11)])
    house.render(c)
    if frame:
        Porch(house, 98, h=71, rise=32).render(c)
        site_clutter(c)
        return c
    front = house.front()
    props.climber(c, front, 197, 80, w=26, bloom="#e9d9a0")
    roof = house.slopes()[1][1]
    props.patch(c, roof, 168, 62, 27, 21, "rost", 0.1)
    props.roof_ladder(c, roof, 40, 0, roof.h * 0.93)
    Porch(house, 98, h=71, rise=32).render(c)
    # Vänster: rabatt under fönstret, vedstapel vid tillbygget så länge det finns ved
    c.kalla("bin", (290, y - 40), "alltid")
    with c.vara("mjolk", "forrad"):
        props.milk_can(c, 240, y + 24, s=0.85)
    props.weeds(c, 112, y + 9, n=7, h=13)
    props.weeds(c, 134, y + 11, n=6, h=16)
    with c.vara("ved", "forrad"):
        props.woodpile(c, 40, y + 22, w=44, h=22)
    props.bench(c, 262, y + 20, w=40)
    props.bucket(c, 296, y + 26, s=0.9)
    props.barrel(c, 318, y + 4)
    props.flower_pot(c, 146, y + 52, s=0.8)
    props.flower_pot(c, 236, y + 50, s=0.8, bloom="smorblomma")
    props.birdhouse(c, 356, y + 26, pole=58, s=0.95)
    props.boots(c, 213, y + 47, s=0.8)
    props.clothesline(c, 268, b - 14, w=88, h=40, items=("skjorta", "strumpa", "strumpa", "handduk"))
    props.wheelbarrow(c, 64, b - 20, load="jord_mork", s=0.95)
    props.stone(c, 118, b - 16, s=0.8)
    return c


def build() -> dict[str, str]:
    return variants("stugan", draw, factions=("torpet",))
