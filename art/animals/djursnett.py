"""
Djuren snett framifrån och snett bakifrån (f45 och b45). Från sidan står de i djur.py, och framifrån och bakifrån i katt_hund.py,
boskap.py och faglar.py. Hur modellen är vriden, och hur rörelserna räknas ut ur sidovyns, står i djurmodell.py.

Måtten är sidovyns (x framåt, y uppåt) och framifrånvyns (z). Samma kod ritar båda vyerna: r.mot säger om djuret kommer emot oss.
Bakifrån ligger huvudet bortanför kroppen, så där ritas nosen först och nacken sist.
"""
from __future__ import annotations

import math

from animals import faglar, katt_hund
from animals.djurmodell import TAU, Djur, Kropp, Sort, benet, lagg_till, runt, slang, stjarna
from animals.sixten_major import GRA, HALSDUK, RAND, VIT
from people.dockstil import Duk, ljusare, morkare, oval, prickigt, tvarrandigt

BEN = {"ben1": 1, "ben2": -1, "ben3": 1, "ben4": -1}


def _z(fram: float, bak: float, **mer) -> dict:
    """Benens plats i sidled, över- och underben."""
    ut = {}
    for k, s in BEN.items():
        ut[k] = ut[k + "u"] = s * (fram if k in ("ben1", "ben2") else bak)
    return ut | mer


def _benen(delade=True, fot=0.88, ner=0.2) -> dict:
    return {k + u: benet(fot, ner) for k in BEN for u in (("", "u") if delade else ("",))}


def _ordning(huvud: list, svans: list, fram=(), bak=(), delade=True) -> dict:
    """Det som är längst bort först: bakdelen när djuret kommer emot oss, huvudet när det går ifrån oss. fram och bak läggs på kroppen."""
    def b(*n):
        return [q for k in n for q in ((k, k + "u") if delade else (k,))]
    return {"f45": [*svans, *b("ben4", "ben2", "ben3"), "kropp", *fram, *b("ben1"), *huvud],
            "b45": [*huvud, *b("ben2", "ben4"), "kropp", *b("ben1", "ben3"), *bak, *svans]}


PINNBEN = {k + u: 180.0 for k in BEN for u in ("", "u")}


def _spets(r: Djur, c: Duk, fot, topp, bredd: float, farg, inuti=None):
    """Ett öra som står upp: en kon, så bred i bild vart det än är vänt."""
    (x, y), (tx, ty) = r.p(*fot)[:2], r.p(*topp)[:2]
    c.form([(x - bredd, y + 1.5), (tx, ty, 1), (x + bredd, y + 1.5)], farg, 1.4, skugga=0)
    if inuti:
        c.form([(x - bredd * 0.5, y - 1), (tx + (x - tx) * 0.22, ty + (y - ty) * 0.24, 1), (x + bredd * 0.5, y - 1)], inuti, 0.4, skugga=0)


def _oga(r: Djur, c: Duk, x, z, y, stor, vitt=None) -> None:
    """Ett öga på var sida om huvudet. Det bortre är smalare, och sitter vid kanten."""
    for s in (-1, 1):
        px, py = r.p(x, s * z, y)[:2]
        k = 1.0 if s > 0 else 0.72
        if vitt:
            c.form(oval(px, py, vitt[0] * k, vitt[1]), "#ffffff", 1.0, skugga=0)
            px += 0.8 * k
        c.form(oval(px, py, stor * k, stor), "blck", 0.2, skugga=0)
        c.dot(px + stor * 0.36, py - stor * 0.42, stor * 0.32, "#ffffff")


# ---------------------------------------------------------------------------
# Sixten


KATT = Kropp((-26, 30, 3.5, 4), (-23, 30.4, 8, 9.4), (-16, 30, 9.6, 12.4), (-4, 29, 9.6, 11), (8, 29.6, 10, 10.6), (16, 30.4, 9.4, 9.6), (21.5, 31, 6, 6))


def _sixten(vy: str) -> dict:
    def kropp(r: Djur, c: Duk):
        q = c.form(KATT.skal(r), GRA, 1.6, skugga=0.24)
        with c.klipp(q):
            if r.mot:
                c.yta([r.p(21, 5, 38), r.p(21, -5, 38), r.p(21.6, -4.6, 27), r.p(19, 0, 20), r.p(21.6, 4.6, 27)], VIT)
            for x in (-19, -11, -3, 5, 13):
                c.strek(KATT.ring(r, x, 8, 104, 7, lut=3), 2.6, RAND, 0.9)
        c.kontur(q, 1.4)

    def duk(r, c):
        """Halsduken: runt halsen med snibben hängande fram, eller knuten i nacken."""
        if r.mot:
            c.form([r.p(17, 11, 38.4), r.p(23, 6, 32.6), r.p(26, 0, 31), r.p(23, -8, 33), r.p(23, -8, 28), r.p(26, 0, 25), r.p(22, 6, 26.6), r.p(15.6, 11, 32.6)], HALSDUK, 1.3)
            c.form([r.p(22, 7.4, 31), r.p(24.6, 2, 30), r.p(24.6, 1.4, 17.4), r.p(21.6, 7, 18.6)], HALSDUK, 1.2)
        else:
            c.form([r.p(21, 11.6, 42), r.p(14, 4, 44), r.p(13, -5, 44), r.p(17, -11.6, 43), r.p(16, -11.6, 37), r.p(11.6, -5, 37), r.p(12, 5, 36.4), r.p(20, 12, 35)], HALSDUK, 1.3)

    def huvud(r: Djur, c: Duk):
        def ora(s):
            _spets(r, c, (24, s * 9, 53), (24.6, s * 11.6, 64), 5.0, GRA, "hud_rod" if r.mot else None)
        if r.mot:
            duk(r, c)
            ora(-1)
            ora(1)
        else:
            c.form(r.klot((36, 0, 41, 5, 6, 4.6)), VIT, 1.1, skugga=0.1)
        q = c.form(r.klot((26, 0, 45.6, 12, 14, 11), (28, 0, 42, 10, 11, 8)), GRA, 1.6, skugga=0.16)
        with c.klipp(q):
            for a in (-0.5, 0, 0.5):
                z = 9 * math.sin(a)
                c.strek([r.p(30, z, 58), r.p(35.4, z * 0.9, 51.6)] if r.mot else [r.p(22, z * 1.2, 57.6), r.p(13.4, z * 1.4, 49)], 2.1, RAND, 0.9)
            for y in (44, 39.6):
                c.strek([r.p(18, 14, y), r.p(27, 13.6, y - 0.4)], 2.1, RAND, 0.9)
            if r.mot:
                c.yta(r.klot((37, 0, 39.4, 4, 8, 5.4)), VIT)
        c.kontur(q, 1.4)
        if not r.mot:
            ora(-1)
            ora(1)
            duk(r, c)
            return
        for s in (-1, 1):
            x, y = r.p(36, s * 6.4, 45.4)[:2]
            k = 1.0 if s > 0 else 0.62
            c.form([(x - 3.7 * k, y - 0.4), (x, y - 2.2), (x + 3.7 * k, y - 0.2), (x + 0.3, y + 2.5)], "halmgult", 0.9, skugga=0)
            c.band([(x + 0.5, y - 1.6), (x + 0.5, y + 1.4)], 1.4, "blck", 0.2)
            c.strek([(x - 4.4 * k, y - 0.6), (x, y - 2.4), (x + 4.6 * k, y - 0.4)], 1.7)
        x, y = r.p(41.4, 0, 41)[:2]
        c.form([(x - 1.8, y - 1), (x + 2, y - 1), (x + 0.4, y + 1.4)], "hud_rod", 0.8, skugga=0)
        c.strek([(x - 3.4, y + 3.6), (x + 0.3, y + 2.4), (x + 2.6, y + 3.4)], 1.0)
        for dx, dy in ((-13, 0.6), (-12.6, 4.4)):
            c.strek([(x - 4, y + 2 + dy * 0.2), (x + dx, y + dy)], 0.6, opacity=0.6)
        for dx, dy in ((9, -0.2), (8.4, 3.2)):
            c.strek([(x + 2.4, y + 1.6 + dy * 0.2), (x + dx, y + dy)], 0.6, opacity=0.6)

    def svans(r: Djur, c: Duk):
        c.band([r.p(x, 0, y) for x, y in ((-24, 33), (-35, 36), (-41, 48), (-38, 60), (-42, 67))], 5.2, GRA, 1.3, rund=True)
        for x, y in ((-34, 36), (-40, 46), (-39, 56)):
            u, v = r.p(x, 0, y)[:2]
            c.strek([(u - 2.6, v + 1.2), (u + 2.6, v - 1.2)], 2.0, RAND, spets=False)
    return {"kropp": kropp, "huvud": huvud, "svans": svans} | _benen()


