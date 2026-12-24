"""
Ikonerna till det som bara ett av lägren behöver: kon, ångpiskan, hästen, skrindan och cykeln, åt Rosa, ångpiskan,
höskrindan och cykelkåren. De ligger för sig så att fröna till de andra ikonerna i varor.py inte ändras.
"""
from __future__ import annotations

import math

from .pensel import KONTUR, Ikon, bana, ljus, mork, oval, stav
from .varor import JARN, KOPPAR, TRA, _hjul, rita

BRUN, VIT, HO = "#a5593a", "#f1e9da", "#d8bb62"


def ko(c: Ikon) -> None:
    """Rosas huvud rakt framifrån, med kransen om hornen."""
    for s in (-1, 1):
        c.form([(64 + s * 24, 34), (64 + s * 38, 28), (64 + s * 42, 10), (64 + s * 34, 16), (64 + s * 20, 24)], "#e6dcc4", 3.4, skugga=None)
        c.form([(64 + s * 28, 40), (64 + s * 48, 34), (64 + s * 60, 44), (64 + s * 50, 56), (64 + s * 32, 54)], mork(BRUN, .15), 3.6, skugga=None)
    kropp = bana("M32,36 C40,24 88,24 96,36 C98,54 92,72 90,88 C86,108 42,108 38,88 C36,72 30,54 32,36 Z")
    c.form(kropp, BRUN, skugga=(-5, -6))
    c.fargfalt("M56,28 L72,28 L76,60 L82,86 L46,86 L52,60 Z", VIT, 1.0, inom=kropp)
    c.streck(kropp, KONTUR, slut=True)
    c.form("M34,88 C34,74 94,74 94,88 C94,112 34,112 34,88 Z", "#e9b9a6", 4.2, skugga=(-4, -5))
    for s in (-1, 1):
        c.prick(64 + s * 13, 91, 3.6)
        c.form(oval(64 + s * 20, 56, 7, 8), "#ffffff", 2.8, skugga=None)
        c.prick(64 + s * 19, 58, 4.0)
    c.streck("M50,102 Q64,108 78,102", 2.6)
    for x, y, f in ((36, 26, "#5b7fb8"), (48, 19, "#f7f1e2"), (62, 16, "#c8405a"), (77, 18, "#f7f1e2"), (90, 24, "#5b7fb8")):
        c.form(oval(x, y + 5, 10, 5, 20), "#6d8a46", 2.4, skugga=None)
        c.form(oval(x, y, 7.4, 7), f, 2.6, skugga=None)
        c.prick(x, y, 2.4, "#e6bf45")


def hast(c: Ikon) -> None:
    """Brunte i profil, med halmhatten på."""
    f = "#85583c"
    c.form("M18,120 C16,88 26,58 50,40 C62,32 78,32 86,40 L112,78 C120,92 108,104 96,98 C86,92 80,84 72,84 C66,96 66,108 70,122 Z", f, skugga=(-6, -6))
    c.form("M80,36 L88,42 L112,80 L104,82 L84,58 Z", VIT, 2.6, skugga=None)
    c.form("M50,36 C32,46 14,74 12,112 L24,118 C26,92 34,74 50,58 Z", "#3a2c24", 3.6, skugga=None)
    c.form(oval(78, 60, 6, 6.6), "#ffffff", 2.6, skugga=None)
    c.prick(79.6, 61, 3.8)
    c.prick(110, 88, 2.6)
    c.streck("M106,100 Q98,100 92,95", 2.4)
    c.streck("M92,96 L82,72 L60,46", 4.6, "#4a3020", spets=False)
    c.form("M30,44 C44,32 92,24 108,32 C100,42 46,52 30,44 Z", "halmgult", 4.0, skugga=(-3, -3))
    c.form("M50,38 L50,20 Q66,8 84,16 L88,32 Q68,30 50,38 Z", "halmgult", 4.0, skugga=(-4, -3))
    c.streck("M51,33 Q68,24 87,28", 6, "#3f66a0", spets=False)
    c.form("M42,40 L34,18 L52,32 Z", f, 3.4, skugga=None)


