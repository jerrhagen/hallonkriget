"""
Varornas ikoner, en per vara i data/goods.json. Ritade i 128 px, visade i 24-64 px.

Regeln är en sak per ikon och en egen silhuett: det som skiljer två varor åt ska synas i formen
och inte bara i färgen. Inga ramar, ingen text, ingen markskugga.
"""
from __future__ import annotations

import math

from .pensel import KONTUR, STRECK, Ikon, bana, blanda, flytta, ljus, mork, oval, stav

TRA = "#c79a5e"         # sågat virke
BARK = "#7d5d43"
VED = "#e2bd80"
JARN = "#66717a"
ROST = "#94532f"
SACK = "#c9a876"
LIN = "#ece4d0"
KOPPAR = "#bf6f3f"
TENN = "#b3b6b2"
STAL = "#8d979c"
FLASK = "#e3a592"
GLAS = "#7a4a2a"


# --- skogen och marken ------------------------------------------------------------------------


def _stock(c: Ikon, x: float, y: float, r: float, dx: float, dy: float, bark: str = BARK) -> None:
    a = math.atan2(dy, dx) + math.pi / 2
    nx, ny = math.cos(a) * r, math.sin(a) * r
    kropp = [(x + nx, y + ny), (x + dx + nx * .96, y + dy + ny * .96), (x + dx + r * .45, y + dy - r * .1),
             (x + dx - nx * .96, y + dy - ny * .96), (x - nx, y - ny)]
    c.form(kropp, bark, skugga=(-3, -9))
    for t in (-.45, .05):
        c.streck([(x + dx * .35 - nx * t, y + dy * .35 - ny * t), (x + dx * .8 - nx * t, y + dy * .8 - ny * t)], 2.0)
    c.form(oval(x, y, r * .92, r), VED, skugga=None)
    c.streck(oval(x + 1, y + .5, r * .56, r * .6), 1.8, slut=True, farg="#8a5f35")
    c.prick(x + 1, y + 1, 2.2, "#8a5f35")


def timmer(c: Ikon) -> None:
    _stock(c, 77, 88, 22, 24, -20)
    _stock(c, 31, 92, 22, 30, -24)
    _stock(c, 53, 52, 22, 42, -26)


def brador(c: Ikon) -> None:
    for x, y, ax, ay in ((40, 116, 78, -30), (46, 97, 74, -31), (38, 80, 80, -28), (45, 61, 76, -32)):
        c.lada((x, y), (ax, ay), (-32, -15), 9, "#ddb676", gavel="#b98a4e", gavel_vid_start=True)
    c.streck([(36, 42), (94, 19)], 1.7, "#8a5f35")
    c.streck([(26, 38), (74, 18)], 1.7, "#8a5f35")


def _kluven(c: Ikon, x: float, y: float, s: float, rot: float, dx: float, dy: float) -> None:
    """Ett vedträ: en kluven fjärdedel av en björk, med nävern uppåt och ändytan mot oss."""
    yta = flytta(bana("M44,86 L46,44 Q82,42 88,84 Z"), x - 64, y - 64, s, rot)
    n = len(yta)
    topp, hoger = yta[1], yta[-1]
    baksida = [(px + dx, py + dy) for px, py in yta]
    naver = yta[1:] + baksida[1:][::-1]
    c.form(naver, "#eee9dd", KONTUR, skugga=None)
    for t, u in ((.18, .25), (.42, .6), (.66, .2), (.8, .7), (.3, .9)):
        k = yta[1 + int(u * (n - 2))]
        c.streck([(k[0] + dx * t, k[1] + dy * t), (k[0] + dx * (t + .15), k[1] + dy * (t + .15))], 3.0, "#3a302a")
    if hoger[1] < yta[0][1] - 4:
        c.form([yta[0], hoger, baksida[-1], baksida[0]], mork(VED, .2), KONTUR, skugga=None)
    c.form(yta, VED, KONTUR, skugga=None)
    for a in (.35, .7):
        p = yta[1 + int(a * (n - 2))]
        c.streck([(yta[0][0] * .75 + p[0] * .25, yta[0][1] * .75 + p[1] * .25),
                  (yta[0][0] * .2 + p[0] * .8, yta[0][1] * .2 + p[1] * .8)], 1.7, "#8a5f35")


def ved(c: Ikon) -> None:
    _kluven(c, 26, 92, .92, -6, 26, -20)
    _kluven(c, 80, 94, 1.0, 6, 24, -18)
    _kluven(c, 48, 50, 1.0, 2, 32, -20)


def sten(c: Ikon) -> None:
    c.form("M50,70 L58,30 L82,18 L108,32 L118,64 L108,92 L66,98 Z", "granit", skugga=(-10, -9))
    c.streck("M82,19 L78,44 L60,58", 2.4)
    c.streck("M78,44 L104,52", 2.4)
    c.form("M8,102 L14,72 L34,58 L58,64 L70,88 L62,112 L20,114 Z", ljus("granit", .18), skugga=(-8, -9))
    c.streck("M34,59 L36,80 L16,88", 2.4)
    c.form("M70,114 L74,96 L90,86 L108,92 L114,112 Z", mork("granit", .12), skugga=(-6, -7))
    c.fargfalt("M86,30 Q96,26 102,36 Q98,44 90,40 Z", "mossgront", .55)


def _spann(c: Ikon, fyllning: str, y: float = 44, farg: str = "gratt_tra") -> None:
    """En laggad träspann med innehåll."""
    c.streck(f"M20,{y} C22,-8 106,-8 108,{y}", 5.4, "blck", spets=False)
    c.streck(f"M20,{y} C22,-8 106,-8 108,{y}", 2.4, "#a98a5c", spets=False)
    kropp = bana(f"M17,{y} L28,108 Q64,126 100,108 L111,{y} Z")
    c.form(kropp, farg, skugga=(-16, -3))
    for t in (.2, .4, .6, .8):
        x0, x1 = 17 + 94 * t, 28 + 72 * t
        c.streck([(x0, y + 12), (x1, 110 + 6 * math.sin(math.pi * t))], 1.9)
    for yy, m in ((66, 5), (94, 10)):
        band = bana(f"M{16+m},{yy} Q64,{yy+18} {112-m},{yy} L{111-m},{yy+8} Q64,{yy+27} {17+m},{yy+8} Z")
        c.form(band, JARN, 2.4, skugga=None)
    c.form(oval(64, y, 47, 14), mork(farg, .15), skugga=None)
    c.form(oval(64, y + 2, 39, 10), fyllning, 2.4, skugga=None)