# ---------------------------------------------------------------------------
# Hundarna. Major har hängande öron, vakthunden stående, lurvig päls och en länk om halsen.


HUND = Kropp((-34, 37.5, 5, 6), (-28, 38.4, 12, 12.4), (-14, 40.4, 11, 12), (0, 39.6, 12.6, 12), (14, 38.4, 14.4, 12.6), (24, 39, 13, 11), (30, 41, 7, 7))


def _hund(vy: str, farg, mork, vit, halsband, sta=False, kedja=False, lurvig=False) -> dict:
    def lurv(c, *punkter):
        for x, y in punkter:
            c.strek([(x, y), (x - 2.4, y + 5)], 0.9, opacity=0.6)

    def kropp(r: Djur, c: Duk):
        q = c.form(HUND.skal(r), farg, 1.7)
        with c.klipp(q):
            if r.mot:
                c.yta([r.p(28, 8, 53), r.p(29, -7, 53), r.p(31, -7, 34), r.p(26, 0, 23), r.p(30, 7, 34)], vit)
            elif not lurvig:
                c.yta([r.p(-34, 3, 40), r.p(-34, -4, 40), r.p(-28, -6, 24), r.p(-28, 6, 24)], vit)
            if lurvig:
                lurv(c, *(HUND.yta(r, [(x, y)])[0][:2] for x in range(-26, 24, 8) for y in (49, 40, 32)))
        c.kontur(q, 1.5)

    def band(r, c):
        if r.mot:
            c.band([r.p(17, 11, 49), r.p(26, 9.6, 44), r.p(32, 0, 43.4), r.p(28, -10, 46)], 4.6, halsband, 1.1)
            if kedja:
                for i in range(3):
                    c.ink(oval(*(u + v for u, v in zip(r.p(33, 1, 39), (-1.4 * i, 5.6 * i))), 2.0, 3.3, 0.3), closed=True, width=1.4)
            else:
                c.form(oval(*r.p(33, 1, 39.4)[:2], 3.7, 3.9), "#e0b84a", 1.1, skugga=0)
        else:
            c.band([r.p(26, 11.6, 50), r.p(17, 6, 52.6), r.p(15, -4, 53), r.p(20, -11, 52)], 4.6, halsband, 1.1)

    def ora(r, c, s):
        if sta:
            _spets(r, c, (30, s * 7, 71), (28.6, s * 11, 84.6), 5.2, mork)
        elif r.mot and s < 0:
            c.form([r.p(28, -12, 71), r.p(33, -14, 69), r.p(33, -17.6, 60), r.p(30, -17, 51), r.p(26, -14, 52)], mork, 1.4)
        else:
            c.form([r.p(26, s * 10, 73), r.p(33, s * 12.4, 71.6), r.p(36, s * 15, 61), r.p(32, s * 15.6, 50.6), r.p(25, s * 15.4, 50), r.p(23, s * 14, 61)], mork, 1.5)

    def nosen(r, c):
        c.form(runt(r, (46, 0, 58, 7, 9, 8), (56, 0, 56.4, 5.4, 6.6, 5.6)), vit, 1.4, skugga=0.12)

    def huvud(r: Djur, c: Duk):
        if r.mot:
            ora(r, c, -1)
        else:
            nosen(r, c)
        c.form(runt(r, (23, 0, 45, 8, 9.6, 8), (30, 0, 55, 10, 10.4, 10), (36.5, 0, 62.4, 11, 12.4, 11)), farg, 1.7)
        if r.mot:
            band(r, c)
            c.yta([r.p(40, 2, 73), r.p(40, -2, 73), r.p(48, -3, 63), r.p(48, 3, 63)], vit)
            nosen(r, c)
            _oga(r, c, 45.4, 6.4, 65, 2.05)
            for z, k in ((6.6, 1.0), (-5.4, 0.6)):
                x, y = r.p(45, z, 69.6)[:2]
                c.strek([(x - 3.8 * k, y + 1.4), (x, y - 0.8), (x + 3.8 * k, y + 1)], 2.0, mork)
            x, y = r.p(61, 0, 60)[:2]
            c.form([(x - 4, y - 2), (x + 3.2, y - 2), (x + 2.6, y + 1.8), (x - 0.4, y + 3), (x - 3, y + 1.8)], "nos", 1.1, skugga=0)
            c.strek([(x - 0.4, y + 3.4), (x - 0.8, y + 6.6), (x - 5, y + 7.6), (x - 9, y + 5.4)], 1.1)
            c.strek([(x - 0.8, y + 6.6), (x + 2, y + 7)], 1.0)
        elif lurvig:
            lurv(c, r.p(28, 4, 70), r.p(28, -5, 68), r.p(24, 0, 62))
        ora(r, c, 1)
        if not r.mot:
            ora(r, c, -1)
            band(r, c)

    def kaft(r: Djur, c: Duk):
        c.form(runt(r, (46, 0, 51.6, 5, 6, 4), (54, 0, 50, 4, 5, 3.4)), "#8a3a30", 1.3, skugga=0)

    def svans(r: Djur, c: Duk):
        if lurvig:
            c.form(slang(r, [(-30, 0, 46), (-38, 0, 51), (-42, 0, 60), (-39, 0, 69)], [9, 11, 11, 3]), farg, 1.5)
            lurv(c, r.p(-38, 0, 58), r.p(-40, 0, 64))
        else:
            c.form(slang(r, [(-30, 0, 47), (-39, 0, 53), (-45, 0, 60), (-48, 0, 66)], [8, 7.4, 5.6, 2.4]), farg, 1.5)

    def skall(r: Djur, c: Duk):
        x, y = r.p(63, 0, 58)[:2]
        for a in ([(4, -8), (11, -15)], [(6, 0), (16, 1)], [(3, 8), (10, 14)]):
            c.strek([(x + u, y + v) for u, v in a], 2.6, spets=False)
    return {"kropp": kropp, "huvud": huvud, "kaft": kaft, "svans": svans} | ({"skall": skall} if r_mot(vy) else {}) | _benen()


