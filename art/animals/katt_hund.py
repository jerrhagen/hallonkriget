"""
Sixten, Major och vakthunden framifrån och bakifrån. Från sidan står de i djur.py, och när de sitter eller ligger i
sixten_major.py.

Benen: ben1 och ben2 fram, ben3 och ben4 bak, i ett stycke var. Kroppen är två delar, bogen och höften, så att bakdelen kan
vicka mot resten. Svansen är två, så att den kan slingra sig.
"""
from __future__ import annotations

import math

from animals.sixten_major import GRA, HALSDUK, RAND, VIT, ansikte, blick, flyttad
from animals.vyer import SKRITT, TAU, Rakt, beta, fot, gang, hall, haller, par, sprang, sta, storre
from people.docka import Pose
from people.dockstil import Duk, morkare, oval
from people.rorelser import nyckla

GRA_BORT = morkare("#9a958b", 0.22)
ANSIKTE = 0.76       # Sixtens huvud mot det han har när han sitter vänd mot oss


def _rand(c: Duk, *streck, bredd=2.4):
    for s in streck:
        c.strek(list(s), bredd, RAND, 0.9)


# ---------------------------------------------------------------------------
# Sixten


def _kattben(x: float, y0: float, y1: float, farg: str, s=1.0, hal=False):
    """Ett ben rakt framifrån, med tassen mot oss. hal: bakifrån, då syns trampdynan i stället för tårna."""
    def rita(c: Duk):
        c.lem(x, y0, y1 - 9, 8.6 * s, 6.4 * s, farg, ink=1.35, topp=False, skugga=0.14)
        c.lem(x, y1 - 10, y1 - 3, 6.6 * s, 6.0 * s, VIT, ink=1.25, topp=False, skugga=0.08)
        if hal:
            c.form([(x - 3.3 * s, y1 - 4), (x + 3.3 * s, y1 - 4), (x + 3.7 * s, y1 - 0.4), (x, y1 + 0.3), (x - 3.7 * s, y1 - 0.4)], VIT, 1.2, skugga=0.12)
            return
        c.form([(x - 3.6 * s, y1 - 4.4), (x, y1 - 5.6), (x + 3.6 * s, y1 - 4.4), (x + 4.9 * s, y1 - 0.8), (x, y1 + 0.7), (x - 4.9 * s, y1 - 0.8)], VIT, 1.25, skugga=0.1)
        for d in (-1.5, 1.5):
            c.strek([(x + d * s, y1 - 2.6), (x + d * s * 1.1, y1 - 0.2)], 0.8, spets=False)
    return rita


def _kattsvans(x: float, y: float, dit: float):
    """Rakt upp, med en krok i toppen. Två delar."""
    def nedre(c: Duk):
        c.band([(x, y), (x + dit * 1.2, y - 9), (x + dit * 1.4, y - 19)], 5.2, GRA, 1.3, rund=True)
        for d in (5, 12):
            c.strek([(x + dit - 2.8, y - d + 0.8), (x + dit + 2.8, y - d - 0.8)], 2.0, RAND, spets=False)

    def ovre(c: Duk):
        c.band([(x + dit * 1.4, y - 19), (x + dit * 1.2, y - 28), (x - dit * 1.2, y - 35)], 5.0, GRA, 1.3, rund=True)
        for d in (22, 29):
            c.strek([(x + dit * 1.2 - 2.8, y - d + 0.6), (x + dit * 1.2 + 2.8, y - d - 0.8)], 2.0, RAND, spets=False)
    return nedre, ovre


