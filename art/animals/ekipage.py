"""
Det som rullar, framifrån och bakifrån: cykelkåren, traktorn, vedkatapulten, ångpiskan och höskrindan med Brunte. Från sidan
står de i armedjur.py och maskiner.py, och färgerna och måtten är desamma: höjden är exakt sidovyns.

Ett hjul som kommer rakt mot oss är en smal stående form och kan inte snurra. Däcken har ett mönster som löper över slitbanan
(däckens "ran"), och det är det som visar att de rullar.
"""
from __future__ import annotations

import math

from animals.vyer import SKRITT, Rakt, fot, hall, par
from people.docka import Pose
from people.dockstil import Duk, ljusare, lurv, morkare, oval, randigt, tvarrandigt
from people.rorelser import nyckla

TAU = math.tau
TRA, TRA_MORK = "#b08a5c", "#8a6844"
JARN, KOPPAR, HO = "#5c5f66", "#c27a4a", "#d8bb62"


def _dack(c: Duk, x, y1, r, w, farg="#3d3a39", ink=1.6):
    """Ett hjul på högkant, från marken y1 och upp."""
    b = min(w * 0.5, 5)
    return c.form([(x - w / 2, y1 - b), (x - w / 2 + b * .5, y1 - 0.4), (x, y1), (x + w / 2 - b * .5, y1 - 0.4), (x + w / 2, y1 - b), (x + w / 2, y1 - 2 * r + b),
                   (x + w / 2 - b * .5, y1 - 2 * r + 0.4), (x, y1 - 2 * r), (x - w / 2 + b * .5, y1 - 2 * r + 0.4), (x - w / 2, y1 - 2 * r + b)], farg, ink, skugga=0.16)


def _trahjul(x, y1, r, w=7):
    """Trähjul med järnskoning och navet som sticker ut åt sidan."""
    s = 1 if x > 0 else -1

    def rita(c: Duk):
        c.form([(x + s * w * .4, y1 - r - 3, 1), (x + s * (w * .5 + 3.4), y1 - r - 2.4, 1), (x + s * (w * .5 + 3.4), y1 - r + 2.4, 1), (x + s * w * .4, y1 - r + 3, 1)], JARN, 1.1, skugga=0)
        _dack(c, x, y1, r, w, TRA_MORK)
        c.strek([(x - w * .16, y1 - 3), (x - w * .16, y1 - 2 * r + 3)], 1.0, TRA, spets=False)
    return rita


def _rull(p: Pose, ben, steg: float, varv: float, t: float) -> None:
    """Mönstret på slitbanan flyttas ett helt antal steg på ett varv av rörelsen."""
    for k in ben:
        p.v[k][2] += hall(p) * steg * ((varv * t) % 1)


# ---------------------------------------------------------------------------
# Cykelkåren


