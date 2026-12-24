"""
Varorna som de bärs på ryggen: <id>_bars. Visas i ungefär en fjärdedels storlek (30 px vid en
figur på 96), så formerna är färre och grövre än i ikonen.

Figuren går åt höger. Nederkanten av det som bärs ligger vid (64, 122) och ryggen är till höger.
Varor som saknas här bärs med sin vanliga ikon, förminskad.
"""
from __future__ import annotations

from typing import Callable

from . import kommande, varor as v
from .pensel import Ikon, bana, flytta, ljus, mork, oval, stav

REP = "#d9c08a"


def _i(c: Ikon, ritning: Callable[[Ikon], None], x: float, y: float, s: float, rot: float = 0) -> None:
    """Ritar en ikon med mitten i (x, y), förminskad men med full pennbredd."""
    gammal, c.penna = c.penna, 1.15 / s ** .8
    with c.group(f"translate({x},{y}) rotate({rot}) scale({s}) translate(-64,-64)"):
        ritning(c)
    c.penna = gammal


def _kont(c: Ikon, innehall: Callable[[Ikon], None]) -> None:
    """Pysslingens flätade kont med något som sticker upp."""
    c.form("M18,60 Q64,44 110,60 Q64,78 18,60 Z", "#7a5a2c", skugga=None)
    # Det som sitter i konten syns bara ovanför kanten.
    c.raw(f'<g clip-path="url(#{c.klipp("M-20,-20 H148 V60 H112 Q64,80 16,60 H-20 Z")})">')
    innehall(c)
    c.raw("</g>")
    kropp = bana("M16,60 Q64,80 112,60 L102,116 Q64,126 26,116 Z")
    c.form(kropp, "halmgult", skugga=(-14, -2))
    for y in (76, 90, 104):
        c.streck(f"M{16+(y-60)*.18},{y-6} Q64,{y+12} {112-(y-60)*.18},{y-6}", 2.6, "#7a5a2c", spets=False)
    for x0, x1 in ((34, 40), (54, 56), (74, 72), (94, 88)):
        c.streck([(x0, 72), (x1, 118)], 2.6, "#7a5a2c", spets=False)
    c.streck(kropp, 4.2, slut=True)
    c.streck("M15,61 Q64,81 113,61", 8.5, spets=False)
    c.streck("M17,61 Q64,80 111,61", 4.2, "#a9803f", spets=False)


def _rep(c: Ikon, d: str) -> None:
    c.streck(d, 8, spets=False)
    c.streck(d, 4, REP, spets=False)


def timmer(c: Ikon) -> None:
    v._stock(c, 34, 98, 25, 46, -66)
    _rep(c, "M36,58 Q62,64 78,86")


def brador(c: Ikon) -> None:
    for x, y, h in ((66, 10, 104), (46, 4, 110), (28, 14, 106)):
        c.form([(x, y), (x + 26, y + 4), (x + 28, y + h), (x + 1, y + h + 2)], "#ddb676", 4.4, skugga=(-6, 0))
    c.streck([(40, 24), (41, 60)], 2.4, "#8a5f35")
    c.streck([(60, 16), (61, 50)], 2.4, "#8a5f35")
    _rep(c, "M24,80 Q60,90 98,78")


def ved(c: Ikon) -> None:
    for x, y, r in ((44, 34, 20), (82, 36, 20), (28, 68, 21), (64, 68, 21), (100, 68, 20), (46, 101, 20), (84, 101, 20)):
        c.form(oval(x, y, r, r * .92, n=9), v.VED, 4.4, skugga=(-4, -5))
        c.streck([(x - 7, y + 4), (x + 6, y - 5)], 2.4, "#8a5f35")
    _rep(c, "M8,60 Q64,44 121,58")


def sten(c: Ikon) -> None:
    c.form("M12,96 L18,46 L46,20 L90,18 L116,50 L118,98 L94,118 L32,118 Z", "granit", 4.4, skugga=(-12, -12))
    _rep(c, "M46,20 Q58,70 48,118")
    _rep(c, "M14,72 Q64,86 118,70")


def skrot(c: Ikon) -> None:
    def i(c):
        _i(c, v.skrot, 66, 48, .74, -30)
    _kont(c, i)


def jarn(c: Ikon) -> None:
    for x, y in ((10, 118), (16, 88)):
        c.form([(x, y), (x + 9, y - 29), (x + 88, y - 29), (x + 98, y)], v.JARN, 4.4, skugga=(-5, -10))
        c.streck([(x + 14, y - 24), (x + 80, y - 24)], 2.6, ljus(v.JARN, .5))
    _rep(c, "M46,58 Q38,88 46,119")
    _rep(c, "M84,58 Q90,88 82,119")


