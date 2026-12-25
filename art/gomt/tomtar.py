"""
De gamla figurerna. Fram till den 23 december 2026 hade Torpets folk röd bollnäsa och toppluva. De ritades om, men de
flyttade inte: på julafton kommer tre av dem fram under stugan och ställer en gröt på trappan.

Kropparna, ansiktena och luvan är de som stod i art/people/kroppsdelar.py och hattar.py före omritningen (commit 1b9c8be),
nerbantade till det som en tomte behöver. Skelettet och gången är desamma som folkets.
"""
from __future__ import annotations

from dataclasses import dataclass, replace

from people import halvkropp, halvprofil
from people import kroppsdelar as K
from people.docka import VYER, Figur, Rigg
from people.dockstil import Duk, blanda, lapp, ljusare, mjuk, morkare, oval, spegla, tvarrandigt
from people.rorelser import rorelser, skelett
from people.vinklar import SNETT, C

HUD, HUDROD = "hud", "hud_rod"
VITT = "#ece7dc"

MATT = replace(K.PYSSLING, typ="tomte", huvud=(2.5, -71), r=17.5, hals=(0, -58), topp=-59, fall=-19, bak=16, fram=16, mage=2.5, axelbredd=13.5, hoftbredd=20, axel=(-1, -50.5), axel_dx=14.5,
               arm=(12.5, 11.5), armtjock=10.5, hoft_y=-23, ben_dx=4.5, ben_dx_fram=8, ben=(10, 13), bentjock=9.5, sko=17, hand=5.6, midja=0.62)


@dataclass(frozen=True)
class Tomte:
    troja: str
    balte: str
    lapp: str
    luva: str
    skagg: str
    stort: bool = False
    rander: str | None = None
    byxor: str = "#5f5648"


# ---- Kroppen ----


class _Bal(halvkropp.Bal):
    """Den runda kroppen under tröjan, för vyerna snett framifrån och bakifrån."""

    def __init__(self, m):
        self.sida, self.rakt = mjuk(_kontur(m, "sida")), mjuk(_kontur(m, "fram"))


def _kontur(m, vy: str) -> list:
    h = m.fall - m.topp
    if vy == "sida":
        return [(1, m.topp - 2), (-m.bak * 0.5, m.topp + 0.5), (-m.bak * 0.93, m.topp + h * 0.24), (-m.bak * 0.98, m.topp + h * 0.6), (-m.bak * 1.06, m.fall - 1, 1), (0, m.fall + 1.8),
                  (m.fram * 1.04, m.fall - 1, 1), (m.fram * 0.98 + m.mage, m.topp + h * 0.64), (m.fram * 0.9 + m.mage * 0.5, m.topp + h * 0.3), (m.fram * 0.55, m.topp + 1)]
    if vy in SNETT:
        ys = [m.topp + 1 + (h - 3) * i / 9 for i in range(10)]
        kanter = [_Bal(m).kant(y) for y in ys]
        (v, hg), n = kanter[-1], C * m.hals[0]
        return [(n, m.topp - 1.5), *[(b, y) for (_, b), y in zip(kanter, ys)], (hg, m.fall - 1, 1), ((v + hg) / 2, m.fall + 1.8), (v, m.fall - 1, 1), *[(a, y) for (a, _), y in list(zip(kanter, ys))[::-1]]]
    g = m.hoftbredd + m.mage * 0.35
    halv = [(m.axelbredd * 0.45, m.topp - 0.5), (m.axelbredd * 0.97, m.topp + h * 0.13), (m.axelbredd * 0.7 + g * 0.35, m.topp + h * 0.42), (g, m.topp + h * 0.72), (m.hoftbredd, m.fall - 1, 1)]
    return [(0, m.topp - 1.5), *halv, (0, m.fall + 1.8), *spegla(halv)[::-1]]


