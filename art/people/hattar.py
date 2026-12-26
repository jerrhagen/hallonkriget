"""
Hattarna. Origo är huvudets mitt med radien 17, precis som huvudena. Varje hatt ritas från sidan,
framifrån, bakifrån och snett (vinklar.py); hatten är det som gör att man känner igen yrket på håll.

En rund hatt är lika från alla håll: bara kanten går längre ner i nacken (ner). Det som sitter på ena sidan, ett öra, ett skaft,
en fjäder, har sin plats runt huvudet. Är platsen på baksidan ritas det före kullen.
"""
from __future__ import annotations

from people.dockstil import (Duk, ljusare, mjuk, morkare, oval, prickigt, randigt, spegla, stickat, tvarrandigt)


def ner(vy: str, bak: float) -> float:
    """Så mycket längre ner kanten går över håret bakifrån, och snett bakifrån lite mindre."""
    return {"bak": bak, "b45": bak * 0.72}.get(vy, 0)


def hakband(c: Duk, vy: str, farg: str, bredd: float = 1.1, y: float = -6, ner: float = 19) -> None:
    """Snöret under hakan, snett framifrån: den närmaste änden framför örat och den bortre vid kinden."""
    if vy == "f45":
        c.strek([(-9.4, y), (-5.6, y + 14), (5, ner)], bredd, farg)
        c.strek([(13.2, y), (12.8, y + 13), (5, ner)], bredd, farg)


def stickad(farg="#8a5a44", rand="#e8dcc0", tofs=None, hojd=1.0):
    """Stickad mössa med uppvik."""
    def rita(c: Duk, vy: str):
        h = -33 * hojd
        dx = -2 if vy == "sida" else 0
        c.form([(-16, -5, 1), (-16.5, -15), (-10 + dx, h + 5), (dx, h), (10 + dx, h + 5), (16.5, -15), (16.5, -6, 1), (0, -9)], farg, 1.5,
               monster=lambda k, p: (tvarrandigt(rand, 9, 3.2)(k, p) if rand else None, stickat()(k, p)))
        lut = 2 if vy == "sida" else 0
        y = ner(vy, 4)
        c.form([(-17.5, -9 + lut), (0, -13), (17.5, -11 - lut), (18, -4 - lut + y * .4), (0, -6 + y), (-18, -2 + lut + y * .4)], ljusare(farg, 0.18), 1.4,
               monster=randigt("blck", 3.2, 0.6, 0.4), skugga=0.15)
        if tofs:
            c.form(oval(dx, h - 2.5, 5.5, 5.2), tofs, 1.2, skugga=0.2)
            for a in (-3, 0, 3):
                c.strek([(dx, h - 2.5), (dx + a, h - 7)], 0.6, opacity=0.5)
    return rita