def r_mot(vy: str) -> bool:
    return vy[0] == "f"


# ---------------------------------------------------------------------------
# Gris och sugga


GRIS = Kropp((-41, 40, 6, 7), (-36, 37, 15, 14), (-22, 35.4, 22.4, 19.4), (4, 34, 24, 20.6), (22, 34, 21, 19), (32, 35, 11, 12))


def _gris(vy: str, farg, flackar=None, sugga=False) -> dict:
    skar = morkare("#eaa598", 0.04)

    def kropp(r: Djur, c: Duk):
        if sugga:
            for x in (-16, -8, 0, 8):
                u, v = r.p(x, 8, 11)[:2]
                c.form([(u - 2.4, v), (u + 2.4, v), (u, v + 5.5)], ljusare(farg, 0.1), 1.0, skugga=0)
        q = c.form(GRIS.skal(r), farg, 1.7)
        if flackar:
            with c.klipp(q):
                for x, y, rx, ry in ((-22, 52, 12, 9), (6, 20, 9, 7), (20, 50, 8, 8)):
                    c.yta(GRIS.yta(r, [(x + rx * math.cos(TAU * i / 14), y + ry * math.sin(TAU * i / 14)) for i in range(14)]), flackar)
            c.ink(q, closed=True, width=1.4, amp=0.4)
        if r.mot:
            c.strek(GRIS.yta(r, [(-27, 46), (-32, 36), (-31, 26)])[:3], 0.9, opacity=0.5)
        else:
            c.strek([r.p(-41, 0, 39), r.p(-41, 0, 30), r.p(-37, 0, 21)], 1.0, opacity=0.6)
            c.strek(GRIS.yta(r, [(-24, 46), (-22, 36), (-25, 26)]), 0.9, opacity=0.5)

    def ora(r, c, s):
        if sugga and s < 0 and not r.mot:
            c.form(runt(r, (30, -10, 53, 5, 4, 4), (39, -15, 45, 4, 4, 7)), morkare(farg, 0.1), 1.4)
        elif sugga:
            c.form([r.p(26, s * 7, 55), r.p(33, s * 13, 57), r.p(42, s * 18, 48), r.p(41, s * 17.6, 36), r.p(33, s * 14, 39.6), r.p(26, s * 10, 47)], morkare(farg, 0.1), 1.4)
        else:
            _spets(r, c, (30, s * 9.6, 52), (28, s * 14.6, 65), 6.0, morkare(farg, 0.08))

    def tryne(r, c):
        c.form(runt(r, (47, 0, 37, 5, 8.6, 8.2), (54, 0, 36.6, 3, 8.4, 7.6)), skar, 1.4, skugga=0.12)
        if r.mot:
            c.form([r.p(57, 8 * math.cos(a), 36.6 + 7 * math.sin(a)) for a in (TAU * i / 16 for i in range(16))], ljusare(skar, 0.12), 0.9, skugga=0)
            for z in (-3, 3):
                c.form(oval(*r.p(57.6, z, 36.8)[:2], 1.15, 1.9), "blck", 0.3, skugga=0)

    def huvud(r: Djur, c: Duk):
        if r.mot and sugga is False:
            ora(r, c, -1)
            ora(r, c, 1)
        elif not r.mot:
            tryne(r, c)
            if sugga:
                ora(r, c, -1)
        c.form(runt(r, (29, 0, 40, 10, 15, 15), (39, 0, 38.6, 11, 13.6, 14)), farg, 1.7)
        if r.mot:
            c.glaze(oval(*r.p(41, 12.6, 33)[:2], 3.8, 3), "hud_rod", 0.5, 1.0)
            tryne(r, c)
            _oga(r, c, 45, 8.6, 44.4, 1.9)
            for s, k in ((1, 1.0), (-1, 0.7)):
                x, y = r.p(44, s * 8.8, 48.6)[:2]
                c.strek([(x - 3.4 * k, y + 0.8), (x, y - 0.6), (x + 3.2 * k, y + 0.8)], 1.2)
            c.strek([r.p(54, -3, 27), r.p(51, 5, 26), r.p(45, 10, 28.4)], 1.1)
        if r.mot == bool(sugga):
            ora(r, c, -1)
        if sugga or not r.mot:
            ora(r, c, 1)

    def svans(r: Djur, c: Duk):
        x, y = r.p(-41, 0, 43)[:2]
        k = 1 if r.mot else 0.9
        pts = [(x + 2, y + 1), (x - 5 * k, y - 4), (x - 9 * k, y + 1), (x - 5 * k, y + 5), (x - 2 * k, y), (x - 7 * k, y - 7), (x - 12 * k, y - 6)]
        c.band(pts, 2.3, ljusare(farg, 0.06), 0.9)
    return {"kropp": kropp, "huvud": huvud, "svans": svans} | _benen(False)


def _suggans_sele(vy: str) -> dict:
    LADER, MORK = "#8a5a34", "#5e3d26"
    s = 1 / 1.32        # måtten i djur.py är i den stora suggans storlek

    def sadel(r: Djur, c: Duk):
        c.band(GRIS.ring(r, -11 * s, -60, 60, 7), 3.0 * s, MORK, 1.0 * s)
        fram, bak = 9 * s, -29 * s
        kant = [GRIS.yta(r, [(x * s, y * s)], 0.6)[0] for x, y in ((9, 60), (6, 46), (-10, 43), (-27, 46), (-31, 60))]
        # Över ryggen och ner en bit på andra sidan
        topp = [r.p(bak, z, y)[:2] for z, y in ((9, 58), (0, 60), (-9, 58))]
        topp2 = [r.p(fram, z, y)[:2] for z, y in ((-9, 58), (0, 59), (9, 57))]
        c.form([*kant, *topp, *topp2], LADER, 1.6, skugga=0.24)
        c.strek([GRIS.yta(r, [(x * s, y * s)], 0.6)[0] for x, y in ((4, 51), (-10, 48), (-25, 51))], 1.0, "#e0c48c", 0.9)

    def grimma(r: Djur, c: Duk):
        c.band([r.p(47, z, y) for z, y in ((9, 32), (9.4, 38), (6, 44.6), (0, 46), (-7, 44), (-9, 38))], 2.2, MORK, 0.9)
        c.band([r.p(47, 9.4, 38), r.p(38, 14, 40), r.p(27, 15.4, 47)], 2.0, MORK, 0.9)
    return {"sadel": sadel} | ({"grimma": grimma} if r_mot(vy) else {})


# ---------------------------------------------------------------------------
# Ko


BRUN, KOVIT = "#a5593a", "#f1e9da"
KO = Kropp((-61, 80, 15, 14), (-51, 76, 25.6, 27), (-38, 70, 27.6, 29), (-20, 65.4, 27.6, 30), (6, 66, 28, 29.4), (28, 70, 29.6, 26), (44, 77, 25, 22.6), (55, 82, 10, 11))


