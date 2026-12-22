"""
Hattarna. Origo är huvudets mitt med radien 17, precis som huvudena. Varje hatt ritas från sidan,
framifrån och bakifrån; hatten är det som gör att man känner igen yrket på håll.
"""
from __future__ import annotations

from people.dockstil import (Duk, blanda, lapp, ljusare, mjuk, morkare, oval, prickigt, randigt, spegla, stickat, tvarrandigt)


def luva(farg="mossa_rod", lappfarg="falurott_mork", tofs="bjorkvitt", monster=None):
    """Pysslingens långa luva: för stor, lappad, med tofsen dinglande."""
    def rita(c: Duk, vy: str, slokar: bool = False):
        if vy == "sida" and slokar:
            # Toppen har fallit fram över näsan
            pts = [(-15.5, 1, 1), (-17, -8), (-14.5, -19), (-5, -28), (7, -31), (18, -27), (26, -17), (28.5, -4), (24, -7), (19, -14), (17, -6, 1),
                   (4, -8.5), (-8, -4)]
            c.form(pts, farg, 1.6, monster=monster)
            if lappfarg:
                lapp(c, -3, -19, 9, 8.5, lappfarg, -0.1)
            c.strek([(7, -25), (14, -21), (18, -14)], 0.9, opacity=0.6)
            c.form([(-16.5, -3), (-6, -9.5), (6, -13), (17, -11.5), (18, -6), (6, -6.5), (-5, -2.8), (-15.5, 3)], ljusare(farg, 0.12), 1.3, skugga=0.15)
            c.form(oval(28, -0.5, 4.4, 4.2), tofs, 1.2, skugga=0.15)
        elif vy == "sida":
            pts = [(-15.5, 1, 1), (-17, -8), (-15, -19), (-20, -29), (-29, -33), (-32.5, -29), (-27, -39), (-14, -41), (-1, -35), (10, -24), (16.5, -10), (17, -6, 1),
                   (4, -8.5), (-8, -4)]
            c.form(pts, farg, 1.6, monster=monster)
            if lappfarg:
                lapp(c, -3, -21, 9, 8.5, lappfarg, -0.25)
            c.form([(-16.5, -3), (-6, -9.5), (6, -13), (17, -11.5), (18, -6), (6, -6.5), (-5, -2.8), (-15.5, 3)], ljusare(farg, 0.12), 1.3, skugga=0.15)
            c.form(oval(-31, -27.5, 4.4, 4.2), tofs, 1.2, skugga=0.15)
        else:
            s = 1 if vy == "fram" else -1
            pts = [(-16.5, -5, 1), (-16, -15), (-9, -29), (0, -39), (11, -41.5), (20, -34), (24.5, -24), (19, -27), (12, -30), (14, -19), (16.5, -5, 1), (0, -8.5)]
            pts = [(s * p[0], *p[1:]) for p in pts]
            c.form(pts, farg, 1.6, monster=monster)
            if lappfarg and vy == "fram":
                lapp(c, -4, -23, 9, 8.5, lappfarg, 0.12)
            y = 0 if vy == "fram" else 5
            c.form([(-17.5, -9), (0, -14 + y * 0.3), (17.5, -9), (18, -3 + y * .6), (0, -7.5 + y * 1.3), (-18, -3 + y * .6)], ljusare(farg, 0.12), 1.3, skugga=0.15)
            c.form(oval(s * 24.5, -21, 4.4, 4.2), tofs, 1.2, skugga=0.15)
    return rita


def stickad(farg="#8a5a44", rand="#e8dcc0", tofs=None, hojd=1.0):
    """Stickad mössa med uppvik."""
    def rita(c: Duk, vy: str):
        h = -33 * hojd
        dx = -2 if vy == "sida" else 0
        c.form([(-16, -5, 1), (-16.5, -15), (-10 + dx, h + 5), (dx, h), (10 + dx, h + 5), (16.5, -15), (16.5, -6, 1), (0, -9)], farg, 1.5,
               monster=lambda k, p: (tvarrandigt(rand, 9, 3.2)(k, p) if rand else None, stickat()(k, p)))
        lut = 2 if vy == "sida" else 0
        y = 4 if vy == "bak" else 0
        c.form([(-17.5, -9 + lut), (0, -13), (17.5, -11 - lut), (18, -4 - lut + y * .4), (0, -6 + y), (-18, -2 + lut + y * .4)], ljusare(farg, 0.18), 1.4,
               monster=randigt("blck", 3.2, 0.6, 0.4), skugga=0.15)
        if tofs:
            c.form(oval(dx, h - 2.5, 5.5, 5.2), tofs, 1.2, skugga=0.2)
            for a in (-3, 0, 3):
                c.strek([(dx, h - 2.5), (dx + a, h - 7)], 0.6, opacity=0.5)
    return rita


