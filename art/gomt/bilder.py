"""
De gömda sakerna som inte är figurer: äggen, hatten, tvätten som blåste bort, satelliten, flygplanet och dess vimplar,
mejeribilen, det som bor i tjärnen, majstången, kräftskivan, flaggan, tårtan, gröten och ropen ur brunnen.

    python art/render.py gomt        # game/art/gomt/gomt@2x.png och gomt.json
    python art/gomt/bilder.py        # art/out/gomt.jpg, alla bilder på gräs

Samma duk, packning och mått som art/liv/bilder.py: origo är där saken står eller hänger, 1 enhet är ett världspixel när skalan är 1.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from gomt.bokstaver import bredd, skriv
from people.docka import packa, rendera_delar
from people.dockstil import Duk, ljusare, morkare, oval, randigt, tvarrandigt

TAU = math.tau
NAMN = "gomt"
BILDER: dict[str, tuple] = {}      # namn -> (ritfunktion, skala i världen)
TRA, TRA2 = "#c49a62", "#a87c48"


def bild(namn: str, skala: float = 1.0, antal: int = 0):
    def lagg_till(f):
        if antal == 0:
            BILDER[namn] = (f, skala)
        for i in range(antal):
            BILDER[f"{namn}_{i}"] = (lambda c, i=i: f(c, i), skala)
        return f
    return lagg_till


def _skugga(c: Duk, x: float, y: float, rx: float, ry: float, styrka: float = 0.42) -> None:
    c.glaze(oval(x, y, rx, ry), "skugga", opacity=styrka, blur=2.5)


# ---------------------------------------------------------------------------
# Hönsgården


@bild("agg", 0.62)
def agg(c: Duk):
    _skugga(c, 1, 0, 10, 3)
    c.form(oval(0, -7, 6.6, 8), "agg", 1.4, skugga=0.2)
    c.strek([(-2.8, -11), (-3.6, -7)], 1.4, "#ffffff", 0.9)


@bild("agg_malat", 0.62, antal=4)
def agg_malat(c: Duk, i: int):
    """Till påsk. Ingen har målat dem."""
    bas, a, b = (("#f0cf5e", "#c8452f", "#6c7d3a"), ("#c9708e", "#fbf6ea", "#7d86c4"), ("#8fb0c8", "#fbf6ea", "#d9a13a"), ("#93a356", "#f0c93a", "#c8452f"))[i]
    _skugga(c, 1, 0, 10, 3)

    def monster(c, pts):
        for y, f in ((-11.5, a), (-3.4, a)):
            c.strek([(-7, y), (-3.5, y - 1.6), (0, y), (3.5, y - 1.6), (7, y)], 1.5, f, 1, spets=False)
        for x in (-4, 0, 4):
            c.dot(x, -7.3, 1.3, b, 1)
    c.form(oval(0, -7, 6.6, 8), bas, 1.4, monster=monster, skugga=0.18)
    c.strek([(-3, -12), (-3.8, -9)], 1.2, "#ffffff", 0.8)


@bild("skal", 0.62)
def skal(c: Duk):
    """Det som blir kvar när kycklingen har gått."""
    for x, v in ((-5, -0.5), (6, 0.6)):
        c.form([(x - 5.6, -3), (x - 3, -5 - v, 1), (x - 1, -2.6, 1), (x + 1.4, -5.4, 1), (x + 3.4, -2.8, 1), (x + 5.6, -4.4, 1), (x + 4, 0.6), (x, 1.6), (x - 4, 0.8)], "agg", 1.1, skugga=0.15)


@bild("radio", 0.5)
def radio(c: Duk):
    """Bakelitradion på fönsterbrädan: tyg över högtalaren, en skala som lyser och två rattar. Origo är mitten av undersidan."""
    lada = [(-23, 0, 1), (-23, -20), (-19, -28), (19, -28), (23, -20), (23, 0, 1)]
    q = c.form(lada, "#6e3f28", 1.8, skugga=0.25)
    with c.klipp(q):
        c.glaze([(-23, -29), (23, -29), (21, -25), (-21, -25)], "#c58a5c", 0.8, 0.8)
    tyg = c.form([(-19, -4, 1), (-19, -22), (-16, -25), (2, -25, 1), (2, -4, 1)], "#dcc48e", 1.1, skugga=0.1)
    with c.klipp(tyg):
        for x in range(-17, 2, 3):
            c.strek([(x, -26), (x, -3)], 0.6, "#a8854c", 0.8, spets=False)
        for y in range(-23, -3, 4):
            c.strek([(-20, y), (3, y)], 0.5, "#a8854c", 0.55, spets=False)
    c.form([(5, -15, 1), (5, -25, 1), (19, -25, 1), (19, -15, 1)], "#ffe08a", 1.1, skugga=0)
    c.strek([(6.5, -20), (17.5, -20)], 0.6, "#7a4c2c", 0.8, spets=False)
    c.strek([(13.6, -24), (13.6, -16)], 1.1, "#c8392b", 1, spets=False)
    for x in (8, 16.4):
        c.form(oval(x, -8, 3.1, 3.1), "#f0e4c6", 1.0, skugga=0.12)


# ---------------------------------------------------------------------------
# Det som blåser


@bild("hatt", 0.62)
def hatt(c: Duk):
    """En svart kulle med brätte. Någon saknar den."""
    c.form([(-12, 2), (-12.6, -8), (-9, -14), (0, -15.4), (9, -14), (12.6, -8), (12, 2)], "#4b4642", 1.7, skugga=0.25)
    c.form([(-12.4, 2.6), (-12.4, -2.4), (0, -1), (12.4, -2.4), (12.4, 2.6), (0, 4.6)], "#8a3326", 1.1, skugga=0.1)
    c.form([(-21, 1.5), (-13, 2.6), (0, 4.4), (13, 2.6), (21, 1.5), (18, 6), (0, 8.6), (-18, 6)], "#3f3a37", 1.6, skugga=0.12)


@bild("plagg", 0.9, antal=4)
def plagg(c: Duk, i: int):
    """Det som hängde på linan: skjortan, strumpan, kalsongerna och handduken. Origo i mitten."""
    if i == 0:
        c.form([(-8, -14, 1), (8, -14, 1), (19, -4), (14, 1, 1), (8.6, -4), (8, 14), (-9, 13), (-8.4, -4), (-15, 1, 1), (-19, -4)], "#8fa3b5", 1.3, monster=randigt("#eee8d8", 5, 1.3, 0.8))
        c.strek([(0, -14), (0.6, 13)], 0.8, opacity=0.6)
        for y in (-9, -3, 3, 9):
            c.dot(1.6, y, 0.8, "#fbf6ea", 1)
    elif i == 1:
        c.form([(-5, -13, 1), (4, -13, 1), (4, 2), (12, 6), (13, 11), (5, 13), (-4, 11), (-5.4, 2)], "#b8402f", 1.3, monster=tvarrandigt("#f0e4ca", 6, 2.4))
    elif i == 2:
        c.form([(-11, -15, 1), (11, -15, 1), (12, -4), (10.6, 15, 1), (3.4, 15.6, 1), (0, -2), (-3.4, 15.6, 1), (-10.6, 15, 1), (-12, -4)], "#f1ebdc", 1.3, skugga=0.2)
        c.strek([(-11, -11.6), (0, -10.6), (11, -11.6)], 0.9)
        c.strek([(0, -10.6), (0.6, -3)], 0.9, opacity=0.7)
        for x in (-7, 7):
            c.strek([(x - 3.4, 12.6), (x + 3.4, 12.8)], 0.8, opacity=0.6)
    else:
        c.form([(-11, -10, 1), (11, -11, 1), (12, 10, 1), (-10, 11, 1)], "#efe6d2", 1.2, skugga=0.18)
        for y in (-7.4, 7):
            c.strek([(-10.6, y), (0, y + 0.6), (11, y - 0.4)], 1.4, "#b8402f", 0.9, spets=False)


# ---------------------------------------------------------------------------
# Himlen


@bild("satellit", 0.85)
def satellit(c: Duk):
    """Sputnik 3 är en kon på tre och en halv meter. Härifrån en prick. Origo i mitten, spetsen framåt."""
    for a, b in (((-15, -8), (-34, -24)), ((-15, 8), (-34, 24)), ((-6, -10), (-18, -31)), ((-6, 10), (-18, 31))):
        c.strek([a, b], 1.5, "#4a4744", spets=False)
    c.form([(22, 0), (18, -5), (-16, -14, 1), (-20, 0), (-16, 14, 1), (18, 5)], "#c3c9cb", 1.7, skugga=0.25)
    for x, h in ((8, 7.4), (-4, 10.6)):
        c.strek([(x, -h), (x + 1.8, 0), (x, h)], 1.0, opacity=0.7)
    for x, y in ((0, -5), (1, 4), (-10, -6), (-10, 5)):
        c.form([(x - 2.6, y - 2, 1), (x + 2.6, y - 1.6, 1), (x + 2.6, y + 1.8, 1), (x - 2.6, y + 2, 1)], "#55707f", 0.8, skugga=0)
    c.strek([(12, -3.4), (18, -2)], 1.4, "#ffffff", 0.9)


@bild("pip", 0.85)
def pip(c: Duk):
    """Den säger pip."""
    for r in (7, 13, 19):
        c.strek([(r * math.cos(a), r * math.sin(a)) for a in (-0.62, -0.3, 0, 0.3, 0.62)], 1.9, spets=True, opacity=0.85)


@bild("plan", 0.9, antal=2)
def plan(c: Duk, i: int):
    """Ett tvåvingat plan i gult. Nosen åt höger, linan i stjärten. Två bilder: propellern."""
    GUL, ROD = "#e3b43c", "#b4402e"
    c.strek([(-10, 12), (4, 22), (18, 12)], 1.8, spets=False)
    for x in (4,):
        c.form(oval(x, 24, 7.4, 7.4), "#3b3532", 1.5, skugga=0)
        c.dot(x, 24, 2.4, "#b9b4a8", 1)
    # Stjärten
    c.form([(-62, -2), (-72, -20), (-62, -24), (-50, -5)], ROD, 1.5)
    # Kroppen
    c.form([(-64, -2), (-40, -8), (-10, -14), (24, -14), (40, -8), (43, 0), (38, 8), (14, 12), (-14, 9), (-44, 3)], GUL, 1.8, skugga=0.26)
    c.form([(28, -13), (41, -8), (43, 0), (39, 8), (28, 10), (31, -2)], ROD, 1.4, skugga=0.12)
    c.form([(-72, -3, 1), (-46, -4, 1), (-46, 0, 1), (-70, 1, 1)], ROD, 1.2, skugga=0)
    # Piloten: läderhuva, glasögon och halsduk
    c.form([(-12, -22), (-24, -26), (-34, -23), (-32, -19), (-20, -19), (-10, -17)], "#f1ebdc", 1.2, skugga=0.1)
    c.form(oval(-6, -23, 7.4, 7.8), "#7a4f32", 1.5, skugga=0.12)
    c.form([(-3, -26), (2.4, -24), (2, -19), (-2.4, -18.4)], "hud", 1.1, skugga=0)
    c.form(oval(0, -23.4, 2.8, 2.6), "#b7cdd6", 1.1, skugga=0)
    c.form([(3, -13, 1), (6, -20, 1), (9, -20, 1), (10, -13, 1)], "#cfdde2", 1.0, skugga=0)
    # Vingarna, den övre närmast oss
    c.form([(-16, 6, 1), (26, 4, 1), (30, 7.4), (26, 10, 1), (-15, 11, 1), (-19, 8.4)], morkare(GUL, 0.12), 1.5, skugga=0.1)
    for x in (-10, 20):
        c.strek([(x, 6), (x + 3, -36)], 1.8, spets=False)
    c.strek([(-10, 6), (22, -36)], 0.8, opacity=0.7, spets=False)
    c.form([(-16, -38, 1), (30, -40, 1), (35, -36.4), (30, -33, 1), (-15, -32, 1), (-20, -35)], GUL, 1.7, skugga=0.12)
    # Propellern
    if i == 0:
        c.form([(44, -4), (47, -22), (50, -21), (48, -2)], TRA2, 1.1, skugga=0)
        c.form([(45, 0), (43, 19), (46, 20), (49, 1)], TRA2, 1.1, skugga=0)
    else:
        c.form([(44, -3), (56, -9), (57, -6), (48, 1)], TRA2, 1.1, skugga=0)
        c.form([(46, -1), (36, 6), (37, 9), (49, 2)], TRA2, 1.1, skugga=0)
    c.glaze(oval(46.5, -1, 4, 21), "#8f8a80", 0.28, 1.4)
    c.form(oval(45, -1, 3.4, 3.8), ROD, 1.2, skugga=0)


@bild("planskugga", 0.9)
def planskugga(c: Duk):
    c.glaze([(-66, 0), (-20, -4), (40, -4), (44, 0), (24, 4), (-18, 4)], "skugga", 0.5, 3)
    c.glaze([(-14, -9), (14, -9), (10, 9), (-18, 9)], "skugga", 0.5, 3)


# Gubbarna för samtalet luftvägen. Varje rad är en växling: först kommer den första, sedan svaret.
VIMPLAR = ["SNÅRET ÄR MITT. HOLGER", "NEJ. ALGOT", "JO. HOLGER",
           "BORTTAPPAD: HATT", "UPPHITTAD: FEL HATT", "HATTEN ÄR MIN",
           "KÖP MJÖLK", "KÖP HELLRE KAFFE", "KÖP INGENTING",
           "ALLT ÄR LUGNT HÄR", "HÄR OCKSÅ", "HUR ÄR DET HOS ER?"]


def _vimpel(text: str):
    def rita(c: Duk):
        h, hojd = 15.0, 25.0
        b = bredd(text, h) + 22
        x = -b / 2
        q = c.form([(x, -hojd / 2, 1), (x + b, -hojd / 2, 1), (x + b, hojd / 2, 1), (x, hojd / 2, 1), (x + 8, 0, 1)], "#f4ecd9", 1.5, skugga=0)
        with c.klipp(q):
            for y in (-hojd / 2 + 2.2, hojd / 2 - 2.2):
                c.ink([(x, y), (x + b, y)], width=1.6, color="#b4402e", taper=False, opacity=0.9)
        skriv(c, text, x + 13, h / 2 - 0.6, h, tjock=2.1)
    return rita


# ---------------------------------------------------------------------------
# Landsvägen


@bild("bil")
def bil(c: Duk):
    """Mejeribilen: rundnäst, grön och gräddvit, med mjölkkannor på flaket. Nosen åt höger, foten på vägen. Hjulen är egna bilder."""
    GRON, CREME = "#5f7f5a", "#efe6cf"
    _skugga(c, 2, 0, 92, 9)
    # Kannorna bakom lämmen
    for x in (-76, -61, -46, -31, -16):
        c.form([(x - 6.4, -34, 1), (x - 6.4, -50), (x - 3.4, -55), (x - 3.4, -59, 1), (x + 3.4, -59, 1), (x + 3.4, -55), (x + 6.4, -50), (x + 6.4, -34, 1)], "#b5babb", 1.3, skugga=0.25)
        c.form([(x - 4.6, -59, 1), (x + 4.6, -59, 1), (x + 4.2, -62.4), (x - 4.2, -62.4)], "#c9cdcd", 1.1, skugga=0)
        c.strek([(x - 3.6, -50), (x - 3.8, -38)], 1.2, "#ffffff", 0.7)
    # Flaket
    c.form([(-90, -42, 1), (0, -42, 1), (0, -20, 1), (-90, -20, 1)], TRA, 1.7, skugga=0.2)
    for y in (-35, -28):
        c.strek([(-89, y), (-1, y + 0.4)], 0.9, opacity=0.6, spets=False)
    for x in (-88, -60, -31, -3):
        c.band([(x, -43), (x, -19)], 2.6, TRA2, 0.9)
    c.form([(-92, -20, 1), (30, -20, 1), (30, -14, 1), (-92, -14, 1)], "#4a4541", 1.3, skugga=0)
    # Hytten
    c.form([(3, -14, 1), (2, -52), (6, -68), (16, -73), (34, -72), (44, -64), (49, -47), (52, -14, 1)], GRON, 1.9, skugga=0.2)
    c.form([(9, -48, 1), (10, -61), (16, -66), (31, -66), (38, -60), (42, -48, 1)], "#bcd0d4", 1.4, skugga=0)
    # Chauffören: keps, cigarett och ingen åsikt
    c.form([(17, -48, 1), (18, -53), (25, -54), (31, -52), (32, -48, 1)], "#6b7f94", 1.1, skugga=0.1)
    c.form(oval(25.4, -57.4, 4.6, 5), "hud", 1.2, skugga=0.1)
    c.form([(29.4, -58, 1), (33.4, -56.6), (29.4, -55.2, 1)], "hud", 0.9, skugga=0)
    c.form([(20, -59.6, 1), (21, -64), (28, -64.4), (31, -61), (35, -59.8), (30, -59, 1)], "#4a4541", 1.1, skugga=0)
    c.dot(27.6, -58, 0.9)
    c.strek([(9, -48), (42, -48)], 1.3, spets=False)
    c.form([(6, -44, 1), (46, -44, 1), (47, -30), (6, -30, 1)], CREME, 1.1, skugga=0.1)
    c.strek([(34, -39.6), (40, -39.6)], 1.8, "#6f7476", spets=False)
    c.strek([(5, -46), (4.4, -15)], 1.0, opacity=0.7, spets=False)
    # Huven och nosen
    c.form([(47, -46), (62, -45), (78, -40), (87, -30), (88, -14, 1), (50, -14, 1)], GRON, 1.8, skugga=0.2)
    c.form([(82, -34), (89, -30), (90, -16, 1), (84, -16, 1)], "#c3c9cb", 1.3, skugga=0.1)
    for y in (-28, -24, -20):
        c.strek([(84.4, y), (89.4, y + 0.4)], 0.8, opacity=0.7)
    c.strek([(54, -37), (68, -36)], 1.0, opacity=0.6)
    c.strek([(54, -32), (69, -31)], 1.0, opacity=0.6)
    # Skärmarna och lyktan
    c.form([(46, -13, 1), (49, -24), (60, -30), (72, -28), (80, -18), (82, -12, 1), (76, -12, 1), (71, -20), (61, -22), (54, -18), (52, -12, 1)], morkare(GRON, 0.18), 1.5, skugga=0.12)
    c.form([(-80, -13, 1), (-77, -22), (-66, -27), (-54, -23), (-48, -13, 1), (-54, -13, 1), (-60, -19), (-68, -20), (-73, -13, 1)], "#4a4541", 1.4, skugga=0)
    c.form(oval(81, -33.6, 4.8, 5.2), "#f4e3a4", 1.4, skugga=0)
    c.form([(84, -12, 1), (95, -13), (95, -8), (84, -8, 1)], "#c3c9cb", 1.2, skugga=0.1)


@bild("hjul")
def hjul(c: Duk):
    """Origo i navet."""
    c.form(oval(0, 0, 11, 11), "#38332f", 1.6, skugga=0.1)
    c.form(oval(0, 0, 6, 6), "#efe6cf", 1.1, skugga=0)
    c.dot(0, 0, 2.2, "#b4402e", 1)
    for a in range(4):
        c.dot(4 * math.cos(a * TAU / 4 + 0.4), 4 * math.sin(a * TAU / 4 + 0.4), 0.8)


# ---------------------------------------------------------------------------
# Tjärnen


def _fjall(c: Duk, pts) -> None:
    x0, y0, x1, y1 = min(p[0] for p in pts), min(p[1] for p in pts), max(p[0] for p in pts), max(p[1] for p in pts)
    for _ in range(int((x1 - x0) * (y1 - y0) / 60)):
        x, y = c.rng.uniform(x0, x1), c.rng.uniform(y0, y1)
        c.strek([(x - 2.4, y - 1), (x, y + 1), (x + 2.4, y - 1)], 0.8, opacity=0.4)


BEST, BEST_LJUS = "#66735a", "#a9ae84"


@bild("best_puckel", antal=3)
def best_puckel(c: Duk, i: int):
    """En bit rygg över ytan. Origo i vattenlinjen."""
    b, h = ((26, 17), (22, 13), (15, 8))[i]
    c.form([(-b, 2, 1), (-b * 0.7, -h * 0.72), (0, -h), (b * 0.7, -h * 0.72), (b, 2, 1), (0, 3.4)], BEST, 1.8, monster=_fjall, skugga=0.3, utom=lambda x, y: y > 0)
    for k in (-0.5, 0, 0.5):
        x, y = k * b, -h * (1 - 0.32 * abs(k) * 2)
        c.form([(x - 3.4, y + 1.4, 1), (x, y - 4.4, 1), (x + 3.4, y + 1.4, 1)], morkare(BEST, 0.2), 1.0, skugga=0)


@bild("best_hals")
def best_hals(c: Duk):
    """Halsen och huvudet från sidan. Det bär inga onda avsikter."""
    c.form([(-11, 3, 1), (-10, -16), (-4, -34), (4, -46), (16, -52), (30, -48), (37, -41), (36, -35), (26, -33), (15, -33), (10, -22), (11, 3, 1)], BEST, 1.8, monster=_fjall, skugga=0.28, utom=lambda x, y: y > 0)
    c.form([(4, 3, 1), (4, -16), (9, -31), (13, -31), (10, -20), (11, 3, 1)], BEST_LJUS, 0, skugga=0)
    for x, y in ((-10, -14), (-7, -26), (-1, -38)):
        c.form([(x + 2, y + 4, 1), (x - 5, y - 2, 1), (x + 3.4, y - 4, 1)], morkare(BEST, 0.2), 1.0, skugga=0)
    c.dot(18.4, -45, 2.3)
    c.dot(19.2, -45.8, 0.7, "#ffffff")
    c.strek([(13.6, -46.8), (18.4, -48.2), (23, -46)], 2.0)
    c.strek([(36, -38), (28, -36.4), (22, -38)], 1.2)
    c.dot(34, -43, 1.1)


@bild("best_fram")
def best_fram(c: Duk):
    """Den har fått syn på den som spelar. Den väntar på att någon av dem ska ge sig."""
    c.form([(-11, 3, 1), (-9, -20), (-10, -36), (10, -36), (9, -20), (11, 3, 1)], BEST, 1.8, monster=_fjall, skugga=0.2, utom=lambda x, y: y > 0)
    c.form([(-5, 3, 1), (-4.4, -30), (4.4, -30), (5, 3, 1)], BEST_LJUS, 0, skugga=0)
    c.form([(0, -56), (12, -52), (15, -42), (11, -33), (0, -30), (-11, -33), (-15, -42), (-12, -52)], BEST, 1.8, skugga=0.16)
    for s in (-1, 1):
        c.dot(s * 8.6, -45, 2.3)
        c.dot(s * 8.6 + 0.7, -45.8, 0.7, "#ffffff")
        c.strek([(s * 3.8, -47), (s * 8.4, -48.4), (s * 13, -46)], 2.0)
        c.dot(s * 3, -38.6, 1.1)
    c.strek([(-6, -34.6), (0, -33.6), (6, -34.6)], 1.2)


# ---------------------------------------------------------------------------
# Årets dagar

LOV = ("#7d9a4e", "#6b8744", "#93a356", "#587a3c")


def _lov(c: Duk, x: float, y: float, n: int, spridning: float, storlek: float = 1.0) -> None:
    r = c.rng
    for _ in range(n):
        a, px, py = r.uniform(0, TAU), x + r.uniform(-spridning, spridning), y + r.uniform(-spridning, spridning)
        l, w = 7.4 * storlek, 2.6 * storlek
        ca, sa = math.cos(a), math.sin(a)
        c.form([(px, py), (px + l * .5 * ca - w * sa, py + l * .5 * sa + w * ca), (px + l * ca, py + l * sa), (px + l * .5 * ca + w * sa, py + l * .5 * sa - w * ca)], r.choice(LOV), 0.7, skugga=0)


def _blomma(c: Duk, x: float, y: float, farg: str, r: float = 1.9) -> None:
    for k in range(5):
        c.dot(x + 2.5 * math.cos(k * 1.257), y + 2.5 * math.sin(k * 1.257), r, farg, 1)
    c.dot(x, y, 1.4, "smorblomma", 1)


@bild("majstang", 1.25)
def majstang(c: Duk):
    """Stången, klädd med björklöv och blommor. Kransarna hänger i korset som egna bilder."""
    _skugga(c, 6, 0, 22, 5)
    c.form([(-7, 1, 1), (-9, -5), (0, -8), (9, -5), (7, 1, 1)], "#9a938c", 1.2)
    c.band([(0, -2), (0, -168)], 3.4, "#7d9a4e", 1.2)
    c.band([(-36, -132), (36, -132)], 3.0, "#7d9a4e", 1.2)
    for i in range(33):
        _lov(c, 0, -8 - i * 4.9, 2, 1.9, 0.86)
    for i in range(15):
        _lov(c, -35 + i * 5, -132, 2, 1.7, 0.86)
    for x, y in ((0, -24), (1.4, -58), (-1.2, -92), (0.6, -118), (0, -132), (-20, -132.6), (21, -131.6), (0, -150)):
        _blomma(c, x, y, c.rng.choice(("prastkrage", "blaklocka", "klover")))
    # Toppen
    c.form([(-3, -168, 1), (0, -178, 1), (3, -168, 1)], "#f0c93a", 1.0, skugga=0)


@bild("majkrans", 1.25)
def majkrans(c: Duk):
    """Origo i snöret, där den hänger."""
    c.strek([(0, 0), (0, 7)], 1.1, "#8a7a5a", spets=False)
    for i in range(22):
        a = i * TAU / 22
        _lov(c, 13 * math.cos(a), 20 + 13 * math.sin(a), 2, 1.5, 0.78)
    for i in range(6):
        a = i * TAU / 6 + 0.3
        _blomma(c, 13 * math.cos(a), 20 + 13 * math.sin(a), ("prastkrage", "blaklocka", "klover")[i % 3], 1.7)


@bild("band", 1.25, antal=2)
def band(c: Duk, i: int):
    """Sidenbandet i stångens kors, blått och gult. Origo i överkanten."""
    c.form([(-1.6, 0, 1), (1.8, 0, 1), (3.4, 14), (0.8, 28), (3, 42, 1), (0, 38.6, 1), (-2.4, 42, 1), (-2.8, 28), (0, 14)], ("#4f77a5", "#e3b43c")[i], 0.8, skugga=0.1)


@bild("stor", 1.0)
def stor(c: Duk):
    """En stör att hänga lyktorna i, 86 hög."""
    _skugga(c, 3, 0, 9, 3)
    c.band([(0, 1), (0.8, -44), (-0.4, -86)], 3.4, TRA2, 1.0)


def _lykta(c: Duk, farg: str, bred: float, hojd: float) -> None:
    c.strek([(0, 0), (0, 5)], 1.0, spets=False)
    c.form([(-3.6, 5, 1), (3.6, 5, 1), (3.6, 8, 1), (-3.6, 8, 1)], "#4a4541", 0.9, skugga=0)
    y = 8 + hojd / 2
    q = c.form(oval(0, y, bred, hojd / 2), farg, 1.3, skugga=0.12)
    with c.klipp(q):
        c.glaze(oval(0, y + 1, bred * 0.55, hojd * 0.32), "#fff0b4", 0.8, 2)
        for k in range(1, int(hojd / 4.2)):
            yy = 8 + k * 4.2
            c.strek([(-bred, yy - 1), (0, yy + 0.6), (bred, yy - 1)], 0.6, opacity=0.4)
    c.strek([(0, 8 + hojd), (0, 13 + hojd)], 1.4, farg, 1)


@bild("lykta", 1.0, antal=4)
def lykta(c: Duk, i: int):
    farg, b, h = (("#d0573f", 9, 17), ("#e3b43c", 8, 21), ("#6f9a6a", 9.4, 16), ("#5f86ae", 8, 19))[i]
    _lykta(c, farg, b, h)


@bild("mane", 1.0)
def mane(c: Duk):
    """Månen i papper, med ansikte. Den ler åt något som hände förra året."""
    c.strek([(0, 0), (0, 5)], 1.0, spets=False)
    q = c.form(oval(0, 24, 19, 19), "#f0cd62", 1.6, skugga=0.12)
    with c.klipp(q):
        c.glaze(oval(-2, 25, 12, 11), "#fff3c0", 0.8, 3)
        for s in (-1, 1):
            c.glaze(oval(s * 10.6, 28.6, 3.8, 3), "#dd7a4c", 0.75, 1.2)
        for y in (12, 17, 31, 36):
            c.strek([(-19, y - 1.4), (0, y), (19, y - 1.4)], 0.5, opacity=0.22)
    for s in (-1, 1):
        c.form([(s * 7 - 3.8, 21), (s * 7, 18), (s * 7 + 3.8, 21), (s * 7, 22.8)], "#fdf7e6", 1.1, skugga=0)
        c.dot(s * 7 + 1.5, 20.6, 1.5)
        c.strek([(s * 2.8, 16.4 - s), (s * 7, 14 - s), (s * 11.6, 15.4 - s)], 1.7)
    c.form([(-2, 20), (1.6, 20), (4.6, 27), (3, 30), (-2, 30), (-4.4, 27.4)], "#e6b244", 1.2, skugga=0.16)
    c.strek([(-9, 32.4), (-4, 35.6), (3, 36), (9, 32.6), (11, 29.8)], 1.7)
    c.strek([(9.6, 28.4), (12.4, 30.8)], 1.1)


@bild("kraftbord", 1.0)
def kraftbord(c: Duk):
    """Bordet på gården i augusti: duken, fatet med kräftor och dill, två flaskor och en hatt av papper."""
    _skugga(c, 2, 0, 54, 8)
    for x in (-40, 40):
        c.band([(x, 0), (x * 0.94, -22)], 3.4, TRA2, 1.0)
    c.form([(-50, -34, 1), (50, -34, 1), (54, -24), (52, -12, 1), (36, -15), (18, -11, 1), (0, -14.6), (-18, -11, 1), (-36, -15), (-52, -12, 1), (-54, -24)], "#f6f1e2", 1.5, monster=randigt("#c8452f", 12, 2.2, 0.55), skugga=0.16)
    c.form([(-46, -39, 1), (46, -39, 1), (52, -29, 1), (-52, -29, 1)], "#fbf7ea", 1.4, skugga=0)
    # Fatet
    c.form(oval(-2, -36, 27, 6.6), "#dfe6e8", 1.3, skugga=0)
    r = c.rng
    for y, n, b in ((-37, 7, 20), (-41, 5, 14), (-45, 3, 7)):
        for k in range(n):
            x = -2 + (k - (n - 1) / 2) * 2 * b / n + r.uniform(-1, 1)
            v = r.uniform(-0.5, 0.5)
            c.form([(x - 5 * math.cos(v), y - 5 * math.sin(v)), (x, y - 3), (x + 5 * math.cos(v), y + 5 * math.sin(v)), (x, y + 2.4)], "#cc4630", 1.0, skugga=0.1)
            c.strek([(x + 4.4 * math.cos(v), y + 4 * math.sin(v)), (x + 8, y + 3 + 3 * v), (x + 9.4, y + 1 + 3 * v)], 1.1, "#a53422")
    for x, y in ((-14, -45), (10, -47), (0, -51)):
        for a in (-0.9, -0.4, 0.1, 0.6):
            c.strek([(x, y), (x + 7 * math.sin(a), y - 7 * math.cos(a))], 0.8, "#587a3c", 1)
    # Flaskorna och glaset
    for x, f in ((34, "#7f9a78"), (42, "#8a6a4c")):
        c.form([(x - 3.4, -34, 1), (x - 3.4, -46), (x - 1.5, -50), (x - 1.5, -56, 1), (x + 1.5, -56, 1), (x + 1.5, -50), (x + 3.4, -46), (x + 3.4, -34, 1)], f, 1.2, skugga=0.2)
        c.strek([(x - 1.8, -45), (x - 1.8, -37)], 1.0, "#ffffff", 0.7)
    # Hatten
    c.form([(-46, -34, 1), (-38, -54, 1), (-29, -33.6, 1), (-37, -31.6)], "#5f86ae", 1.3, skugga=0.12)
    c.strek([(-42.6, -42), (-37, -40), (-33, -42)], 1.3, "#f6f1e2", 1, spets=False)
    c.dot(-38, -54.6, 2.6, "#e3b43c", 1)


@bild("flaggstang", 1.25)
def flaggstang(c: Duk):
    """Vit, 178 hög, med knopp."""
    _skugga(c, 5, 0, 16, 4)
    c.form([(-7, 1, 1), (-6, -9, 1), (6, -9, 1), (7, 1, 1)], "#9a938c", 1.2)
    c.band([(0, -6), (0, -174)], 2.8, "#f3eee0", 1.1)
    c.form(oval(0, -177, 3.2, 3.2), "#e3b43c", 1.1, skugga=0.1)
    c.strek([(2.6, -12), (2.4, -170)], 0.6, opacity=0.5, spets=False)


@bild("flagga", 1.25)
def flagga(c: Duk):
    """Tygets övre hörn vid stången är origo. Spelet vågar den."""
    b, h = 74, 46
    q = c.form([(0, 0, 1), (b, 0, 1), (b, h, 1), (0, h, 1)], "#4f77a5", 1.4, skugga=0)
    with c.klipp(q):
        c.yta([(22, -2), (32, -2), (32, h + 2), (22, h + 2)], "#ecc04a")
        c.yta([(-2, 18.4), (b + 2, 18.4), (b + 2, 27.8), (-2, 27.8)], "#ecc04a")
    c.kontur(q, 1.3)


@bild("tarta", 0.72)
def tarta(c: Duk):
    """Pannkakstårta: sju pannkakor, sylt mellan, hallon överst och ett ljus. Den fjortonde juli fyller Sixten år."""
    _skugga(c, 1, 0, 26, 5)
    c.form(oval(0, -3, 26, 6), "#e4ebee", 1.4, skugga=0.1)
    for i in range(7):
        y = -6 - i * 3.4
        c.form([(-18, y), (-19, y - 2), (-17, y - 3.6), (17, y - 3.6), (19, y - 2), (18, y), (0, y + 2.6)], "#dba95c" if i % 2 else "#cf9748", 1.0, skugga=0.1)
        if i % 2:
            c.strek([(-17, y + 0.4), (0, y + 2.6), (17, y + 0.4)], 1.5, "#a12f45", 0.9)
    c.form(oval(0, -30.4, 18, 4.4), "#e6b768", 1.2, skugga=0)
    c.form([(-12, -31), (-5, -35), (6, -35), (13, -31.6), (5, -28.6), (-6, -28.4)], "#a12f45", 1.0, skugga=0)
    for x, y in ((-9, -33), (-3, -35.6), (4, -34.4), (9, -32.6), (0, -31.6), (-5, -31)):
        c.form(oval(x, y, 2.9, 3), "hallon", 0.8, skugga=0.1)
    c.form([(-1.3, -36, 1), (1.3, -36, 1), (1.3, -48, 1), (-1.3, -48, 1)], "#f7f1df", 0.9, skugga=0)
    c.form([(-1.9, -49.6), (0, -56, 1), (1.9, -49.6), (0, -47.6)], "#f6b63e", 0.7, skugga=0)


@bild("grot", 0.62)
def grot(c: Duk):
    """Julgröten på trappan, med smöröga."""
    _skugga(c, 1, 0, 19, 4)
    c.form([(-16, -13), (16, -13), (14, -3), (8, 1, 1), (-8, 1, 1), (-14, -3)], "#7fa0b8", 1.5)
    c.form(oval(0, -13.5, 16, 5), "#f3ead2", 1.4, skugga=0)
    c.form([(-12, -14), (-6, -19), (2, -20.4), (9, -18), (13, -13.6), (0, -11)], "#f7f0dc", 1.1, skugga=0.1)
    c.form([(-2.6, -18.6), (2.8, -19), (3.8, -16.4), (-2, -15.8)], "#f0c33c", 0.9, skugga=0)
    c.strek([(-14, -7), (0, -5), (14, -7)], 1.1, "#e9f0f2", 0.9)


@bild("grot_tom", 0.62)
def grot_tom(c: Duk):
    """Någon har ätit upp. Skeden står kvar."""
    _skugga(c, 1, 0, 19, 4)
    c.band([(2, -14), (13, -31)], 2.4, TRA, 0.9, rund=True)
    c.form([(-16, -13), (16, -13), (14, -3), (8, 1, 1), (-8, 1, 1), (-14, -3)], "#7fa0b8", 1.5)
    c.form(oval(0, -13.5, 16, 5), "#5e7c92", 1.4, skugga=0)
    c.strek([(-10, -12), (-4, -10.6), (3, -10.8)], 1.8, "#f3ead2", 0.9)
    c.strek([(-14, -7), (0, -5), (14, -7)], 1.1, "#e9f0f2", 0.9)


# ---------------------------------------------------------------------------
# Brunnen

ROP = ["HALLÅ!", "ALLÅ", "LLÅ", "Å", "JA?", "VAD ÄR DET?", "FEL BRUNN.", "HÄR ÄR DET VÅTT."]


def _rop(text: str):
    def rita(c: Duk):
        h = 13.0
        skriv(c, text, -bredd(text, h) / 2 + 0.6, 0.6, h, "#f6f1e2", 4.6)
        c.rng.seed(len(text) * 7 + 1)
        skriv(c, text, -bredd(text, h) / 2, 0, h, tjock=1.9)
    return rita


for _i, _t in enumerate(VIMPLAR):
    BILDER[f"vimpel_{_i}"] = (_vimpel(_t), 1.9)
for _i, _t in enumerate(ROP):
    BILDER[f"rop_{_i}"] = (_rop(_t), 1.0)


# ---------------------------------------------------------------------------


def _rendera():
    return rendera_delar({f"gomt_{n}": (f, 110 if "mane" in n or "lykta" in n or "krans" in n or "band" in n or "flagga" == n or "best" in n else 60) for n, (f, _) in BILDER.items()})


def bygg(mapp: Path) -> None:
    """Anropas av art/render.py."""
    atlas, plats = packa(_rendera(), 1536)
    mapp.mkdir(parents=True, exist_ok=True)
    atlas.save(mapp / f"{NAMN}@2x.png", optimize=True)
    rader = [f' "{n}": {json.dumps([round(x) for x in plats[f"gomt_{n}"]] + [s])}' for n, (_, s) in BILDER.items()]
    (mapp / f"{NAMN}.json").write_text("{\n" + ",\n".join(rader) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  {mapp.name}/{NAMN}@2x.png: {len(BILDER)} bilder, {atlas.width}×{atlas.height}")


def ark(ut: Path) -> None:
    from PIL import Image
    alla = _rendera()
    im = Image.new("RGBA", (8 * 230, (len(alla) + 7) // 8 * 230), "#a9b56f")
    for k, (img, _, _) in enumerate(alla.values()):
        s = min(2.0, 220 / max(img.size))
        img = img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))))
        im.alpha_composite(img, (k % 8 * 230 + 115 - img.width // 2, k // 8 * 230 + 115 - img.height // 2))
    im.convert("RGB").save(ut, quality=92)


if __name__ == "__main__":
    from gomt import bilder as _denna
    _denna.ark(Path(__file__).resolve().parent.parent / "out" / "gomt.jpg")