def cykel(farg: str, dam: bool) -> dict:
    """vy -> (delar, ordning), med samma sadel, styre och vevparti som från sidan (cykel i armedjur.py)."""
    R, KROM = 25, "#c9ccd0"

    def hjul(y1):
        def rita(c: Duk):
            _dack(c, 0, y1, R, 5, "#2f2c2b", 1.3)
        return rita

    def ran(y1):
        def rita(c: Duk):
            for i in range(6):
                y = y1 - 5 - i * 7
                c.strek([(-1.8, y), (0, y - 1.8), (1.8, y)], 1.0, "#8d8a84", spets=False)
        return rita

    def gaffel(c: Duk):
        """Framgaffeln, stänkskärmen, styrröret, styret, lyktan och ringklockan."""
        for s in (-1, 1):
            c.band([(s * 4.4, -20), (s * 4.6, -48), (s * 3, -60)], 2.8, farg, 1.0)
        c.form([(-3.6, -20), (-3.6, -44), (-2.4, -52), (2.4, -52), (3.6, -44), (3.6, -20), (2.6, -44), (-2.6, -44)], farg, 1.0, skugga=0)
        c.form([(-3.8, -46), (-3.4, -52), (0, -54), (3.4, -52), (3.8, -46), (0, -48)], farg, 1.2, skugga=0.1)
        c.band([(0, -56), (0, -84)], 4.6, farg, 1.1)
        c.band([(-15, -81), (-11, -87), (-4, -86), (0, -84), (4, -86), (11, -87), (15, -81)], 2.6, KROM, 1.0)
        for s in (-1, 1):
            c.band([(s * 13.6, -83.4), (s * 18.4, -79.4)], 3.8, "#3a302a", 1.0)
        c.form(oval(0, -72, 6.2, 6.2), KROM, 1.4, skugga=0.1)
        c.form(oval(0, -72, 4.3, 4.3), "halmgult_ljus", 1.0, skugga=0)
        c.form([(-10, -88), (-9, -92.6), (-5, -92.6), (-4, -88)], "#d2a546", 1.0, skugga=0.1)

    def styre(c: Duk):
        c.band([(-15, -84), (-11, -90), (-4, -89), (0, -87), (4, -89), (11, -90), (15, -84)], 2.6, KROM, 1.0)
        for s in (-1, 1):
            c.band([(s * 13.6, -86.4), (s * 18.4, -82.4)], 3.8, "#3a302a", 1.0)
        c.form([(4, -91), (5, -95.6), (9, -95.6), (10, -91)], "#d2a546", 1.0, skugga=0.1)

    def bak(c: Duk):
        """Bakgaffeln, skärmen med reflexen, pakethållaren och psalmboken."""
        for s in (-1, 1):
            if dam:
                for i in range(4):
                    c.strek([(s * 4, -28 - i * 1.5), (s * (5.6 - i * .4), -36 - i * 5)], 0.8, "#b8402f", 0.95)
            c.band([(s * 5, -24), (s * 4.6, -44), (s * 3.4, -58)], 2.2, farg, 1.0)
            c.form(oval(s * 5.8, -24, 2, 2.4), KROM, 0.9, skugga=0)
        c.form([(-4, -28), (-4, -46), (-2.6, -53), (2.6, -53), (4, -46), (4, -28), (0, -26)], farg, 1.2, skugga=0.14)
        c.form(oval(0, -37, 2.3, 2.3), "#c8372c", 1.0, skugga=0)
        for s in (-1, 1):
            c.band([(s * 6.4, -26), (s * 8, -56)], 1.6, "#8d9096", 0.8)
        c.band([(-9.4, -57), (9.4, -57)], 2.4, "#8d9096", 1.0)
        c.form([(-7.4, -65.6, 1), (7.4, -65.6, 1), (7.8, -58, 1), (-7.8, -58, 1)], "#2f2a2c", 1.2, skugga=0.1)
        c.strek([(-7, -60), (7, -60)], 1.5, "#c9a24a", spets=False)

    def sadel(c: Duk):
        c.form([(-10, -76), (-8, -81), (0, -79.6), (8, -81), (10, -76), (5, -72.6), (-5, -72.6)], "#6b4630", 1.4, skugga=0.2)

    def rafsan(bakifran):
        """Räfsan är surrad längs ramen med huvudet framåt: framifrån syns pinnraden, bakifrån bara skaftets ände."""
        def rita(c: Duk):
            if bakifran:
                c.skaft((13, -62), (9, -74), 3.2, TRA)
                c.form(oval(13.2, -61, 2.2, 2.2), "#e0bd86", 1.0, skugga=0)
                return
            c.skaft((-5, -66), (25, -63), 4.0, TRA)
            for i in range(6):
                c.band([(-2 + i * 5, -64.6 + i * .5), (-2.6 + i * 5, -57.6 + i * .5)], 1.6, "#cdb27a", 0.8)
        return rita

    def pedal(s):
        def rita(c: Duk):
            c.band([(s * 3, -27), (s * 7, -27)], 2.2, "#8d9096", 0.8)
            c.form([(s * 5.4, -28.8, 1), (s * 13, -28.8, 1), (s * 13, -25.2, 1), (s * 5.4, -25.2, 1)], "#3a302a", 0.9, skugga=0)
        return rita

    def delar(h):
        b = h < 0
        f, r = (4, -7) if not b else (-8, 3)      # framhjulets och bakhjulets fot
        d = {"kropp": (None, (0, 0), bak if b else gaffel), "hjul1": ("kropp", (0, f), hjul(f)), "ran1": ("hjul1", (0, f), ran(f)), "hjul2": ("kropp", (0, r), hjul(r)),
             "ran2": ("hjul2", (0, r), ran(r)), "vev": ("kropp", (-h * 9, -27), pedal(-h)), "vev2": ("kropp", (h * 9, -27), pedal(h)),
             "sits": ("kropp", (0, -77), None), "sadel": ("kropp", (0, -76), sadel), "rafsa": ("kropp", (0, -64), rafsan(b)), "styre": ("kropp", (0, -84), styre if b else None)}
        return d
    return {"fram": (delar(1), ["hjul2", "ran2", "sadel", "vev", "vev2", "barn1", "rafsa", "hjul1", "ran1", "kropp"]),
            "bak": (delar(-1), ["hjul1", "ran1", "styre", "rafsa", "vev", "vev2", "sadel", "barn1", "hjul2", "ran2", "kropp"])}


def _trampar(p: Pose, fas: float) -> None:
    d = 3 * hall(p)
    p.v["vev"][2], p.v["vev2"][2] = -9.6 * math.cos(fas) + d * math.sin(fas), 9.6 * math.cos(fas) - d * math.sin(fas)


def cyklar(p: Pose, t: float) -> None:
    _rull(p, ("ran1", "ran2"), 7, 11, t)
    _trampar(p, TAU * t)
    p.v["kropp"][0] = 2.4 * math.sin(TAU * t) * hall(p)


def cykel_star(p: Pose, t: float) -> None:
    _trampar(p, math.pi / 2)


def cykel_kor_pa(p: Pose, t: float) -> None:
    a = nyckla(t, (0, 0.0), (0.26, -0.5), (0.5, 1.0), (0.68, 0.6), (1, 0.0))
    _trampar(p, math.pi / 2 + 0.7 * a)
    p.v["kropp"][2] = hall(p) * 11 * a - 5 * max(0, a)
    p.v["kropp"][0] = 5 * a * hall(p)
    p.v["ran1"][2] = p.v["ran2"][2] = 3 * a


# ---------------------------------------------------------------------------
# Traktorn