def _katt_fram():
    k = ANSIKTE

    def hoft(c):
        q = c.form(par([(0, -46), (8.6, -44), (13.8, -34), (13.4, -24), (8, -18), (0, -17)]), GRA_BORT, 1.5)
        with c.klipp(q):
            _rand(c, [(-15, -34), (-9, -33)], [(15, -34), (9, -33)], [(-15, -27), (-9, -27)], [(15, -27), (9, -27)])

    def bog(c):
        q = c.form(par([(0, -42), (7, -39), (10.6, -31), (10.8, -23), (7.4, -16.5), (0, -15)]), GRA, 1.5)
        with c.klipp(q):
            _rand(c, [(-12, -29), (-7.4, -28)], [(12, -29), (7.4, -28)], [(-12, -23), (-8, -22.4)], [(12, -23), (8, -22.4)])
            c.yta([(-4.6, -40), (4.6, -40), (4.4, -22), (0, -17), (-4.4, -22)], VIT)
        c.ink(q, closed=True, width=1.3, amp=0.4)

    def duk(c):
        c.form([(-11, -36.6), (0, -31), (11, -36.6), (11, -31), (0, -25.6), (-11, -31)], HALSDUK, 1.3)
        c.form([(1, -29), (6.4, -30), (7.4, -17.6), (2, -16.8)], HALSDUK, 1.2)

    def huvud(c):
        ansikte(c, k)
        blick(c, k)

    ner, upp = _kattsvans(0, -42, 1.6)
    d = {"kropp": (None, (0, -26), bog), "hoft": ("kropp", (0, -30), hoft),
         "ben3": ("hoft", (-7.6, -28), _kattben(-7.6, -28, -5, GRA_BORT, 0.92)), "ben4": ("hoft", (7.6, -28), _kattben(7.6, -28, -5, GRA_BORT, 0.92)),
         "ben1": ("kropp", (-5.2, -25), _kattben(-5.2, -25, 0, GRA)), "ben2": ("kropp", (5.2, -25), _kattben(5.2, -25, 0, GRA)),
         "duk": ("kropp", (0, -33), duk), "huvud": ("kropp", (0, -33), flyttad(huvud, 0, -33)),
         "svans": ("hoft", (0, -42), ner), "tipp": ("svans", (2.2, -61), upp), "vara": ("huvud", (0, -34), None)}
    return d, ["svans", "tipp", "ben3", "ben4", "hoft", "ben1", "ben2", "kropp", "duk", "huvud", "vara"]


