"""Rosteriet, 1×1, bara Torpets: kulrosten över elden, säckar med säd, och en kaffepanna till skorstenshatt."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def draw(faction: str = "torpet", frame: bool = False):
    c = Sheet(1, 1, over=96, seed=723, faction=faction, frame=frame)
    b = c.height
    y = b - 44
    c.ground(64, y + 9, 60, 25)
    house = House(x=24, y=y, w=66, d=44, wall=50, rise=36, form="gavel", walls="puts", roof="tegel", base=3, overhang=6,
                  openings=[Door(41, w=21, h=40, color="gron_farg"), Window(33, 54, 14, 13, panes=(2, 1))],
                  chimneys=[Chimney(0.42, w=17, h=26, d=12, kind="tegel", lean=-3)])
    house.render(c)
    if frame:
        site_clutter(c)
        return c
    # Pannan på skorstenen rycker när det kokar
    with c.pa(house.front()), c.part("panna", (house.smoke[0], house.smoke[1] + 3), "pendel", "arbete", grader=3, takt=0.45):
        g.coffee_pot(c, house.smoke[0], house.smoke[1] + 3, s=0.98)
    g.roaster(c, 30, b - 14, s=0.95, w=36, r=11)
    props.sack(c, 104, y + 9, s=0.95)
    props.sack(c, 116, y + 15, s=0.85, flip=-1)
    g.beans(c, 102, b - 9, s=0.95)
    return c


def build() -> dict[str, str]:
    return variants("rosteriet", draw, factions=("torpet",))