def _kropp(c: Duk, m, d: Tomte, vy: str) -> None:
    h = m.fall - m.topp
    mid = m.topp + h * m.midja
    pts = mjuk(_kontur(m, vy))
    x0, x1 = min(p[0] for p in pts) - 3, max(p[0] for p in pts) + 3
    c.yta(pts, d.troja)
    with c.klipp(pts):
        c.band([(x0, mid + 1), (0, mid + 2.6), (x1, mid + 1)], 2.6, d.balte, ink=0.8)
    if vy in SNETT:
        x, y = _Bal(m).pa(vy, 52 if vy == "f45" else 150, m.topp + h * 0.78)
        lapp(c, x, y, 8, 7.5, d.lapp, 0.12 if vy == "f45" else -0.15)
    elif vy == "bak":
        lapp(c, -m.axelbredd * 0.3, m.topp + h * 0.75, 8, 7.5, d.lapp, -0.15)
    else:
        lapp(c, m.fram * 0.45 if vy == "sida" else m.axelbredd * 0.45, m.topp + h * 0.8, 8, 7.5, d.lapp, 0.12)
    c.skugga(pts, 0.34)
    for x in (-m.bak * 0.55, m.hoftbredd * 0.3):
        c.strek([(x, m.fall - 1), (x + 0.8, m.fall - h * 0.16)], 0.8, opacity=0.55)
    c.kontur(pts, 1.5)


def _overarm(c: Duk, m, d: Tomte) -> None:
    c.lem(0, 1, m.arm[0], m.armtjock * 1.06, m.armtjock, d.troja, botten=True)


def _underarm(c: Duk, m, d: Tomte) -> None:
    ln, t, r = m.arm[1], m.armtjock, m.hand
    c.form(oval(0.4, ln + r * 0.55, r * 0.92, r, n=12), HUD, 1.3, skugga=0.12)
    c.strek([(r * 0.75, ln - 0.5), (r * 1.05, ln + r * 0.35), (r * 0.45, ln + r * 0.7)], 1.0)
    c.lem(0, 0, ln - 1.5, t, t * 0.94, d.troja, topp=False)
    c.strek([(-t * 0.48, ln - 1.2), (0, ln + 0.2), (t * 0.48, ln - 1.2)], 1.3, spets=False)


def _lar(c: Duk, m, d: Tomte) -> None:
    c.lem(0, 0, m.ben[0], m.bentjock * 1.08, m.bentjock, d.byxor, topp=False, botten=True)


def _vad(c: Duk, m, d: Tomte, vy: str) -> None:
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h = s * 0.42
    c.lem(0, 0, ln - h * 0.8, t, t * 0.95, d.byxor, topp=False)
    if vy == "sida":
        pts = [(-t * 0.58, ln - h * 1.05, 1), (t * 0.5, ln - h * 1.05, 1), (t * 0.62, ln - h * 0.75), (s * 0.55, ln - h * 0.72), (s * 0.74, ln - h * 0.25), (s * 0.7, ln, 1), (-t * 0.62, ln, 1), (-t * 0.68, ln - h * 0.5)]
    elif vy == "f45":
        pts = [(-t * 0.56, ln - h * 1.05, 1), (t * 0.5, ln - h * 1.05, 1), (t * 0.66, ln - h * 0.7), (s * 0.46, ln - h * 0.5), (s * 0.62, ln - h * 0.04), (s * 0.5, ln + h * 0.3, 1), (s * 0.16, ln + h * 0.32), (-t * 0.58, ln + h * 0.06, 1), (-t * 0.7, ln - h * 0.5)]
    elif vy == "b45":
        pts = [(-t * 0.56, ln - h * 1.05, 1), (t * 0.5, ln - h * 1.05, 1), (t * 0.64, ln - h * 0.95), (s * 0.46, ln - h * 0.92), (s * 0.58, ln - h * 0.5), (s * 0.4, ln - h * 0.12, 1), (t * 0.3, ln + h * 0.12), (-t * 0.6, ln + h * 0.1, 1), (-t * 0.72, ln - h * 0.45)]
    else:
        w, dr = t * 0.72, h * 0.22 if vy == "fram" else 0
        pts = [(-t * 0.5, ln - h * 1.05, 1), (t * 0.5, ln - h * 1.05, 1), (w, ln - h * 0.4), (w * 0.95, ln + dr, 1), (-w * 0.95, ln + dr, 1), (-w, ln - h * 0.4)]
    c.form(pts, "#77573a", 1.4, skugga=0.25)


# ---- Huvudet. Origo i dess mitt, radien 17. ----


def _oga(c: Duk, x: float, y: float) -> None:
    c.dot(x, y, 1.75, opacity=1.0)
    c.dot(x + 0.5, y - 0.6, 0.56, color="#ffffff", opacity=0.9)