def traktor() -> dict:
    GRA = "#9ba19f"

    def fronthjul(x, y1):
        return lambda c: _dack(c, x, y1, 18, 9)

    def storhjul(x, y1):
        s = 1 if x > 0 else -1

        def rita(c: Duk):
            c.form([(x + s * 6, y1 - 42), (x + s * 11, y1 - 40), (x + s * 11, y1 - 28), (x + s * 6, y1 - 26)], "#b8402f", 1.3, skugga=0.1)
            _dack(c, x, y1, 34, 16)
        return rita

    def ran(x, y1, r, w, steg, n):
        def rita(c: Duk):
            for i in range(n):
                y = y1 - r - (n - 1) * steg / 2 + (i - 0.5) * steg
                for s in (-1, 1):
                    c.strek([(x + s * w * .42, y + 1.6), (x + s * 0.8, y - 1.6)], 1.8, "#7a7570", spets=False)
        return rita

    def huv(c: Duk):
        """Motorhuven framifrån: grillen, den enda lyktan och framaxeln."""
        c.band([(-20, -19), (20, -19)], 5, "#6b6f70", 1.4)
        c.form([(-8, -34, 1), (8, -34, 1), (6, -16, 1), (-6, -16, 1)], "#6b6f70", 1.4)
        c.form(par([(0, -74), (11, -72.6), (17, -65), (18, -50), (16, -34, 1), (0, -33)]), GRA, 1.8)
        c.form(par([(0, -50), (9, -49.4), (11.4, -46), (11, -37), (0, -36)]), "#6b6f70", 1.3, skugga=0)
        for x in (-7.4, -3.7, 0, 3.7, 7.4):
            c.strek([(x, -48.4), (x, -37.6)], 1.3, "#33302e", spets=False)
        c.form(oval(0, -61, 7.4, 7.4), "#7f8584", 1.5, skugga=0)
        c.form(oval(0, -61, 5.4, 5.4), "halmgult_ljus", 1.1, skugga=0)
        c.strek([(-13.6, -64), (-14.8, -44)], 1.0, opacity=0.5)
        c.strek([(13.6, -64), (14.8, -44)], 1.0, opacity=0.5)

    def bakstam(c: Duk):
        """Bakaxeln och växellådan, med dragkroken."""
        c.band([(-28, -34), (28, -34)], 9, "#6b6f70", 1.6)
        c.form(par([(0, -56), (10, -54), (14, -44), (14, -30), (9, -22), (0, -20)]), GRA, 1.7)
        c.form(oval(0, -38, 7, 7), "#7f8584", 1.3, skugga=0.1)
        for i in range(6):
            a = TAU * i / 6
            c.dot(4.8 * math.cos(a), -38 + 4.8 * math.sin(a), 0.8)
        c.band([(0, -24), (0, -16), (4, -12), (0, -9), (-3.4, -12)], 2.6, "#4f4a46", 1.0)

    def ror(c: Duk):
        c.band([(13, -62), (19, -66), (20, -92), (20, -98)], 5, "#4f4a46", 1.2)

    def huvbak(c: Duk):
        """Motorhuven bakifrån, bortom förarens knän."""
        c.form(par([(0, -84), (11, -82.6), (17, -75), (18, -60), (16, -40, 1), (0, -39)]), morkare(GRA, 0.14), 1.7)

    def ratt(c: Duk):
        c.ink(oval(0, -82, 10.4, 4.4), closed=True, width=4.6, color="blck", opacity=1, amp=0.3)
        c.ink(oval(0, -82, 10.4, 4.4), closed=True, width=2.4, color="#33302e", opacity=1, amp=0.2)

    def skarmar(b):
        def rita(c: Duk):
            for s in (-1, 1):
                c.form([(s * 20, -52), (s * 21, -72), (s * 27, -80 + b), (s * 38, -80 + b), (s * 43, -70), (s * 43.6, -58), (s * 39.6, -62), (s * 36, -71), (s * 28, -71.6), (s * 25, -64), (s * 24.4, -50)], ljusare(GRA, 0.12), 1.7)
        return rita

    def sate(c: Duk):
        c.form([(-14, -86), (-8, -89), (8, -89), (14, -86), (16, -68), (17, -58), (0, -55), (-17, -58), (-16, -68)], "#5e4634", 1.6)
        c.strek([(-10, -83), (0, -85), (10, -83)], 1.0, "#8a6a4c", 0.8)
        c.strek([(-15, -66), (0, -64), (15, -66)], 1.2, opacity=0.7)

    def rok(c: Duk):
        c.form(oval(0, -7, 6, 5), "#d8d2c6", 1.1, skugga=0.12)
        c.form(oval(4, -17, 8, 6.5), "#e0dace", 1.1, skugga=0.12)
        c.form(oval(9, -29, 10, 7.5), "#e8e3d8", 1.0, skugga=0.12)

    def delar(h):
        b = h < 0
        f, r = (7, -9) if not b else (-13, 5)
        d = {"kropp": (None, (0, -30), bakstam if b else huv), "ror": ("kropp", (0, -30), ror), "rok": ("kropp", (20, -99), rok), "huvbak": ("kropp", (0, -30), huvbak if b else None), "sits": ("kropp", (0, -76 if b else -82), None),
             "sate": ("kropp", (0, -30), sate), "ratt": ("kropp", (0, -30 if not b else -36), ratt), "skarm": ("kropp", (0, -30), skarmar(0 if not b else 4))}
        for k, x in (("hjul1", -h * 21), ("hjul3", h * 21)):
            d[k] = (None, (x, f), fronthjul(x, f))
            d["ran" + k[-1]] = (k, (x, f), ran(x, f, 18, 9, 6, 5))
        for k, x in (("hjul2", -h * 33), ("hjul4", h * 33)):
            d[k] = (None, (x, r), storhjul(x, r))
            d["ran" + k[-1]] = (k, (x, r), ran(x, r, 34, 16, 9, 6))
        return d
    return {"fram": (delar(1), ["hjul2", "ran2", "hjul4", "ran4", "skarm", "sate", "barn1", "ratt", "rok", "ror", "kropp", "hjul1", "ran1", "hjul3", "ran3"]),
            "bak": (delar(-1), ["hjul1", "ran1", "hjul3", "ran3", "rok", "ror", "huvbak", "ratt", "barn1", "kropp", "sate", "hjul2", "ran2", "hjul4", "ran4", "skarm"])}