def _ko(vy: str) -> dict:
    def juver(r, c):
        c.form(runt(r, (-36, 0, 42, 8, 10, 9), (-26, 0, 41, 8, 9, 9)), "#eab5a4", 1.5)
        for x, z in ((-36, 5), (-27, 5)):
            u, v = r.p(x, z, 34)[:2]
            c.form([(u - 2, v - 1), (u + 2, v - 1), (u + 1.4, v + 7), (u - 1.4, v + 7)], "#eab5a4", 1.1, skugga=0)

    def kropp(r: Djur, c: Duk):
        juver(r, c)
        q = c.form(KO.skal(r), KOVIT, 1.8)
        with c.klipp(q):
            for flack in ([(-66, 112), (-22, 110), (-12, 84), (-24, 62), (-48, 54), (-68, 60)], [(8, 112), (57, 112), (62, 80), (56, 62), (40, 57), (20, 70), (14, 88)]):
                c.yta(stjarna([KO.yta(r, flack, 2, s) for s in (1, -1)]), BRUN)     # samma fläck på båda sidor om ryggen
            c.yta(KO.yta(r, [(-2 + 10 * math.cos(TAU * i / 12), 50 + 7 * math.sin(TAU * i / 12)) for i in range(12)]), BRUN)
            if r.mot:       # bringan är vit
                c.yta([r.p(56, 5, 86), r.p(56, -5, 86), r.p(52, -9, 60), r.p(44, 0, 44), r.p(52, 9, 60)], KOVIT)
        c.skugga(q, 0.24)
        c.kontur(q, 1.65)
        if r.mot:
            c.strek([r.p(55, 0, 70), r.p(54, 1, 60), r.p(50, 1, 52)], 1.0, opacity=0.5)
        else:
            c.strek([r.p(-61, 7, 90), r.p(-61, 9, 76), r.p(-58, 8, 62)], 1.0, opacity=0.45)
            c.strek([r.p(-61, -5, 90), r.p(-61, -7, 76), r.p(-58, -6, 62)], 1.0, opacity=0.45)

    def horn(r, c, s):
        c.form([r.p(61, s * z, y) for z, y in ((5, 113), (12, 116), (17.4, 124), (16, 133), (11.4, 125.6), (5.6, 121))], "#e6dcc4", 1.4, skugga=0.1)

    def ora(r, c, s):
        c.form([r.p(57, s * 9, 109), r.p(55, s * 17, 114.6), r.p(54, s * 26, 110), r.p(56, s * 22, 102.4), r.p(58, s * 12, 102)], BRUN, 1.4)

    def mule(r, c):
        c.form(runt(r, (82, 0, 83, 6, 9.6, 8), (87, 0, 80, 5.4, 10.4, 7)), "#e9b9a6", 1.5, skugga=0.12)
        if r.mot:
            for z in (-5, 5):
                c.form(oval(*r.p(92, z, 82.6)[:2], 1.3, 2), "blck", 0.3, skugga=0)
            c.strek([r.p(92, -4, 75.6), r.p(91, 4, 75), r.p(84, 9, 77.4)], 1.1)

    def skalla(r, c):
        """Klämman runt halsen med skällan under."""
        c.band([r.p(42, 11, 97), r.p(51, 10.6, 84), r.p(56, 0, 75), r.p(56, -9, 80)], 3.4, "#6b4630", 1.0)
        x, y = r.p(56, 1, 73)[:2]
        c.form([(x - 4, y, 1), (x + 4, y, 1), (x + 6, y + 12, 1), (x - 6, y + 12, 1)], "#d0a64a", 1.4)
        c.dot(x, y + 13.4, 2)

    def huvud(r: Djur, c: Duk):
        if r.mot:
            horn(r, c, -1)
            ora(r, c, -1)
        else:
            mule(r, c)
        c.form(runt(r, (42, 0, 83, 10, 14, 16), (54, 0, 95, 10, 11, 13), (62, 0, 104, 10, 12, 12)), BRUN, 1.8)
        if r.mot:
            skalla(r, c)
        q = c.form(runt(r, (64, 0, 106, 10, 13, 11.4), (74, 0, 95, 9, 9.8, 10), (83, 0, 84, 7, 8.6, 8)), BRUN, 1.8)
        if r.mot:
            with c.klipp(q):
                c.yta([r.p(x, z, y) for x, z, y in ((68, 4, 117), (76, 3.4, 105), (86, 6, 90), (88, 6, 82), (88, -6, 82), (86, -6, 90), (76, -3.4, 105), (68, -4, 117))], KOVIT)
            c.kontur(q, 1.65)
            mule(r, c)
            _oga(r, c, 71, 9.8, 101, 1.9, (2.9, 3.4))
            for s, k in ((1, 1.0), (-1, 0.7)):
                x, y = r.p(71, s * 9.8, 105.6)[:2]
                c.strek([(x - 4 * k, y + 1.6), (x, y - 0.4), (x + 4 * k, y + 2)], 1.5)
        horn(r, c, 1)
        ora(r, c, 1)
        if not r.mot:
            horn(r, c, -1)
            ora(r, c, -1)

    def svans(r: Djur, c: Duk):
        c.band([r.p(x, 0, y) for x, y in ((-59, 91), (-68, 80), (-69, 62), (-66, 49))], 3.3, KOVIT, 1.2)
        x, y = r.p(-66, 0, 51)[:2]
        c.form([(x - 3, y), (x + 3, y), (x + 5.4, y + 12), (x, y + 21), (x - 5.4, y + 12)], BRUN, 1.4)
    return {"kropp": kropp, "huvud": huvud, "svans": svans} | _benen()


def _rosas(vy: str) -> dict:
    """Trasmattan över ryggen, kransen om hornen och hötappen på metspöet."""
    from animals.armedjur import _blomma
    RAND_ = [("#b8402f", -31, 5), ("#4f6f98", -24, 4), ("#efe3c8", -18, 3), ("#6d7b4a", -12, 5), ("#d8a53e", -5, 4), ("#efe3c8", 1, 3), ("#b8402f", 7, 5), ("#4f6f98", 13, 3)]

    def tvars(r, x, ut=1.6, y1=56):
        """Mattan tvärs över ryggen vid x: från kanten mot oss, över och ner på andra sidan så långt den syns."""
        m, h, b = KO.pa(x)
        a0 = math.asin((y1 - m) / h)
        return [r.p(x, (b + ut) * math.cos(a), m + (h + ut) * math.sin(a))[:2] for a in (a0 + (math.radians(130) - a0) * i / 10 for i in range(11))]

    def matta(r: Djur, c: Duk):
        fram, bak = tvars(r, 16), tvars(r, -34)

        def tyg(k, p):
            for farg, x, b in RAND_:
                k.ink(tvars(r, x), width=b * 0.86, color=farg, opacity=0.95, taper=False, amp=0.6)
            tvarrandigt("blck", 3.4, 0.5, 0.35)(k, p)
        c.form([*((*q, 1) if i in (0, 10) else q for i, q in enumerate(fram)), *((*q, 1) if i in (0, 10) else q for i, q in enumerate(bak[::-1]))], "#e6d9bb", 1.6, monster=tyg, skugga=0.2)
        for i in range(12):
            x, y = tvars(r, -32 + i * 4.3)[0]
            c.strek([(x, y), (x + c.rng.uniform(-1, 1), y + 5.4)], 1.2, "#efe3c8", spets=False)

    def krans(r: Djur, c: Duk):
        for z, y in ((15, 111), (10, 117), (4, 120), (-4, 120), (-10, 117), (-15, 111)):
            for d in (-.8, .5):
                x, v = r.p(64, z, y)[:2]
                c.form(oval(x + 3 * math.cos(d), v - 3 * math.sin(d), 5.0, 2.4, d + (0.5 if z < 0 else -0.5)), "#6d8a46", 0.8, skugga=0.1)
        for z, y, f in ((14, 113, "#f7f1e2"), (7.4, 119, "#5b7fb8"), (0, 121.4, "#f7f1e2"), (-7.4, 119, "#c8405a"), (-14, 113, "#5b7fb8")):
            _blomma(c, *r.p(65, z, y)[:2], f)
    return {"tacke": matta, "krans": krans}