def vatten(c: Ikon) -> None:
    _spann(c, "#5f93ad", farg="#a98c66")
    c.streck("M40,45 Q50,41 60,45", 2.4, "#e4f0f2")
    c.streck("M66,48 Q76,45 86,48", 2.4, "#e4f0f2")


def skrot(c: Ikon) -> None:
    # Den läckande hinken på sida, med en bäddfjäder som sticker upp.
    fj = []
    for i in range(46):
        a = i * .52
        fj.append((92 + 13 * math.cos(a) + i * .10, 66 - i * 1.15 + 5 * math.sin(a)))
    c.streck(fj, 5.6, spets=False)
    c.streck(fj, 2.4, ljus(STAL, .3), spets=False)
    c.form("M28,34 L92,56 Q110,82 88,108 L20,114 Z", ROST, skugga=(-3, -15))
    c.fargfalt("M50,42 L74,50 L70,62 L58,58 Z", ljus(STAL, .1), .85)
    c.fargfalt("M46,100 L66,98 L72,109 L44,111 Z", mork(ROST, .3), .6)
    c.streck("M68,49 Q84,80 66,110", 2.6)
    c.form("M78,72 L90,68 L96,82 L88,92 L76,86 Z", "#2e2420", 2.6, skugga=None)
    c.form(oval(24, 74, 15, 40, 4), mork(ROST, .35), skugga=None)
    c.form(oval(26, 75, 9, 31, 4), "#3b2a22", 2.4, skugga=None)
    c.streck("M20,36 C-2,52 0,100 20,112", 5, spets=False)


def jarn(c: Ikon) -> None:
    def tacka(x, y):
        d = (30, -20)
        c.form([(x + 8, y - 26), (x + 36, y - 26), (x + 36 + d[0], y - 26 + d[1]), (x + 8 + d[0], y - 26 + d[1])],
               ljus(JARN, .38), 3.4, skugga=None)
        c.form([(x + 46, y), (x + 36, y - 26), (x + 36 + d[0], y - 26 + d[1]), (x + 46 + d[0], y + d[1])],
               mork(JARN, .35), KONTUR, skugga=None)
        c.form([(x, y), (x + 8, y - 26), (x + 36, y - 26), (x + 46, y)], JARN, KONTUR, skugga=(-3, -4))
    tacka(50, 110)
    tacka(4, 112)
    tacka(28, 78)


# --- åkern, ängen och snåret ------------------------------------------------------------------


def _ax(c: Ikon, x: float, y: float, rot: float, s: float = 1.0, farg: str = "halmgult", agnar: bool = True) -> None:
    """Ett sädesax med foten i (x, y)."""
    t = lambda pts: flytta(pts, x - 64, y - 64, s, rot)
    if agnar:
        for d in (-13, -6, 6, 13):
            c.streck(t([(64 + d * .5, 34), (64 + d, 4 + abs(d) * .5)]), 2.0, "#8a6424")
    c.form(t(bana("M64,66 C55,58 54,40 59,28 L64,16 L69,28 C74,40 73,58 64,66 Z")), farg, 3.0, skugga=None)
    for yy in (56, 46, 36):
        c.streck(t([(56.5, yy - 7), (64, yy), (71.5, yy - 7)]), 2.0, "#7a5520", spets=False)


def sad(c: Ikon) -> None:
    c.form("M54,72 L24,116 L34,112 L42,119 L52,113 L62,120 L74,113 L84,119 L94,112 L104,116 L74,72 Z", "#d3a944",
           skugga=(-14, 0))
    for x0, x1 in ((57, 38), (61, 51), (64, 64), (67, 78), (71, 90)):
        c.streck([(x0, 80), (x1, 112)], 1.9, "#7a5520")
    for x, y, r, s in ((40, 62, -52, .8), (88, 62, 52, .8), (47, 58, -30, .95), (81, 58, 30, .95), (57, 60, -11, 1.05),
                       (72, 60, 11, 1.05)):
        _ax(c, x, y, r, s, "#dfb74c")
    c.form("M42,60 Q64,50 86,60 L78,82 Q64,88 50,82 Z", "#d3a944", 3.0, skugga=(-8, -2))
    c.form("M46,69 Q64,76 82,69 L80,78 Q64,86 48,78 Z", "falurott", 2.8, skugga=None)


def _sackkropp(c: Ikon, farg: str) -> None:
    c.form("M26,48 C10,72 8,104 22,114 Q64,122 106,114 C120,104 118,72 102,48 Z", farg, skugga=(-12, -7))


def _potatis(c: Ikon, x, y, rx, ry, rot, farg="#c4a066") -> None:
    c.form(oval(x, y, rx, ry, rot), farg, skugga=(-5, -6))
    for dx, dy in ((-.4, -.1), (.3, -.35)):
        c.streck([(x + dx * rx - 2.5, y + dy * ry), (x + dx * rx + 2.5, y + dy * ry + 1)], 2.4, "#6b4a2a")


def potatis(c: Ikon) -> None:
    _potatis(c, 64, 24, 20, 15, 10)
    _potatis(c, 40, 40, 23, 17, -28)
    _potatis(c, 86, 42, 24, 17, 24)
    _sackkropp(c, SACK)
    c.form("M20,50 Q64,68 108,50 L112,62 Q64,82 16,62 Z", ljus(SACK, .3), 3.6, skugga=(0, -4))
    c.streck("M34,82 Q30,94 34,106", 2.2)
    c.streck("M92,80 Q98,94 94,104", 2.2)