def _bolmar(p: Pose, t: float) -> None:
    q = (t * 3) % 1
    p.skala("rok", 0.55 + 0.55 * q, 0.55 + 0.55 * q)
    p.v["rok"][1], p.v["rok"][2] = 4 * q, -8 * q


def traktor_kor(p: Pose, t: float) -> None:
    _rull(p, ("ran1", "ran3"), 6, 12, t)
    _rull(p, ("ran2", "ran4"), 9, 8, t)
    p.v["kropp"][0] = 1.1 * math.sin(TAU * t * 3)
    p.v["kropp"][2] = 1.1 * math.sin(TAU * t * 6)
    _bolmar(p, t)


def traktor_vilar(p: Pose, t: float) -> None:
    p.v["kropp"][2] = 0.8 * math.sin(TAU * t * 8)
    _bolmar(p, t)


def traktor_rammar(p: Pose, t: float) -> None:
    a = nyckla(t, (0, 0.0), (0.3, -0.5), (0.52, 1.0), (0.66, 0.7), (1, 0.0))
    for k in ("kropp", "hjul1", "hjul2", "hjul3", "hjul4"):
        p.v[k][2] = hall(p) * 13 * a
    for k in ("ran1", "ran2", "ran3", "ran4"):
        p.v[k][2] = hall(p) * 4 * a
    p.v["kropp"][2] -= 3 * max(0, a)
    _bolmar(p, t)


# ---------------------------------------------------------------------------
# Vedkatapulten


VILAR = 0.62        # armen lutar bakåt: så stor del av dess längd syns


def katapult() -> dict:
    def ram(bakifran):
        def rita(c: Duk):
            for s in (-1, 1):
                c.skaft((s * 15, -26), (s * 12, -76), 6.5, TRA)
            c.skaft((-15, -46), (15, -46), 4.6, TRA_MORK)
            c.band([(-16, -74), (16, -74)], 5.4, JARN, 1.3)
            c.band([(-26, -20), (26, -20)], 4.4, TRA_MORK, 1.2)
            c.form([(-21, -33, 1), (21, -33, 1), (21, -21, 1), (-21, -21, 1)], TRA, 1.7, monster=tvarrandigt("#7a5a38", 5, 0.8, 0.5))
            for y in (-40, -43.5):
                c.strek([(-13.6, y), (13.6, y - 0.6)], 1.6, "#d9c38a", spets=False)
            if bakifran:
                # Handtaget de knuffar på
                for s in (-1, 1):
                    c.skaft((s * 17, -24), (s * 19, -44), 4.4, TRA)
                c.skaft((-24, -44), (24, -44), 5, TRA)
            else:
                c.form([(-13, -46, 1), (13, -47, 1), (13, -34, 1), (-13, -33, 1)], "#e8dcc0", 1.3, skugga=0.1)
                for x in (-6, 0, 6):
                    c.strek([(x, -43.6), (x, -36.4)], 1.3)
        return rita

    def arm(c: Duk):
        c.skaft((0, -62), (0, -134), 6.5, "#c49a62")
        c.form([(-10, -132), (-13, -143), (-9, -150), (9, -150), (13, -143), (10, -132), (0, -128)], TRA_MORK, 1.6)

    def sten(c: Duk):
        """Motvikten, en sten i rep."""
        c.form([(-10, -60), (-11, -50), (-5, -43), (6, -43), (11, -51), (9, -60), (0, -63)], "#a29c93", 1.7)
        c.band([(0, -66), (0, -43)], 2.2, "#d9c38a", 0.9)

    def ved(c: Duk):
        """Vedträet ligger tvärs över skeden. Det är ritat högre än det är, för armens lutning trycker ihop det."""
        c.form([(-15, -160, 1), (12, -162, 1), (13, -146, 1), (-14, -144, 1)], TRA_MORK, 1.5, monster=randigt("#5a4028", 5, 0.8, 0.5))
        c.form(oval(13, -154, 3.6, 8), "#e0bd86", 1.1, skugga=0)

    def delar(h):
        b = h < 0
        f, r = (5, -9) if not b else (-11, 3)
        sx, sy = (28, -30) if not b else (24, 13)
        d = {"kropp": (None, (0, -26), ram(b)), "arm": ("kropp", (0, -74), arm), "sten": ("kropp", (0, -74), sten), "verktyg": ("arm", (0, -146), ved),
             "sits1": (None, (-h * sx, sy + 3), None), "sits2": (None, (h * sx, sy), None)}
        for k, x, y1 in (("hjul1", -27, f), ("hjul3", 27, f), ("hjul2", -28, r), ("hjul4", 28, r)):
            d[k] = (None, (x, y1), _trahjul(x, y1, 20))
        return d
    return {"fram": (delar(1), ["barn2", "barn1", "hjul2", "hjul4", "arm", "verktyg", "kropp", "sten", "hjul1", "hjul3"]),
            "bak": (delar(-1), ["hjul1", "hjul3", "sten", "kropp", "arm", "verktyg", "hjul2", "hjul4", "barn2", "barn1"])}


def _armen(p: Pose, a: float) -> None:
    """a: hur långt armen har gått, som från sidan: 0 vilar bakåt, 1 har slagit till framåt."""
    v = math.radians(-60 + 104 * a)
    hojd = math.cos(v) - hall(p) * 0.14 * math.sin(v)
    p.skala("arm", 1, max(0.08, hojd))
    p.skala("sten", 1, 0.7 + 0.3 * math.cos(v))