def angpiska(c: Ikon) -> None:
    """Kopparpannan på hjul och en mattpiska: de två sakerna den består av."""
    for x, y, rx, ry, v in ((101, 20, 10, 14, 0), (88, 40, 9, 12, -34), (114, 40, 9, 12, 34)):
        c.streck(oval(x, y, rx, ry, v), 8.6, slut=True)
        c.streck(oval(x, y, rx, ry, v), 3.8, "#e0b670", slut=True)
    c.form(stav((101, 46), (92, 96), 8), "#c99c58", 3.6, skugga=None)
    c.form(stav((30, 50), (28, 12), 11), "#8b9692", 3.6, skugga=(-2, 0))
    c.form("M18,14 L42,12 L29,2 Z", "#6b6f73", 3.4, skugga=None)
    c.form("M10,66 C10,38 26,30 44,30 C62,30 78,38 78,66 Z", KOPPAR, skugga=(-6, -5))
    c.streck("M22,56 Q24,44 34,40", 4.4, "#f0c79a")
    c.form("M12,66 L76,66 L76,96 L12,96 Z", "#5f6064", skugga=(-5, -4))
    c.form("M28,74 L56,74 L56,94 L28,94 Z", "#2f2620", 3.2, skugga=None)
    c.form("M32,93 L36,80 L42,87 L47,76 L53,93 Z", "#e2843a", 1.4, skugga=None)
    c.form(stav((4, 98), (100, 98), 11), TRA, 4.0, skugga=(0, -4))
    _hjul(c, 24, 108, 15, "#a87a48", 3)
    _hjul(c, 74, 108, 15, "#a87a48", 3)


def skrinda(c: Ikon) -> None:
    """Skrindan med lasset, utan häst."""
    c.form("M10,58 C10,30 30,34 38,24 C54,14 74,20 84,26 C104,26 116,38 116,58 L112,80 L14,80 Z", HO, skugga=(-6, -8))
    for d in ("M26,48 L40,40", "M50,34 L64,30", "M74,42 L90,36", "M34,60 L48,54", "M66,56 L82,50", "M92,54 L104,48"):
        c.streck(d, 2.4, "#8f7430")
    for x in (24, 46, 68, 90, 108):
        c.form(stav((x, 88), (x + (x - 64) * .1, 46), 6), "#c4ad88", 2.8, skugga=None)
    c.form(stav((6, 50), (122, 48), 7), "#c4ad88", 3.4, skugga=None)
    c.form(stav((8, 88), (120, 88), 13), TRA, 4.2, skugga=(0, -4))
    _hjul(c, 32, 102, 19, "#a87a48", 4)
    _hjul(c, 96, 102, 19, "#a87a48", 4)


def cykel(c: Ikon) -> None:
    """Prästens cykel."""
    for x in (32, 96):
        c.streck(oval(x, 86, 26, 26), 9.4, slut=True)
        c.streck(oval(x, 86, 26, 26), 2.4, "#c9ccd0", slut=True)
        for i in range(4):
            a = math.pi * i / 4 + .2
            c.streck([(x - 22 * math.cos(a), 86 - 22 * math.sin(a)), (x + 22 * math.cos(a), 86 + 22 * math.sin(a))], 1.6, "#7d8288", spets=False)
        c.prick(x, 86, 4.4)
    for a, b in (((32, 86), (50, 48)), ((32, 86), (60, 86)), ((60, 86), (48, 40)), ((60, 86), (84, 50)), ((50, 50), (82, 46)), ((80, 32), (96, 86))):
        c.form(stav(a, b, 6.4), "#4a5a50", 3.0, skugga=None)
    c.form("M34,38 Q48,28 66,36 Q56,44 38,42 Z", "#6b4630", 3.4, skugga=(-2, -2))
    c.streck("M80,32 Q78,20 92,22", 6.4, spets=False)
    c.streck("M80,31 Q79,22 91,23", 2.4, "#c9ccd0", spets=False)
    c.form(oval(60, 86, 7), JARN, 3.0, skugga=None)
    c.form(oval(96, 42, 8), ljus("halmgult", .3), 3.2, skugga=None)


KOMMANDE = [ko, hast, angpiska, skrinda, cykel]
ZOOMS = (1,)


def build() -> dict[str, str]:
    return {f.__name__: rita(f, 7100 + 23 * i) for i, f in enumerate(KOMMANDE)}