def ho(c: Ikon) -> None:
    # En hövålm. Konturen är strån som hänger om varandra, inte en linje.
    r = c.rng
    kropp = bana("M8,110 C4,84 16,56 40,36 C52,24 74,22 86,34 C112,54 124,84 120,110 Q92,118 64,114 Q34,120 8,110 Z")
    c.form(kropp, "#c0b35c", 0, skugga=(-14, -8))
    for _ in range(46):
        t = r.uniform(-1, 1)
        y0 = r.uniform(34, 92)
        x0 = 64 + t * min(48, 14 + (y0 - 26) * .62)
        c.streck([(x0, y0), (x0 + t * 10 + r.uniform(-7, 7), y0 + r.uniform(12, 20))], 2.0,
                 r.choice(["#75702f", "#efe6a6", "#75702f", "#e3d78c"]))
    kant = bana("M8,112 C4,84 16,56 40,36 C52,24 74,22 86,34 C112,54 124,84 120,112", steg=9)
    for i in range(0, len(kant) - 1):
        x, y = kant[i]
        ut = -1 if x < 64 else 1
        lut = min(1.0, abs(x - 63) / 34)
        c.streck([(x - ut * 9 * lut - ut * 3, y - 15 * lut - 2), (x, y - 3 * lut),
                  (x + ut * (9 - 4 * lut) + r.uniform(-2, 2), y + 13 * lut + r.uniform(-2, 4))], 3.0, "#3d3a1c")
    for x in range(12, 120, 9):
        c.streck([(x, 113 + r.uniform(-3, 2)), (x + r.uniform(8, 13), 115 + r.uniform(-3, 4))], 3.0, "#3d3a1c")
    for a, b in (((52, 34), (40, 14)), ((70, 32), (84, 12)), ((61, 32), (63, 12))):
        c.streck([a, b], 2.6, "#3d3a1c")


def hallon(c: Ikon) -> None:
    c.form("M66,34 C84,8 108,8 122,16 C116,36 100,48 74,42 Z", "mossgront", 3.6, skugga=(-3, -5))
    c.streck("M74,38 Q94,28 112,20", 2.0)
    kropp = bana("M22,54 C22,34 44,30 60,32 C80,30 100,36 100,56 C100,84 78,116 62,118 C46,116 22,84 22,54 Z")
    c.form(kropp, "hallon", skugga=None)
    for y, xs in ((50, (34, 52, 70, 88)), (66, (30, 46, 62, 78, 92)), (82, (40, 56, 72, 85)), (97, (50, 64, 76)), (109, (62,))):
        for x in xs:
            c.form(oval(x, y, 9.6, 9.2, n=12), blanda("hallon", "#5e1530", max(0, (x + y - 118) / 130)), 2.0, skugga=None)
            c.fargfalt(oval(x - 3, y - 3.5, 2.4, 2, n=8), "#f0b8b8", .85)
    c.streck(kropp, KONTUR, slut=True)
    c.form("M60,38 L46,46 L46,36 L28,40 L42,28 L36,18 L54,24 L60,10 L68,24 L84,22 L76,32 L88,42 L72,38 L68,48 Z",
           "#7f9142", 3.4, skugga=None)


def kart(c: Ikon) -> None:
    c.streck("M16,18 Q50,26 86,12", 6.4, BARK, spets=False)
    c.streck("M44,22 Q40,34 40,48", 3.6)
    c.streck("M70,18 Q82,34 86,50", 3.6)
    c.form("M80,14 C96,4 116,10 122,26 C106,36 88,32 80,14 Z", "mossgront", 3.4, skugga=(-3, -5))
    c.form(oval(86, 78, 27, 32, -8), "#8fa83f", skugga=(-9, -8))
    c.streck("M88,48 Q104,68 98,104", 2.2, "#51621f")
    c.form(oval(40, 80, 28, 33, 8), "#a9bd55", skugga=(-9, -8))
    c.streck("M40,49 Q24,70 32,108", 2.2, "#51621f")
    c.fargfalt(oval(46, 64, 5, 9, 20), "#e6edb4", .9)
    c.fargfalt(oval(80, 62, 4, 7, 10), "#d8e29a", .8)


# --- djuren och det de ger --------------------------------------------------------------------


def _agg(c: Ikon, x, y, s, rot, farg) -> None:
    f = flytta(bana("M64,24 C82,24 94,56 94,74 C94,94 80,104 64,104 C48,104 34,94 34,74 C34,56 46,24 64,24 Z"),
               x - 64, y - 64, s, rot)
    c.form(f, farg, skugga=(-8, -8), ton=.32)


def agg(c: Ikon) -> None:
    _agg(c, 66, 42, .86, 6, "#f3e8cf")
    _agg(c, 36, 78, .84, -16, "#d9a678")
    _agg(c, 88, 80, .86, 20, "#efe0c0")


def mjolk(c: Ikon) -> None:
    c.streck("M36,46 C10,48 12,78 28,82", 7.0, spets=False)
    c.streck("M36,46 C10,48 12,78 28,82", 3.0, TENN, spets=False)
    c.streck("M92,46 C118,48 116,78 100,82", 7.0, spets=False)
    c.streck("M92,46 C118,48 116,78 100,82", 3.0, TENN, spets=False)
    c.form("M42,34 L44,42 C28,52 26,58 26,70 L28,114 Q64,124 100,114 L102,70 C102,58 100,52 84,42 L86,34 Z", "#c3c8c6",
           skugga=(-16, -2))
    c.fargfalt("M36,64 L44,62 L46,108 L38,106 Z", "#f4f4ee", .8)
    c.streck("M27,66 Q64,78 101,66", 2.4)
    c.streck("M28,104 Q64,115 100,104", 2.4)
    c.form("M36,20 Q64,30 92,20 L90,36 Q64,46 38,36 Z", "#aab1b0", skugga=(-10, 0))
    c.form(oval(64, 19, 29, 8.5), "#d4d8d5", skugga=None)
    c.streck("M54,16 C54,2 74,2 74,16", 4.6, spets=False)


def ull(c: Ikon) -> None:
    c.form("M14,84 C2,72 10,56 22,56 C20,40 36,32 46,38 C52,22 76,22 82,36 C96,30 110,42 106,56 C122,58 126,76 114,86 "
           "C116,100 100,108 90,102 C82,112 66,112 60,104 C50,114 34,112 30,102 C18,104 10,96 14,84 Z", "#ddd4c0",
           skugga=(-7, -10), ton=.45)
    for x, y, s in ((40, 54, 1), (70, 46, 1.1), (94, 62, 1), (28, 78, 1), (56, 76, 1.2), (82, 84, 1.05), (104, 82, .8),
                    (44, 98, .8), (68, 100, .7)):
        sp = [(x + s * (1.5 + t * .62) * math.cos(t * .62), y + s * (1.5 + t * .56) * math.sin(t * .62)) for t in range(15)]
        c.streck(sp, 2.1, "#6e6252")