def _huvud_snett_fram(c: Duk, d: Tomte) -> None:
    k = d.skagg
    c.form([(-13, -7), (-16.5, 1), (-14, 9), (-7, 11), (-6, -6)], k, 1.2)
    c.form([(11, 1), (12.4, -4), (16, -4), (16.6, 1), (13, 4)], morkare(HUD, 0.08), 1.1, skugga=0.1)
    ansikte = c.form([(0, -16.3), (9, -13.4), (13.2, -6), (14, 2), (12, 9.4), (6.4, 15), (-1.4, 15.4), (-8.4, 12), (-13.2, 5), (-14, -4), (-10.6, -12)], HUD, 1.5, skugga=0.2)
    with c.klipp(ansikte):
        c.glaze(oval(-2.6, 5.2, 4.4, 3.5), HUDROD, 0.6, 1.2)
        c.glaze(oval(12.4, 5, 2.4, 3.1), HUDROD, 0.6, 1.2)
    c.form([(-9.6, -3), (-13.4, -4.2), (-15.6, 0.6), (-12.6, 5), (-9, 3.4)], HUD, 1.1, skugga=0.1)
    c.form([(-10.6, 1), (-14.6, 9.6), (-12.4, 20), (-4.6, 27.6), (4.6, 28.6), (12.8, 22), (15.6, 12.6), (14, 6), (9.6, 8), (3.6, 7.4), (-3, 5.6)] if d.stort else
           [(-10.6, 2), (-12.4, 8), (-8.6, 16), (-1.6, 21), (5.6, 20.8), (12, 15), (14.4, 8.6), (13, 4), (9.6, 8), (3.6, 7), (-3.4, 5.6)], k, 1.3, skugga=0.18)
    for x, y in ((-5, 12.4), (0.6, 14.4), (6.4, 14)):
        c.strek([(x, y), (x + 0.6, y + 4.8)], 0.7, opacity=0.5)
    c.form([(8.6, 6.6), (12.4, 5.4), (15.8, 7.8), (15.4, 10.8), (11.6, 10.6), (8.4, 9.8)], ljusare(k, 0.15), 1.05, skugga=0.05)
    c.form([(8.8, 6.8), (3.4, 5), (-3.4, 7), (-5.2, 10.4), (1.4, 11), (8.2, 10)], ljusare(k, 0.15), 1.1, skugga=0.05)
    c.form(oval(9.2, 2.6, 6.5, 5.7), blanda(HUD, HUDROD, 0.9), 1.35, skugga=0.12)
    c.dot(10.8, 0.5, 1.1, "#fff3df", 0.7)
    _oga(c, 0.8, -4.2)
    _oga(c, 11.4, -4.5)
    c.strek([(-2, -8), (0.8, -9.4), (3.8, -8.4)], 1.7, morkare(k, 0.35), 0.95)
    c.strek([(9.4, -8.6), (11.6, -9.4), (13.6, -8)], 1.7, morkare(k, 0.35), 0.95)


def _huvud_snett_bak(c: Duk, d: Tomte) -> None:
    k = d.skagg
    # Skägget, kinden och näsan skymtar på andra sidan
    c.form([(3, 4), (13, 3), (16.4, 7), (15, 17 if d.stort else 13), (8, 24 if d.stort else 18.5), (0, 20 if d.stort else 15)], k, 1.2, skugga=0.18)
    c.form(oval(14.8, 2, 5, 5), blanda(HUD, HUDROD, 0.9), 1.25, skugga=0.12)
    f = c.form([(0, -16.4), (9, -13.6), (13.4, -6), (13.8, 2), (11, 9), (4, 13.6), (-4, 13.8), (-10.6, 10), (-15, 2), (-14, -7), (-9, -13.6)], HUD, 1.4, skugga=0.2)
    with c.klipp(f):
        c.glaze(oval(12, 6, 2.4, 3.2), HUDROD, 0.6, 1.2)
    c.form([(0, -16.5), (8.4, -14), (10, -7), (8, 0), (7.4, 7), (2.6, 13.4), (-5, 14.2), (-11.4, 10.4), (-15.4, 2), (-14, -7), (-9, -13.8)], k, 1.4)
    for x in (-9, -4, 1.4):
        c.strek([(x, 3), (x * 0.94, 10)], 0.7, opacity=0.4)
    c.form([(6.4, 3.6), (5.6, -1.6), (8.6, -4.8), (11.8, -2.6), (11, 3.2)], HUD, 1.1, skugga=0.1)