def _katt_bak():
    k = ANSIKTE

    def huvud(c):
        for s in (-1, 1):
            c.form(storre([(s * 17, -20), (s * 17, -38, 1), (s * 5, -28)], k), morkare("#9a958b", 0.1), 1.4, skugga=0.1)
        q = c.form(storre([(0, -30), (12, -28), (18.4, -18), (16.6, -7), (8, -1), (0, 0), (-8, -1), (-16.6, -7), (-18.4, -18), (-12, -28)], k), GRA, 1.6, skugga=0.16)
        with c.klipp(q):
            _rand(c, *(storre(r, k) for r in ([(0, -31), (0, -14)], [(-6, -30), (-5, -17)], [(6, -30), (5, -17)], [(-20, -15), (-13, -13)], [(20, -15), (13, -13)])), bredd=2.1)

    def duk(c):
        c.form([(-10.6, -44), (0, -41), (10.6, -44), (11, -38.6), (0, -35.4), (-11, -38.6)], HALSDUK, 1.3)

    def bog(c):
        c.form(par([(0, -44), (8, -42), (10.6, -34), (10, -24), (0, -20)]), GRA_BORT, 1.4)

    def hoft(c):
        q = c.form(par([(0, -40.6), (7, -39), (11.4, -31), (13, -21), (10, -13), (4, -10.6), (0, -11.4)]), GRA, 1.5)
        with c.klipp(q):
            _rand(c, [(-14, -33), (-8.4, -35), (-5, -39)], [(14, -33), (8.4, -35), (5, -39)], [(-15, -26.5), (-9, -28), (-4.4, -31.6)], [(15, -26.5), (9, -28), (4.4, -31.6)],
                  [(-15, -20), (-10, -21.4), (-6.4, -24)], [(15, -20), (10, -21.4), (6.4, -24)])

    def bakben(x):
        s = 1 if x > 0 else -1

        def rita(c):
            q = c.form([(x - s * 3.6, -26), (x + s * 5, -24), (x + s * 6.2, -15), (x + s * 3.6, -8.4), (x - s * 3.2, -8.4), (x - s * 5, -16)], GRA, 1.35, skugga=0.16)
            with c.klipp(q):
                _rand(c, [(x + s * 7, -19), (x + s * 2, -18)], [(x + s * 7, -13.6), (x + s * 2, -13)], bredd=2.0)
            c.lem(x, -10, -3, 6.6, 5.8, VIT, ink=1.25, topp=False, skugga=0.08)
            c.form([(x - 3.4, -4), (x + 3.4, -4), (x + 3.9, -0.4), (x, 0.4), (x - 3.9, -0.4)], VIT, 1.2, skugga=0.12)
        return rita

    ner, upp = _kattsvans(0, -34, -1.6)
    d = {"kropp": (None, (0, -26), bog), "hoft": ("kropp", (0, -28), hoft),
         "ben1": ("kropp", (5, -28), _kattben(5, -28, -5, GRA_BORT, 0.92, hal=True)), "ben2": ("kropp", (-5, -28), _kattben(-5, -28, -5, GRA_BORT, 0.92, hal=True)),
         "ben3": ("hoft", (6.8, -23), bakben(6.8)), "ben4": ("hoft", (-6.8, -23), bakben(-6.8)),
         "duk": ("kropp", (0, -40), duk), "huvud": ("kropp", (0, -37), flyttad(huvud, 0, -37)),
         "svans": ("hoft", (0, -34), ner), "tipp": ("svans", (-2.2, -53), upp), "vara": ("huvud", (0, -36), None)}
    return d, ["vara", "huvud", "duk", "ben1", "ben2", "kropp", "ben3", "ben4", "hoft", "svans", "tipp"]


def katten() -> Rakt:
    return Rakt({"fram": _katt_fram(), "bak": _katt_bak()}, (40, 16, -2))


def _slingrar(upp=0.0, s=6.0, langd=1.0, fart=1):
    """Svansen rakt upp och krokig i toppen, med en liten gung efter bakdelen. langd: mindre än 1 när den pekar från oss, under noll mot oss."""
    def rita(p: Pose, t: float):
        a = TAU * t * fart
        p.vrid("svans", upp + s * math.sin(a))
        p.vrid("tipp", 1.8 * s * math.sin(a - 1.0))
        p.skala("svans", 1, langd)
    return rita


def _tryckt(ned: float, huvud: float, steg=0.0, lyft=0.0):
    """Magen i gräset: kroppen ner, benen vikta och huvudet lågt. steg över noll smyger framåt, ett ben i taget."""
    def rita(p: Pose, t: float):
        p.lagg("kropp", 0, 0, ned)
        for k, f0 in SKRITT.items():
            f = TAU * (t + f0)
            sving = max(0.0, -math.sin(f)) if steg else 0.0
            fot(p, k, steg * math.cos(f) if steg else 0.0, ned / 24 + lyft * sving, 9 if k in ("ben3", "ben4") else 3)
        p.lagg("huvud", 0, 0, huvud)
    return rita