def skinn(c: Ikon) -> None:
    c.form("M52,14 Q64,22 76,14 L82,30 L108,18 L118,34 L98,50 Q90,64 98,80 L120,96 L108,112 L82,98 Q72,104 66,118 "
           "Q60,104 46,98 L20,112 L8,96 L30,80 Q38,64 30,50 L10,34 L20,18 L46,30 Z", "#dba888", skugga=(-6, -7))
    c.fargfalt("M64,34 Q84,40 82,62 Q84,86 66,96 Q46,86 46,62 Q44,42 64,34 Z", "#b97b5c", .5)
    c.streck("M64,32 Q61,62 65,98", 2.2, "#7e4a33")
    for a, b in (((24, 26), (30, 32)), ((104, 26), (99, 33)), ((22, 100), (30, 96)), ((106, 100), (99, 96))):
        c.streck([a, b], 2.0, "#7e4a33")


def lader(c: Ikon) -> None:
    c.form("M30,60 L102,26 C120,28 124,62 112,74 L44,110 Z", "#8a5230", skugga=(-4, -13))
    c.form("M42,110 Q74,104 116,72 L122,84 Q84,118 50,122 Q40,120 42,110 Z", "#a5673c", 3.6, skugga=None)
    c.form(oval(33, 86, 21, 28, -14), "#b67a4c", skugga=None)
    c.streck("M46,96 C38,112 18,100 19,82 C20,66 38,62 43,76 C46,88 32,96 28,86 C27,80 32,76 35,80", 2.8)
    c.form("M66,43 L78,37 C88,48 92,72 86,88 L74,95 C80,76 76,56 66,43 Z", "#5c3520", 3.0, skugga=None)
    c.form(oval(83, 66, 6.5, 8, -14), "halmgult", 2.6, skugga=None)


def gris(c: Ikon) -> None:
    f = ljus(FLASK, .12)
    c.streck("M20,62 C6,58 6,44 16,46 C22,50 12,56 8,50", 4.2, spets=False)
    for x in (42, 80):
        c.form([(x, 88), (x + 14, 88), (x + 12, 110), (x + 1, 110)], mork(f, .22), 3.6, skugga=None)
    c.form("M18,70 C18,46 40,40 62,42 L74,42 C80,34 98,32 108,42 L112,54 L121,57 L121,74 L108,78 C102,92 84,98 60,98 "
           "C32,98 18,90 18,70 Z", f, skugga=(-3, -11))
    for x in (28, 68):
        c.form([(x, 88), (x + 15, 90), (x + 13, 114), (x + 2, 114)], f, 3.8, skugga=(-4, 0))
        c.streck([(x + 2, 108), (x + 13, 108)], 2.6)
    c.form("M76,44 L74,22 L96,36 Q90,48 76,44 Z", mork(f, .1), 3.6, skugga=None)
    c.form("M112,54 Q120,54 121,58 L121,73 Q118,76 111,76 Q107,64 112,54 Z", "#cf7f72", 3.4, skugga=None)
    c.prick(116, 62, 1.8)
    c.prick(116, 69, 1.8)
    c.prick(101, 53, 3.4)
    c.streck("M98,79 Q104,80 108,76", 2.2)


def sugga(c: Ikon) -> None:
    f = "#d9b3a0"
    c.streck("M10,52 C0,52 0,68 8,68", 4.2, spets=False)
    for x in (30, 78):
        c.form([(x, 88), (x + 16, 88), (x + 13, 112), (x + 2, 112)], mork(f, .3), 3.6, skugga=None)
    kropp = bana("M8,62 C6,32 34,22 58,24 C80,22 96,28 104,42 L112,64 L122,78 L118,92 L104,94 C96,92 90,92 84,94 "
                 "C66,106 40,106 26,96 C12,92 9,78 8,62 Z")
    c.form(kropp, f, skugga=None)
    for d in ("M20,30 C36,22 50,30 44,44 C36,56 18,50 14,44 Z", "M56,20 C72,18 82,30 74,40 C62,46 54,34 56,20 Z",
              "M30,64 C42,58 56,66 50,76 C40,84 26,76 30,64 Z", "M70,58 C78,54 84,62 80,70 C72,72 66,66 70,58 Z"):
        c.fargfalt(d, "#4a403c", .85, inom=kropp)
    c.skugga(kropp, f, (-3, -12))
    c.streck(kropp, KONTUR, slut=True)
    for x in (36, 48, 60, 70):
        c.form(oval(x, 101, 4.4, 5, n=10), "#cf8d7e", 2.6, skugga=None)
    for x in (12, 86):
        c.form([(x, 86), (x + 17, 88), (x + 14, 116), (x + 2, 116)], f, 3.8, skugga=(-4, 0))
        c.streck([(x + 2, 110), (x + 14, 110)], 2.6)
    c.form("M80,36 C92,30 108,40 108,66 C98,72 88,62 80,36 Z", "#5a4d47", 3.6, skugga=None)
    c.form("M112,72 L122,77 Q126,86 118,93 L110,93 Q106,82 112,72 Z", "#c98374", 3.4, skugga=None)
    c.prick(117, 81, 1.8)
    c.prick(115, 88, 1.8)
    c.prick(110, 63, 2.6)


def hona(c: Ikon) -> None:
    f = "#b8713c"
    for x in (56, 70):
        c.streck([(x, 96), (x + 2, 114), (x + 13, 116)], 4.4, "#c98a24", spets=False)
        c.streck([(x + 2, 114), (x - 7, 117)], 3.6, "#c98a24")
    c.form("M82,26 L80,10 L89,16 L94,6 L100,15 L109,11 L106,28 Z", "kam", 3.4, skugga=None)
    c.form("M24,18 C10,24 6,42 14,62 C20,90 42,104 66,102 C92,100 104,80 104,58 L108,38 C108,20 86,18 80,32 C74,48 "
           "62,54 50,50 C42,46 38,28 24,18 Z", f, skugga=(-5, -13))
    c.streck("M17,32 Q26,40 32,52", 2.4)
    c.form("M34,62 C48,54 70,58 80,66 C76,84 56,90 44,82 Q36,74 34,62 Z", mork(f, .22), 3.2, skugga=None)
    c.streck("M46,68 Q58,68 68,72", 2.2)
    c.streck("M50,77 Q58,78 65,78", 2.2)
    c.form("M106,32 L123,40 L106,46 Z", "nabb", 3.2, skugga=None)
    c.form("M100,47 Q110,48 107,60 Q99,62 98,52 Z", "kam", 2.8, skugga=None)
    c.prick(96, 34, 3.4)