def _huvud(c: Duk, d: Tomte, vy: str) -> None:
    k = d.skagg
    if vy in SNETT:
        return (_huvud_snett_fram if vy == "f45" else _huvud_snett_bak)(c, d)
    if vy == "bak":
        for s in (-1, 1):
            c.form([(s * 10, 2), (s * 16, 6), (s * 14, 15), (s * 7, 15)], k, 1.2)
            c.form([(s * 13.5, -3), (s * 18, -3.5), (s * 18.5, 2), (s * 14, 5)], HUD, 1.1, skugga=0.1)
        c.form([(0, -16.5), (12.5, -11), (15.4, -1), (12.5, 9), (6, 13.5), (0, 14), (-6, 13.5), (-12.5, 9), (-15.4, -1), (-12.5, -11)], k, 1.4)
        return
    if vy == "sida":
        c.form([(-15, -6), (-16.5, 3), (-13, 10), (-6, 11), (-6, -6)], k, 1.2)
        ansikte = c.form([(-13, -8), (-13.5, 3), (-8, 12.5), (2, 16), (10.5, 13), (14.5, 5), (14.2, -3), (12, -11), (0, -16)], HUD, 1.5, skugga=0.2)
        with c.klipp(ansikte):
            c.glaze(oval(5.5, 5.5, 4.6, 3.6), HUDROD, 0.6, 1.2)
        c.form([(-7.5, -2.5), (-10.5, -3), (-11.5, 1.5), (-8.5, 5), (-6, 3)], HUD, 1.1, skugga=0.1)
        c.form([(-10, 0), (-13, 10), (-10, 21), (-1, 28), (9, 26), (15, 17), (16, 7), (11, 8), (5, 6), (-3, 4)] if d.stort else
               [(-9.5, 1.5), (-10, 8), (-6, 16), (2, 21), (10, 18.5), (15, 11), (15.5, 6), (11, 8), (5, 6.5), (-3, 5.5)], k, 1.3, skugga=0.18)
        for x, y in ((-4, 12), (2, 15), (7.5, 14)):
            c.strek([(x, y), (x + 1.2, y + 4.5)], 0.7, opacity=0.5)
        c.form([(3, 6), (9, 4), (16.5, 5.5), (17, 9), (11, 9.5), (5, 10.5), (0, 9)], ljusare(k, 0.15), 1.1, skugga=0.05)
        c.form(oval(15.2, 1.8, 6.6, 5.7), blanda(HUD, HUDROD, 0.9), 1.35, skugga=0.12)
        c.dot(16.5, -0.2, 1.1, "#fff3df", 0.7)
        _oga(c, 7.2, -4.2)
        c.strek([(4.8, -8), (7.6, -9.4), (10.4, -8.6)], 1.7, morkare(k, 0.35), 0.95)
        return
    for s in (-1, 1):
        c.form([(s * 12, -8), (s * 17, -2), (s * 16, 8), (s * 10, 11)], k, 1.2)
        c.form([(s * 13.5, -3), (s * 18, -3.5), (s * 18.5, 2), (s * 14, 5)], HUD, 1.1, skugga=0.1)
    ansikte = c.form([(0, -16), (12, -11), (14.8, -2), (13.6, 7), (7.5, 14), (0, 16), (-7.5, 14), (-13.6, 7), (-14.8, -2), (-12, -11)], HUD, 1.5, skugga=0.2)
    with c.klipp(ansikte):
        for s in (-1, 1):
            c.glaze(oval(s * 9, 5, 4.2, 3.4), HUDROD, 0.6, 1.2)
    halv = [(12.5, 1), (17, 9), (15.5, 20), (7, 27.5)] if d.stort else [(12.5, 2), (15, 8), (11.5, 16), (5.5, 20.5)]
    c.form([(6, 7), *halv, (0, 29 if d.stort else 21.5), *spegla(halv)[::-1], (-6, 7), (0, 8)], k, 1.3, skugga=0.18)
    for x in (-5, 0.5, 5.5):
        c.strek([(x, 13), (x * 0.85, 18.5)], 0.7, opacity=0.5)
    for s in (-1, 1):
        c.form([(0, 7), (s * 5, 5.4), (s * 11.5, 8), (s * 12.5, 11), (s * 6, 11), (0, 10)], ljusare(k, 0.15), 1.1, skugga=0.05)
    c.form(oval(0, 3, 6.4, 5.6), blanda(HUD, HUDROD, 0.9), 1.35, skugga=0.12)
    c.dot(1.6, 1, 1.1, "#fff3df", 0.7)
    for s in (-1, 1):
        _oga(c, s * 6.4, -4)
        c.strek([(s * 3.8, -8), (s * 6.6, -9.2), (s * 9.4, -8)], 1.7, morkare(k, 0.35), 0.95)