# ---------------------------------------------------------------------------
# Får


ULL, FARMORK = "#ddd5c2", "#51473f"


def _far(vy: str) -> dict:
    def lockig(c, skal, n, farg=ULL, ink=1.7, monster=None):
        """Samma lockiga kant som från sidan: bågar längs konturen."""
        mx, my = sum(p[0] for p in skal) / len(skal), sum(p[1] for p in skal) / len(skal)
        ut = []
        for i in range(n):
            for d, k in ((0, 1.0), (0.45, 0.9)):
                j = (i + d) / n * len(skal)
                a, b = skal[int(j) % len(skal)], skal[(int(j) + 1) % len(skal)]
                f = j - int(j)
                ut.append((mx + k * (a[0] + (b[0] - a[0]) * f - mx), my + k * (a[1] + (b[1] - a[1]) * f - my)))
        return c.form(ut, farg, ink, monster=monster)

    def kropp(r: Djur, c: Duk):
        skal = r.klot((-14, 0, 39, 23, 22, 23), (6, 0, 39, 23, 21, 22.6))
        x0, x1, y0, y1 = min(p[0] for p in skal), max(p[0] for p in skal), min(p[1] for p in skal), max(p[1] for p in skal)

        def lockar(k, pts):
            for _ in range(24):
                x, y = k.rng.uniform(x0 + 5, x1 - 5), k.rng.uniform(y0 + 4, y1 - 4)
                k.strek([(x - 3, y), (x - 1, y - 3), (x + 2, y - 1.5), (x + 1, y + 1.4)], 0.9, opacity=0.45)
        lockig(c, stjarnskal(skal), 13, monster=lockar)

    def ora(r, c, s):
        c.form([r.p(27, s * 6.4, 55), r.p(24, s * 14, 57), r.p(22, s * 19, 52), r.p(24, s * 14, 48.6), r.p(27, s * 7, 49.6)], FARMORK, 1.3)

    def tuss(r, c):
        lockig(c, stjarnskal(r.klot((26, 0, 59.6, 9, 10, 6))), 7, ink=1.5)

    def huvud(r: Djur, c: Duk):
        if r.mot:
            ora(r, c, -1)
        q = runt(r, (28, 0, 49, 8, 8.4, 8.6), (41, 0, 41, 6, 5.8, 6))
        c.form(q, FARMORK, 1.6)
        if r.mot:
            for s, k in ((1, 1.0), (-1, 0.75)):
                x, y = r.p(35, s * 6.4, 49)[:2]
                c.form(oval(x, y, 2.2 * k, 2.2), "#f4ecd9", 0.3, skugga=0)
                c.dot(x + 0.5, y + 0.3, 1.3)
            x, y = r.p(46, 0, 40)[:2]
            c.strek([(x - 5, y + 2.6), (x - 1, y + 1.6), (x + 1.4, y + 2.6)], 1.0, "#e6dcc4")
            c.strek([(x - 1.6, y - 1.4), (x - 0.4, y - 0.4)], 0.9, "#e6dcc4")
        tuss(r, c)
        ora(r, c, 1)
        if not r.mot:
            ora(r, c, -1)

    def svans(r: Djur, c: Duk):
        c.form(r.klot((-37, 0, 42, 5, 5.6, 6), (-41, 0, 35, 4, 4.6, 5.6)), ULL, 1.5)
    return {"kropp": kropp, "huvud": huvud, "svans": svans} | _benen(False)


def stjarnskal(skal, n=60) -> list:
    """Punkterna jämnt fördelade längs konturen."""
    langd = [math.dist(a, b) for a, b in zip(skal, skal[1:] + skal[:1])]
    hela, ut = sum(langd), []
    for i in range(n):
        s, j = hela * i / n, 0
        while s > langd[j]:
            s -= langd[j]
            j += 1
        a, b = skal[j], skal[(j + 1) % len(skal)]
        f = s / langd[j] if langd[j] else 0
        ut.append((a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f))
    return ut


# ---------------------------------------------------------------------------
# Gås


def _vingyta(r: Djur, pts, z0: float, z1: float, x1: float) -> list:
    """En hopfälld vinge: platt mot sidan, och närmare ryggraden ju längre bak (z1 vid x1)."""
    return [r.p(x, z0 + (z1 - z0) * min(1.0, max(0.0, (x + 2) / (x1 + 2))), y, *horn) for x, y, *horn in pts]


GAS = Kropp((-26, 28.4, 5, 6), (-16, 25, 11.4, 12.6), (-2, 23.4, 13.4, 15.2), (10, 23.6, 13, 14.4), (19, 26, 8.6, 9.6))


