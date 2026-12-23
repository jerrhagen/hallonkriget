"""
Byggkitet: rita ett hus ur en kort beskrivning, i två lägerfärger, som färdigt och som stomme.
Läs art/STIL.md först. Minsta möjliga byggnad:

    from kit import *

    def draw(faction, frame):
        c = Sheet(2, 2, over=100, seed=21, faction=faction, frame=frame)
        c.ground(130, 312, 112, 26)
        House(x=50, y=302, w=120, d=80, wall=66, rise=56, openings=[Door(100)]).render(c)
        if frame:
            site_clutter(c)
            return c
        props.bucket(c, 40, 312)
        return c

    def build():
        return variants("smedjan", draw)
"""
from svglib import ellipse_points, rect_points  # noqa: F401

from kit import liv, props  # noqa: F401
from kit.building import site_clutter, variants  # noqa: F401
from kit.factions import FACTIONS  # noqa: F401
from kit.house import Chimney, Door, Gate, Hatch, House, Porch, Window, pick, ribbon  # noqa: F401
from kit.roofs import ROOFS  # noqa: F401
from kit.sheet import TILE, Sheet, Surface  # noqa: F401
from kit.walls import WALLS  # noqa: F401
