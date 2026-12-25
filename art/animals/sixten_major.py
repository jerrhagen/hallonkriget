"""
Sixten och Major när de inte går: sittande, liggande, sovande, och Sixten som kikar fram under stugan.
En hopkrupen katt går inte att vrida fram ur en som står, så varje ställning är en egen figur med få delar.
Gången, smygandet och skallet hör till djurens vanliga skelett och står i djur.py.

    sixten_sitter   från sidan: vila (tittar sig om), stirra (bara svanstippen rör sig)
    sixten_fram     sitter och tittar på den som spelar
    sixten_sover    hoprullad
    sixten_kikar    hålet under stugan: två ögon i mörkret, sedan resten av huvudet
    major_ligger    vila (huvudet uppe), sova (huvudet på tassarna)
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse
from people.dockstil import Duk, morkare, oval
from people.rorelser import nyckla
from animals.vyer import storre

TAU = math.tau
GRA, RAND, VIT, HALSDUK = "katt_gra", "katt_rand", "katt_vit", "mossgront"
BRUN, MORK = "hund_brun", "hund_mork"


def flyttad(rita, dx: float, dy: float, vrid: float = 0):
    """Samma del någon annanstans i djurets rum."""
    def ny(c: Duk):
        with c.group(f"translate({dx} {dy}) rotate({vrid})"):
            rita(c)
    return ny


def _rand(c: Duk, *streck, bredd=2.6):
    for s in streck:
        c.strek(list(s), bredd, RAND, 0.9)


def _blink(p: Pose, t: float, *nar: float, del_="lock"):
    """Ögonlocket är en egen del som bara har storlek medan han blundar."""
    blundar = any(a <= t < a + 0.05 for a in nar)
    p.skala(del_, 1, 1 if blundar else 0.01)


# ---------------------------------------------------------------------------
# Sixten


def _sitter(docka, huvud):
    def kropp(c):
        q = c.form([(1, -50), (12, -47), (17, -30), (15, -14), (13, -3), (-2, -1), (-16, 0), (-23, -7), (-21, -19), (-12, -31)], GRA, 1.6)
        with c.klipp(q):
            _rand(c, [(-9, -36), (-5, -30), (-3, -25)], [(-16, -28), (-11, -23), (-8, -19)], [(-22, -18), (-16, -15), (-12, -13)])
            c.yta([(13, -32), (20, -30), (18, -10), (12, -12)], VIT)
        c.ink(q, closed=True, width=1.4, amp=0.4)

    def lar(c):
        q = c.form([(-12, -19), (-2, -18), (4, -10), (4, -2), (-6, -0.5), (-16, -1), (-19, -9)], GRA, 1.4, skugga=0.18)
        with c.klipp(q):
            _rand(c, [(-10, -17), (-6, -13), (-7, -8)], [(-3, -16), (0, -11), (-1, -7)], bredd=2.2)
        c.form([(-3, -5), (6, -5), (10, -2.5), (9.5, 0, 1), (-3, 0, 1)], VIT, 1.2, skugga=0.1)

    def ben(x, farg):
        def rita(c):
            c.form([(x - 4, -24), (x + 4, -24), (x + 3, -12), (x - 3, -12)], farg, 1.3, skugga=0.12)
            c.form([(x - 3, -13), (x + 3, -13), (x + 3, -5), (x + 7, -2.5), (x + 7, 0, 1), (x - 3.4, 0, 1)], VIT, 1.3, skugga=0.1)
        return rita

    def svans(c):
        c.band([(-15, -4), (-26, -3), (-36, -4), (-41, -9)], 5.4, GRA, 1.3, rund=True)
        for x, y in ((-24, -3), (-31, -3.4)):
            c.strek([(x, y - 2.6), (x - 0.6, y + 2.6)], 2.0, RAND, spets=False)

    def tipp(c):
        c.band([(-40, -8), (-43, -14), (-41, -20)], 5.0, GRA, 1.3, rund=True)
        c.strek([(-44.5, -13.5), (-39.8, -14.5)], 2.2, RAND, spets=False)

    def lock(c):
        c.form(oval(23.3, -60.6, 3.4, 3.2), GRA, 0.6, skugga=0)
        c.strek([(20.2, -60), (23.4, -58.9), (26.4, -60)], 1.3)

    def se_sig_om(p, t):
        p.vrid("huvud", nyckla(t, (0, 0), (0.2, 0), (0.25, -9), (0.4, -9), (0.45, 6), (0.7, 6), (0.75, 0)))
        p.vrid("tipp", 26 * nyckla(t, (0, 0), (0.1, 1), (0.18, -0.3), (0.26, 0), (0.6, 0), (0.7, 1), (0.8, 0)))
        p.skala("kropp", 1, 1 + 0.012 * math.sin(TAU * t * 2))
        _blink(p, t, 0.5, 0.92)

    def stirra(p, t):
        p.lagg("huvud", 3, 1.5, 0.8)
        p.vrid("tipp", 34 * nyckla(t, (0, 0), (0.55, 0), (0.6, 1), (0.68, -0.4), (0.76, 0)))
        _blink(p, t, 0.3)

    d = {"kropp": (None, (0, 0), kropp), "lar": ("kropp", (-8, -8), lar), "ben1": ("kropp", (12, -20), ben(12, GRA)), "ben2": ("kropp", (7, -20), ben(7, morkare("#9a958b", 0.22))),
         "huvud": ("kropp", (8, -47), flyttad(huvud, -9, -14)), "lock": ("huvud", (23.3, -60), lock),
         "svans": ("kropp", (-16, -4), svans), "tipp": ("svans", (-40, -8), tipp)}
    docka("sixten_sitter", d, ["tipp", "svans", "ben2", "kropp", "ben1", "lar", "huvud", "lock"],
          {"vila": Rorelse(se_sig_om, 40, fart=6), "stirra": Rorelse(stirra, 48, fart=6)}, 70, arbete="vila", slag="vila", skugga=58, skugga_x=-4)


def ansikte(c: Duk, k=1.0):
    """Sixten framifrån: samma ansikte som i porträttet. Hakan i (0, 0), k gånger så stort."""
    def f(points, *arg, **kw):
        return c.form(storre(points, k), *arg, **kw)
    f([(-17, -22), (-17, -38, 1), (-6, -29)], GRA, 1.5, skugga=0)
    f([(17, -22), (17, -38, 1), (6, -29)], GRA, 1.5, skugga=0)
    for s in (-1, 1):
        f([(s * 14.6, -26), (s * 14.8, -33, 1), (s * 9, -28.4)], "hud_rod", 0.5, skugga=0)
    q = f([(0, -30), (12, -28), (19, -18), (17, -7), (8, -1), (0, 0), (-8, -1), (-17, -7), (-19, -18), (-12, -28)], GRA, 1.7, skugga=0.16)
    with c.klipp(q):
        _rand(c, *(storre(r, k) for r in ([(0, -31), (0, -22)], [(-5.5, -30), (-4.5, -23.5)], [(5.5, -30), (4.5, -23.5)], [(-20, -14), (-13, -13)], [(20, -14), (13, -13)])), bredd=2.3 * k ** 0.5)
        c.yta(oval(0, -5 * k, 8.5 * k, 6 * k), VIT)
    c.ink(q, closed=True, width=1.4, amp=0.4)


def blick(c: Duk, k=1.0):
    for s in (-1, 1):
        c.form(storre([(s * 3.4, -15), (s * 7.6, -17.4), (s * 12.2, -15.4), (s * 8, -11.6)], k), "halmgult", 1.0, skugga=0)
        c.band(storre([(s * 7.8, -16.4), (s * 7.8, -12.8)], k), 1.5, "blck", 0.2)
        c.strek(storre([(s * 2.8, -15.4), (s * 7.6, -17.4), (s * 13, -15.8)], k), 1.9 * k ** 0.5)
    c.form(storre([(-2.6, -9.4), (2.6, -9.4), (0, -6.6)], k), "hud_rod", 0.8, skugga=0)
    c.strek(storre([(-3.6, -3.2), (0, -5), (3.6, -3.2)], k), 1.0)
    for s in (-1, 1):
        c.strek(storre([(s * 8, -7), (s * 22, -9)], k), 0.6, opacity=0.6)
        c.strek(storre([(s * 8, -5), (s * 21, -4)], k), 0.6, opacity=0.6)


def _blund(c: Duk):
    for s in (-1, 1):
        c.form(oval(s * 7.8, -14.6, 5.2, 3.6), GRA, 0.5, skugga=0)
        c.strek([(s * 3.4, -14.6), (s * 7.8, -12.8), (s * 12.2, -14.8)], 1.4)


def _fram(docka):
    def kropp(c):
        q = c.form([(0, -38), (9, -34), (15, -20), (18, -8), (14, -1), (0, 0), (-14, -1), (-18, -8), (-15, -20), (-9, -34)], GRA, 1.6)
        with c.klipp(q):
            _rand(c, [(-19, -12), (-13, -12)], [(-17, -20), (-11, -19)], [(19, -12), (13, -12)], [(17, -20), (11, -19)])
            c.yta([(-6, -36), (6, -36), (5, -14), (-5, -14)], VIT)
        c.ink(q, closed=True, width=1.4, amp=0.4)
        for s in (-1, 1):
            c.form([(s * 0.8, -15), (s * 7, -16), (s * 7.6, -4), (s * 9, -1.5), (s * 8, 1), (s * 0.8, 1)], VIT, 1.2, skugga=0.1)

    def svans(c):
        c.band([(13, -4), (21, -3), (25, 0), (19, 3)], 5.2, GRA, 1.3, rund=True)
        c.strek([(20.5, -6), (19.4, -0.4)], 2.0, RAND, spets=False)

    def tipp(c):
        c.band([(20, 3), (10, 4.4), (1, 3.4)], 5.0, GRA, 1.3, rund=True)
        for x in (13, 6):
            c.strek([(x, 1.8), (x - 0.6, 6.4)], 2.0, RAND, spets=False)

    def huvud(c):
        with c.group("translate(0 -34)"):
            ansikte(c)
            blick(c)

    def duk(c):
        c.form([(-13, -37), (0, -33), (13, -37), (13, -31), (0, -26.5), (-13, -31)], HALSDUK, 1.3)
        c.form([(2, -30), (8, -31), (9, -17), (3, -16)], HALSDUK, 1.2)

    def vila(p, t):
        x = nyckla(t, (0, 0), (0.25, 0), (0.3, -1), (0.5, -1), (0.56, 1), (0.8, 1), (0.86, 0))
        p.lagg("huvud", 4 * x, 1.6 * x, 0)
        p.vrid("tipp", 16 * nyckla(t, (0, 0), (0.12, 1), (0.2, 0), (0.66, 0), (0.72, 1), (0.8, 0)))
        _blink(p, t, 0.15, 0.62)

    d = {"kropp": (None, (0, 0), kropp), "duk": ("kropp", (0, -34), duk), "huvud": ("kropp", (0, -36), huvud), "lock": ("huvud", (0, -48), flyttad(_blund, 0, -34)),
         "svans": ("kropp", (13, -4), svans), "tipp": ("svans", (20, 3), tipp)}
    docka("sixten_fram", d, ["svans", "kropp", "tipp", "duk", "huvud", "lock"], {"vila": Rorelse(vila, 48, fart=6)}, 72, arbete="vila", slag="vila", skugga=52)


def _sover(docka):
    def kropp(c):
        q = c.form([(-27, -8), (-24, -18), (-10, -24), (8, -23), (22, -17), (27, -8), (22, -1), (0, 0), (-21, -1)], GRA, 1.6)
        with c.klipp(q):
            _rand(c, [(-20, -22), (-17, -14)], [(-11, -25), (-9, -16)], [(-2, -26), (-1, -17)], [(7, -25), (6, -17)])
        c.ink(q, closed=True, width=1.4, amp=0.4)

    def svans(c):
        c.band([(-24, -7), (-20, -1), (-8, 1), (4, 0.4)], 5.4, GRA, 1.3, rund=True)
        for x in (-16, -8, -1):
            c.strek([(x, -2.6), (x - 0.6, 3.4)], 2.0, RAND, spets=False)

    def huvud(c):
        c.form([(-3, -17), (4, -22), (10, -17), (10, -4), (3, 0), (-2, -5)], HALSDUK, 1.3)
        c.form([(1, -7), (5, -5), (-1, 3), (-7, 1)], HALSDUK, 1.2)
        c.form([(7, -15), (5, -25, 1), (14, -20)], GRA, 1.4, skugga=0)
        c.form([(20, -19), (27, -24, 1), (27, -14)], GRA, 1.4, skugga=0)
        q = c.form([(4, -9), (8, -18), (17, -21), (26, -17), (29, -9), (24, -2), (14, -0.5), (6, -3)], GRA, 1.6, skugga=0.14)
        with c.klipp(q):
            _rand(c, [(16, -22), (16.4, -15)], [(11.5, -21), (13, -15)], [(21, -21), (20, -15)], bredd=2.1)
            c.yta(oval(17, -3.6, 6.4, 4), VIT)
        c.ink(q, closed=True, width=1.4, amp=0.4)
        for x in (11, 22.6):
            c.strek([(x - 3, -10), (x, -8.4), (x + 3, -10)], 1.4)
        c.form([(15, -6.6), (19, -6.6), (17, -4.4)], "hud_rod", 0.7, skugga=0)

    def andas(p, t):
        a = 0.5 - 0.5 * math.cos(TAU * t)
        p.skala("kropp", 1 + 0.008 * a, 1 + 0.07 * a)
        p.v["huvud"][2] = -0.5 * a

    d = {"kropp": (None, (0, 0), kropp), "svans": ("kropp", (-24, -6), svans), "huvud": ("kropp", (16, -4), huvud)}
    docka("sixten_sover", d, ["kropp", "svans", "huvud"], {"vila": Rorelse(andas, 24, fart=6)}, 30, arbete="vila", slag="vila", skugga=68)


def _kikar(docka):
    """Hålet i stenfoten. Huvudet växer fram ur mörkret."""
    def hal(c):
        c.form([(-27, 1, 1), (-28, -14), (-20, -28), (0, -33), (20, -28), (28, -14), (27, 1, 1)], "#c2b08e", 1.5)
        for a in ([(-27, -13), (-18, -14)], [(-19, -27), (-14, -20)], [(0, -33), (0, -25)], [(19, -27), (14, -20)], [(27, -13), (18, -14)]):
            c.strek(a, 1.1)
        c.form([(-19, 1, 1), (-18.5, -14), (-11, -23), (0, -25.5), (11, -23), (18.5, -14), (19, 1, 1)], "#211a16", 1.3, skugga=0)

    def ogon(c):
        for s in (-1, 1):
            c.form([(s * 2.8, -11.4), (s * 7, -14), (s * 11, -11.6), (s * 7, -8.6)], "#f2cf55", 0.6, skugga=0)
            c.band([(s * 6.8, -13.2), (s * 6.8, -9.6)], 1.4, "blck", 0.2)

    def huvud(c):
        c.form([(-12, -4), (0, -1), (12, -4), (13, 2), (0, 5), (-13, 2)], HALSDUK, 1.2)
        ansikte(c)
        blick(c)

    def kika(p, t):
        ut = nyckla(t, (0, 0.0), (0.42, 0.0), (0.5, 1.0), (0.86, 1.0), (0.9, 0.0), (1, 0.0))
        at = nyckla(t, (0, 0), (0.55, 0), (0.6, -1), (0.7, -1), (0.75, 1), (0.84, 1), (0.88, 0))
        p.skala("huvud", max(0.01, 0.55 + 0.45 * ut) if ut > 0.05 else 0.01, max(0.01, 0.55 + 0.45 * ut) if ut > 0.05 else 0.01)
        p.lagg("huvud", 7 * at, 3 * at, 4 * ut)
        blundar = 0.12 <= t < 0.16 or 0.3 <= t < 0.33
        p.skala("ogon", 1, 0.01 if blundar or ut > 0.05 else 1)
        p.v["ogon"][1] = 3 * nyckla(t, (0, -1), (0.18, -1), (0.22, 1), (0.4, 1), (0.5, 0))

    d = {"kropp": (None, (0, 0), hal), "ogon": ("kropp", (0, -11), ogon), "huvud": ("kropp", (0, -3), huvud)}
    docka("sixten_kikar", d, ["kropp", "ogon", "huvud"], {"vila": Rorelse(kika, 60, fart=8)}, 40, arbete="vila", slag="vila", skugga=1)


# ---------------------------------------------------------------------------
# Major


def _ligger(docka, huvud, kaft):
    def kropp(c):
        q = c.form([(-38, -12), (-33, -24), (-18, -29), (2, -30), (18, -34), (27, -26), (27, -10), (18, -1), (-14, 0), (-33, -1)], BRUN, 1.7)
        with c.klipp(q):
            c.yta([(20, -24), (30, -26), (30, -2), (18, -2)], VIT)
        c.ink(q, closed=True, width=1.5, amp=0.4)

    def lar(c):
        c.form([(-34, -8), (-28, -21), (-15, -20), (-10, -9), (-15, -1), (-30, 0)], BRUN, 1.5, skugga=0.2)
        c.form([(-20, -7), (-8, -7), (-3, -4), (-3, 0, 1), (-20, 0, 1)], VIT, 1.3, skugga=0.1)

    def tass(x, farg):
        def rita(c):
            c.form([(x - 14, -12), (x - 4, -12), (x + 4, -7.5), (x + 2, -0.5, 1), (x - 14, 0, 1)], farg, 1.4, skugga=0.14)
            c.form([(x - 2, -8.4), (x + 14, -8), (x + 20, -4.4), (x + 20, 0, 1), (x - 3, 0, 1)], VIT, 1.4, skugga=0.1)
        return rita

    def svans(c):
        c.form([(-34, -10), (-46, -8), (-58, -9), (-59, -4), (-46, -1.6), (-33, -2)], BRUN, 1.4)

    def vakt(p, t):
        """Ligger med huvudet uppe och följer dem som går förbi."""
        p.lagg("huvud", nyckla(t, (0, 8), (0.3, 8), (0.36, 0), (0.55, 0), (0.62, 13), (0.85, 13), (0.92, 8)))
        p.vrid("svans", 7 * max(0, math.sin(TAU * t * 5)) * (1 if t < 0.4 else 0))

    def somna(p, t):
        a = 0.5 - 0.5 * math.cos(TAU * t)
        p.lagg("huvud", 12 + a, 7, 15)
        p.skala("kropp", 1, 1 + 0.03 * a)

    def lock(c):
        c.form(oval(41, -45.5, 3.6, 3.2), BRUN, 0.4, skugga=0)
        c.strek([(37.6, -45.4), (41.2, -43.8), (44.6, -45)], 1.5)

    def vaken(rita):
        def ny(p, t):
            rita(p, t)
            _blink(p, t, 0.5)
        return ny

    # Huvudet är detsamma som när han står, en bit längre ner.
    ner = 18
    d = {"kropp": (None, (0, 0), kropp), "lar": ("kropp", (-22, -8), lar), "ben1": ("kropp", (20, -6), tass(27, BRUN)), "ben2": ("kropp", (24, -6), tass(33, morkare("#9a6a3e", 0.22))),
         "huvud": ("kropp", (20, -28), flyttad(huvud, -2, ner)), "kaft": ("huvud", (39, -35), flyttad(kaft, -2, ner)), "svans": ("kropp", (-34, -6), svans), "lock": ("huvud", (41, -45.5), lock)}
    docka("major_ligger", d, ["svans", "ben2", "kropp", "lar", "ben1", "kaft", "huvud", "lock"],
          {"vila": Rorelse(vaken(vakt), 40, fart=6), "sova": Rorelse(somna, 24, fart=6)}, 56, arbete="vila", slag="vila", skugga=104, skugga_x=-2)


def samla(docka, sixten: dict, major: dict) -> None:
    """docka är funktionen i djur.py; sixten och major är deras delar när de står."""
    _sitter(docka, sixten["huvud"][2])
    _fram(docka)
    _sover(docka)
    _kikar(docka)
    _ligger(docka, major["huvud"][2], major["kaft"][2])