def keps(farg="#6d6a63", skarm=None, knapp=True, monster=None, blank=False, bakvand=False):
    """Sixpence eller skärmmössa: platt, med skärm."""
    sk = skarm or morkare(farg, 0.2)

    def rita(c: Duk, vy: str):
        if vy == "sida":
            f = -1 if bakvand else 1

            def v(p):
                return [(f * q[0], *q[1:]) for q in p]
            c.form(v([(12, -11), (22, -9.5), (27, -5.5), (20, -5.5), (11, -6.5)]), sk, 1.4, skugga=0.1)
            c.form(v([(-16.5, -5, 1), (-19, -12), (-14, -20), (-2, -23.5), (11, -20.5), (18, -13), (15.5, -7.5, 1), (0, -8.5)]), farg, 1.6, monster=monster)
            c.strek(v([(-15.5, -8), (0, -12), (15.5, -10.5)]), 1.0, opacity=0.7)
            if blank:
                c.strek(v([(-15.5, -7), (0, -10), (15.5, -8.8)]), 2.0, "#2f2b2a", spets=False)
            if knapp:
                c.dot(-2 * f, -23.5, 1.8)
        else:
            y = 5 if vy == "bak" else 0
            c.form([(-17, -6 + y * .5, 1), (-20, -13), (-13, -21.5), (0, -24), (13, -21.5), (20, -13), (17, -6 + y * .5, 1), (0, -9 + y)], farg, 1.6, monster=monster)
            if blank:
                c.strek([(-17, -8 + y * .4), (0, -11 + y), (17, -8 + y * .4)], 2.4, "#2f2b2a", spets=False)
            if (vy == "fram") != bakvand:
                c.form([(-13.5, -11), (0, -14.5), (13.5, -11), (16, -5.5), (0, -8.5), (-16, -5.5)], sk, 1.4, skugga=0.1)
            elif bakvand and vy == "bak":
                c.form([(-13, -5), (0, -8), (13, -5), (12, 0), (0, 2.5), (-12, 0)], sk, 1.3, skugga=0.1)
            if knapp:
                c.dot(0, -24, 1.8)
    return rita


def bratte(farg="halmgult", kulle=15, bredd=30, band="mossa_rod", platt=False, flata=False, hang=2.5, fjader=None, vass=False, uppvik=0):
    """Hatt med brätte: halmhatt, filthatt, båthatt och plommonstop beroende på måtten."""
    def rita(c: Duk, vy: str):
        dx = -1 if vy == "sida" else 0
        y0 = -8
        top = y0 - kulle
        mon = _flatat if flata else None
        b = bredd
        # Brättets undersida bakom huvudet hörs till hatten bara när man ser den framifrån
        if platt:
            k = [(-13.5 + dx, y0, 1), (-13 + dx, top + 1, 1), (0, top - 1.5), (13 + dx, top + 1, 1), (13.5 + dx, y0, 1)]
        elif vass:
            k = [(-14 + dx, y0, 1), (-11 + dx, top + 7), (-3 + dx, top - 2), (4 + dx, top - 1), (11 + dx, top + 8), (14 + dx, y0, 1)]
        else:
            k = [(-14.5 + dx, y0, 1), (-14 + dx, top + 6), (-7 + dx, top), (1 + dx, top + 1.5), (8 + dx, top), (14 + dx, top + 6), (14.5 + dx, y0, 1)]
        c.form(k, farg, 1.6, monster=mon)
        if band:
            with c.klipp(mjuk(k)):
                c.band([(-18, y0 - 3), (0, y0 - 1.5), (18, y0 - 3)], 4, band, 0.9)
        yb = y0 + (3 if vy == "bak" else 0)
        c.form([(-b, yb + hang - uppvik), (-b * 0.55, yb - 3.4), (0, yb - 4.2), (b * 0.55, yb - 3.4), (b, yb + hang - uppvik), (b * 0.6, yb + 3.2), (0, yb + 4.4), (-b * 0.6, yb + 3.2)],
               ljusare(farg, 0.1), 1.6, monster=mon, skugga=0.18)
        if fjader:
            s = -1 if vy == "bak" else 1
            x = -8 if vy == "sida" else 11 * s
            c.form([(x, y0 - 2), (x - 5, top - 2), (x - 11, top - 14), (x - 1, top - 9), (x + 3, y0 - 6)], fjader, 1.2, skugga=0.1)
            c.strek([(x, y0 - 2), (x - 8, top - 10)], 0.7)
    return rita