def _gas(vy: str, farg, sadel, topp, vinge) -> dict:
    grann = "#ffffff" if farg != "#a8a092" else ljusare(farg, 0.3)

    def stjart(r, c):
        c.form(runt(r, (-20, 0, 27.6, 6, 8.4, 7.6), (-35, 0, 35, 3, 5, 2.4)), farg if farg != "#a8a092" else grann, 1.5)
        for z in (-2.4, 2.4):
            c.strek([r.p(-35, z, 36), r.p(-24, z * 1.6, 33)], 0.8, opacity=0.5)

    def bortre(r, c):
        """Vingen på andra sidan: bara kanten som sticker ut över ryggen."""
        c.form(GAS.yta(r, [(9, 31), (0, 35), (-16, 33), (-30, 28), (-20, 22), (0, 20)], 2, -1), vinge, 1.3)

    def kropp(r: Djur, c: Duk):
        if r.mot:
            stjart(r, c)
        else:
            bortre(r, c)
        q = c.form(GAS.skal(r), farg, 1.7)
        if sadel:
            with c.klipp(q):
                c.yta(GAS.yta(r, [(-34, 44), (8, 46), (14, 33), (2, 25), (-20, 22), (-32, 26)], 1), sadel)
                c.yta(GAS.yta(r, [(-34, 44), (8, 46), (14, 33), (2, 25), (-20, 22), (-32, 26)], 1, -1), sadel)
            c.kontur(q, 1.5)
        if r.mot:
            for x, z, y in ((16, 6, 19), (18, 0, 16), (16, -5, 19)):
                u, v = r.p(x, z, y)[:2]
                c.strek([(u - 2, v - 1.4), (u, v), (u + 2, v - 1.4)], 0.8, opacity=0.5)
        else:
            stjart(r, c)

    def vingen(r: Djur, c: Duk):
        def pa(pts):
            return _vingyta(r, pts, 15.6, 8, -34)
        c.form(pa([(12, 30), (0, 34), (-16, 32), (-31, 27), (-22, 24), (-24, 20), (-13, 20), (-13, 16), (2, 18), (11, 23)]), vinge, 1.4)
        for a in ([(-20, 26), (-6, 28)], [(-12, 21), (0, 24)]):
            c.strek(pa(a), 0.8, opacity=0.6)

    def nabb(r, c):
        c.form(runt(r, (29, 0, 62.4, 3, 4.6, 5), (36, 0, 60.4, 3.4, 4.2, 3.4), (41, 0, 59.4, 2.6, 3.4, 2)), faglar.NABB, 1.4, skugga=0.12)
        if r.mot:
            c.strek([r.p(43, 0, 58.6), r.p(38, 4, 59.4), r.p(31, 5, 61)], 0.8)
            for z in (-1.6, 1.8):
                c.dot(*r.p(36, z, 63.4)[:2], 0.7)

    def huvud(r: Djur, c: Duk):
        if not r.mot:
            nabb(r, c)
        q = c.form(runt(r, (15, 0, 27, 7.4, 8.4, 6), (18.6, 0, 40, 5.4, 5.6, 5), (18.6, 0, 54, 5, 5.2, 5), (22.6, 0, 64, 7.8, 7.4, 7.4)), farg, 1.7)
        if topp:
            with c.klipp(q):
                x, y = r.p(20, 0, 46)[:2]
                c.yta([(x - 16, y - 32), (x + 18, y - 32), (x + 18, y - 4), (x + 5, y + 1.6), (x - 14, y - 1)], topp)
            c.kontur(q, 1.5)
        if r.mot:
            nabb(r, c)
            _oga(r, c, 25.6, 6.6, 65.4, 1.75)
            x, y = r.p(25, 6.4, 69.4)[:2]
            c.strek([(x - 3, y + 0.6), (x + 2.6, y - 0.4)], 1.2)
    return {"kropp": kropp, "huvud": huvud, "vinge": vingen, "ben1": benet(0.9, 0.2), "ben2": benet(0.9, 0.2)}


def _halsduk(vy: str) -> dict:
    def band(r: Djur, c: Duk):
        x, y = r.p(18, 0, 0)[:2]
        if not r.mot:
            c.form([(x - 2, y - 39, 1), r.p(8, 3, 35), r.p(-2, 6, 27, 1), r.p(-3, -4, 26.6, 1), r.p(8, -5, 34), (x + 3, y - 37, 1)], "#ffffff", 1.4, skugga=0.12)
        c.form([(x - 7.6, y - 45, 1), (x + 0.6, y - 41.8), (x + 7.6, y - 45, 1), (x + 8, y - 38, 1), (x + 0.8, y - 33.8), (x - 8, y - 38, 1)], "#ffffff", 1.5, skugga=0.12)
        if r.mot:
            c.form([(x - 6, y - 40, 1), (x - 11, y - 34), (x - 16, y - 26, 1), (x - 8.6, y - 24.6, 1), (x - 4.6, y - 31), (x - 2, y - 36.4, 1)], "#ffffff", 1.4, skugga=0.12)
    return {"band": band}


def _paraden(vy: str) -> dict:
    """Paradgåsens sidenband, knutet i nacken, och rosetten på bröstet."""
    def band(r: Djur, c: Duk):
        x, y = r.p(18, 0, 0)[:2]

        def ros(k):
            u, v = r.p(12, 0, 39)[:2]
            for s in (-1, 1):
                c.form([(u, v), (u + s * 6 * k, v - 8), (u + s * 11 * k, v - 5.6), (u + s * 10.4 * k, v + 1.6), (u + s * 5 * k, v + 3)], "#ffffff", 1.3, skugga=0.14)
                c.form([(u + s * 0.6, v + 1), (u + s * 5 * k, v + 10), (u + s * 4.6 * k, v + 16, 1), (u + s * 1, v + 13)], "#ffffff", 1.2, skugga=0.12)
            c.form(oval(u, v, 2.6, 3.1), "#ffffff", 1.2, skugga=0.12)
        if r.mot:
            u, v = r.p(12, 3, 40)[:2]
            c.form([(u + 3, v), (u - 5, v - 7), (u - 10, v - 2), (u - 5, v + 4)], "#ffffff", 1.3, skugga=0.14)
        c.form([(x - 7, y - 43, 1), (x + 0.6, y - 40.4), (x + 7, y - 43, 1), (x + 7.4, y - 37, 1), (x + 0.8, y - 34), (x - 7.4, y - 37, 1)], "#ffffff", 1.4, skugga=0.12)
        if not r.mot:
            ros(0.9)

    def rosett(r: Djur, c: Duk):
        x, y = r.p(20.6, 2, 0)[:2]
        with c.group(f"translate({x} {y}) scale(0.86 1)"):
            faglar._rosett(c)
    return {"band": band} | ({"rosett": rosett} if r_mot(vy) else {})


def _sassnipan(vy: str) -> dict:
    """Såssnipan: skålen som en båt längs huvudet, med pipen framåt och örat bakåt."""
    PORSLIN, SAS = "#f4efe2", "#8a5a34"

    def ring(r, x0, x1, b, y, spets=0.0):
        """Kanten uppifrån. spets: pipen är högre."""
        ut = []
        for i in range(24):
            a = TAU * i / 24
            k = max(0.0, math.cos(a)) ** 3
            ut.append(r.p((x0 + x1) / 2 + (x1 - x0) / 2 * math.cos(a), b * math.sin(a) * (1 - 0.45 * k), y + spets * k)[:2])
        return ut

    def hatt(r: Djur, c: Duk):
        ora = [r.p(8, 0, 73), r.p(0, 0, 76), r.p(-3, 0, 84), r.p(4, 0, 88), r.p(9, 0, 83)]
        if r.mot:
            c.band(ora, 2.6, PORSLIN, 1.0)
        c.form(r.klot((21.5, 0, 69.6, 7, 6, 2.4)), PORSLIN, 1.2, skugga=0.2)
        kant = ring(r, 5.6, 42, 11, 81, 4.6)
        c.form(stjarnskal_runt(kant, r.klot((23, 0, 75, 11, 8, 5.4))), PORSLIN, 1.5, skugga=0.24)
        c.form(kant, PORSLIN, 1.2, skugga=0)
        c.form(ring(r, 8, 36, 8.6, 81.4, 1.6), SAS, 0.9, skugga=0.1)
        kanten = [r.p(24 + 15 * math.cos(a), 9.6 * math.sin(a), 77.4)[:2] for a in (math.radians((-35 if r.mot else 0) + 180 * i / 8 - (0 if r.mot else -10)) for i in range(9))]
        c.strek(kanten, 1.6, "#6f8fb4", spets=False)
        if r.mot:
            x, y = r.p(41, 0, 82)[:2]
            c.form([(x - 1.4, y), (x + 1.8, y), (x + 1.4, y + 6), (x - 0.4, y + 6.4)], SAS, 0.7, skugga=0)
        else:
            c.band(ora, 2.6, PORSLIN, 1.0)
    return {"hatt": hatt}


def stjarnskal_runt(a, b):
    from animals.modell import hall_ihop
    return hall_ihop([*a, *b])


