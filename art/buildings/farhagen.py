"""Fårhagen, 2×2: gärdsgård runt bete, ett öppet vindskydd med torvtak och foderhäcken mitt i."""
from husdelar_g3b import foderhack, grind, hotapp, mark, matta, stangsel, stolpe, tuvor, ullkorg, ulltapp
from kit import *

ONLY_2X = True


def _inne(c, s, u0, u1, v0, v1):
    x, y = s.at(u0, v0)
    for i, (dx, dy, w, h) in enumerate(((20, -1, 34, 15), (48, -2, 34, 13), (74, -1, 32, 14))):
        with c.vara("ho", "in", i + 3):
            hotapp(c, x + dx, y + dy, w=w, h=h)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=10, seed=1217, faction=faction, frame=frame)
    b = c.height
    y, d = b - 34, 146
    x0, x1 = 12, 194
    fl, fr = (x0, y), (x1, y)
    bl, br = mark(x0, y, d), mark(x1, y, d)
    matta(c, [fl, fr, br, bl], "ang_ljus", 0.55, key="bete")
    c.ground(178, y - 12, 58, 30)
    stangsel(c, bl, br, "tro", 27)
    stangsel(c, bl, fl, "tro", 27)
    skydd = House(x=98, y=y - 82, w=108, d=46, wall=44, rise=14, form="pulpet", walls="gles",
                  roof={"torpet": "torv", "storgarden": "brader"}, base=0, overhang=8,
                  openings=[Gate(54, 94, 37, leaves=0, inside=_inne)])
    skydd.render(c)
    if frame:
        props.lumber(c, 84, y - 26, w=66, n=4)
    else:
        tuvor(c, [mark(x0 + 4, y, 10), mark(x1 - 50, y, 10), mark(x1 - 40, y, 72), mark(x0, y, d - 8)], 34, "bete", h=6)
        foderhack(c, 74, y - 30, s=1.05)
        props.stone(c, 126, y - 16, s=1.1)
    stangsel(c, fr, br, "tro", 27)
    g0 = 148
    stangsel(c, fl, (g0, y), "tro", 27)
    grind(c, (g0 + 2, y), w=32, h=26, sgn=-1)
    stolpe(c, (g0, y), h=38)
    stolpe(c, (x1, y), h=38)
    if frame:
        props.bucket(c, 214, b - 10, s=0.8)
        return c
    # Ullen: korgen vid grinden, och tappar som fastnat i gärdsgården
    ullkorg(c, 226, y + 16, s=1.05)
    for i, (x, dy) in enumerate(((36, 25), (96, 21))):
        with c.part(f"ulltapp_{i}", (x, y - dy), "pendel", grader=14):
            ulltapp(c, x, y - dy + 6, s=0.42)
    if c.torpet:
        props.weeds(c, 60, y + 7, n=5)
    return c


def build() -> dict[str, str]:
    return variants("farhagen", draw)