def katapult_ga(p: Pose, t: float) -> None:
    p.v["kropp"][0] = 1.0 * math.sin(TAU * t)
    p.v["kropp"][2] = -1.0 * abs(math.sin(TAU * t))
    for k, f in (("hjul1", 0), ("hjul3", .5), ("hjul2", .25), ("hjul4", .75)):
        p.v[k][2] = -0.7 * max(0, math.sin(TAU * (t + f)))
    _armen(p, 0.015 * math.sin(TAU * t + 1))


def katapult_vilar(p: Pose, t: float) -> None:
    _armen(p, 0.006 * math.sin(TAU * t))


def katapult_skjuter(p: Pose, t: float) -> None:
    _armen(p, nyckla(t, (0, 0.0), (0.42, -0.12), (0.56, -0.12), (0.8, 1.0), (0.9, 0.86), (1, 0.96)))
    studs = nyckla(t, (0, 0), (0.72, 0), (0.84, 1), (1, 0.15))
    p.v["kropp"][2] = -hall(p) * 4 * studs


def katapult_laddas(p: Pose, t: float) -> None:
    _armen(p, nyckla(t, (0, 0.96), (0.1, 0.96), (0.34, 0.5), (0.42, 0.55), (0.72, 0.0), (0.8, 0.04), (0.88, 0.0)))
    p.v["verktyg"][2] = -26 * nyckla(t, (0.74, 1.0), (0.94, 0.0))


# ---------------------------------------------------------------------------
# Ångpiskan


def angpiska(mattpiska) -> dict:
    def ram(bakifran):
        def rita(c: Duk):
            PLAT = "#5f6064"
            c.band([(-30, -17), (30, -17)], 4.4, TRA_MORK, 1.2)
            c.form([(-28, -32, 1), (28, -32, 1), (28, -21, 1), (-28, -21, 1)], TRA, 1.7, monster=tvarrandigt("#7a5a38", 5, 0.8, 0.5))
            c.form([(-25, -62, 1), (25, -62, 1), (26, -31, 1), (-26, -31, 1)], PLAT, 1.7, skugga=0.3)
            c.form([(-29, -62, 1), (-30, -74), (-23, -91), (0, -99), (23, -91), (30, -74), (29, -62, 1)], KOPPAR, 1.8, skugga=0.34)
            for x in range(-25, 27, 7):
                c.dot(x, -66.4, 1.1, "#7a4426")
            c.strek([(-21, -74), (-15, -87)], 3.0, "#f0c79a", 0.85)
            c.band([(-30, -70), (0, -71.6), (30, -70)], 2.4, "#a4623a", 0.8)
            c.form([(0, -97, 1), (6, -97, 1), (5, -108, 1), (1, -108, 1)], "#d2a546", 1.1)
            c.form(oval(3, -110, 4, 2.6), "#d2a546", 1.0, skugga=0)
            if bakifran:
                # Veden baktill, med ändarna mot oss, och handtaget
                for x, y in ((-19, -37), (-8, -37), (3, -37), (14, -37), (-13.6, -46), (-2.6, -46), (8.4, -46)):
                    c.form(oval(x, y, 5.6, 5.2), "#e0bd86", 1.3, skugga=0.12)
                    c.ink(oval(x, y, 2.6, 2.4), closed=True, width=0.7, opacity=0.6)
                for s in (-1, 1):
                    c.skaft((s * 25, -26), (s * 26, -46), 4.4, TRA)
                c.skaft((-30, -46), (30, -46), 4.6, TRA)
            else:
                # Plåten är lagad, och de två armarna bär axeln med piskorna
                c.form([(-9, -56, 1), (9, -57, 1), (9, -38, 1), (-9, -37, 1)], "#74767a", 1.2, skugga=0.2)
                for x, y in ((-6.4, -53), (6.4, -54), (6.4, -41), (-6.4, -40)):
                    c.dot(x, y, 1)
        return rita

    def axel(c: Duk):
        for s in (-1, 1):
            c.skaft((s * 26, -26), (s * 26, -50), 5, TRA_MORK)
        c.band([(-31, -50), (31, -50)], 4.6, JARN, 1.3)
        for s in (-1, 1):
            c.form(oval(s * 31, -50, 3, 3.6), "#c9a24a", 1.0, skugga=0)

    def skorsten(c: Duk):
        c.form([(-15, -88, 1), (-5, -91, 1), (-5, -128, 1), (-15, -127, 1)], "#7f8488", 1.5, skugga=0.3)
        c.form([(-20, -129, 1), (0, -130, 1), (-10, -139, 1)], "#6b6f73", 1.3)
        for y in (-106, -109):
            c.strek([(-16, y), (-4, y - 1)], 1.2, "#d0a64a", spets=False)

    def anga(c: Duk):
        c.form(lurv(oval(0, 0, 9, 7.4), 0.8, c.rng, ner=0), "#f1ece0", 1.1, skugga=0.14)
        c.form(lurv(oval(-4, -12, 11, 8.6), 0.8, c.rng, ner=0), "#f6f2e8", 1.1, skugga=0.14)

    def delar(h):
        b = h < 0
        f, r = (3, -9) if not b else (-11, 3)
        d = {"kropp": (None, (0, -26), ram(b)), "skorsten": ("kropp", (0, -26), skorsten), "rok": ("kropp", (-10, -141), anga), "axel": ("kropp", (0, -26 if not b else -20), axel),
             "sits1": (None, (-h * 19, -26 if not b else 15), None), "sits2": ("kropp", (h * 15, -38 if not b else -28), None)}
        for i, x in ((1, -13), (2, -13), (3, 13), (4, 13)):
            d[f"piska{i}"] = ("kropp", (x, -50), lambda c, x=x: _flyttad(c, x, -50, mattpiska))
        for k, x, y1 in (("hjul1", -34, f), ("hjul3", 34, f), ("hjul2", -34, r), ("hjul4", 34, r)):
            d[k] = (None, (x, y1), _trahjul(x, y1, 17))
        return d
    piskor = ["piska1", "piska2", "piska3", "piska4"]
    return {"fram": (delar(1), ["rok", "skorsten", "barn1", "barn2", "hjul2", "hjul4", "kropp", "hjul1", "hjul3", "axel", *piskor]),
            "bak": (delar(-1), [*piskor, "axel", "hjul1", "hjul3", "rok", "skorsten", "kropp", "hjul2", "hjul4", "barn2", "barn1"])}