def kattens(ror: dict) -> None:
    """Sixtens rörelser framifrån och bakifrån, ihop med dem från sidan."""
    def smyger(p, t):
        _tryckt(9, 6, 0.15, 0.2)(p, t)
        s = math.sin(TAU * t)
        p.lagg("hoft", 0, 1.5 * s, -1.5)
        p.lagg("huvud", 0, -0.8 * s, 0)
        _slingrar(0, 9, 0.42 if p.vy == "fram" else -0.55)(p, t)

    def hukar(p, t):
        """Bakdelen vickar innan han sätter av, men det blir inget."""
        _tryckt(9, 7)(p, t)
        vick = nyckla(t, (0, 0), (0.5, 0), (0.54, 1), (0.74, 1), (0.8, 0))
        p.lagg("hoft", 3 * vick * math.sin(TAU * t * 14), 2.2 * vick * math.sin(TAU * t * 14), -3)
        _slingrar(0, 26, 0.5 if p.vy == "fram" else -0.6, 3)(p, t)

    rakt = {"ga": gang(0.15, 0.24, 1.8, 1.3, 0.8, inat=5, rump=4, nick=0.6, mer=_slingrar(0, 5)),
            "lunka": gang(0.2, 0.34, 2.0, 1.2, 2.6, inat=4, rump=4, nick=1.0, mer=_slingrar(0, 7)),
            "spring": sprang(0.3, 7, 0.4, 0.06, mer=lambda p, t: _slingrar(0, 7, 0.4 if p.vy == "fram" else -0.5)(p, t)),
            "smyg": smyger, "huka": hukar, "vila": sta(1.0, 0.6, mer=_slingrar(0, 7, 1, 2))}
    for k, r in rakt.items():
        ror[k].rita = haller(ror[k].rita, r)


# ---------------------------------------------------------------------------
# Hundarna. Major har hängande öron och släta sidor; vakthunden står med öronen i vädret, är lurvig och har en länk om halsen.


def _hundben(x: float, y0: float, y1: float, farg: str, tass: str, s=1.0, lurvig=False):
    def rita(c: Duk):
        c.lem(x, y0, y1 - 15, 11.4 * s, 9.2 * s, farg, ink=1.5, topp=False, skugga=0.14)
        c.lem(x, y1 - 17, y1 - 3, 9.0 * s, 7.8 * s, tass, ink=1.4, topp=False, skugga=0.1)
        if lurvig:
            c.strek([(x - 2, y1 - 24), (x - 3, y1 - 19)], 0.9, opacity=0.6)
        c.form([(x - 4.6 * s, y1 - 5.4), (x, y1 - 6.8), (x + 4.6 * s, y1 - 5.4), (x + 6 * s, y1 - 1), (x, y1 + 0.8), (x - 6 * s, y1 - 1)], tass, 1.4, skugga=0.1)
        for d in (-1.9, 1.9):
            c.strek([(x + d * s, y1 - 3.2), (x + d * s * 1.1, y1 - 0.2)], 0.9, spets=False)
    return rita


def _hundsvans(x: float, y: float, farg: str, lurvig: bool, k=1.0):
    def rita(c: Duk):
        if lurvig:
            c.form([(x - 4, y + 2), (x - 6.4, y - 9 * k), (x - 5, y - 20 * k), (x + 1, y - 27 * k), (x + 6, y - 19 * k), (x + 6.4, y - 8 * k), (x + 4, y + 2)], farg, 1.5)
            c.strek([(x - 2, y - 8), (x - 1, y - 16)], 0.9, opacity=0.6)
            c.strek([(x + 2.4, y - 6), (x + 3, y - 13)], 0.9, opacity=0.6)
        else:
            c.form([(x - 4, y + 2), (x - 4.4, y - 9 * k), (x - 2.4, y - 20 * k), (x + 0.6, y - 27.4 * k), (x + 2.6, y - 19 * k), (x + 4.4, y - 8 * k), (x + 4, y + 2)], farg, 1.5)
    return rita


def _lurv(c: Duk, *punkter):
    for x, y in punkter:
        c.strek([(x, y), (x - 1.6, y + 5)], 0.9, opacity=0.6)