def _luva(c: Duk, d: Tomte, vy: str) -> None:
    """Toppluvan: för stor, lappad, med tofsen dinglande."""
    monster = tvarrandigt(d.rander, 11, 3.4) if d.rander else None
    if vy == "sida":
        c.form([(-15.5, 1, 1), (-17, -8), (-15, -19), (-20, -29), (-29, -33), (-32.5, -29), (-27, -39), (-14, -41), (-1, -35), (10, -24), (16.5, -10), (17, -6, 1), (4, -8.5), (-8, -4)], d.luva, 1.6, monster=monster)
        lapp(c, -3, -21, 9, 8.5, morkare(d.luva, 0.3), -0.25)
        c.form([(-16.5, -3), (-6, -9.5), (6, -13), (17, -11.5), (18, -6), (6, -6.5), (-5, -2.8), (-15.5, 3)], ljusare(d.luva, 0.12), 1.3, skugga=0.15)
        c.form(oval(-31, -27.5, 4.4, 4.2), "bjorkvitt", 1.2, skugga=0.15)
        return
    if vy in SNETT:
        # Toppen faller bakåt: snett bakifrån mot oss, och därför lite lägre
        ner = 0 if vy == "f45" else 4
        c.form([(-16.4, -2, 1), (-17, -10), (-15.6, -20), (-18, -27 + ner), (-22.6, -26 + ner), (-26.4, -23 + ner), (-24.4, -33 + ner), (-13.6, -40), (-1, -38), (9, -27), (15.8, -12), (16.8, -6, 1), (3, -8.5), (-8, -5)], d.luva, 1.6, monster=monster)
        if vy == "f45":
            lapp(c, -1, -21, 9, 8.5, morkare(d.luva, 0.3), -0.1)
            brattet = [(-17.2, -5), (-7, -11.4), (5, -13.6), (17, -10), (17.8, -4.6), (6, -7.4), (-6, -5), (-16.6, 1.4)]
        else:
            brattet = [(-17.2, -7), (-6, -10.6), (6, -12), (17, -10.4), (17.6, -5), (7, -4), (-5, -1), (-16.8, 0)]
        c.form(brattet, ljusare(d.luva, 0.12), 1.3, skugga=0.15)
        c.form(oval(-25.4, -19.4 + ner, 4.4, 4.2), "bjorkvitt", 1.2, skugga=0.15)
        return
    s = 1 if vy == "fram" else -1
    c.form([(s * p[0], *p[1:]) for p in [(-16.5, -5, 1), (-16, -15), (-9, -29), (0, -39), (11, -41.5), (20, -34), (24.5, -24), (19, -27), (12, -30), (14, -19), (16.5, -5, 1), (0, -8.5)]], d.luva, 1.6, monster=monster)
    if vy == "fram":
        lapp(c, -4, -23, 9, 8.5, morkare(d.luva, 0.3), 0.12)
    y = 0 if vy == "fram" else 5
    c.form([(-17.5, -9), (0, -14 + y * 0.3), (17.5, -9), (18, -3 + y * .6), (0, -7.5 + y * 1.3), (-18, -3 + y * .6)], ljusare(d.luva, 0.12), 1.3, skugga=0.15)
    c.form(oval(s * 24.5, -21, 4.4, 4.2), "bjorkvitt", 1.2, skugga=0.15)


# ---- Det de bär ----


def grot(c: Duk) -> None:
    """Fatet med gröt, i båda händerna. Smöret har nyss hamnat i mitten."""
    c.form([(-15, -7), (15, -7), (13, 4), (7, 8, 1), (-7, 8, 1), (-13, 4)], "#7fa0b8", 1.5)
    c.form(oval(0, -7.5, 15, 5), "#f3ead2", 1.4, skugga=0)
    c.form([(-11, -8), (-6, -13), (2, -14.4), (9, -12), (12, -7.6), (0, -5)], "#f7f0dc", 1.1, skugga=0.1)
    c.form([(-2.4, -12.6), (2.6, -13), (3.6, -10.4), (-2, -9.8)], "#f0c33c", 0.9, skugga=0)
    c.strek([(-13, -1), (0, 1), (13, -1)], 1.1, "#e9f0f2", 0.9)