# ---------------------------------------------------------------------------
# Höna


HONA = Kropp((-18, 19.6, 5.6, 6.4), (-9, 18, 10.4, 11.6), (3, 17.4, 10.6, 12.4), (11, 18.6, 8.4, 9.4), (15.6, 20, 3.4, 4))


def _hona(vy: str, farg) -> dict:
    ljus = ljusare(farg, 0.2) if farg != "hona_vit" else "#e4dcc8"

    def stjart(r, c):
        ton = farg if not r.mot else morkare("#f1ede2" if farg == "hona_vit" else "#a5673f", 0.12)
        if r.mot:
            c.form([r.p(-9, 6, 25), r.p(-19, 9, 34), r.p(-25, 8.4, 41), r.p(-23, 3.4, 38), r.p(-29.6, 0, 43), r.p(-25, -3.6, 38), r.p(-25, -9, 41.4), r.p(-18, -9, 34), r.p(-9, -6, 25), r.p(-14, 0, 19)], ton, 1.5)
            for z in (-5.4, 0, 5.4):
                c.strek([r.p(-24, z, 37), r.p(-15, z * 0.6, 27)], 0.8, opacity=0.6)
            return
        # Bakifrån ser vi solfjädern från baksidan, lutad ditåt den pekar
        x0, y0 = r.p(-11, 0, 0)[:2]

        def f(x, y):
            return x0 + 0.86 * x - 0.46 * (y - 20), y0 - y
        c.form([f(*q) for q in ((-5, 19), (-10, 29), (-13, 37), (-7.6, 36.4), (-5, 42), (-0.6, 38), (4, 42.4), (7, 37), (12, 38), (10, 29), (5, 20))], ton, 1.5)
        for x in (-6.4, 0, 6.4):
            c.strek([f(x, 35), f(x * 0.5, 25)], 0.8, opacity=0.6)

    def kropp(r: Djur, c: Duk):
        if r.mot:
            stjart(r, c)
        else:
            c.form(HONA.yta(r, [(4, 24), (-5, 26), (-14, 23), (-18, 17), (-8, 12), (4, 14)], 1.6, -1), ljus, 1.2)
        c.form(HONA.skal(r), farg, 1.6)
        if r.mot:
            for x, z, y in ((12, 5, 14), (13, 0, 11.6), (12, -4, 14)):
                u, v = r.p(x, z, y)[:2]
                c.strek([(u - 1.8, v - 1.4), (u, v), (u + 1.8, v - 1.4)], 0.8, opacity=0.55)
        else:
            stjart(r, c)

    def vinge(r: Djur, c: Duk):
        c.form(_vingyta(r, [(5, 23), (-4, 25), (-13, 22), (-18, 16), (-11, 14), (-12, 11), (-3, 12), (4, 15)], 13, 9, -20), ljus, 1.2, skugga=0.2)
        c.strek(_vingyta(r, [(-11, 16), (-5, 18)], 13, 9, -20), 0.8, opacity=0.6)

    def nabb(r, c):
        c.form([r.p(25, 3.6, 40.6), r.p(26, 0, 42.4), r.p(25, -3.6, 40.6), r.p(33.6, 0, 37.4, 1), r.p(25, 0, 35)], "nabb", 1.2, skugga=0.1)

    def huvud(r: Djur, c: Duk):
        x, y = r.p(19, 0, 45)[:2]
        k = 0.84
        kam = [(-6 * k, 1), (-6 * k, -7), (-2 * k, -4), (0, -9.4), (3 * k, -4), (7 * k, -6), (6 * k, 1)]
        c.form([(x + u, y + v) for u, v in kam], "kam", 1.2, skugga=0.1)
        if not r.mot:
            nabb(r, c)
        c.form(runt(r, (11, 0, 23, 7.4, 7.8, 5), (15, 0, 33, 6.2, 6.2, 6), (19.4, 0, 40.4, 7.2, 6.6, 6.4)), farg, 1.6)
        if r.mot:
            for s in (-1, 1):
                u, v = r.p(25.4, s * 2.4, 34.6)[:2]
                c.form([(u - 1.4, v), (u + 1.5, v), (u + 1.4, v + 6), (u - 0.6, v + 6.2)], "kam", 1.0, skugga=0)
            nabb(r, c)
            _oga(r, c, 22.4, 5.4, 41.4, 1.6)
        else:
            c.strek([r.p(8, 4, 31), r.p(7.4, 4, 26)], 0.8, opacity=0.6)
            c.strek([r.p(8, -3, 31), r.p(7.4, -3, 26)], 0.8, opacity=0.6)
    return {"kropp": kropp, "huvud": huvud, "vinge": vinge, "ben1": benet(0.9, 0.2), "ben2": benet(0.9, 0.2)}


def _fingerborgen(vy: str) -> dict:
    def hatt(r: Djur, c: Duk):
        with c.group("translate({} {})".format(*r.p(18.4, 0, -0.6)[:2])):
            faglar.fingerborg(c)
    return {"hatt": hatt}


# ---------------------------------------------------------------------------


# Rådjuret, i en egen atlas (art/vilt/vilt.py)


RA, RA_MORK, RA_LJUS, HOV = "#b2723f", "#7f4e2c", "#ecdcbd", "#2f2620"
RADJUR = Kropp((-39, 59, 6, 6.6), (-31, 59.5, 13, 12.6), (-14, 59.5, 15.4, 13.6), (4, 58, 15.6, 12.8), (20, 60, 14.8, 12.4), (31, 60, 10.4, 9), (35, 59, 4, 4.4))


def _radjur(vy: str, prickar=False) -> dict:
    def kropp(r: Djur, c: Duk):
        q = c.form(RADJUR.skal(r), RA, 1.7, skugga=0.18)
        with c.klipp(q):
            c.glaze(stjarna([RADJUR.yta(r, [(-42, 76), (0, 78), (32, 76), (26, 69), (0, 67), (-28, 68)], 1, s) for s in (1, -1)]), RA_MORK, 0.4, 3)
            c.glaze(RADJUR.yta(r, [(-30, 47), (0, 49), (26, 50), (20, 40), (0, 38), (-30, 40)], 1), RA_LJUS, 0.75, 2.5)
        c.kontur(q, 1.6)
        for x, y in ((-28, 66), (-20, 69), (-11, 69), (-2, 68), (8, 69), (-24, 60), (-15, 62), (-5, 61), (4, 62), (12, 62)) if prickar else ():
            c.dot(*RADJUR.yta(r, [(x, y)])[0][:2], 1.7, "#f3ead4", 0.95)

    def ora(s):
        def rita(r: Djur, c: Duk):
            c.form([r.p(44, s * z, y) for z, y in ((3, 100), (8, 110), (16, 117), (20, 115), (17, 105), (8, 96))], RA if s > 0 or not r.mot else morkare(RA, 0.12), 1.4, skugga=0.08)
            if r.mot:
                c.form([r.p(44.6, s * z, y) for z, y in ((7, 101), (10.6, 108), (17, 114), (15, 105.6), (9, 99))], RA_LJUS, 0, skugga=0)
        return rita

    def huvud(r: Djur, c: Duk):
        c.form(runt(r, (20, 0, 60, 8, 8, 7), (31, 0, 80, 6.6, 6.6, 8), (42, 0, 94, 7, 7.4, 7.6)), RA, 1.6, skugga=0.16)
        q = c.form(runt(r, (47, 0, 94.6, 7.6, 8.2, 8), (57, 0, 90, 5.6, 5.8, 5.8), (64, 0, 87.4, 3.6, 4.4, 3.8)), RA, 1.6, skugga=0.12)
        if not r.mot:
            return
        with c.klipp(q):
            c.yta(r.klot((62, 0, 84, 5, 5, 3)), RA_LJUS)
        c.kontur(q, 1.5)
        x, y = r.p(67.4, 0, 89)[:2]
        c.form([(x - 2.8, y - 1.6), (x + 2, y - 1.6), (x + 1.4, y + 1.4), (x - 0.4, y + 2.4), (x - 2, y + 1.4)], HOV, 0.7, skugga=0)
        _oga(r, c, 52, 6.4, 95, 2.6)
        x, y = r.p(51.6, 6.6, 98.6)[:2]
        c.strek([(x - 3.6, y + 0.8), (x, y - 0.6), (x + 3.4, y + 1.2)], 1.0, opacity=0.8)

    def spegel(r: Djur, c: Duk):
        c.form([r.p(-40, z, y) for z, y in ((0, 70), (6.4, 69), (9, 61), (6, 51), (0, 48), (-6, 51), (-9, 61), (-6.4, 69))], "#f3ead4", 1.3, skugga=0.05)
        c.strek([r.p(-41, 0, 64), r.p(-41, 0.4, 56)], 1.0, opacity=0.5)
    return {"kropp": kropp, "huvud": huvud, "ora1": ora(1), "ora2": ora(-1)} | ({} if r_mot(vy) else {"spegel": spegel}) | _benen(True, 0.9, 0.16)