def _flyttad(c: Duk, x, y, rita) -> None:
    with c.group(f"translate({x} {y})"):
        rita(c, 46)


def _piskar(p: Pose, t: float, varv: float) -> None:
    """Två par piskor på samma axel, ett kvarts varv från varandra. Vi ser dem uppifrån och ner: långa när de står rakt upp."""
    for i, f in ((1, 0), (2, .5), (3, .25), (4, .75)):
        v = math.cos(TAU * (varv * t + f))
        p.skala(f"piska{i}", 1, v if abs(v) > 0.06 else 0.06)


def _anga(p: Pose, t: float, svaj: float) -> None:
    p.v["kropp"][0] = svaj * math.sin(TAU * t * 2)
    p.v["kropp"][2] = -0.8 * abs(math.sin(TAU * t * 3))
    q = (t * 2) % 1
    p.skala("rok", 0.5 + 0.6 * q, 0.5 + 0.6 * q)
    p.v["rok"][1], p.v["rok"][2] = -3 * q, -11 * q


def angpiska_ga(p: Pose, t: float) -> None:
    _piskar(p, t, 0.5)
    _anga(p, t, 0.8)
    for k, f in (("hjul1", 0), ("hjul3", .5), ("hjul2", .25), ("hjul4", .75)):
        p.v[k][2] = -0.7 * max(0, math.sin(TAU * (t + f)))


def angpiska_vilar(p: Pose, t: float) -> None:
    _piskar(p, t, 0.5)
    _anga(p, t, 0.4)


def angpiska_slar(p: Pose, t: float) -> None:
    _piskar(p, t, 2)
    _anga(p, t, 1.8)
    a = nyckla(t, (0, 0.0), (0.2, -0.4), (0.45, 1.0), (0.7, 0.8), (1, 0.0))
    for k in ("kropp", "hjul1", "hjul2", "hjul3", "hjul4"):
        p.v[k][2] += hall(p) * 11 * a


# ---------------------------------------------------------------------------
# Höskrindan