def gas(c: Ikon) -> None:
    f = "#f1ecdf"
    for x in (50, 64):
        c.streck([(x, 96), (x + 1, 112)], 4.8, "#cf7a22", spets=False)
        c.form([(x - 3, 116), (x + 1, 109), (x + 15, 117)], "#dd8a2c", 2.8, skugga=None)
    c.form("M6,58 C22,62 40,54 56,56 C70,58 76,54 77,42 C78,30 74,26 76,16 C80,4 100,4 102,18 C104,30 94,36 95,50 "
           "C100,80 84,100 56,100 C28,100 14,82 6,58 Z", f, skugga=(-4, -12), ton=.42)
    c.form("M22,68 C38,62 62,64 74,74 C62,90 40,92 28,82 Z", mork(f, .1), 3.2, skugga=None)
    c.streck("M38,72 Q52,72 62,77", 2.2)
    c.streck("M40,81 Q50,82 58,83", 2.2)
    c.form("M100,12 L122,20 Q120,28 101,26 Z", "#dd8a2c", 3.4, skugga=None)
    c.prick(92, 16, 3.0)


def abborre(c: Ikon) -> None:
    f = "#7f8f4c"
    c.form("M42,46 L52,18 L64,24 L74,20 L82,28 L92,48 Z", "#5d6b3d", 3.4, skugga=None)
    for a, b in (((56, 22), (58, 44)), ((66, 24), (68, 42)), ((76, 24), (78, 42))):
        c.streck([a, b], 2.2)
    c.form("M52,86 L46,108 L66,102 L70,88 Z", "#cf5a32", 3.4, skugga=None)
    c.form("M80,86 L84,106 L98,96 L94,82 Z", "#cf5a32", 3.4, skugga=None)
    c.form("M100,62 L122,38 Q116,64 124,90 L100,74 Z", "#cf5a32", 3.6, skugga=None)
    kropp = bana("M4,68 C18,44 42,38 64,42 C84,46 96,56 106,66 C96,78 82,88 60,92 C36,94 16,86 4,68 Z")
    c.form(kropp, f, skugga=None)
    c.fargfalt("M4,72 C30,82 70,82 104,68 L100,100 L10,100 Z", "#e9dfae", .8, inom=kropp)
    for x in (46, 60, 74, 87):
        c.fargfalt([(x - 4, 36), (x + 4, 36), (x + 1, 78), (x - 1, 78)], "#36401f", .85, inom=kropp)
    c.streck(kropp, KONTUR, slut=True)
    c.streck("M32,46 Q40,66 30,88", 2.8)
    c.prick(19, 62, 4.6, "#e9c04a")
    c.prick(19, 62, 2.6)
    c.streck("M5,69 Q12,74 17,73", 2.4)


# --- maten ------------------------------------------------------------------------------------


def mjol(c: Ikon) -> None:
    c.form("M46,36 L36,12 Q50,20 62,10 Q76,20 92,12 L82,36 Z", LIN, skugga=(-8, 0), ton=.4)
    kropp = bana("M46,36 C22,48 10,78 18,110 Q64,122 110,110 C118,78 106,48 82,36 Z")
    c.form(kropp, LIN, skugga=None)
    for x in (56, 68):
        c.fargfalt([(x, 34), (x + 5, 34), (x + 7, 120), (x - 1, 120)], "emalj_bla", .85, inom=kropp)
    c.skugga(kropp, LIN, (-13, -6), ton=.42)
    c.streck(kropp, KONTUR, slut=True)
    c.streck("M50,46 Q40,58 38,70", 2.2)
    c.streck("M82,48 Q92,60 93,72", 2.2)
    c.form("M43,32 Q64,40 85,32 L85,41 Q64,49 43,41 Z", SACK, 3.2, skugga=None)


def knackebrod(c: Ikon) -> None:
    f = "#c08c4e"
    r = c.rng

    def bit(v0: float, v1: float, cx: float, cy: float) -> None:
        """En bit av kakan mellan två vinklar, med hålet i mitten och brutna kanter."""
        n = max(6, int((v1 - v0) / 12))
        ytter = [(cx + 53 * math.cos(math.radians(v0 + (v1 - v0) * i / n)) + r.uniform(-.8, .8),
                  cy + 51 * math.sin(math.radians(v0 + (v1 - v0) * i / n))) for i in range(n + 1)]
        inre = [(cx + 13 * math.cos(math.radians(v1 + (v0 - v1) * i / 8)),
                 cy + 12.5 * math.sin(math.radians(v1 + (v0 - v1) * i / 8))) for i in range(9)]

        def brott(a, b):
            return [(a[0] + (b[0] - a[0]) * t + r.uniform(-2, 2), a[1] + (b[1] - a[1]) * t + r.uniform(-2, 2))
                    for t in (.25, .5, .75)]
        form = ytter + brott(ytter[-1], inre[0]) + inre + brott(inre[-1], ytter[0])
        c.form([(x + 2, y + 5) for x, y in form], mork(f, .3), KONTUR, skugga=None)
        c.form(form, f, KONTUR, skugga=(-5, -6), ton=.35)
        for rad, step in ((22, 26), (32, 19), (43, 15)):
            v = v0 + 9
            while v < v1 - 6:
                a = math.radians(v + r.uniform(-3, 3))
                c.prick(cx + rad * math.cos(a), cy + rad * .97 * math.sin(a), 2.3, "#6b421c")
                v += step

    bit(5, 292, 60, 66)
    bit(296, 361, 67, 60)


def pannkakor(c: Ikon) -> None:
    c.form("M4,92 Q64,82 124,92 Q112,116 64,117 Q16,116 4,92 Z", "#e9ecec", skugga=(-6, -8), ton=.4)
    c.streck("M14,99 Q64,112 114,99", 2.6, "emalj_bla")
    for i, y in enumerate((88, 77, 66, 55)):
        dx = (0, 3, -3, 1)[i]
        c.form(bana(f"M{16+dx},{y} C{16+dx},{y-20} {112+dx},{y-20} {112+dx},{y} C{112+dx},{y+18} {16+dx},{y+18} {16+dx},{y} Z"),
               "#e2b264", 3.4, skugga=(0, -6), ton=.4)
    c.fargfalt(oval(65, 53, 38, 9.5), "#a96a2c", .55)
    c.form("M44,50 C46,38 62,34 72,40 C88,40 92,52 82,56 C84,66 78,72 74,62 C62,62 42,60 44,50 Z", "hallon", 3.4,
           skugga=(-3, -4))
    c.fargfalt(oval(60, 45, 5, 2.4, -14), "#f0b8b8", .9)