def potatis(c: Ikon) -> None:
    def i(c):
        v._potatis(c, 64, 26, 23, 17, 8)
        v._potatis(c, 38, 48, 24, 18, -24)
        v._potatis(c, 88, 48, 25, 18, 22)
    _kont(c, i)


def ho(c: Ikon) -> None:
    c.form("M10,66 C6,30 34,10 64,12 C98,10 122,32 118,68 C120,102 94,120 64,118 C32,120 8,100 10,66 Z", "#c0b35c", 4.0,
           skugga=(-12, -10))
    r = c.rng
    for _ in range(26):
        x, y = r.uniform(24, 98), r.uniform(26, 96)
        c.streck([(x, y), (x + r.uniform(-12, 12), y + r.uniform(8, 16))], 2.8, r.choice(["#75702f", "#efe6a6"]))
    for a, b in (((22, 32), (8, 20)), ((104, 30), (120, 18)), ((64, 14), (60, 2)), ((14, 88), (2, 96)), ((112, 92), (125, 98))):
        c.streck([a, b], 3.6, "#3d3a1c")
    _rep(c, "M44,14 Q34,64 46,117")
    _rep(c, "M86,14 Q94,64 84,117")


def hallon(c: Ikon) -> None:
    def i(c):
        for x, y in ((64, 24), (38, 38), (90, 38), (64, 52), (35, 58), (93, 58)):
            c.form(oval(x, y, 18, 17), "hallon", 4.0, skugga=None)
            for dx, dy in ((-7, -5), (5, -7), (-1, 5), (9, 4)):
                c.fargfalt(oval(x + dx, y + dy, 3.4, 3, n=8), "#e08a98", .9)
        c.form("M50,12 L60,16 L64,4 L69,15 L80,11 L71,23 L57,23 Z", "#7f9142", 3.4, skugga=None)
    _kont(c, i)


def kart(c: Ikon) -> None:
    def i(c):
        for x, y in ((64, 28), (38, 42), (90, 42), (64, 54)):
            c.form(oval(x, y, 18, 19), "#a3b64f", 4.2, skugga=(-6, -6))
            c.fargfalt(oval(x - 6, y - 8, 3.4, 5, 25), "#e6edb4", .9)
    _kont(c, i)


def agg(c: Ikon) -> None:
    def i(c):
        v._agg(c, 64, 42, .98, 6, "#f3e8cf")
    _kont(c, i)


def hona(c: Ikon) -> None:
    def i(c):
        _i(c, v.hona, 60, 50, .8)
    _kont(c, i)


def gas(c: Ikon) -> None:
    def i(c):
        _i(c, v.gas, 62, 54, .82)
    _kont(c, i)


def gris(c: Ikon) -> None:
    def i(c):
        _i(c, v.gris, 54, 48, .86, -20)
    _kont(c, i)


def ko(c: Ikon) -> None:
    """En hel ko får inte plats i en kont. Hon tittar ut."""
    def i(c):
        _i(c, kommande.ko, 62, 46, .86, -6)
    _kont(c, i)


def hast(c: Ikon) -> None:
    def i(c):
        _i(c, kommande.hast, 60, 44, .84)
    _kont(c, i)


def abborre(c: Ikon) -> None:
    def i(c):
        _i(c, v.abborre, 44, 42, .72, 74)
        _i(c, v.abborre, 82, 40, .74, 104)
    _kont(c, i)


def ull(c: Ikon) -> None:
    c.form("M14,72 C4,50 20,32 34,34 C38,14 66,10 76,24 C96,16 114,32 110,50 C124,64 122,90 106,96 C100,116 74,120 64,110 "
           "C48,122 24,112 24,96 C10,92 8,82 14,72 Z", "#ddd4c0", 4.4, skugga=(-9, -10))
    for x, y in ((40, 56), (90, 58), (42, 92), (88, 90)):
        c.streck(f"M{x-8},{y+2} q8,-14 16,-2 q0,9 -8,7", 2.8, "#6e6252")
    _rep(c, "M64,20 Q56,66 64,110")
    _rep(c, "M12,72 Q64,80 116,70")


def skinn(c: Ikon) -> None:
    c.form("M12,46 C8,24 30,22 34,30 L98,26 C118,24 122,46 116,60 L118,92 C116,110 96,110 92,102 L36,106 C16,112 8,96 14,82 Z",
           "#dba888", 4.4, skugga=(-6, -14))
    c.streck("M22,60 Q64,54 110,58", 2.8, "#7e4a33")
    _rep(c, "M42,29 Q36,66 42,106")
    _rep(c, "M88,27 Q92,66 86,103")