def skrinda(blomma) -> dict:
    BRUN, MAN, SKAGG, LADER = "#85583c", "#3a2c24", "#d9c8a6", "#4a3020"

    def hastkropp(b):
        def rita(c: Duk):
            if b:
                # Länden, med svansen i mitten som egen del
                c.form(par([(0, -116), (12, -114), (21, -104), (23, -88), (19, -70), (12, -62), (0, -61)]), BRUN, 1.9, skugga=0.3)
                c.strek([(0, -108), (0.6, -84)], 1.0, opacity=0.45)
                c.band([(-20, -98), (-8, -106), (0, -107), (8, -106), (20, -98)], 3.0, LADER, 1.0)
                return
            c.form(par([(0, -114), (13, -112), (20, -102), (22, -84), (17, -68), (0, -60)]), BRUN, 1.9, skugga=0.3)
            c.strek([(-1, -80), (0, -68)], 1.0, opacity=0.45)
        return rita

    def bakdel(c: Duk):
        c.form(par([(0, -120), (14, -118), (23, -106), (25, -88), (20, -70), (0, -64)]), morkare(BRUN, 0.2), 1.8, skugga=0.2)

    def bogtra(c: Duk):
        q = oval(0, -93, 16.4, 21, n=26)
        c.ink(q, closed=True, width=9.4, color="blck", opacity=1, amp=0.4)
        c.ink(q, closed=True, width=6.2, color="#8a5a34", opacity=1, amp=0.3)
        for x, y in ((-6, -115.6), (0, -117.6), (6, -115.6)):
            c.form(oval(x, y, 2.9, 2.9), "#d2a546", 0.9, skugga=0)

    def huvud(c: Duk):
        # Halsen, ansiktet med bläsen, mulen och tränset
        c.form(par([(0, -140), (8.6, -134), (12.4, -110), (12.6, -92), (0, -84)]), BRUN, 1.7)
        q = c.form(par([(0, -153), (7.4, -151), (10.6, -141), (8.8, -126), (6.8, -114), (0, -106)]), BRUN, 1.9, skugga=0.2)
        with c.klipp(q):
            c.yta(par([(0, -150), (3.4, -144), (2.4, -130), (3.6, -118), (0, -116)]), "#f1e9da")
        c.kontur(q, 1.6)
        c.form(par([(0, -120.6), (6.6, -119), (8.8, -112), (6, -104.6), (0, -103)]), "#c9a08a", 1.4, skugga=0.1)
        for s in (-1, 1):
            c.form(oval(s * 4, -112.4, 1.3, 2.1), "blck", 0.3, skugga=0)
            c.form(oval(s * 7.6, -138, 2.6, 3.1), "#ffffff", 0.9, skugga=0)
            c.dot(s * 7.8, -137.4, 1.8)
            c.strek([(s * 4.6, -141), (s * 7.8, -142.6), (s * 11, -140)], 1.4)
            c.band([(s * 9.6, -146), (s * 8.4, -126), (s * 7.2, -120)], 2.2, LADER, 0.9)
        c.band([(-7.6, -122.6), (0, -121), (7.6, -122.6)], 2.4, LADER, 0.9)
        c.strek([(-3.6, -107), (0, -106), (3.6, -107)], 1.0)
        # Luggen
        c.form(lurv([(-6, -153), (6, -153), (4, -144), (0, -138), (-4, -144)], 3.0, c.rng, tat=4, ner=0.9), MAN, 1.2, skugga=0.1)

    def nacke(c: Duk):
        c.form(par([(0, -152), (7, -150), (9.4, -138), (12, -112), (0, -102)]), BRUN, 1.7)
        c.form(lurv([(-4, -153), (4, -153), (6, -132), (5, -108), (0, -102), (-5, -108), (-6, -132)], 3.6, c.rng, tat=4.6, ner=0.9), MAN, 1.4, skugga=0.1)

    def hatt(c: Duk):
        for s in (-1, 1):
            c.form([(s * 5, -154), (s * 9.6, -168, 1), (s * 13, -153)], BRUN, 1.3)
        c.form([(-21, -148), (-12, -155), (0, -157), (12, -155), (21, -148), (11, -147), (0, -145.6), (-11, -147)], "halmgult", 1.5, monster=randigt("#a27a2c", 4.2, 0.7, 0.6), skugga=0.18)
        c.form([(-9.6, -153.6, 1), (-9, -163), (0, -168.6), (9, -163), (9.6, -153.6, 1), (0, -152)], "halmgult", 1.5, monster=tvarrandigt("#a27a2c", 3.4, 0.7, 0.6), skugga=0.2)
        c.band([(-9.6, -156), (0, -154.6), (9.6, -156)], 3.4, "#3f66a0", 0.9)

    def svans(c: Duk):
        c.form(lurv([(-4, -106), (4, -106), (7, -86), (7, -62), (2, -44), (-3, -44), (-7, -62), (-6, -86)], 3.2, c.rng, tat=5, ner=0.9), MAN, 1.5, skugga=0.12)

    def ben(x, y1, farg, bindel=False):
        def rita(c: Duk):
            c.lem(x, -78 + y1, y1 - 36, 15, 11.4, farg, topp=False, skugga=0.24)
            if bindel:
                c.form([(x - 8, -62 + y1, 1), (x + 8, -63 + y1, 1), (x + 7.4, -51 + y1, 1), (x - 7.4, -50 + y1, 1)], "#f4efe2", 1.3, skugga=0.18)
                c.strek([(x - 7.6, -56 + y1), (x + 7.6, -57 + y1)], 3.2, "#3f66a0", spets=False)
            c.lem(x, y1 - 37, y1 - 10, 11.4, 10.4, farg, topp=False, skugga=0.18)
            c.form([(x - 6.6, y1 - 9, 1), (x + 6.6, y1 - 9, 1), (x + 8.4, y1, 1), (x - 8.4, y1, 1)], "#3f342b", 1.5, skugga=0.1)
            c.form(lurv([(x - 6.6, y1 - 18), (x + 6.6, y1 - 18), (x + 8.8, y1 - 5), (x, y1 - 3.4), (x - 8.8, y1 - 5)], 2.6, c.rng, tat=3.4, ner=1.0), SKAGG, 1.1, skugga=0.12)
        return rita

    def flak(b):
        def rita(c: Duk):
            c.band([(-38, -23), (38, -23)], 5, TRA_MORK, 1.3)
            c.form([(-38, -47, 1), (38, -47, 1), (38, -36, 1), (-38, -36, 1)], TRA_MORK, 1.7, monster=tvarrandigt("#5a4028", 4, 0.8, 0.5))
            if b:
                # Bakljuset är en röd trasa, som på alla lass
                c.form([(19, -38, 1), (30, -38, 1), (29, -22, 1), (24.6, -26, 1), (20, -21, 1)], "#b8402f", 1.2)
        return rita

    def hack(c: Duk):
        """Häcken: spjälor som lutar utåt på sidorna, och två rakt mot oss."""
        for x in (-38, -13, 13, 38):
            c.skaft((x, -44), (x * 1.32, -87), 4.0, "#b9a27e")
        c.skaft((-53, -84), (53, -86), 4.6, "#c4ad88")
        c.skaft((-46, -64), (46, -65), 4.0, "#c4ad88")

    def ho(y0, y1, ton=0.0, w=48):
        def rita(c: Duk):
            topp = [(-w, y0 + 18), (-w * .8, y0 + 5), (-w * .45, y0 - 3), (0, y0 - 6), (w * .45, y0 - 2), (w * .8, y0 + 6), (w, y0 + 19)]
            c.form(lurv([*topp, (w * .9, y1), (0, y1 + 3), (-w * .9, y1)], 4.4, c.rng, tat=5, ner=0.3), ljusare(HO, ton) if ton else HO, 1.6, skugga=0.22)
            for _ in range(28):
                x, y = c.rng.uniform(-w * .84, w * .84), c.rng.uniform(y0 + 9, y1 - 2)
                v = c.rng.uniform(-.7, .7)
                c.strek([(x, y), (x + 9 * math.cos(v), y + 9 * math.sin(v) - 2)], 0.8, "#8f7430", 0.75)
            for x, y, f in ((-w * .6, y0 + 16, "#5b7fb8"), (w * .3, y0 + 12, "#f7f1e2"), (w * .7, y0 + 24, "#c8405a")):
                blomma(c, x, y, f, 1.9)
        return rita

    def tom(b):
        """Tömmarna mellan betslet och kuskens händer."""
        def rita(c: Duk):
            for s in (-1, 1):
                c.strek([(s * 8, -118), (s * 14, -138), (11 + s * 8, -168)] if not b else [(s * 9, -132), (s * 13, -122), (-11 + s * 6, -108)], 1.6, LADER, spets=False)
        return rita

    def skaklar(c: Duk):
        for s in (-1, 1):
            c.band([(s * 30, -58), (s * 25, -66), (s * 23, -76)], 4.4, TRA, 1.2)

    HAST, VAGN = 22, -30            # hästen närmast, framifrån

    def delar(h):
        b = h < 0
        hy, vy = (HAST, VAGN) if not b else (-26, 20)

        def ned(rita, dy):
            def r(c: Duk):
                with c.group(f"translate(0 {dy})"):
                    rita(c)
            return r
        d = {"vagn": (None, (0, vy - 42), ned(flak(b), vy)), "ho_bak": ("vagn", (0, vy - 50), ned(ho(-114, -46, 0.12), vy)), "ho_fram": ("vagn", (0, vy - 50), ned(ho(-96, -44), vy)),
             "hack": ("vagn", (0, vy - 44), ned(hack, vy)),
             "sits1": ("vagn", (-h * 21, vy - 58), None), "sits2": ("vagn", (h * 19, vy - 55), None), "sits3": ("vagn", (h * 11, vy - (80 if not b else 92)), None),
             "hast": (None, (0, hy - 80), ned(hastkropp(b), hy)), "huvud": ("hast", (0, hy - 98), ned(nacke if b else huvud, hy)), "hatt": ("huvud", (0, hy - 152), ned(hatt, hy)),
             "tom": ("hast", (0, hy - 118), ned(tom(b), hy)), "bogtra": ("hast", (0, hy - 90), None if b else ned(bogtra, hy)), "skaklar": ("hast", (0, hy - 70), ned(skaklar, hy)),
             "bakdel": ("hast", (0, hy - 90), None if b else ned(bakdel, hy)), "svans": ("hast", (0, hy - 104), ned(svans, hy) if b else None)}
        for k, x, bak in (("ben1", -11, 0), ("ben2", 11, 0), ("ben3", -14, 1), ("ben4", 14, 1)):
            nara = bool(bak) == b
            y1 = 0 if nara else -11
            d[k] = ("hast", (h * x, hy - 74), ned(ben(h * x, y1, BRUN if nara else morkare(BRUN, 0.28), bindel=k == "ben1"), hy))
        for k, x, y1 in (("hjul1", -41, 0), ("hjul3", 41, 0), ("hjul2", -41, -12), ("hjul4", 41, -12)):
            d[k] = (None, (x, vy + y1), _trahjul(x, vy + y1, 23))
        return d
    vagnen = ["hjul2", "hjul4", "ho_bak", "barn1", "barn2", "ho_fram", "vagn", "hack"]
    return {"fram": (delar(1), [*vagnen, "hjul1", "hjul3", "barn3", "skaklar", "ben3", "ben4", "bakdel", "ben1", "ben2", "hast", "bogtra", "tom", "huvud", "hatt"]),
            "bak": (delar(-1), ["huvud", "hatt", "ben1", "ben2", "ben3", "ben4", "hast", "svans", "skaklar", "tom", "barn3", *vagnen, "hjul1", "hjul3"])}