def _bockens(vy: str) -> dict:
    def horn(r: Djur, c: Duk):
        for s in (-1, 1):
            c.band([r.p(47, s * z, y) for z, y in ((3.4, 102), (5.4, 112), (4, 121), (6, 128))], 2.2, "#8a6d4e", 0.9)
            c.band([r.p(47, s * 4.6, 117), r.p(51, s * 8, 121)], 1.8, "#8a6d4e", 0.8)
    return {"horn": horn}


def radjuren(rigg) -> None:
    def b(*n):
        return [q for k in n for q in (k, k + "u")]
    sort = Sort(_z(6, 8, ora1=5, ora2=-5), _radjur, {"f45": ["spegel", *b("ben4", "ben2"), "kropp", *b("ben3", "ben1"), "ora2", "ora1", "horn", "huvud"],
                                                       "b45": ["huvud", "ora2", "ora1", "horn", *b("ben2", "ben4"), "kropp", *b("ben1", "ben3"), "spegel"]}, PINNBEN, {"huvud": 40}, bredd=42)
    lagg_till(rigg, "radjur", sort, {"radjur": ((), {}), "radjur_bock": ((), _bockens), "radjur_kid": ((True,), {})})


# ---------------------------------------------------------------------------


def samla(rigg) -> None:
    """Efter allt annat i atlasen: rörelserna räknas ut ur dem som finns."""
    katt = Sort(_z(5, 6.4), _sixten, _ordning(["huvud", "vara"], ["svans"]), PINNBEN | {"svans": -27}, bredd=26)
    lagg_till(rigg, "sixten", katt, {"sixten": ((), {})})
    hund = Sort(_z(6.8, 8.6), _hund, _ordning(["kaft", "huvud", "skall"], ["svans"]), PINNBEN | {"svans": -45}, bredd=46)
    lagg_till(rigg, "hund", hund, {"major": (katt_hund.MAJOR, {}), "vakthund": (katt_hund.VAKT, {})})

    gris = Sort(_z(8.6, 11), _gris, _ordning(["huvud"], ["svans"], delade=False), PINNBEN, bredd=58)
    lagg_till(rigg, "gris", gris, {"gris": (("#e8b0a0",), {}), "gris_flackig": (("#e8b0a0", "#8d6a5c"), {})})
    s = 1.32
    ordning = _ordning(["huvud", "grimma"], ["svans"], ["sadel", "barn1"], ["sadel"], delade=False)
    ordning["b45"] = [k for k in ordning["b45"] if k != "sadel"]
    ordning["b45"].insert(ordning["b45"].index("kropp") + 1, "sadel")
    ordning["b45"].append("barn1")
    sugga = Sort(_z(8.6 * s, 11 * s), _gris, ordning, PINNBEN, bredd=76, skala=s)
    farger = ("#dfa593", "#7d5a4c", True)
    lagg_till(rigg, "sugga", sugga, {"sugga": (farger, {}), "flaskkavalleriet": (farger, _suggans_sele)})

    ko = Sort(_z(12.6, 15), _ko, _ordning(["huvud", "krans"], ["svans"], ["tacke", "barn1"]), PINNBEN | {"svans": 188}, bredd=84)
    ko.ordning["b45"] = ["huvud", "krans", "ben2", "ben2u", "ben4", "ben4u", "kropp", "tacke", "ben1", "ben1u", "ben3", "ben3u", "svans", "barn1"]
    lagg_till(rigg, "ko", ko, {"ko": ((), {}), "rosa": ((), _rosas)})

    far = Sort(_z(7.4, 9.6), _far, {"f45": ["svans", "ben4", "ben2", "ben3", "ben1", "kropp", "huvud"], "b45": ["huvud", "ben2", "ben4", "ben1", "ben3", "kropp", "svans"]}, PINNBEN, bredd=50)
    lagg_till(rigg, "far", far, {"far": ((), {})})

    fagel = {"ben1": 180.0, "ben2": 180.0}
    gas = Sort({"ben1": 5.2, "ben2": -5.2, "vinge": 15}, _gas, {"f45": ["ben2", "kropp", "ben1", "vinge", "huvud", "hatt", "band", "rosett"], "b45": ["huvud", "hatt", "ben2", "kropp", "ben1", "vinge", "band"]},
               fagel | {"huvud": 14.0}, bredd=40)
    vit, brun, gra = ("#f1ede2", None, None, "#cfc8b8"), ("#f1ede2", "#8d7a62", "#8d7a62", "#7d6b55"), ("#a8a092", None, None, "#857c6e")
    lagg_till(rigg, "gas", gas, {"gas": (vit, {}), "gas_marten": (brun, lambda vy: _halsduk(vy) | _sassnipan(vy)), "gas_marten_2": (gra, _halsduk), "gas_marten_3": (brun, _halsduk),
                                 "gas_gra": (gra, {}), "gas_brun": (brun, {}), "gas_parad": (vit, _paraden)})
    hona = Sort({"ben1": 4.4, "ben2": -4.4, "vinge": 12, "verktyg": 12}, _hona, {"f45": ["ben2", "kropp", "ben1", "verktyg", "vinge", "huvud", "hatt"], "b45": ["huvud", "hatt", "ben2", "kropp", "ben1", "verktyg", "vinge"]},
                fagel | {"huvud": 20.0}, bredd=32)
    lagg_till(rigg, "hona", hona, {"hona": (("hona_vit",), {}), "hona_brun": (("hona_brun",), {}), "honschocktruppen": (("hona_vit",), _fingerborgen), "honschocktruppen_2": (("hona_brun",), _fingerborgen)})