def keps(farg="#6d6a63", skarm=None, knapp=True, monster=None, blank=False, bakvand=False, glasogon=False):
    """Vegamössa eller keps: mjuk kulle som påsar sig över skärmen."""
    sk = skarm or morkare(farg, 0.2)

    def rita(c: Duk, vy: str):
        if vy == "sida":
            f = -1 if bakvand else 1

            def v(p):
                return [(f * q[0], *q[1:]) for q in p]
            c.form(v([(9, -11), (17, -12), (25, -8.5), (28, -4.6), (21, -5.4), (12, -6)]), sk, 1.35, skugga=0.12)
            c.form(v([(-15.6, -3.6, 1), (-19, -9), (-19.4, -15), (-13, -20.4), (-3, -22), (8, -20.6), (17, -16), (21, -11.4), (15, -8.4, 1), (0, -8)]), farg, 1.5, monster=monster)
            c.strek(v([(-15.6, -5.6), (-2, -9.6), (14.6, -10)]), 1.0, opacity=0.75)
            c.strek(v([(9, -11), (12, -14), (17, -14.6)]), 0.8, opacity=0.6)
            c.strek(v([(-15, -9), (-10, -13), (-9, -17)]), 0.8, opacity=0.5)
            if blank:
                c.strek(v([(-15.5, -5.4), (0, -9), (15, -8.6)]), 2.0, "#2f2b2a", spets=False)
            if knapp:
                c.dot(-2 * f, -22.2, 1.5)
            if glasogon:
                c.band([(-15, -8), (0, -12.4), (13, -13)], 2.2, "#5a4030", 0.8)
                c.form(oval(12, -14, 4.8, 4.2), "vatten_ljus", 1.3, skugga=0.1)
        elif vy in ("f45", "b45"):
            _keps_snett(c, vy, farg, sk, knapp, monster, blank, bakvand, glasogon)
        else:
            y = 5 if vy == "bak" else 0
            c.form([(-15.6, -5 + y * .5, 1), (-20, -10.6), (-19, -17), (-8, -21.4), (4, -22.4), (15, -19.6), (20.6, -13), (15.8, -5.6 + y * .5, 1), (0, -9 + y)], farg, 1.5, monster=monster)
            c.strek([(-14, -10), (-11, -14), (-13, -17.6)], 0.8, opacity=0.5)
            c.strek([(15, -9.6), (11, -13), (12, -17)], 0.8, opacity=0.5)
            if blank:
                c.strek([(-16, -7 + y * .4), (0, -10.6 + y), (16, -7 + y * .4)], 2.4, "#2f2b2a", spets=False)
            if (vy == "fram") != bakvand:
                c.form([(-12.6, -10.4), (0, -13.6), (12.6, -10.8), (15, -5), (6, -6.2), (0, -6.8), (-7, -6), (-15, -4.6)], sk, 1.35, skugga=0.12)
            elif bakvand and vy == "bak":
                c.form([(-13, -5), (0, -8), (13, -5), (12, 0), (0, 2.5), (-12, 0)], sk, 1.3, skugga=0.1)
            if knapp:
                c.dot(0.6, -22.4, 1.5)
            if glasogon:
                c.band([(-16, -9 + y), (0, -14 + y), (16, -9 + y)], 2.2, "#5a4030", 0.8)
                for x in (-6, 6) if vy == "fram" else ():
                    c.form(oval(x, -15.4, 4.8, 4.2), "vatten_ljus", 1.3, skugga=0.1)
    return rita


def _keps_snett(c, vy, farg, sk, knapp, monster, blank, bakvand, glasogon):
    """Kullen lite dragen åt skärmens håll. Skärmen är framför, eller sticker ut bakom när den är på andra sidan."""
    y = ner(vy, 5)
    fram = (vy == "f45") != bakvand             # skärmen mot oss
    f = 1 if not bakvand else -1                # skärmen åt höger i bilden

    def v(p):
        return [(f * q[0], *q[1:]) for q in p]
    if not fram:
        c.form(v([(8, -12), (15, -13.4), (23, -11.6), (24.6, -8.8), (18, -7.4), (10, -7)]), sk, 1.3, skugga=0.12)
    c.form(v([(-15.6, -4.6 + y * .7, 1), (-19.6, -10), (-19.4, -16.4), (-10.6, -21), (1, -22.4), (12, -20.4), (19.4, -15), (20.4, -10.6), (15.8, -6.8 + y * .5, 1), (0, -8.8 + y)]), farg, 1.5, monster=monster)
    c.strek(v([(-15, -9.6), (-11, -13.4), (-11.4, -17)]), 0.8, opacity=0.5)
    c.strek(v([(12, -11.6), (12.4, -14), (15, -15.6)]), 0.8, opacity=0.55)
    if blank:
        c.strek([(-15.8, -6.2 + y * .5), (0, -9.8 + y), (15.8, -7.6 + y * .4)], 2.2, "#2f2b2a", spets=False)
    if fram:
        if vy == "f45":
            c.form([(-6.4, -8.6), (3, -12.4), (14.6, -12), (19.6, -8), (21.6, -3), (14.6, -3.2), (6, -3.8), (-3.4, -4.4)], sk, 1.35, skugga=0.12)
        else:
            c.form([(-14.6, -6.6), (-6, -6), (4.4, -4.6), (2, 1), (-7, 2.4), (-16, -0.4), (-18.8, -4.6)], sk, 1.3, skugga=0.1)
    if knapp:
        c.dot(-0.6, -22.4, 1.5)
    if glasogon:
        c.band([(-15.6, -8.6 + y * .6), (0, -13 + y), (15.6, -11 + y * .4)], 2.2, "#5a4030", 0.8)
        if vy == "f45":
            c.form(oval(14.4, -14.6, 3.2, 4.2), "vatten_ljus", 1.2, skugga=0.1)
            c.form(oval(5.8, -15.2, 4.8, 4.2), "vatten_ljus", 1.3, skugga=0.1)