def _flatat(c, pts):
    """Halmens flätning."""
    randigt("#a27a2c", 4.2, 0.7, 0.6, lutning=2)(c, pts)
    tvarrandigt("#a27a2c", 3.4, 0.7, 0.6)(c, pts)


def skinnmossa(farg="#7a5638", ull="#d9cbb0"):
    """Mössa med öronlappar och fårskinnskant."""
    def rita(c: Duk, vy: str):
        c.form([(-16.5, -6, 1), (-16.5, -17), (-8, -26), (4, -26), (14, -19), (16.5, -7, 1), (0, -9)], farg, 1.6)
        if vy == "sida":
            c.form([(-14, -7), (-3, -7), (-2.5, 3), (-6, 11), (-11, 10), (-15, 2)], farg, 1.4)
            c.strek([(-7, 11), (-6, 15), (-8, 19)], 1.0)
            c.form([(4, -9), (5, -19), (12, -20), (18, -14), (18.5, -6), (11, -5)], ull, 1.4, monster=_ull)
        else:
            for s in (-1, 1):
                c.form([(s * 12, -8), (s * 18, -7), (s * 19, 4), (s * 16, 11), (s * 11.5, 9)], farg, 1.4)
                c.strek([(s * 15, 11), (s * 14, 17)], 1.0)
            if vy == "fram":
                c.form([(-14, -6), (-13, -17), (0, -20.5), (13, -17), (14, -6), (0, -8.5)], ull, 1.4, monster=_ull)
            else:
                c.form([(-15, -8), (0, -10), (15, -8), (13, 6), (0, 9), (-13, 6)], farg, 1.4)
    return rita


def _ull(c, pts):
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    y = min(ys)
    while y < max(ys):
        x = min(xs) + c.rng.uniform(0, 3)
        while x < max(xs):
            c.strek([(x - 1.6, y), (x, y - 1.8), (x + 1.4, y - 0.2)], 0.7, opacity=0.5)
            x += 5
        y += 4


def sydvast(farg="#e3b62f"):
    def rita(c: Duk, vy: str):
        if vy == "sida":
            c.form([(-29, 7), (-24, -3), (-12, -10), (6, -12), (17, -11), (22, -6.5), (14, -5), (2, -4), (-9, 1), (-20, 10)], ljusare(farg, 0.12), 1.6)
            c.form([(-15, -5, 1), (-15, -18), (-6, -26), (5, -25), (13, -18), (15.5, -8.5, 1), (0, -9)], farg, 1.6)
            c.strek([(-1, -25), (0, -9)], 0.9, opacity=0.6)
            c.strek([(-10, 0), (-5, 12), (4, 17)], 1.1)
        else:
            c.form([(-15, -6, 1), (-14, -19), (-5, -26), (5, -26), (14, -19), (15, -6, 1)], farg, 1.6)
            c.strek([(0, -26), (0, -12)], 0.9, opacity=0.6)
            if vy == "fram":
                c.form([(-24, 2), (-17, -9), (0, -13), (17, -9), (24, 2), (13, -4.5), (0, -7), (-13, -4.5)], ljusare(farg, 0.12), 1.6)
            else:
                c.form([(-22, -1), (-15, -9), (0, -11), (15, -9), (22, -1), (17, 11), (0, 16), (-17, 11)], ljusare(farg, 0.12), 1.6)
    return rita


def bagarmossa(farg="#f7f1e2", hog=True):
    """Hög och pösig för bagaren, låg och nersjunken för mjölnaren."""
    def rita(c: Duk, vy: str):
        s = {"sida": -1, "fram": 1, "bak": -1}[vy]
        if hog:
            pts = [(-13, -8, 1), (-14, -24), (-22, -31), (-17, -42), (-6, -44), (3, -47), (14, -43), (20, -33), (14, -24), (13.5, -8, 1)]
        else:
            pts = [(-14, -8, 1), (-19, -14), (-23, -20), (-17, -26), (-4, -25), (8, -22), (15, -16), (14.5, -8, 1)]
        pts = [(-s * p[0], *p[1:]) for p in pts]
        c.form(pts, farg, 1.6, skugga=0.24)
        if hog:
            for x in (-7, 0, 7):
                c.strek([(x, -20), (x * 1.3, -33)], 0.9, opacity=0.5)
        y = 5 if vy == "bak" else 0
        lut = 1.5 if vy == "sida" else 0
        c.form([(-16.5, -12 + lut), (0, -14.5), (16.5, -12 - lut), (16.5, -5 - lut + y * .4), (0, -7.5 + y), (-16.5, -4.5 + lut + y * .4)], ljusare(farg, 0.3), 1.4, skugga=0.15)
    return rita