def _hund_fram(farg, mork, vit, halsband, sta=False, kedja=False, lurvig=False):
    bort = morkare(farg, 0.22)
    tass = farg if lurvig else vit

    def hoft(c):
        c.form(par([(0, -56), (10, -54), (15.4, -45), (15, -33), (9, -26), (0, -25)]), bort, 1.6)

    def bog(c):
        q = c.form(par([(0, -54), (9, -51), (13.6, -41), (13.4, -31), (9, -23), (0, -21)]), farg, 1.7)
        with c.klipp(q):
            c.yta([(-7, -54), (7, -54), (7.6, -34), (0, -25), (-7.6, -34)], vit)
            if lurvig:
                _lurv(c, (-10, -44), (11, -44), (-9, -36), (10.6, -35))
        c.ink(q, closed=True, width=1.5, amp=0.4)
        if lurvig:
            c.strek([(-3, -35), (-1, -30.6), (0.6, -34), (3, -30)], 0.9, opacity=0.6)

    def band(c):
        c.band([(-10.6, -49), (0, -44.6), (10.6, -49)], 4.6, halsband, 1.1)
        if kedja:
            for i in range(3):
                c.ink(oval(1.6 + i * 1.4, -40 + i * 5.6, 2.0, 3.3, 0.2), closed=True, width=1.4)
        else:
            c.form(oval(0, -41.4, 3.8, 4.0), "#e0b84a", 1.1, skugga=0)
            c.strek([(-1.6, -40), (1.6, -40)], 0.8, spets=False)

    def huvud(c):
        if sta:
            for s in (-1, 1):
                c.form([(s * 11.6, -66), (s * 12.6, -84, 1), (s * 2.6, -74)], mork, 1.5)
        q = c.form(par([(0, -75), (8, -73.6), (13, -67), (12.6, -59), (8.6, -53), (0, -50)]), farg, 1.7)
        with c.klipp(q):
            c.yta([(-1.8, -76), (1.8, -76), (2.8, -64), (-2.8, -64)], vit)
            if lurvig:
                _lurv(c, (-8, -73), (9, -73), (-10, -62), (11, -62))
        c.ink(q, closed=True, width=1.5, amp=0.4)
        for s in (-1, 1):
            c.dot(s * 6.2, -65, 2.1)
            c.dot(s * 6.2 + 0.8, -65.8, 0.65, "#ffffff")
            c.strek([(s * 2.8, -69), (s * 6.4, -70.8), (s * 10, -68.8)], 2.0, mork)
        if not sta:
            for s in (-1, 1):
                c.form([(s * 9, -73.6), (s * 14.6, -72), (s * 17.4, -62), (s * 16.6, -52), (s * 12.4, -49.6), (s * 10.4, -56), (s * 10.6, -66)], mork, 1.5)

    def kaft(c):
        c.form([(-6, -53), (6, -53), (5.4, -45), (0, -42), (-5.4, -45)], "#8a3a30", 1.3, skugga=0)
        c.form([(-3, -50), (3, -50), (2.8, -44.6), (0, -43.4), (-2.8, -44.6)], "hud_rod", 0.6, skugga=0)

    def nos(c):
        """Nosen sitter för sig, så att den kan höjas när han gapar."""
        c.form([(0, -65), (5.4, -63), (9.4, -57), (8, -51.4), (0, -49), (-8, -51.4), (-9.4, -57), (-5.4, -63)], vit, 1.4, skugga=0.12)
        c.form([(-4, -64.6), (4, -64.6), (2.8, -60.6), (0, -59.2), (-2.8, -60.6)], "nos", 1.1, skugga=0)
        c.strek([(0, -59), (0, -55)], 1.1)
        c.strek([(-5.6, -54.6), (-2.6, -53), (0, -55), (2.6, -53), (5.6, -54.6)], 1.1)

    d = {"kropp": (None, (0, -36), bog), "hoft": ("kropp", (0, -40), hoft),
         "ben3": ("hoft", (-9.6, -38), _hundben(-9.6, -38, -7, bort, tass if not lurvig else bort, 0.92, lurvig)), "ben4": ("hoft", (9.6, -38), _hundben(9.6, -38, -7, bort, tass if not lurvig else bort, 0.92, lurvig)),
         "ben1": ("kropp", (-6.8, -34), _hundben(-6.8, -34, 0, farg, tass, 1, lurvig)), "ben2": ("kropp", (6.8, -34), _hundben(6.8, -34, 0, farg, tass, 1, lurvig)),
         "halsband": ("kropp", (0, -46), band), "huvud": ("kropp", (0, -48), huvud), "kaft": ("huvud", (0, -52), kaft), "nos": ("huvud", (0, -56), nos),
         "svans": ("hoft", (0, -53), _hundsvans(0, -53, farg, lurvig, 1.12))}
    return d, ["svans", "ben3", "ben4", "hoft", "ben1", "ben2", "kropp", "halsband", "huvud", "kaft", "nos"]