def lykta(c: Duk) -> None:
    """Stallyktan han går först med."""
    c.strek([(-6, 10), (-6.5, 2), (0, -1.5), (6.5, 2), (6, 10)], 1.4, spets=False)
    c.form([(-7, 8, 1), (7, 8, 1), (5, 12, 1), (-5, 12, 1)], "#5f676a", 1.2, skugga=0.1)
    c.form([(-5.6, 12, 1), (5.6, 12, 1), (6.4, 26, 1), (-6.4, 26, 1)], "#f8dc8a", 1.3, skugga=0)
    c.form([(-1.8, 23), (0, 14.6, 1), (1.8, 23), (0, 24.4)], "#ee9a3a", 0.8, skugga=0)
    c.form([(-7.6, 26, 1), (7.6, 26, 1), (7, 30, 1), (-7, 30, 1)], "#5f676a", 1.2, skugga=0.1)


def sked(c: Duk) -> None:
    """Skeden, i träslag och storlek som en spade. Greppet i origo och bladet uppåt."""
    c.skaft((0, 20), (0, -34), 3.0, "#b98a54")
    c.form([(0, -30), (-7.4, -38), (-7.6, -50), (0, -57), (7.6, -50), (7.4, -38)], "#c79a62", 1.5)
    c.form([(0, -35), (-4, -40), (-4.4, -48), (0, -52.4), (4.4, -48), (4, -40)], "#a87c48", 0.9, skugga=0)


TOMTAR = {
    # Först lyktan, sedan gröten, sist skeden.
    "tomte_lykta": (Tomte("#8c8478", "halmgult", "ull_brun", "mossa_rod", VITT, byxor="#5b5146"), "hang", "lykta", lykta),
    "tomte_grot": (Tomte("#7e8a72", "halmgult", "#b5683a", "#c25b46", "#a9a397", stort=True, byxor="#6b5a44"), "fram", "grot", grot),
    "tomte_sked": (Tomte("#9a8564", "#8a3326", "#6d7b4a", "#a83f34", "#b5683a", rander="#e9dcc0", byxor="#5f5a50"), "axel", "sked", sked),
}


def samla(rigg: Rigg) -> None:
    m = MATT
    sk = skelett(m)
    sk.namn = m.typ
    rigg.skelett[m.typ] = sk
    ror = {k: r for k, r in rorelser(m).items() if k in ("bjud", "hoft_b", "nicka") or k.partition("_")[0] in ("ga", "vila") and k.partition("_")[2] in ("fri", "hang", "fram", "axel")}
    rigg.rorelser[m.typ] = ror
    halvprofil.koppla(sk, ror, m)
    for namn, (d, hall, sak, rita) in TOMTAR.items():
        delar = {}
        for vy in (*VYER, *SNETT):
            oa, ua = rigg.del_(f"{namn}_overarm", lambda c, d=d: _overarm(c, m, d)), rigg.del_(f"{namn}_underarm", lambda c, d=d: _underarm(c, m, d))
            lar, vad = rigg.del_(f"{namn}_lar", lambda c, d=d: _lar(c, m, d)), rigg.del_(f"{namn}_vad_{vy}", lambda c, d=d, vy=vy: _vad(c, m, d, vy))
            s = {k: (del_, 1, 0, 0) for b in "FB" for k, del_ in ((f"arm{b}_o", oa), (f"arm{b}_u", ua), (f"ben{b}_o", lar), (f"ben{b}_u", vad))}
            s["kropp"] = (rigg.del_(f"{namn}_kropp_{vy}", lambda c, d=d, vy=vy: _kropp(c, m, d, vy)), 1, 0, -m.hoft_y)
            hx = {"sida": 1, "f45": C, "b45": C}.get(vy, 0) * (m.huvud[0] - m.hals[0])
            s["huvud"] = (rigg.del_(f"{namn}_huvud_{vy}", lambda c, d=d, vy=vy: _huvud(c, d, vy)), m.r / 17, hx, m.huvud[1] - m.hals[1])
            s["hatt"] = (rigg.del_(f"{namn}_luva_{vy}", lambda c, d=d, vy=vy: _luva(c, d, vy)), m.r / 17, 0, 0)
            s["verktyg"] = (rigg.del_(sak, rita, 100), 1, 0, 0)
            delar[vy] = s
        rigg.figurer[namn] = Figur(namn, m.typ, delar, hall, "vila_" + hall, "bjud", 104, skugga=54)
        # Utan det han bar, på vägen hem
        tomhant = {vy: {k: v for k, v in s.items() if k != "verktyg"} for vy, s in delar.items()}
        rigg.figurer[f"{namn}_tom"] = Figur(f"{namn}_tom", m.typ, tomhant, "fri", "vila_fri", "bjud", 104, skugga=54)