def huvudduk(farg="#c04a3c", monster=None, knut="bak"):
    """Knuten duk över håret."""
    def rita(c: Duk, vy: str):
        if vy == "sida":
            c.form([(-12, 5), (-20, 9), (-25, 17), (-19, 16), (-15, 19), (-11, 11)], farg, 1.3, monster=monster)
            c.form([(11, -12), (6, -18.5), (-6, -20), (-16, -13), (-18.5, -1), (-14, 8), (-9, 7), (-8, -2), (-1, -9)], farg, 1.6, monster=monster)
        elif vy == "fram":
            c.form([(0, -20.5), (12, -17), (18.5, -5), (17, 6), (13, 4), (10, -5), (0, -10.5), (-10, -5), (-13, 4), (-17, 6), (-18.5, -5), (-12, -17)], farg, 1.6, monster=monster)
        else:
            for s in (-1, 1):
                c.form([(0, 11), (s * 8, 15), (s * 10, 23), (s * 3, 19)], farg, 1.2, monster=monster)
            c.form([(0, -20.5), (13, -16), (18.5, -3), (13, 9), (0, 14), (-13, 9), (-18.5, -3), (-13, -16)], farg, 1.6, monster=monster)
    return rita


def hatta(farg="#f6f0e2", band="emalj_bla"):
    """Kokerskans veckade hätta."""
    def rita(c: Duk, vy: str):
        if vy == "sida":
            c.form([(9, -13), (4, -22), (-8, -25), (-19, -18), (-21, -5), (-15, 3), (-8, -2), (-1, -9)], farg, 1.6)
            for q in ([(-7, -22), (-9, -10)], [(-15, -17), (-12, -8)], [(-19, -7), (-12, -4)]):
                c.strek(q, 0.8, opacity=0.5)
            c.band([(6, -15), (-3, -9), (-9.5, 0)], 2.6, band, 0.9)
            c.form([(14, -14), (9, -17), (2, -13), (-4, -7), (-9, 2), (-6, 6), (-2, -2), (4, -7), (12, -10)], ljusare(farg, 0.4), 1.3, skugga=0.1)
        elif vy == "fram":
            c.form([(0, -26), (13, -22), (20, -10), (18, 1), (13, -5), (0, -12), (-13, -5), (-18, 1), (-20, -10), (-13, -22)], farg, 1.6)
            ruff = [(0, -18), (6, -17), (10, -15), (14.5, -11), (17.5, -6), (19, 0), (17, 4), (13.5, 1), (11, -5), (6, -9), (0, -11)]
            c.form(ruff + spegla(ruff)[1:-1][::-1], ljusare(farg, 0.4), 1.4, skugga=0.1)
            c.band([(-15, -13), (0, -21), (15, -13)], 2.6, band, 0.9)
        else:
            c.form([(0, -26), (14, -21), (20, -8), (14, 5), (0, 9), (-14, 5), (-20, -8), (-14, -21)], farg, 1.6)
            for x in (-9, -3, 3, 9):
                c.strek([(x, 6), (x * 1.1, -6)], 0.8, opacity=0.5)
            c.band([(-13, 5), (0, 8.5), (13, 5)], 2.6, band, 0.9)
    return rita


def pappershatt():
    """Snickarens hatt, vikt av en tidning."""
    def rita(c: Duk, vy: str):
        def text(k, p):
            tvarrandigt("#6b665c", 3.2, 0.8, 0.55)(k, p)
        if vy == "sida":
            c.form([(-19, -7, 1), (-2, -29, 1), (18, -10, 1), (0, -10)], "#efe8d4", 1.6, monster=text)
            c.form([(-20, -4, 1), (-17, -13, 1), (17, -15, 1), (21, -8, 1), (0, -7)], "#f7f1e0", 1.5, monster=text, skugga=0.15)
        else:
            y = 4 if vy == "bak" else 0
            c.form([(-17, -9, 1), (-3, -30, 1), (3, -30, 1), (17, -9, 1)], "#efe8d4", 1.6, monster=text)
            c.strek([(0, -30), (0, -12)], 1.0)
            c.form([(-20, -5 + y * .5, 1), (-17, -15, 1), (17, -15, 1), (20, -5 + y * .5, 1), (0, -7 + y)], "#f7f1e0", 1.5, monster=text, skugga=0.15)
    return rita