def _korvbit(c: Ikon, d: str) -> None:
    c.form(d, "#a5452f", skugga=(-5, -7))


def korv(c: Ikon) -> None:
    f = "#a34a33"
    c.streck("M112,56 Q122,62 114,72", 5.4, spets=False)
    c.form("M10,38 C12,24 26,26 32,32 C52,46 78,42 94,30 C104,22 120,30 116,44 C110,62 82,74 58,72 C32,70 8,54 10,38 Z", f,
           skugga=(-4, -10))
    c.form("M10,88 C6,74 20,68 30,76 C50,90 76,88 92,74 C102,66 118,70 118,84 C114,104 84,120 58,118 C32,116 12,104 10,88 Z",
           f, skugga=(-4, -10))
    c.streck("M34,42 Q58,54 84,44", 3.0, "#e2a288")
    c.streck("M34,88 Q58,100 82,90", 3.0, "#e2a288")
    c.form("M106,46 L120,52 L121,74 L108,80 L112,64 Z", "#e6d3a8", 3.0, skugga=None)
    c.streck("M12,32 L4,22", 3.4)
    c.streck("M12,82 L3,76", 3.4)


def sylt(c: Ikon) -> None:
    kropp = bana("M30,42 C18,50 18,58 18,68 L20,108 Q64,122 108,108 L110,68 C110,58 110,50 98,42 Z")
    c.form(kropp, "#a3213c", skugga=(-14, -4))
    c.fargfalt("M22,50 L106,50 L106,58 Q64,66 22,58 Z", "#dfe6df", .75, inom=kropp)
    c.streck(kropp, KONTUR, slut=True)
    for x, y in ((40, 94), (58, 100), (92, 96), (76, 88), (88, 74), (50, 78)):
        c.prick(x, y, 3.2, "#6b1226")
    c.fargfalt("M27,64 L35,66 L36,100 L29,97 Z", "#efb4b4", .9)
    c.form("M22,40 L30,14 Q64,4 98,14 L106,40 L94,46 L84,41 L74,48 L64,42 L54,48 L44,41 L34,46 Z", "#e9e2cd",
           skugga=(-7, -3), ton=.38)
    c.streck("M27,28 Q64,40 101,28", 4.0, "falurott", spets=False)


def svagdricka(c: Ikon) -> None:
    c.form("M52,36 L52,44 C50,56 32,58 32,76 L34,112 Q64,122 94,112 L96,76 C96,58 78,56 76,44 L76,36 Z", GLAS,
           skugga=(-13, -2))
    c.fargfalt("M39,72 L46,66 L46,82 L39,82 Z", "#d6a36c", .8)
    c.form("M33,82 Q64,92 95,82 L94,104 Q64,114 34,104 Z", "#ead9a4", 3.0, skugga=(-10, 0), ton=.35)
    c.streck("M46,97 Q64,102 82,97", 3.2, "falurott")
    c.form("M50,36 L50,26 Q64,20 78,26 L78,36 Q64,42 50,36 Z", mork(GLAS, .15), 3.6, skugga=None)
    c.form("M52,22 C50,6 78,6 76,22 Q64,28 52,22 Z", "#f0eadb", skugga=(-5, -2), ton=.35)
    c.streck("M51,46 L46,34 L50,18", 2.8, spets=False)
    c.streck("M77,46 L82,34 L78,18", 2.8, spets=False)


def saft(c: Ikon) -> None:
    # En tillbringare: pipen till vänster och örat till höger skiljer den från burken och flaskan.
    c.streck("M88,44 C122,34 124,88 92,92", 9.5, spets=False)
    c.streck("M88,44 C122,34 124,88 92,92", 4.0, "#dfe6df", spets=False)
    kropp = bana("M20,22 L40,28 L88,24 C88,42 82,48 90,64 C100,86 96,106 86,116 Q58,124 34,116 C22,104 20,84 30,64 C36,50 34,38 20,22 Z")
    c.form(kropp, "#dfe6df", skugga=(-10, -3))
    c.fargfalt("M32,60 Q60,70 89,60 C100,84 98,106 86,115 Q58,122 34,115 C22,104 20,84 32,60 Z", "#c22f45", .95, inom=kropp)
    c.fargfalt(oval(60, 62, 28, 5.5), "#e2697a", .95, inom=kropp)
    c.streck(kropp, KONTUR, slut=True)
    c.fargfalt("M36,76 L43,78 L42,104 L36,100 Z", "#efb4b4", .9)
    for x, y in ((56, 60), (70, 62)):
        c.form(oval(x, y, 6.5), "hallon", 2.6, skugga=None)


def kaffe(c: Ikon) -> None:
    # Kokkaffepannan i koppar.
    c.form("M34,68 L6,42 L14,34 L42,52 Z", KOPPAR, skugga=None)
    c.streck("M92,54 C122,44 126,82 98,92", 9.0, spets=False)
    c.streck("M92,54 C122,44 126,82 98,92", 3.6, "#4c3b33", spets=False)
    c.form("M42,40 L22,104 Q62,122 104,104 L84,40 Z", KOPPAR, skugga=(-16, -2))
    c.fargfalt("M44,54 L51,53 L42,102 L33,100 Z", "#f2c9a2", .85)
    c.streck("M25,95 Q62,110 101,95", 2.4)
    c.form("M38,40 C40,24 86,24 88,40 Q63,50 38,40 Z", mork(KOPPAR, .1), skugga=(-8, -2))
    c.form(oval(63, 20, 8, 7), "#3a2c26", 3.4, skugga=None)


def surrogatkaffe(c: Ikon) -> None:
    pase = "#c39a63"
    c.form("M26,38 L22,112 Q58,120 96,112 L92,38 Z", pase, skugga=(-14, -3))
    c.form("M26,40 L34,8 L84,8 L92,40 Q60,46 26,40 Z", ljus(pase, .2), skugga=(-9, -3))
    c.form("M31,18 L34,6 L84,6 L87,18 Q60,22 31,18 Z", pase, 3.0, skugga=None)
    c.streck("M26,40 L36,62", 2.0)
    c.streck("M92,40 L82,62", 2.0)
    _ax(c, 59, 104, 0, 1.0, "#e6c25a")
    for x, y, a in ((94, 100, -30), (110, 110, 20), (84, 114, 8)):
        c.form(oval(x, y, 10, 7, a, n=14), "#5b3518", 2.8, skugga=None)
        c.streck(flytta([(-6, 0), (6, 0)], x, y, 1, a, (0, 0)), 1.8, "#d3a878")