def bratte(farg="halmgult", kulle=15, bredd=30, band="mossa_rod", platt=False, flata=False, hang=2.5, fjader=None, vass=False, uppvik=0, ax=False):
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
        def axet(x, s):
            # Strået måste synas på håll: var det tunnare svävade axet ovanför hatten
            c.strek([(x, y0 - 2), (x + s * 4, top - 1), (x + s * 8, top - 11)], 3.0)
            c.strek([(x, y0 - 2), (x + s * 4, top - 1), (x + s * 8, top - 11)], 1.5, "#d2a647")
            for i in range(4):
                for q in (-1, 1):
                    c.form(oval(x + s * (4.6 + i) + q * 2, top - 2.5 - i * 3.2, 1.6, 2.6, q * 0.5), "halmgult", 0.7, skugga=0)

        def fjadern(x):
            c.form([(x, y0 - 2), (x - 5, top - 2), (x - 11, top - 14), (x - 1, top - 9), (x + 3, y0 - 6)], fjader, 1.2, skugga=0.1)
            c.strek([(x, y0 - 2), (x - 8, top - 10)], 0.7)
        if ax and vy == "b45":
            axet(-1, 1)                 # på andra sidan kullen: bara axet syns över den
        if fjader and vy == "f45":
            fjadern(3)
        c.form(k, farg, 1.6, monster=mon)
        if band:
            with c.klipp(mjuk(k)):
                c.band([(-18, y0 - 3), (0, y0 - 1.5), (18, y0 - 3)], 4, band, 0.9)
        yb = y0 + ner(vy, 3)
        c.form([(-b, yb + hang - uppvik), (-b * 0.55, yb - 3.4), (0, yb - 4.2), (b * 0.55, yb - 3.4), (b, yb + hang - uppvik), (b * 0.6, yb + 3.2), (0, yb + 4.4), (-b * 0.6, yb + 3.2)],
               ljusare(farg, 0.1), 1.6, monster=mon, skugga=0.18)
        if ax and vy != "b45":
            s = -1 if vy == "bak" else 1        # ett ax i bandet
            axet((8 if vy == "f45" else 6) * s, s)
        if fjader and vy != "f45":
            fjadern({"sida": -8, "fram": 11, "bak": -11, "b45": -11}[vy])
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
        elif vy == "f45":
            c.form([(12.6, -8), (17, -7), (18.6, 2), (16.4, 9), (13, 6)], morkare(farg, 0.12), 1.3)
            c.strek([(16, 9), (15.6, 14)], 1.0)
            c.form([(-16.6, -7), (-6, -7.4), (-5.4, 3), (-8, 11), (-13, 10.4), (-17.4, 2)], farg, 1.4)
            c.strek([(-10, 11), (-9, 15), (-10.6, 19)], 1.0)
            c.form([(-4.6, -7), (-4, -18), (6, -21), (16, -17), (18, -9), (16.6, -4.6), (7, -6.6)], ull, 1.4, monster=_ull)
        elif vy == "b45":
            c.form([(13, -14), (17.6, -14), (19, -7), (15, -5)], ull, 1.2, monster=_ull)
            c.form([(-17, -8), (-4, -9.6), (7, -8), (5.6, 5), (-4, 8.6), (-14.4, 4)], farg, 1.4)
            c.form([(4.6, -8), (14.4, -7.4), (15.6, 3), (12.6, 10.6), (7.8, 10), (4.4, 2)], farg, 1.4)
            c.strek([(11, 10.6), (11.6, 17)], 1.0)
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
        elif vy == "f45":
            c.form([(-26, 6), (-22, -4), (-12, -9), (-4, -4), (-12, 1), (-18, 10)], morkare(farg, 0.12), 1.5)
            c.form([(-15, -5.4, 1), (-14.4, -18.6), (-5.4, -26), (5, -25.6), (13.6, -18.6), (15.2, -7.4, 1), (0, -9)], farg, 1.6)
            c.strek([(4, -25.4), (6.4, -10)], 0.9, opacity=0.6)
            c.form([(-22, 3.6), (-14, -7.6), (2, -12.6), (17, -10.6), (24, -2.4), (22, 1), (12, -4.6), (0, -6), (-10, -2.6), (-15, 3)], ljusare(farg, 0.12), 1.6)
        elif vy == "b45":
            c.form([(6, -10), (15, -11), (22, -6.4), (17, -2), (8, -3)], ljusare(farg, 0.02), 1.5)
            c.form([(-15.2, -6, 1), (-14.2, -18.8), (-5.4, -26), (5, -25.6), (13.8, -18.8), (15.2, -7, 1)], farg, 1.6)
            c.strek([(-4, -25.6), (-6, -11)], 0.9, opacity=0.6)
            c.form([(-27, 3), (-21, -7), (-6, -11), (9, -10.4), (18, -5), (14, 2), (6, 9), (-7, 14), (-21, 12)], ljusare(farg, 0.12), 1.6)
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
        if hog:
            pts = [(-13, -8, 1), (-14, -24), (-22, -31), (-17, -42), (-6, -44), (3, -47), (14, -43), (20, -33), (14, -24), (13.5, -8, 1)]
        else:
            pts = [(-14, -8, 1), (-19, -14), (-23, -20), (-17, -26), (-4, -25), (8, -22), (15, -16), (14.5, -8, 1)]
        if vy == "fram":
            pts = [(-p[0], *p[1:]) for p in pts]
        elif vy == "f45":
            # Pöset hänger åt höger, mot oss: lika mycket på båda sidor
            pts = [((p[0] - q[0]) / 2, (p[1] + q[1]) / 2, *p[2:]) for p, q in zip(pts, pts[::-1])]
        c.form(pts, farg, 1.6, skugga=0.24)
        if hog:
            for x in (-7, 0, 7):
                c.strek([(x, -20), (x * 1.3, -33)], 0.9, opacity=0.5)
        y = ner(vy, 5)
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
        elif vy == "f45":
            c.form([(-11, 6), (-17, 9), (-20.6, 16.6), (-15.6, 16), (-12, 19), (-8.6, 11)], farg, 1.3, monster=monster)
            c.form([(4, -20.4), (13.4, -16.4), (16.8, -6), (15.2, 3.4), (13.2, 1), (12.4, -7), (7.4, -11.4), (-1.4, -8.6), (-7.6, -1.4), (-8.6, 6.6), (-13.6, 8), (-18, -0.6), (-16.6, -12.4), (-8, -19.4)], farg, 1.6, monster=monster)
        elif vy == "b45":
            c.form([(2, -20.6), (13.4, -16.4), (15.4, -10), (12.6, -5), (8.6, 4), (3, 10.6), (-7, 13), (-15, 7), (-18.4, -3), (-15, -14)], farg, 1.6, monster=monster)
            for s, k in ((-1, 0.9), (1, 1.0)):
                c.form([(-7, 9.6), (-7 + s * 7 * k, 14), (-7 + s * 8 * k, 22), (-7 + s * 2, 18)], farg, 1.2, monster=monster)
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
        elif vy == "f45":
            c.form([(6, -24), (-7, -25.6), (-18.4, -18.6), (-21, -6), (-15.6, 3), (-8, 0), (0, -10), (13, -12), (17, -5), (17.4, -14)], farg, 1.6)
            for q in ([(-9, -22.6), (-9.6, -10)], [(-16, -17), (-12, -7.4)], [(-19.4, -7), (-12, -3.6)]):
                c.strek(q, 0.8, opacity=0.5)
            c.band([(16, -13.6), (6.4, -19.6), (-4.6, -14), (-10.6, -1.6)], 2.6, band, 0.9)
            c.form([(6, -17.6), (13, -15.6), (17.6, -9), (18.6, -1), (16, 2.6), (13.4, -3.4), (9, -8.6), (2, -9.4), (-4.4, -4), (-7.6, 5), (-12, 5.4), (-11.6, -3), (-6.6, -11.4), (0, -16)], ljusare(farg, 0.4), 1.4, skugga=0.1)
        elif vy == "b45":
            c.form([(8, -16.4), (14, -14.4), (17, -8), (15.6, -1), (12, 3), (9.4, 1)], ljusare(farg, 0.4), 1.3, skugga=0.1)
            c.form([(2, -25.8), (12, -20), (13.6, -9), (9, 4), (0, 8), (-14, 5), (-20.4, -7), (-14.4, -21)], farg, 1.6)
            for x in (-12.4, -7, -1.4, 4):
                c.strek([(x, 5.4), (x * 1.1 - 0.6, -6)], 0.8, opacity=0.5)
            c.band([(-14.4, 4.6), (-3, 7.6), (9, 4), (13.4, -8)], 2.6, band, 0.9)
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
            y = ner(vy, 4)
            m = {"f45": 4, "b45": -4}.get(vy, 0)           # vecket i änden
            c.form([(-17, -9, 1), (-3 + m * .2, -30, 1), (3 + m * .2, -30, 1), (17, -9, 1)], "#efe8d4", 1.6, monster=text)
            c.strek([(m * .4, -30), (m, -12)], 1.0)
            c.form([(-20, -5 + y * .5, 1), (-17, -15, 1), (17, -15, 1), (20, -5 + y * .5, 1), (0, -7 + y)], "#f7f1e0", 1.5, monster=text, skugga=0.15)
    return rita