def knackebrod(c: Ikon) -> None:
    def i(c):
        for x in (86, 64, 42):
            c.form(oval(x, 50, 27, 42), "#c08c4e", 4.2, skugga=(-6, -4))
            c.form(oval(x, 40, 5, 9), "#4a2e18", 2.6, skugga=None)
        for dx, dy in ((-10, -14), (10, -10), (-12, 6), (12, 8)):
            c.prick(42 + dx, 42 + dy, 2.8, "#6b421c")
    _kont(c, i)


def pannkakor(c: Ikon) -> None:
    def i(c):
        for k, y in enumerate((58, 47, 36, 25)):
            dx = (0, 3, -3, 1)[k]
            c.form(bana(f"M{24+dx},{y} C{24+dx},{y-18} {104+dx},{y-18} {104+dx},{y} C{104+dx},{y+17} {24+dx},{y+17} {24+dx},{y} Z"),
                   "#e2b264", 4.2, skugga=(0, -6))
        c.fargfalt(oval(65, 23, 28, 7), "#a96a2c", .55)
    _kont(c, i)


def korv(c: Ikon) -> None:
    def i(c):
        for d in ("M22,66 C16,36 28,8 44,12 C60,18 54,42 50,66 Z", "M52,68 C48,40 54,2 70,4 C86,8 82,42 80,68 Z",
                  "M80,66 C78,42 84,14 98,16 C114,20 110,46 106,64 Z"):
            c.form(d, "#a34a33", 4.4, skugga=(-6, -4))
        c.streck("M66,14 Q62,28 62,44", 3.4, "#e2a288")
        c.streck([(70, 5), (74, -3)], 4)
    _kont(c, i)


def sylt(c: Ikon) -> None:
    def i(c):
        _i(c, v.sylt, 38, 44, .56)
        _i(c, v.sylt, 86, 42, .58)
    _kont(c, i)


def svagdricka(c: Ikon) -> None:
    def i(c):
        _i(c, v.svagdricka, 42, 44, .72, -4)
        _i(c, v.svagdricka, 86, 44, .72, 4)
    _kont(c, i)


def saft(c: Ikon) -> None:
    def i(c):
        _i(c, v.saft, 38, 44, .66)
        _i(c, v.saft, 88, 44, .66)
    _kont(c, i)


def kaffe(c: Ikon) -> None:
    def i(c):
        _i(c, v.kaffe, 62, 42, .72)
    _kont(c, i)


def verktyg(c: Ikon) -> None:
    def i(c):
        c.form(stav((44, 70), (36, 22), 11), v.TRA, 4.2, skugga=(-3, 0))
        c.form("M12,16 L16,32 L52,28 L64,34 Q64,18 48,10 Z", v.JARN, 4.4, skugga=(-3, -6))
        c.form("M74,68 L76,30 L70,10 Q84,2 98,10 L94,30 L98,68 Z", "#b5814a", 4.4, skugga=(-5, 0))
        c.form(oval(84, 19, 4, 6), "#4a2e18", 2.6, skugga=None)
    _kont(c, i)


def syfingerborgar(c: Ikon) -> None:
    def i(c):
        v._fingerborg(c, 92, 46, .56, 14, "#c9a04a")
        v._fingerborg(c, 36, 46, .56, -14, "#a9b0b2")
        v._fingerborg(c, 64, 38, .6, 0, "#c9a04a")
    _kont(c, i)


def _upp(c: Ikon, ritning: Callable[[Ikon], None], s: float = .82) -> None:
    """Skaftade saker bärs med huvudet uppåt."""
    c.penna = 1.25
    with c.group(f"translate(64,64) rotate(-43) scale({s}) translate(-64,-64)"):
        ritning(c)


def rafsa(c: Ikon) -> None:
    _upp(c, v.rafsa)


def hogaffel(c: Ikon) -> None:
    _upp(c, v.hogaffel)


def tralans(c: Ikon) -> None:
    _upp(c, v.tralans, .76)


BARS = [timmer, brador, ved, sten, skrot, jarn, potatis, ho, hallon, kart, agg, hona, gas, gris, abborre, ull, skinn,
        knackebrod, pannkakor, korv, sylt, svagdricka, kaffe, verktyg, syfingerborgar, rafsa, hogaffel, tralans, saft, ko, hast]

ZOOMS = (1,)


def build() -> dict[str, str]:
    return {f"{f.__name__}_bars": v.rita(f, 4100 + 17 * i) for i, f in enumerate(BARS)}