def _hund_bak(farg, mork, vit, halsband, sta=False, kedja=False, lurvig=False):
    bort = morkare(farg, 0.22)
    tass = farg if lurvig else vit

    def huvud(c):
        if sta:
            for s in (-1, 1):
                c.form([(s * 11.4, -68), (s * 12, -86, 1), (s * 2.4, -76)], mork, 1.5)
        q = c.form(par([(0, -77), (8, -75.6), (12.6, -69), (12, -60), (8, -54), (0, -52)]), farg, 1.7)
        if lurvig:
            with c.klipp(q):
                _lurv(c, (-6, -72), (1, -74), (7, -71), (-3, -65), (4, -64))
        if not sta:
            for s in (-1, 1):
                c.form([(s * 8, -75.4), (s * 14, -74), (s * 17.4, -64), (s * 16.6, -54), (s * 12.6, -52), (s * 10.4, -58), (s * 9.6, -68)], mork, 1.5)

    def band(c):
        c.band([(-10, -55), (0, -52.6), (10, -55)], 4.4, halsband, 1.1)

    def bog(c):
        c.form(par([(0, -57), (9, -55), (13, -46), (12.4, -33), (0, -28)]), bort, 1.6)

    def hoft(c):
        q = c.form(par([(0, -53), (8, -51.6), (13.8, -43), (15.6, -31), (12.6, -21), (5, -17), (0, -18.4)]), farg, 1.7)
        with c.klipp(q):
            if lurvig:
                _lurv(c, (-8, -44), (8, -45), (-11, -34), (11, -34), (-4, -27), (5, -27))
            else:
                c.yta([(-3.4, -36), (3.4, -36), (5.4, -16), (-5.4, -16)], vit)
        c.ink(q, closed=True, width=1.5, amp=0.4)

    def bakben(x):
        s = 1 if x > 0 else -1

        def rita(c):
            c.form([(x - s * 5, -36), (x + s * 6, -34), (x + s * 7.6, -23), (x + s * 4.4, -14), (x - s * 4, -14), (x - s * 6.4, -24)], farg, 1.5, skugga=0.16)
            c.lem(x, -17, -4, 9.0, 7.6, tass, ink=1.4, topp=False, skugga=0.1)
            c.form([(x - 4.4, -5.4), (x + 4.4, -5.4), (x + 5, -0.6), (x, 0.4), (x - 5, -0.6)], tass, 1.35, skugga=0.12)
        return rita

    d = {"kropp": (None, (0, -36), bog), "hoft": ("kropp", (0, -40), hoft),
         "ben1": ("kropp", (6.4, -38), _hundben(6.4, -38, -7, bort, tass if not lurvig else bort, 0.92, lurvig)), "ben2": ("kropp", (-6.4, -38), _hundben(-6.4, -38, -7, bort, tass if not lurvig else bort, 0.92, lurvig)),
         "ben3": ("hoft", (8.4, -31), bakben(8.4)), "ben4": ("hoft", (-8.4, -31), bakben(-8.4)),
         "halsband": ("kropp", (0, -52), band), "huvud": ("kropp", (0, -51), huvud), "svans": ("hoft", (0, -46), _hundsvans(0, -46, farg, lurvig))}
    return d, ["huvud", "halsband", "ben1", "ben2", "kropp", "ben3", "ben4", "hoft", "svans"]