def knutduk(farg="#f4eedf"):
    """Näsduk med en knut i varje hörn, mot solen."""
    def rita(c: Duk, vy: str):
        c.form([(-16, -7, 1), (-15, -16), (-6, -22), (6, -22), (15, -16), (16, -8, 1), (0, -10)], farg, 1.5,
               monster=randigt("emalj_bla", 5.5, 1.2, 0.6))
        hor = [(-12.6, -6), (12.6, -6.6)] if vy in ("f45", "b45") else [(-17, -8), (17, -9)] + ([(-6, -9.5)] if vy == "sida" else [])
        for x, y in hor:
            s = -1 if x < 0 else 1
            c.form([(x, y), (x + s * 7, y - 5), (x + s * 8, y + 1), (x + s * 4, y + 5)], farg, 1.2, skugga=0.1)
            c.form(oval(x, y, 2.8, 2.6), farg, 1.1, skugga=0.1)
    return rita


def skinnkalott(farg="#4f3a2c"):
    """Smedens lilla skinnkalott."""
    def rita(c: Duk, vy: str):
        y = ner(vy, 6)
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
            hal = [(0, -22), (5, -33, 1), (9, -23), (18, -29, 1), (16, -18), (27, -15, 1), (18, -7), (24, 3, 1), (14, 3), (11, -6), (0, {"fram": -10, "f45": -8, "b45": 5, "bak": 8}[vy])]
            c.form(hal + spegla(hal)[1:-1][::-1], har, 1.5)
        if vy not in ("bak", "b45"):
            c.band([(-16, -12), (0, -14), (15, -13)], 2.6, "#5a4030", 0.9)
            for x, k in {"sida": ((3, 1), (12, 1)), "fram": ((-6.5, 1), (6.5, 1)), "f45": ((14.4, 0.72), (5.6, 1))}[vy]:
                c.form(oval(x, -14, 5.2 * k, 5), "#8a7a4a", 1.3, skugga=0)
                c.form(oval(x, -14, 3.3 * k, 3.1), "vatten_ljus", 0.9, skugga=0)
                c.dot(x + 1, -15.2, 0.9, "#ffffff")
        else:
            c.band([(-16, -11), (0, -9), (16, -11)], 2.6, "#5a4030", 0.9)
    return rita