# --- det man gör ------------------------------------------------------------------------------


def verktyg(c: Ikon) -> None:
    c.form(stav((78, 46), (24, 112), 14, 17), TRA, skugga=(-3, -4))
    c.streck([(68, 62), (36, 100)], 1.9, "#8a5f35")
    huvud = flytta(bana("M22,52 L22,76 L66,76 L72,72 L88,72 C100,74 108,82 114,88 C112,66 104,52 88,50 L72,54 L66,52 Z"),
                   6, -26, 1.0, 38)
    c.form(huvud, JARN, skugga=(-5, -8))
    c.streck(flytta([(34, 53), (34, 75)], 6, -26, 1.0, 38), 2.6)


def _skaft(c: Ikon, a, b, w=9.5) -> None:
    c.form(stav(a, b, w), TRA, 4.0, skugga=(-2, -3))


def rafsa(c: Ikon) -> None:
    _skaft(c, (12, 118), (76, 54))
    for t in (0.02, .2, .4, .6, .8, .98):
        x, y = 40 + 62 * t, 22 + 60 * t
        c.form(stav((x, y), (x + 15, y - 15), 9, 5), ljus(TRA, .3), 2.8, skugga=None)
    c.streck([(56, 74), (52, 42)], 4.0, spets=False)
    c.streck([(56, 74), (86, 74)], 4.0, spets=False)
    c.form(stav((34, 17), (107, 88), 15), "#d9b076", skugga=(-3, -5))


def hogaffel(c: Ikon) -> None:
    _skaft(c, (14, 118), (64, 62))
    for d in ("M60,68 C36,48 42,30 64,8", "M64,64 C74,50 84,38 98,22", "M60,68 C84,86 100,82 120,58"):
        c.streck(d, 11, spets=False)
    for d in ("M60,68 C36,48 42,30 64,8", "M64,64 C74,50 84,38 98,22", "M60,68 C84,86 100,82 120,58"):
        c.streck(d, 4.6, ljus(JARN, .25), spets=False)
    c.form(stav((52, 76), (68, 58), 15), JARN, 3.6, skugga=None)


def tralans(c: Ikon) -> None:
    # En tornerlans: randig stång, trubbig knopp och en tratt som skyddar handen.
    c.form(stav((10, 118), (30, 98), 9), TRA, 3.2, skugga=(-2, -3))
    stang = stav((34, 94), (112, 16), 16, 10)
    c.form(stang, "#ead9b4", 0, skugga=None)
    for t in (.34, .52, .69, .85):
        x, y = 40 + 72 * t, 88 - 72 * t
        c.fargfalt([(x - 14, y - 2), (x - 5, y - 11), (x + 14, y + 2), (x + 5, y + 11)], "falurott", .95, inom=stang)
    c.skugga(stang, "#ead9b4", (-3, -4))
    c.streck(stang, KONTUR, slut=True)
    c.form(oval(114, 14, 9), "#8a5230", skugga=(-3, -4))
    c.form("M17,84 Q12,92 24,104 Q36,116 44,111 L56,82 Q53,73 46,72 Z", "#a87a48", skugga=(-5, -5))
    c.streck("M17,84 Q22,93 30,98 Q37,106 44,111", 2.2)
    c.form(stav((8, 120), (15, 113), 16), "#5c3520", 3.0, skugga=None)


def slangbella(c: Ikon) -> None:
    c.form("M55,122 L55,84 C52,70 26,60 18,20 L34,13 C40,42 56,54 64,64 C72,54 88,42 94,13 L110,20 C102,60 76,70 73,84 "
           "L73,122 Q64,126 55,122 Z", "#a2754a", skugga=(-4, -3))
    for x0, x1 in ((27, 50), (101, 78)):
        c.streck([(x0, 28), (x1, 88)], 7.4, spets=False)
        c.streck([(x0, 28), (x1, 88)], 3.4, "falurott", spets=False)
    c.form("M44,84 Q64,92 84,84 L80,102 Q64,110 48,102 Z", "#6b4128", 3.2, skugga=(-4, -4))
    for x in (27, 101):
        c.form(stav((x - 10, 28), (x + 10, 27), 9), "#d9c9a3", 2.8, skugga=None)


def kastrullock(c: Ikon) -> None:
    c.form(oval(62, 70, 57, 48, 8), "emalj_bla", skugga=None)
    c.form(oval(61, 67, 48, 39, 8), "#eeeae0", 2.8, skugga=(-8, -9), ton=.36)
    c.streck(oval(61, 66, 32, 25, 8), 2.2, "#8f8b82", slut=True)
    c.fargfalt(oval(33, 50, 9, 4, -46), "#ffffff", .95)
    c.fargfalt("M96,92 L106,84 L110,92 L100,99 Z", "#2e2824", .9)       # där emaljen har gått
    c.form("M50,62 L54,44 L72,44 L76,62 Q63,70 50,62 Z", "#4a3a33", 3.4, skugga=None)
    c.form(oval(63, 40, 19, 13), "#33291f", skugga=None)
    c.fargfalt(oval(57, 36, 6, 2.6, -10), "#b8a794", .9)


def _fingerborg(c: Ikon, x, y, s, rot, farg) -> None:
    t = lambda d: flytta(bana(d), x - 64, y - 64, s, rot)
    c.form(t("M32,96 L42,36 C44,18 84,18 86,36 L96,96 Q64,108 32,96 Z"), farg, skugga=(-12, -2))
    for yy, n in ((36, 3), (48, 4), (60, 4), (72, 5)):
        for i in range(n):
            w = 15 + (yy - 36) * .2
            px = 64 + (i - (n - 1) / 2) * (2 * w / (n - 1)) * .95
            (qx, qy), = flytta([(px, yy + 2.4 * math.cos((px - 64) / 14))], x - 64, y - 64, s, rot)
            c.prick(qx, qy, 2.5 * s ** .5, mork(farg, .65))
    c.form(t("M29,86 Q64,99 99,86 L101,100 Q64,114 27,100 Z"), ljus(farg, .3), 3.4, skugga=None)