MAJOR = ("hund_brun", "hund_mork", "katt_vit", "halsband")
VAKT = ("#6f6a64", "#3b3530", "#d8cdb8", "#5e3d26", True, True, True)


def hunden() -> Rakt:
    return Rakt({"fram": _hund_fram(*MAJOR), "bak": _hund_bak(*MAJOR)}, (46, 19, -3))


def hundbyten(sort) -> dict:
    """Delarna till en figur på samma skelett, som docka() vill ha dem."""
    return {f"{vy}:{k}": v[2] for vy, rita in (("fram", _hund_fram), ("bak", _hund_bak)) for k, v in rita(*sort)[0].items()}


def _viftar(s=16.0, langd=1.0, fart=2):
    """Svansen går och hela bakdelen är med. Framifrån syns den bara när den går ut på sidan om huvudet, så där tar den i mer."""
    def rita(p: Pose, t: float):
        a = TAU * t * fart
        p.vrid("svans", (1.5 if p.vy == "fram" else 1.0) * s * math.sin(a))
        p.skala("svans", 1, langd)
        p.lagg("hoft", 0, -0.1 * s * math.sin(a), 0)
    return rita


def hundens(ror: dict) -> None:
    """Hundarnas rörelser framifrån och bakifrån, ihop med dem från sidan."""
    def gapar(p, a):
        if p.vy != "fram":
            return
        p.lagg("nos", 0, 0, -1.6 * a)
        p.skala("kaft", 0.8 + 0.2 * a, max(0.05, a))

    def mun(rita, a=0.0):
        def ny(p, t):
            rita(p, t)
            gapar(p, a)
        return ny

    def nosar(p, t):
        """Nosen i backen: man ser mer av hjässan."""
        if p.vy == "fram":
            p.lagg("nos", 0, 0, 5 * nyckla(t, (0, 0), (0.15, 1), (0.85, 1), (1, 0)))
        _viftar(14, 1, 3)(p, t)

    def hugger(p, t):
        """Kastar sig fram och gapar två gånger."""
        a = nyckla(t, (0, 0.0), (0.2, -0.5), (0.45, 1.0), (0.6, 0.5), (0.75, 1.0), (1, 0.0))
        h = hall(p)
        p.lagg("kropp", 0, 0, h * 5 * a)
        for k in ("ben1", "ben2"):
            fot(p, k, 0.2 * a)
        for k in ("ben3", "ben4"):
            fot(p, k, -0.1 * a)
        p.lagg("huvud", 0, 0, (4 if h > 0 else -3) * a)
        gapar(p, max(0.0, a))
        p.skala("svans", 1, 0.7)

    def sitter(p, t):
        """Sitter: bakdelen i marken, frambenen raka."""
        p.lagg("hoft", 0, 0, 13)
        p.skala("hoft", 1.18, 1)
        for k in ("ben3", "ben4"):
            fot(p, k, 0, 0.42 if p.vy == "fram" else 0.5, 20)
        a = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0))
        p.lagg("huvud", 3 * a, 2.4 * a, 0.6 * math.sin(TAU * t))
        p.lagg("svans", 80 + 9 * math.sin(TAU * t * 4), 0, 24)
        gapar(p, 0.0)

    rakt = {"ga": mun(gang(0.16, 0.26, 1.8, 1.6, 1.4, inat=4, rump=5, nick=0.9, mer=_viftar(25))),
            "lunka": mun(gang(0.2, 0.34, 2.2, 1.6, 4.0, inat=3, rump=5, nick=1.4, mer=_viftar(28)), 0.5),
            "spring": mun(sprang(0.3, 9, 0.42, 0.06, mer=_viftar(13, 0.72, 1)), 1.0), "vila": mun(sta(1.0, 0.6, mer=_viftar(20, fart=3))), "sitta": sitter, "sla": hugger,
            "ata": mun(beta(17, mer=nosar))}
    for k, r in rakt.items():
        ror[k].rita = haller(ror[k].rita, r)