def fjallhatt(farg="#5d7043", fjader="#e9e2d0"):
    """Gåsvaktarens spetsiga filthatt med gåsfjäder."""
    return bratte(farg, kulle=22, bredd=21, band="#3f4a2c", vass=True, fjader=fjader, hang=3)


prick_rod = huvudduk("#c04a3c", prickigt("#fbf3e2", 6.5, 1.3))
rand_bla = huvudduk("#6f8fb4", randigt("#f3ecda", 5, 1.7, 0.9))



def vante(farg="#b4473a", monster=None):
    """Pysslingens mössa: en vante ur stugans vantlåda. Mudden sitter om huvudet och tummen står rakt ut."""
    def mon(c, p):
        if monster:
            monster(c, p)
        stickat()(c, p)

    def mudd(c, pts, y):
        c.form(pts, ljusare(farg, 0.2), 1.2, monster=randigt("blck", 2.9, 0.6, 0.5), skugga=0.15)

    def rita(c: Duk, vy: str, slokar: bool = False):
        if vy == "sida" and slokar:
            c.form([(-13, -14), (-19, -21), (-19, -29), (-11, -32), (-5, -27), (-4, -17)], farg, 1.25, monster=mon)      # tummen hänger bakåt
            c.form([(-15, -11, 1), (-13, -24), (-3, -31), (9, -31), (20, -25), (25, -13), (23.5, -2), (18, 1), (14.5, -4), (14.5, -12, 1)], farg, 1.4, monster=mon)
            mudd(c, [(-15.6, -2.4), (0, -7.6), (15.6, -6.6), (16.4, -13), (0, -16), (-16.6, -10.4)], 0)
        elif vy == "sida":
            c.form([(2, -18), (8, -27), (15, -33), (21, -31.6), (21.6, -25), (15, -18.6), (11, -13)], farg, 1.25, monster=mon)      # tummen
            c.form([(-15.4, -11, 1), (-17.4, -22), (-22, -32), (-21.6, -41), (-13, -45.6), (-3, -42.4), (3, -33), (9, -23), (14.6, -12, 1)], farg, 1.4, monster=mon)
            mudd(c, [(-15.6, -2.4), (0, -7.6), (15.6, -6.6), (16.4, -13), (0, -16), (-16.6, -10.4)], 0)
        elif vy in ("f45", "b45"):
            # Tummen står rakt åt sidan härifrån, och är bakom vanten när hen går bort
            if vy == "f45":
                c.form([(5, -17.4), (12, -26), (19.6, -31.8), (25.6, -29.8), (25.4, -23), (18.6, -16), (13, -11.4)], farg, 1.25, monster=mon)
            c.form([(-15.2, -11, 1), (-16.6, -23), (-19, -34), (-16, -43), (-6.4, -45.6), (2.4, -41.6), (6.8, -31.6), (11, -21), (14.6, -12, 1)], farg, 1.4, monster=mon)
            y = 0 if vy == "f45" else 3.4
            mudd(c, [(-15.8, -3.2 + y * 0.5), (0, -7.5 + y), (15.8, -5 + y * 0.7), (16.6, -12.6), (0, -15.8 + y * 0.4), (-16.8, -11.4)], y)
        else:
            s = 1 if vy == "fram" else -1
            y = 0 if vy == "fram" else 5

            def v(p):
                return [(s * q[0], *q[1:]) for q in p]
            c.form(v([(7, -17), (15, -25), (22, -30), (27, -27), (26, -20), (19, -13), (13, -10)]), farg, 1.25, monster=mon)
            c.form(v([(-14.6, -11, 1), (-15.4, -24), (-15, -36), (-8, -44), (2, -44.6), (8, -38), (10.4, -28), (14.4, -11, 1)]), farg, 1.4, monster=mon)
            mudd(c, [(-15.8, -4 + y * .6), (0, -7.4 + y), (15.8, -4 + y * .6), (16.8, -12), (0, -15.6 + y * .4), (-16.8, -12)], y)
    return rita