def knutduk(farg="#f4eedf"):
    """Näsduk med en knut i varje hörn, mot solen."""
    def rita(c: Duk, vy: str):
        c.form([(-16, -7, 1), (-15, -16), (-6, -22), (6, -22), (15, -16), (16, -8, 1), (0, -10)], farg, 1.5,
               monster=randigt("emalj_bla", 5.5, 1.2, 0.6))
        hor = [(-17, -8), (17, -9)] + ([(-6, -9.5)] if vy == "sida" else [])
        for x, y in hor:
            s = -1 if x < 0 else 1
            c.form([(x, y), (x + s * 7, y - 5), (x + s * 8, y + 1), (x + s * 4, y + 5)], farg, 1.2, skugga=0.1)
            c.form(oval(x, y, 2.8, 2.6), farg, 1.1, skugga=0.1)
    return rita


def basker(farg="#6b4534"):
    def rita(c: Duk, vy: str):
        s = {"sida": -1, "fram": 1, "bak": -1}[vy]
        pts = [(-14, -9, 1), (-21, -13), (-22, -20), (-10, -25), (6, -23), (15, -16), (15, -9, 1), (0, -11)]
        c.form([(-s * p[0], *p[1:]) for p in pts], farg, 1.6)
        c.strek([(s * 4, -24), (s * 5, -29)], 1.8)
        y = 4 if vy == "bak" else 0
        c.strek([(-15.5, -8 + y * .3), (0, -11 + y), (15.5, -9 + y * .3)], 2.4, morkare(farg, 0.3), spets=False)
    return rita


def skinnkalott(farg="#4f3a2c"):
    """Smedens lilla skinnkalott."""
    def rita(c: Duk, vy: str):
        y = 6 if vy == "bak" else 0
        c.form([(-16, -7 + y * .5, 1), (-15.5, -16), (-6, -22), (6, -22), (15, -16), (16, -8 + y * .5, 1), (0, -11 + y)], farg, 1.6)
        c.strek([(-8, -20.5), (-9, -10)], 0.8, "#c9a878", 0.8)
        c.strek([(6, -21), (8, -11)], 0.8, "#c9a878", 0.8)
    return rita


def uppfinnarhar(har="#e9e4d8"):
    """Vilt vitt hår åt alla håll och svetsglasögon uppskjutna i pannan."""
    def rita(c: Duk, vy: str):
        if vy == "sida":
            c.form([(9, -13), (12, -22, 1), (4, -20), (3, -31, 1), (-4, -23), (-11, -32, 1), (-12, -22), (-23, -24, 1), (-18, -14), (-28, -9, 1), (-18, -4), (-24, 5, 1), (-12, 5), (-8, -4), (0, -10)],
                   har, 1.5)
        else:
            hal = [(0, -22), (5, -33, 1), (9, -23), (18, -29, 1), (16, -18), (27, -15, 1), (18, -7), (24, 3, 1), (14, 3), (11, -6), (0, -10 if vy == "fram" else 8)]
            c.form(hal + spegla(hal)[1:-1][::-1], har, 1.5)
        if vy != "bak":
            c.band([(-16, -12), (0, -14), (15, -13)], 2.6, "#5a4030", 0.9)
            for x in ((3, 12) if vy == "sida" else (-6.5, 6.5)):
                c.form(oval(x, -14, 5.2, 5), "#8a7a4a", 1.3, skugga=0)
                c.form(oval(x, -14, 3.3, 3.1), "vatten_ljus", 0.9, skugga=0)
                c.dot(x + 1, -15.2, 0.9, "#ffffff")
        else:
            c.band([(-16, -11), (0, -9), (16, -11)], 2.6, "#5a4030", 0.9)
    return rita


def fjallhatt(farg="#5d7043", fjader="#e9e2d0"):
    """Gåsvaktarens spetsiga filthatt med gåsfjäder."""
    return bratte(farg, kulle=22, bredd=21, band="#3f4a2c", vass=True, fjader=fjader, hang=3)


prick_rod = huvudduk("#c04a3c", prickigt("#fbf3e2", 6.5, 1.3))
rand_bla = huvudduk("#6f8fb4", randigt("#f3ecda", 5, 1.7, 0.9))