def syfingerborgar(c: Ikon) -> None:
    _fingerborg(c, 82, 52, .84, 10, "#c9a04a")
    _fingerborg(c, 42, 74, .86, -10, "#a9b0b2")


def stickad_mossa(c: Ikon) -> None:
    f = "#5d7ea6"
    kropp = bana("M20,88 C18,54 36,32 64,30 C92,32 110,54 108,88 Q64,102 20,88 Z")
    c.form(kropp, f, skugga=None)
    for i in range(7):
        x = 24 + i * 13.4
        c.fargfalt([(x, 72), (x + 6.7, 58), (x + 13.4, 72), (x + 6.7, 79)], "#f0e8d6", .95, inom=kropp)
    c.fargfalt("M30,50 Q64,40 98,50 L101,56 Q64,46 27,56 Z", "#f0e8d6", .95, inom=kropp)
    c.skugga(kropp, f, (-12, -4))
    c.streck(kropp, KONTUR, slut=True)
    c.form("M14,82 Q64,98 114,82 L116,106 Q64,122 12,106 Z", "falurott", skugga=(-10, -3))
    for i in range(1, 9):
        x = 14 + i * 11.2
        yy = 9 * math.sin(math.pi * i / 9)
        c.streck([(x, 87 + yy), (x, 106 + yy)], 2.2)
    c.form("M64,4 L70,9 L80,8 L80,17 L87,23 L79,29 L78,38 L69,35 L62,40 L56,34 L46,35 L47,26 L40,20 L49,15 L51,7 L59,10 Z",
           "#f0e8d6", 3.8, skugga=(-4, -5), ton=.38)


def _hjul(c: Ikon, x, y, r, farg=TRA, ekrar=4, dack: str | None = None, nav=.2) -> None:
    c.form(oval(x, y, r), dack or farg, skugga=None)
    if dack:
        c.form(oval(x, y, r * .6), farg, 2.8, skugga=(-3, -3))
        c.prick(x, y, r * .16)
        return
    c.form(oval(x, y, r * .68), "#f4ecd9", 2.6, skugga=None)
    for i in range(ekrar):
        a = math.pi * i / ekrar + .3
        dx, dy = r * .7 * math.cos(a), r * .7 * math.sin(a)
        c.streck([(x - dx, y - dy), (x + dx, y + dy)], 4.0, spets=False)
    c.form(oval(x, y, r * nav + 1), mork(farg, .2), 2.6, skugga=None)


def vedkatapult(c: Ikon) -> None:
    c.form(stav((92, 96), (34, 22), 10), "#b98a52", 4.0, skugga=None)
    c.form("M8,24 C10,40 34,46 46,28 L40,16 Z", "#8a5230", 3.8, skugga=(-3, -4))
    c.form(stav((10, 20), (44, 8), 17), VED, 3.8, skugga=(-3, -4))
    c.prick(41, 9, 2.0, "#8a5f35")
    c.form(stav((56, 92), (74, 44), 11), TRA, 4.0, skugga=None)
    c.form(stav((96, 92), (76, 44), 11), TRA, 4.0, skugga=(-3, 0))
    c.form(oval(75, 45, 8.5), JARN, 3.4, skugga=None)
    c.form(stav((10, 92), (122, 92), 15), TRA, skugga=(0, -5))
    _hjul(c, 32, 102, 18, "#a87a48", 3)
    _hjul(c, 98, 102, 18, "#a87a48", 3)


def traktor(c: Ikon) -> None:
    c.streck("M94,48 L94,16", 9, spets=False)
    c.streck("M94,46 L94,19", 3.6, STAL, spets=False)
    c.form("M44,64 L44,50 L58,46 L110,50 Q118,52 118,62 L116,84 L44,86 Z", "#8b9692", skugga=(-4, -10))
    for x in (101, 107, 113):
        c.streck([(x, 58), (x, 78)], 2.2)
    c.streck("M62,58 L92,60", 2.4)
    c.streck("M58,48 L48,28", 5, spets=False)
    c.streck("M38,34 L58,24", 6, spets=False)
    c.form("M8,40 Q14,36 18,42 L20,54 L36,54 L36,62 L14,62 Z", "#4a3a33", 3.6, skugga=None)
    c.form("M4,70 C8,46 56,42 68,74 L60,80 L8,80 Z", "#8b9692", skugga=(-4, -8))
    _hjul(c, 36, 86, 32, "falurott", dack="#4a4340")
    _hjul(c, 104, 100, 18, "falurott", dack="#4a4340")


def bensin(c: Ikon) -> None:
    c.form("M88,30 L104,12 L116,20 L104,42 Z", mork("falurott", .3), 3.8, skugga=None)
    c.streck("M36,28 L40,12 L76,12 L80,28", 9.5, spets=False)
    c.streck("M36,28 L40,12 L76,12 L80,28", 4.0, "falurott", spets=False)
    c.form("M16,36 Q16,27 26,27 L92,27 L108,44 L108,106 Q108,116 98,116 L26,116 Q16,116 16,106 Z", "falurott",
           skugga=(-9, -8))
    c.streck("M34,46 L88,100", 4.2, "#6d2417", spets=False)
    c.streck("M88,46 L34,100", 4.2, "#6d2417", spets=False)
    c.streck("M27,42 L27,98", 3.2, "#e7a08d")
    c.form(oval(61, 73, 15), "#ead9a4", 3.0, skugga=None)
    c.form("M61,63 C68,72 69,82 61,82 C53,82 54,72 61,63 Z", "#3a2c26", 0, skugga=None)


VAROR = [timmer, brador, ved, sten, vatten, skrot, jarn, sad, potatis, ho, mjol, agg, mjolk, gris, ull, skinn, lader,
         hona, gas, sugga, hallon, kart, abborre, knackebrod, pannkakor, korv, sylt, svagdricka, kaffe, surrogatkaffe,
         verktyg, rafsa, hogaffel, kastrullock, tralans, slangbella, stickad_mossa, syfingerborgar, vedkatapult, traktor,
         bensin, saft]

# Bilderna behövs bara i en storlek: 128 px räcker till 64 px även på en skärm med dubbel upplösning.
ZOOMS = (1,)


def rita(funktion, frö: int) -> str:
    c = Ikon(frö)
    funktion(c)
    return c.to_svg()


def build() -> dict[str, str]:
    return {f.__name__: rita(f, 1958 + 31 * i) for i, f in enumerate(VAROR)}