def durkslag(farg="#aeb4b6"):
    """Räfsbrigadens hjälm på Storgården: kökets durkslag, med öronen kvar och ett snöre under hakan."""
    def rita(c: Duk, vy: str):
        def hal(k, p):
            for rad, y in enumerate((-11, -15, -19)):
                for i in range(-4, 5):
                    x = i * (4.4 - rad * 0.5) + (2 if rad % 2 else 0)
                    k.dot(x, y + abs(i) * 0.3, 0.8, "#3b3f42", 0.9)
        y = ner(vy, 3)
        hakband(c, vy, "#7a5a38")
        if vy == "sida":
            c.strek([(-3, -7), (1, 8), (7, 20)], 1.1, "#7a5a38")
        elif vy == "fram":
            for s in (-1, 1):
                c.strek([(s * 14, -6), (s * 12, 9), (0, 20)], 1.1, "#7a5a38")
        for s in ((-1, 1) if vy in ("fram", "bak") else (0,)):
            if s:
                c.band([(s * 16, -9 + y * .5), (s * 23, -11), (s * 23, -5), (s * 16, -5.4 + y * .5)], 1.9, "#8b9194", 0.8)
        c.form([(-16.6, -6 + y * .5, 1), (-16, -15), (-9.6, -23), (0, -25.6), (9.6, -23), (16, -15), (16.6, -7 + y * .5, 1), (0, -8 + y)], farg, 1.5, monster=hal, skugga=0.34)
        c.form([(-18.4, -8.6 + y * .4), (0, -11.4 + y), (18.4, -9.4 + y * .4), (18.4, -5.6 + y * .4), (0, -7.4 + y), (-18.4, -4.6 + y * .4)], ljusare(farg, 0.3), 1.2, skugga=0.12)
        c.strek([(-9, -19), (-5, -22.4)], 1.8, "#ffffff", 0.85)
        if vy == "sida":
            c.band([(-3, -7), (-4.6, -1.4), (3.4, -1.4), (2.6, -7.6)], 1.9, "#8b9194", 0.8)
        elif vy in ("f45", "b45"):
            s = -1 if vy == "f45" else 1
            c.band([(s * 8, -7 + y * .6), (s * 12.6, -1), (s * 19, -4), (s * 15.4, -9 + y * .4)], 1.9, "#8b9194", 0.8)
    return rita