def skrinda_ga(p: Pose, t: float) -> None:
    for k, f0 in SKRITT.items():
        f = TAU * (t + f0)
        sving = max(0.0, -math.sin(f))
        fot(p, k, 0.1 * math.cos(f), 0.16 * sving, -1.6)
    over = math.sin(TAU * (t + SKRITT["ben1"]))
    p.v["hast"][0], p.v["hast"][1] = 1.0 * over, 1.4 * over
    p.lagg("huvud", -1.4 * over, 0, 1.8 * math.sin(TAU * t * 2 + 1))
    p.lagg("hatt", 2 * math.sin(TAU * t * 2 + 2))
    p.lagg("svans", 7 * math.sin(TAU * t))
    p.v["vagn"][0] = 1.1 * math.sin(TAU * t + 0.6)
    p.v["vagn"][2] = -0.9 * abs(math.sin(TAU * t * 2))
    for k, f in (("hjul1", 0), ("hjul3", .5), ("hjul2", .25), ("hjul4", .75)):
        p.v[k][2] = -0.8 * max(0, math.sin(TAU * (t + f)))


def skrinda_vilar(p: Pose, t: float) -> None:
    titt = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.62, 1), (0.72, 0))
    p.lagg("huvud", 4 * titt, 2 * titt, 3 * titt)
    p.lagg("hatt", 2 * titt)
    p.lagg("svans", 11 * max(0, math.sin(TAU * t * 3)))
    fot(p, "ben4", 0, 0.05, 2)


def skrinda_skjuter(p: Pose, t: float) -> None:
    small = nyckla(t, (0, 0.0), (0.56, 0.0), (0.66, 1.0), (1, 0.0))
    p.v["vagn"][2] = -2 * small
    p.lagg("huvud", 0, 0, -4 * small)
    p.lagg("hatt", -8 * small)
    p.lagg("svans", 16 * small)


SKUGGA = {"cykelkaren": (50, 34, -4), "traktorn": (104, 46, -4), "vedkatapulten": (92, 52, -6), "angpiskan": (98, 56, -6), "hoskrindan": (122, 84, -14)}