def kastrullhjalm(farg="#7f97b4"):
    """Vedkastaren på Storgården: en emaljkastrull med skaftet i nacken."""
    def rita(c: Duk, vy: str):
        y = ner(vy, 4)
        hakband(c, vy, "#7a5a38")
        if vy == "f45":
            c.band([(-12, -14), (-20, -18.6), (-28, -20)], 3.4, "#3c4650", 1.1)
        if vy == "sida":
            c.band([(-15, -12), (-26, -15), (-37, -15)], 3.6, "#3c4650", 1.1)
            c.strek([(-3, -7), (1, 8), (7, 20)], 1.1, "#7a5a38")
        elif vy == "fram":
            for s in (-1, 1):
                c.strek([(s * 14, -6), (s * 12, 9), (0, 20)], 1.1, "#7a5a38")
        c.form([(-17, -5 + y * .6, 1), (-17, -23), (-14, -27), (0, -28.6), (14, -27), (17, -23.6), (17.2, -7 + y * .6, 1), (0, -8 + y)], farg, 1.5, skugga=0.32)
        c.strek([(-17.4, -6.4 + y * .6), (0, -9.8 + y), (17.6, -8 + y * .6)], 2.4, "#efe9da", spets=False)
        c.strek([(-10, -23), (-10.6, -14)], 1.9, "#ffffff", 0.75)
        c.form(oval(7, -17, 2.6, 2.0), "#3c4650", 0.5, skugga=0)      # en flisa ur emaljen
        if vy == "bak":
            c.band([(0, -13), (3, -8), (4, 3)], 3.6, "#3c4650", 1.1)
        elif vy == "b45":
            c.band([(-11, -12), (-19, -11), (-28, -6)], 3.6, "#3c4650", 1.1)
    return rita


def kopphjalm(farg="#f4efe2", rand="#b4473a"):
    """Räfsbrigadens hjälm på Torpet: en kaffekopp upp och ner, med örat bakåt."""
    def rita(c: Duk, vy: str):
        y = ner(vy, 4)
        if vy == "f45":
            c.band([(-12, -13), (-20.4, -14.4), (-20.6, -22), (-11, -23.4)], 2.9, farg, 1.0)
        if vy == "sida":
            c.band([(-15, -11), (-23, -12), (-24, -21), (-13, -22)], 3.0, farg, 1.0)
        elif vy == "bak":
            c.band([(3, -11), (6, -16), (3, -22)], 3.0, farg, 1.0)
        c.form([(-16.8, -5 + y * .5, 1), (-15.6, -16), (-11, -26, 1), (0, -27.6), (11, -26, 1), (15.8, -16), (17, -6 + y * .5, 1), (0, -8 + y)], farg, 1.5, skugga=0.3)
        c.strek([(-15.8, -9 + y * .5), (0, -11.8 + y), (16, -10 + y * .5)], 2.8, rand, spets=False)
        c.form([(-9, -26, 1), (-8, -30, 1), (8, -30, 1), (9, -26, 1), (0, -27)], farg, 1.2, skugga=0.2)
        c.strek([(8, -24), (6, -19), (9, -15)], 0.8, opacity=0.7)       # en spricka
        if vy == "bak":
            c.band([(0, -11), (6.5, -13), (5.5, -20), (0, -21)], 3.0, farg, 1.0)
        elif vy == "b45":
            c.band([(-11.4, -10.6), (-19.6, -9.6), (-19.8, -18), (-11, -21)], 3.0, farg, 1.0)
    return rita
