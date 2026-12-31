"""
Gränssnittets symboler, i samma bläck och akvarell som varorna. 128 px, visade i 20-48 px.

Flikarna och verktygen är saker från gården. Spelets reglage (paus, hastighet, stäng, pilar) är
penseldrag i en färg. Formationens kommandon är hjälmar i led, med pilar.
"""
from __future__ import annotations

import math
from typing import Callable

from goods.pensel import KONTUR, STRECK, Ikon, bana, flytta, ljus, mork, oval, stav
from goods import varor

ROD = "falurott"
GRON = "mossgront"
TRA = varor.TRA


def _pil(c: Ikon, d: str, farg: str = ROD, bredd: float = 13, huvud: float = 17) -> None:
    """En pil längs en bana, som ett penseldrag med kontur."""
    p = bana(d, steg=14)
    slut, fore = p[-1], p[-4] if len(p) > 4 else p[0]
    ln = math.dist(slut, fore)
    ux, uy = (slut[0] - fore[0]) / ln, (slut[1] - fore[1]) / ln
    hals = (slut[0] - ux * huvud * .9, slut[1] - uy * huvud * .9)
    linje = [q for q in p if (q[0] - hals[0]) * ux + (q[1] - hals[1]) * uy < 0 or math.dist(q, slut) > huvud * 1.6] + [hals]
    v, h = [], []
    for i, q in enumerate(linje):
        a, b = linje[max(0, i - 1)], linje[min(len(linje) - 1, i + 1)]
        l2 = math.dist(a, b) or 1
        nx, ny = -(b[1] - a[1]) / l2, (b[0] - a[0]) / l2
        w = bredd / 2 * (.75 + .25 * i / max(1, len(linje) - 1))
        v.append((q[0] + nx * w, q[1] + ny * w))
        h.append((q[0] - nx * w, q[1] - ny * w))
    nx, ny = -uy, ux
    spets = [(hals[0] + nx * huvud, hals[1] + ny * huvud), slut, (hals[0] - nx * huvud, hals[1] - ny * huvud)]
    c.form(v + spets + h[::-1], farg, 3.4, skugga=None)


# --- flikarna -----------------------------------------------------------------------------------


def bygg(c: Ikon) -> None:
    # Ett husbygge: stommen står, halva taket är lagt.
    for a, b in (((22, 116), (22, 60)), ((64, 116), (64, 58)), ((106, 116), (106, 60))):
        c.form(stav(a, b, 11), TRA, 3.6, skugga=(-3, 0))
    c.form(stav((16, 88), (112, 88), 9), TRA, 3.4, skugga=(0, -3))
    c.form([(28, 116), (28, 93), (58, 93), (58, 116)], ROD, 3.2, skugga=(-3, -4))
    c.streck([(43, 94), (43, 115)], STRECK)
    c.form(stav((12, 60), (116, 60), 11), TRA, 3.6, skugga=(0, -3))
    c.form(stav((64, 14), (118, 62), 11), TRA, 3.6, skugga=(-3, -3))
    c.form(stav((64, 38), (64, 56), 9), TRA, 3.2, skugga=None)
    c.form("M4,64 L58,10 L74,10 L36,62 Z", "takpapp", skugga=(-4, -5))
    c.streck([(24, 47), (46, 50)], STRECK, "#cfc6b4")
    c.streck([(42, 29), (59, 32)], STRECK, "#cfc6b4")


def forrad(c: Ikon) -> None:
    # En hylla i boden: säck, burk och låda.
    with c.group("translate(4,8) scale(.46)"):
        c.penna = 1.7
        varor.mjol(c)
    with c.group("translate(66,8) scale(.45)"):
        varor.sylt(c)
    c.penna = 1.0
    c.form("M6,64 L122,62 L122,74 L6,76 Z", TRA, skugga=(0, -4))
    c.form("M20,86 L108,85 L106,112 L22,113 Z", "#b98a4e", 3.6, skugga=(-6, -5))
    c.streck([(21, 99), (107, 98)], STRECK)
    c.streck([(54, 92), (74, 92)], 5)
    c.form("M6,112 L122,110 L122,121 L6,123 Z", TRA, skugga=(0, -4))
    for x in (9, 119):
        c.streck([(x, 4), (x, 120)], 6, spets=False)
        c.streck([(x, 6), (x, 118)], 2.6, TRA, spets=False)


def _i(x: float, y: float, s: float):
    """Flyttar och förminskar en bana som är ritad med ansiktets mitt i (64, 74)."""
    def t(d):
        return flytta(bana(d) if isinstance(d, str) else d, x - 64, y - 74, s)
    return t


def _pyssling(c: Ikon, x: float, y: float, s: float, vante: str, rand: str, troja: str, har: str) -> None:
    """Huvudet på en pyssling från sidan, som i art/people: en vante på huvudet, stort öra och lång näsa."""
    t = _i(x, y, s)
    c.form(t("M28,132 C26,112 40,104 60,104 C84,104 94,114 94,132 Z"), troja, skugga=(-6, -4))
    c.form(t("M34,60 C30,84 38,102 52,106 L60,62 Z"), har, 3.0, skugga=None)
    # Ansiktet med näsan rakt fram.
    c.form(t("M44,56 C40,86 48,104 68,106 C84,107 92,100 92,92 C106,94 121,88 120,80 C119,73 104,74 95,72 C96,66 95,60 94,54 Z"), "hud", 3.6, skugga=(-6, -5))
    c.form(t("M46,64 C36,54 22,56 22,68 C23,80 36,86 46,82 Z"), "hud", 3.2, skugga=(-3, -4))
    c.fargfalt(t(oval(76, 86, 7, 5)), "hud_rod", .6)
    (ox, oy), = t([(83, 66)])
    c.prick(ox, oy, 5.4)
    c.streck(t("M74,96 Q82,99 88,95"), 2.8)
    # Vanten: tummen bakåt, två ränder och ett uppvikt mudd.
    c.form(t("M42,30 C28,30 14,18 18,8 C24,-2 40,8 50,18 Z"), vante, 3.4, skugga=None)
    kropp = "M40,42 C34,16 36,-20 60,-22 C86,-24 100,10 98,42 Z"
    c.form(t(kropp), vante, skugga=(-8, -4))
    for y0 in (-4, 18):
        c.streck(t(f"M{41 if y0 > 0 else 46},{y0 + 3} Q68,{y0 - 5} {92 if y0 > 0 else 85},{y0 + 1}"), 7, rand, spets=False)
    c.form(t("M32,60 C30,50 32,42 34,38 Q68,28 102,38 C105,44 106,52 104,58 Q68,48 32,60 Z"), ljus(vante, .3), 3.4, skugga=(-5, 0))


def _drang(c: Ikon, x: float, y: float, s: float, keps: str, skjorta: str, har: str, mustasch: str | None = None) -> None:
    """Huvudet på en dräng från sidan: platt keps, stor näsa och krage."""
    t = _i(x, y, s)
    c.form(t("M20,134 C20,114 36,106 56,106 C82,106 96,114 96,134 Z"), skjorta, skugga=(-6, -4))
    c.form(t("M44,92 L74,92 L76,112 L42,112 Z"), "hud", 3.0, skugga=(-4, -2))
    c.form(t("M40,104 L58,114 L76,104 L82,114 L62,124 L36,114 Z"), "prastkrage", 2.8, skugga=None)
    c.form(t("M34,44 C32,60 34,74 42,80 L56,48 Z"), har, 3.0, skugga=None)
    c.form(t("M44,44 C40,72 46,98 64,102 C80,105 90,98 89,88 C104,90 119,86 118,77 C116,70 101,68 93,58 L92,44 Z"), "hud", 3.6, skugga=(-6, -5))
    c.form(t(oval(48, 68, 7, 10)), "hud", 2.8, skugga=None)
    c.fargfalt(t(oval(72, 80, 7, 5)), "hud_rod", .5)
    (ox, oy), = t([(82, 58)])
    c.prick(ox, oy, 4.8)
    if mustasch:
        c.form(t("M70,90 C78,82 92,84 98,92 C88,96 78,97 70,90 Z"), mustasch, 2.6, skugga=None)
    else:
        c.streck(t("M72,92 Q80,94 87,91"), 2.8)
    # Kepsen, med skärmen framåt.
    c.form(t("M88,40 C104,38 122,44 124,52 C112,54 100,52 88,50 Z"), mork(keps, .25), 3.2, skugga=None)
    c.form(t("M30,48 C22,28 38,10 66,10 C94,10 108,26 104,42 Q68,40 30,48 Z"), keps, skugga=(-8, -5))
    c.streck(t("M36,40 Q66,30 100,36"), 2.6)


def folk_torpet(c: Ikon) -> None:
    _pyssling(c, 86, 72, .64, "#b4473a", "#ecdcb8", "#6d6a4c", "#b8743e")
    _pyssling(c, 48, 82, .80, "#dda63a", "#b4532f", "#a5553f", "#c9ab68")


def folk_storgarden(c: Ikon) -> None:
    _drang(c, 86, 60, .72, "#8a6a4a", "#b9c3cc", "#6b4a33", "#6b4a33")
    _drang(c, 46, 72, .86, "#7d8186", "#ece6d6", "#5d4636")


def arme(c: Ikon) -> None:
    # Räfsan och högaffeln i kors, med huvudena uppåt.
    c.penna = 1.15
    with c.group("translate(76,66) rotate(-19) scale(.86) translate(-64,-64)"):
        varor.rafsa(c)
    with c.group("translate(52,66) rotate(-68) scale(.86) translate(-64,-64)"):
        varor.hogaffel(c)
    c.penna = 1.0


# --- bygga --------------------------------------------------------------------------------------


def stig(c: Ikon) -> None:
    c.form("M6,104 C2,70 20,34 60,26 C96,20 124,44 122,84 C120,112 88,120 60,118 C32,120 10,118 6,104 Z", "ang", 3.2,
           skugga=(-5, -6))
    vag = bana("M34,119 C30,96 84,92 78,70 C74,54 44,56 48,38 L52,27 L70,25 C66,44 106,46 104,72 C102,96 66,98 72,118 Z")
    c.form(vag, "grus", 3.0, skugga=None)
    for x, y in ((56, 106), (76, 92), (90, 72), (72, 54), (58, 40)):
        c.form(oval(x, y, 5.5, 3.6), "jord_mork", 0, skugga=None)
    for x, y in ((20, 84), (28, 58), (104, 100)):
        c.streck([(x - 5, y - 8), (x, y), (x + 5, y - 9)], 2.6, "mossgront_mork")


def grusvag(c: Ikon) -> None:
    # Stigens tuva, men vägen är rak, ljus och bred, med kantsten på båda sidor.
    c.form("M6,104 C2,70 20,34 60,26 C96,20 124,44 122,84 C120,112 88,120 60,118 C32,120 10,118 6,104 Z", "ang", 3.2,
           skugga=(-5, -6))
    c.form("M26,119 L47,27 L80,25 L103,117 Z", "#e2dccb", 3.0, skugga=None)
    for x, y in ((52, 108), (76, 104), (62, 88), (83, 84), (55, 70), (72, 62), (63, 46)):
        c.prick(x, y, 2.6, "#a79f8d")
    for v, h, r in (((25, 112), (104, 110), 9), ((31, 88), (97, 87), 8), ((37, 66), (91, 65), 7), ((42, 46), (86, 45), 6), ((46, 30), (81, 29), 5)):
        for x, y in (v, h):
            c.form(oval(x, y, r, r * .74), "granit", 2.8, skugga=(-2, -2))


def gardsgard(c: Ikon) -> None:
    # Stengärdsgård.
    g = "granit"
    for d, f in (("M4,112 L8,86 L34,82 L44,94 L42,116 L10,118 Z", g), ("M42,116 L46,90 L68,84 L84,92 L84,116 Z", mork(g, .15)),
                 ("M84,116 L86,92 L104,84 L122,92 L124,114 Z", ljus(g, .15)), ("M14,84 L20,60 L46,56 L60,66 L58,86 L38,90 Z", ljus(g, .15)),
                 ("M58,86 L62,64 L88,58 L98,70 L96,88 L76,92 Z", g), ("M96,86 L98,66 L112,62 L120,72 L118,90 Z", mork(g, .15)),
                 ("M34,60 L40,40 L62,34 L74,44 L72,62 L52,66 Z", mork(g, .1)), ("M72,62 L76,44 L94,42 L104,54 L98,66 Z", ljus(g, .2))):
        c.form(d, f, 3.4, skugga=(-6, -6))
    c.fargfalt("M22,62 Q36,54 46,60 Q38,68 26,68 Z", GRON, .6)
    c.fargfalt("M88,94 Q100,86 108,92 Q100,98 92,98 Z", GRON, .6)


def staket(c: Ikon) -> None:
    for y in (62, 94):
        c.form(stav((3, y), (125, y - 2), 11), mork("knutvirke", .12), 3.2, skugga=(0, -3))
    for i, x in enumerate((8, 32, 56, 80, 104)):
        y = (30, 26, 32, 27, 31)[i]
        c.form([(x, 118), (x + 1, y + 12), (x + 8, y), (x + 16, y + 12), (x + 16, 118)], "knutvirke", 3.6, skugga=(-4, 0))


def riv(c: Ikon) -> None:
    # Kofoten och den avbrutna brädan.
    c.form("M4,72 L46,62 L40,74 L54,76 L46,86 L50,92 L6,100 Z", TRA, skugga=(-3, -5))
    c.form("M124,58 L78,68 L84,78 L70,82 L78,90 L72,98 L124,88 Z", TRA, skugga=(-3, -5))
    c.streck("M14,86 L38,80", 2.0, "#8a5f35")
    c.streck("M92,80 L116,74", 2.0, "#8a5f35")
    c.form("M29,120 L42,122 L74,44 C80,28 92,24 98,34 L94,52 L104,42 L110,52 L114,28 C104,4 74,8 63,36 Z", ROD,
           skugga=(-4, -4))


# --- varorna i ett lager ------------------------------------------------------------------------


def _las(c: Ikon, bygel: str, farg: str) -> None:
    c.streck(bygel, 16, spets=False)
    c.streck(bygel, 9.5, ljus(varor.JARN, .3), spets=False)
    c.form("M20,60 Q64,52 108,60 L104,112 Q64,124 24,112 Z", farg, skugga=(-12, -7))
    c.fargfalt("M56,82 C52,70 76,70 72,82 L77,102 L51,102 Z", "#2e2420")


def sparra(c: Ikon) -> None:
    _las(c, "M36,64 L36,40 C36,6 92,6 92,40 L92,64", ROD)


def oppna(c: Ikon) -> None:
    _las(c, "M92,64 L92,36 C92,2 40,2 38,34", "#d0a24a")


def ej_in(c: Ikon) -> None:
    # Pilen ner stannar mot bommen: tas inte emot.
    _pil(c, "M64,8 L64,88", GRON, 34, 40)
    c.form(stav((10, 105), (118, 103), 24), ROD, 5, skugga=(0, -6))


def ej_ut(c: Ikon) -> None:
    # Pilen upp stannar mot bommen: lämnas inte ut.
    _pil(c, "M64,120 L64,40", GRON, 34, 40)
    c.form(stav((10, 25), (118, 23), 24), ROD, 5, skugga=(0, -6))


def _prio(c: Ikon, n: int) -> None:
    for i in range(3):
        x, topp = 14 + 36 * i, (82, 52, 20)[i]
        full = i < n
        c.form([(x, 116), (x + 1, topp + 3), (x + 27, topp), (x + 28, 115)], ROD if full else "#d8c9a6",
               3.8 if full else 2.6, skugga=(-6, -4) if full else None)


# --- spelets reglage ----------------------------------------------------------------------------

BLACK = "#4b3a2e"


def paus(c: Ikon) -> None:
    c.form("M28,20 L52,18 L53,110 L29,111 Z", BLACK, 3, skugga=None)
    c.form("M76,19 L100,17 L101,109 L77,111 Z", BLACK, 3, skugga=None)


def hastighet_1(c: Ikon) -> None:
    c.form("M34,14 L106,63 L35,114 Z", BLACK, 3, skugga=None)


def hastighet_2(c: Ikon) -> None:
    c.form("M12,22 L64,63 L13,106 Z", BLACK, 3, skugga=None)
    c.form("M66,21 L120,63 L67,107 Z", BLACK, 3, skugga=None)


def stang(c: Ikon) -> None:
    c.form("M22,34 L36,20 L64,48 L94,19 L108,33 L80,63 L109,94 L95,108 L64,79 L34,109 L20,95 L49,63 Z", ROD, 3.2, skugga=None)


def _bok(c: Ikon) -> None:
    c.form("M10,52 L64,60 L118,52 L118,112 L64,121 L10,112 Z", "emalj_bla", skugga=None)
    c.form("M16,48 Q44,42 64,54 Q84,42 112,48 L112,104 Q84,98 64,110 Q44,98 16,104 Z", "papper", 3.4, skugga=(-4, -5))
    c.streck("M64,55 L64,109", 2.6)
    for y in (66, 78, 90):
        c.streck(f"M24,{y-2} Q42,{y-5} 55,{y+2}", 2.2, "#7a6a56")
        c.streck(f"M73,{y+2} Q88,{y-5} 104,{y-2}", 2.2, "#7a6a56")


def spara(c: Ikon) -> None:
    _bok(c)
    _pil(c, "M64,4 L64,86", ROD, 17, 24)


def ladda(c: Ikon) -> None:
    _bok(c)
    _pil(c, "M64,92 L64,4", GRON, 17, 24)


def meny(c: Ikon) -> None:
    for y in (28, 62, 96):
        c.form([(16, y), (111, y - 3), (112, y + 12), (17, y + 14)], BLACK, 3, skugga=None)


def _plus(c: Ikon) -> None:
    c.form("M92,6 L108,6 L108,22 L124,22 L124,38 L108,38 L108,54 L92,54 L92,38 L76,38 L76,22 L92,22 Z", GRON, 3.6, skugga=None)


def utbilda_torpet(c: Ikon) -> None:
    _pyssling(c, 46, 82, .80, "#dda63a", "#b4532f", "#a5553f", "#c9ab68")
    _plus(c)


def utbilda_storgarden(c: Ikon) -> None:
    _drang(c, 46, 74, .86, "#7d8186", "#ece6d6", "#5d4636")
    _plus(c)


def varning(c: Ikon) -> None:
    # En bräda på en stör, målad för hand med rött.
    c.form(stav((66, 78), (62, 126), 13), TRA, 3.6, skugga=(-4, 0))
    c.form("M14,18 L112,8 L118,82 L18,92 Z", "#f3ead2", 4.2, skugga=(-6, -6))
    c.streck([(17, 55), (115, 45)], 1.8, "#b9a98a")
    c.form("M56,19 L77,17 L72,58 L62,59 Z", ROD, 3.0, skugga=None)
    c.form(oval(67, 73, 7.5, 7), ROD, 3.0, skugga=None)
    for x, y in ((24, 28), (105, 20), (27, 82), (109, 73)):
        c.prick(x, y, 2.8)


def folj(c: Ikon) -> None:
    # Fältkikaren, sedd uppifrån, med remmen.
    c.streck(bana("M24,56 C4,20 40,2 64,16 C88,2 124,20 104,56"), 9, spets=False)
    c.streck(bana("M24,56 C4,20 40,2 64,16 C88,2 124,20 104,56"), 4.4, "#8a5a36", spets=False)
    c.form("M52,48 L76,48 L76,84 L52,84 Z", "#6a6560", 3.4, skugga=(0, -5))
    for v in (-1, 1):
        x = 64 + v * 27
        c.form([(x - 13, 34), (x + 13, 34), (x + 15, 52), (x - 15, 52)], "#4c4742", 3.6, skugga=(-4, -2))
        c.form([(x - 16, 50), (x + 16, 50), (x + 22, 104), (x - 22, 104)], "#7a4f33", 3.8, skugga=(-7, -4))
        c.form([(x - 24, 100), (x + 24, 100), (x + 24, 118), (x - 24, 118)], "#4c4742", 3.8, skugga=(-6, -3))
        c.streck([(x - 10, 60), (x - 13, 92)], 3, "#b98a63")


def tass(c: Ikon) -> None:
    # Ett tassavtryck i blått bläck: Sixtens eller Majors. Trampdynan och fyra tår.
    for x, y, rx, ry in ((22, 62, 12, 16), (47, 32, 13, 18), (81, 32, 13, 18), (106, 62, 12, 16)):
        c.form(oval(x, y, rx, ry), "#5b7690", 3.8, skugga=(-3, -4))
    c.form("M64,58 C80,58 86,72 96,82 C108,95 100,115 82,113 C74,112 70,109 64,109 C58,109 54,112 46,113 C28,115 20,95 32,82 C42,72 48,58 64,58 Z", "#5b7690", 4.2, skugga=(-6, -6))


# --- armén --------------------------------------------------------------------------------------


def _hjalm(c: Ikon, x: float, y: float, r: float = 13, farg: str = ROD) -> None:
    """En man i ledet: en hjälm ur köket, sedd rakt framifrån."""
    c.form([(x - r * .82, y + r * .5), (x - r * .72, y - r * .45), (x, y - r * .95), (x + r * .72, y - r * .45), (x + r * .82, y + r * .5)], farg, 3.0, skugga=(-4, -2))
    c.form([(x - r * 1.08, y + r * .78), (x - r * 1.02, y + r * .36), (x, y + r * .2), (x + r * 1.02, y + r * .36), (x + r * 1.08, y + r * .78), (x, y + r * .62)], ljus(farg, .3), 2.6, skugga=None)


def anfall(c: Ikon) -> None:
    # Högaffeln rakt fram, och smällen.
    c.form("M98,20 L104,42 L126,34 L112,56 L127,72 L106,76 L110,100 L92,84 L78,102 L78,78 L60,66 L80,54 L74,30 L92,42 Z",
           ROD, 3.2, skugga=(-4, -5))
    with c.group("translate(46,63) rotate(45) scale(.86) translate(-64,-64)"):
        c.penna = 1.15
        varor.hogaffel(c)
    c.penna = 1.0


def ga(c: Ikon) -> None:
    # En stövel som kliver.
    c.form("M34,10 L74,8 L74,62 C84,70 104,70 114,82 L116,96 L34,98 Z", "#8a5230", skugga=(-9, -7))
    c.form("M31,95 L117,93 L117,104 L84,105 L82,110 L32,110 Z", "#3a2c26", 3.0, skugga=None)
    c.form("M31,8 L77,6 L77,22 L31,24 Z", "#b67a4c", 3.4, skugga=(-4, 0))
    c.streck("M74,62 Q66,70 58,72", STRECK)
    for y, x in ((44, 4), (64, 9), (84, 4)):
        c.streck([(x, y), (x + 18, y)], 5)


def halt(c: Ikon) -> None:
    # En uppsträckt vante.
    c.form("M36,84 C28,52 30,20 48,12 C62,4 80,8 86,24 C90,36 90,48 89,56 C96,46 108,40 114,50 C118,60 102,74 90,90 Z", ROD,
           skugga=(-7, -7))
    c.form("M34,82 Q62,92 92,86 L92,112 Q62,122 34,110 Z", "knutvirke", skugga=(-7, -2))
    for x in (46, 57, 68, 80):
        c.streck([(x, 90), (x, 112)], STRECK)
    c.fargfalt("M44,44 L52,34 L60,44 L52,54 Z", "knutvirke", .95)
    c.fargfalt("M62,44 L70,34 L78,44 L70,54 Z", "knutvirke", .95)


def vand_hoger(c: Ikon) -> None:
    _pil(c, "M22,112 C8,40 60,18 84,38 C98,50 102,66 100,94", ROD, 20, 27)


def vand_vanster(c: Ikon) -> None:
    _pil(c, "M106,112 C120,40 68,18 44,38 C30,50 26,66 28,94", ROD, 20, 27)


def fler_rader(c: Ikon) -> None:
    for y in (26, 62, 98):
        for x in (22, 56):
            _hjalm(c, x, y, 14)
    _pil(c, "M100,12 L100,118", GRON, 15, 21)


def farre_rader(c: Ikon) -> None:
    for x in (18, 49, 80, 111):
        _hjalm(c, x, 34, 14)
    _pil(c, "M64,82 L8,82", GRON, 15, 21)
    _pil(c, "M64,82 L120,82", GRON, 15, 21)


def dela(c: Ikon) -> None:
    for x, y in ((18, 32), (18, 68), (110, 32), (110, 68)):
        _hjalm(c, x, y, 14)
    c.streck([(64, 12), (64, 78)], 4.5)
    _pil(c, "M52,104 L6,104", GRON, 15, 20)
    _pil(c, "M76,104 L122,104", GRON, 15, 20)


def sla_ihop(c: Ikon) -> None:
    for x, y in ((47, 32), (47, 68), (81, 32), (81, 68)):
        _hjalm(c, x, y, 14)
    _pil(c, "M4,104 L58,104", GRON, 15, 20)
    _pil(c, "M124,104 L70,104", GRON, 15, 20)


def mata(c: Ikon) -> None:
    # Grötfatet med skeden.
    c.form(stav((70, 60), (112, 12), 9, 11), TRA, 3.6, skugga=(-3, -2))
    c.form("M8,58 C10,94 32,112 64,112 C96,112 118,94 120,58 Z", "emalj_bla", skugga=(-12, -8))
    c.form("M42,108 L86,108 L90,120 L38,120 Z", mork("emalj_bla", .2), 3.4, skugga=None)
    c.form(oval(64, 58, 56, 16), "knutvirke", skugga=None)
    c.form("M20,58 Q32,46 48,50 Q64,40 80,50 Q98,46 108,58 Q88,69 64,69 Q38,69 20,58 Z", "#e6cf9a", 2.6, skugga=None)
    c.form(oval(58, 56, 9, 4.6), "smorblomma", 2.2, skugga=None)


def sang(c: Ikon) -> None:
    # En utdragssäng från sidan: gavlarna, bolstret, kudden och det randiga täcket.
    c.form("M18,74 L110,74 L110,100 L18,100 Z", TRA, 3.6, skugga=(0, -6))
    c.form("M18,58 Q40,52 64,55 L110,58 L110,78 L18,78 Z", "knutvirke", 3.4, skugga=(0, -5))
    c.form("M20,60 Q18,42 32,41 Q48,40 50,48 Q51,58 46,62 L22,63 Z", "prastkrage", 3.2, skugga=(-4, -4))
    c.form("M50,52 Q78,44 110,52 L111,86 Q80,90 50,86 Z", ROD, 3.6, skugga=(-4, -7))
    for x in (66, 82, 98):
        c.streck([(x, 51), (x + 1, 86)], 4.4, "#efe2c2", spets=False)
    c.form("M6,26 Q12,20 19,26 L20,114 L7,114 Z", TRA, 3.8, skugga=(-3, 0))
    c.form("M108,44 Q115,38 121,44 L122,114 L109,114 Z", TRA, 3.8, skugga=(-3, 0))


def medalj(c: Ikon) -> None:
    # Korken på ett snöre: den som har klarat tre sammanstötningar.
    c.streck("M30,4 C36,30 50,46 64,60 C78,46 92,30 98,4", 8.5, spets=False)
    c.streck("M30,4 C36,30 50,46 64,60 C78,46 92,30 98,4", 4.4, ROD, spets=False)
    c.form("M42,58 Q64,50 86,58 L92,112 Q64,124 36,112 Z", "#cf9f63", skugga=(-10, -6))
    c.form(oval(64, 59, 22, 7), "#e2bd86", 2.8, skugga=None)
    for x, y in ((52, 78), (66, 90), (54, 100), (76, 74), (80, 102)):
        c.prick(x, y, 2.8, "#7a5230")


def tidning(c: Ikon) -> None:
    # Bygdens tidning, vikt på mitten.
    c.form("M12,22 L108,14 L118,104 L22,116 Z", mork("papper", .18), 3.4, skugga=None)
    c.form("M8,16 L104,10 L111,98 L16,108 Z", "papper", skugga=(-5, -6))
    c.fargfalt("M17,24 L96,18 L97,32 L18,38 Z", "#3a302a")
    c.fargfalt("M20,48 L55,45 L58,76 L23,79 Z", "granit")
    c.streck("M20,48 L55,45 L58,76 L23,79 Z", 2.0, slut=True)
    for i, y in enumerate((46, 56, 66, 76)):
        c.streck([(65, y - 1), (100 if i < 3 else 88, y - 4)], 2.6, "#6a5a4a")
    c.streck([(24, 90), (102, 84)], 2.6, "#6a5a4a")


def bok(c: Ikon) -> None:
    # Gårdsboken: röda klotpärmar, en etikett på framsidan och papperet som syns nertill.
    c.form("M22,96 L98,88 L108,100 L104,114 L30,122 L20,110 Z", "papper", 3.4, skugga=None)
    c.streck([(32, 112), (103, 104)], 2.2, "#8a7a66")
    c.form("M20,18 Q20,10 28,9 L92,4 Q99,4 100,11 L107,92 Q107,98 100,99 L30,107 Q22,107 21,99 Z", ROD, skugga=(-6, -7))
    c.streck("M33,10 L40,105", 3.0)
    c.form("M50,28 L88,24 L91,54 L53,58 Z", "papper", 2.8, skugga=None)
    c.streck([(58, 38), (82, 36)], 2.8, "#6a5a4a")
    c.streck([(59, 47), (76, 45)], 2.8, "#6a5a4a")


def klart(c: Ikon) -> None:
    """Bocken för ett klarat mål, i grönt bläck."""
    d = "M24,70 C34,78 42,90 50,104 C62,70 80,42 106,22"
    c.streck(d, 21, "blck", spets=False)
    c.streck(d, 12.5, "#6f8a45", spets=False)


def klocka(c: Ikon) -> None:
    """Fickuret: tiden som är kvar."""
    c.streck("M64,30 L64,14", 9, spets=False)
    c.streck(oval(64, 13, 9, 7), 5, slut=True)
    c.form(oval(64, 74, 45, 45), "halmgult", 4.6)
    c.form(oval(64, 74, 34, 34), "#fbf5e6", 3.2, skugga=None)
    for x, y in ((64, 45), (93, 74), (64, 103), (35, 74)):
        c.prick(x, y, 3.2)
    c.streck([(64, 75), (64, 53)], 6, spets=False)
    c.streck([(64, 75), (80, 84)], 6, spets=False)
    c.prick(64, 75, 5)


def patron(c: Ikon) -> None:
    # Gubbens salthagelpatron: pappershylsa med mässingsbotten, och saltet som rinner ur.
    with c.group("rotate(24 64 64)"):
        c.form("M40,20 L88,20 L88,92 L40,92 Z", ROD, skugga=(-11, 0))
        c.form(oval(64, 21, 24, 7), "prastkrage", 3.0, skugga=None)
        c.form("M37,88 L91,88 L93,114 L35,114 Z", "#cfa246", skugga=(-9, -3))
        c.streck([(46, 34), (46, 82)], 3.2, "#e7a08e")
    for x, y in ((104, 14), (114, 30), (100, 34), (118, 50)):
        c.form(oval(x, y, 4.6, 4.2), "prastkrage", 2.2, skugga=None)


def storma(c: Ikon) -> None:
    # Stöveln i språng, med dammet efter sig och smällen framför tån.
    c.form("M104,38 L109,54 L124,48 L116,62 L126,74 L110,75 L108,92 L98,80 L86,90 L90,74 L78,64 L93,60 Z", ROD, 3.2, skugga=(-3, -4))
    with c.group("translate(52,58) rotate(-24) scale(.80) translate(-70,-56)"):
        c.form("M34,10 L74,8 L74,62 C84,70 104,70 114,82 L116,96 L34,98 Z", "#8a5230", skugga=(-9, -7))
        c.form("M31,95 L117,93 L117,104 L84,105 L82,110 L32,110 Z", "#3a2c26", 3.0, skugga=None)
        c.form("M31,8 L77,6 L77,22 L31,24 Z", "#b67a4c", 3.4, skugga=(-4, 0))
        c.streck("M74,62 Q66,70 58,72", STRECK)
    for x, y, r in ((14, 108, 11), (32, 114, 9), (50, 112, 6)):
        c.form(oval(x, y, r, r * .72), "knutvirke", 2.8, skugga=(-2, -2))
    for y, x, l in ((30, 4, 20), (50, 2, 14), (72, 6, 16)):
        c.streck([(x, y), (x + l, y)], 5)


def hem(c: Ikon) -> None:
    # Den egna stugan, framifrån: dörren står i mitten, och ljuset är tänt.
    c.form("M84,10 L98,8 L99,44 L85,38 Z", "granit", 3.4, skugga=(-4, 0))
    c.form("M20,60 L64,22 L108,60 L106,114 L22,114 Z", ROD, 3.8, skugga=(-6, -4))
    c.form("M6,60 L58,14 Q64,9 70,14 L122,60 L112,68 L64,28 L16,68 Z", "takpapp", 3.8, skugga=(-3, -5))
    c.form("M52,72 L78,72 L78,114 L52,114 Z", "prastkrage", 3.4, skugga=(-3, 0))
    c.prick(72, 95, 2.6)
    for x in (28, 86):
        c.form([(x, 74), (x + 16, 74), (x + 16, 92), (x, 92)], "#f0c65a", 3.2, skugga=None)
        c.streck([(x + 8, 75), (x + 8, 91)], 2.2, slut=False)


def retratt(c: Ikon) -> None:
    # Stöveln från storma åt andra hållet, med pilen bakåt över sig.
    _pil(c, "M122,26 L10,26", GRON, 17, 24)
    with c.group("translate(66,82) rotate(16) scale(-.66,.66) translate(-70,-56)"):
        c.form("M34,10 L74,8 L74,62 C84,70 104,70 114,82 L116,96 L34,98 Z", "#8a5230", skugga=(9, -7))
        c.form("M31,95 L117,93 L117,104 L84,105 L82,110 L32,110 Z", "#3a2c26", 3.0, skugga=None)
        c.form("M31,8 L77,6 L77,22 L31,24 Z", "#b67a4c", 3.4, skugga=(4, 0))
        c.streck("M74,62 Q66,70 58,72", STRECK)
    for x, y, r in ((114, 110, 11), (98, 116, 8)):
        c.form(oval(x, y, r, r * .72), "knutvirke", 2.8, skugga=(-2, -2))
    for y, x, l in ((58, 98, 20), (76, 104, 16), (94, 100, 18)):
        c.streck([(x, y), (x + l, y)], 5)


SYMBOLER: list[Callable[[Ikon], None]] = [
    bygg, forrad, folk_torpet, arme, stig, gardsgard, staket, riv, sparra, oppna, paus, hastighet_1,
    hastighet_2, spara, ladda, meny, utbilda_torpet, stang, anfall, ga, halt, vand_vanster, vand_hoger, fler_rader, farre_rader,
    dela, sla_ihop, mata, varning, sang, medalj, tidning, patron, klart, klocka, ej_in, ej_ut, grusvag, storma,
    # Nya läggs sist: platsen i listan är fröet, och en som läggs emellan ritar om alla efter sig.
    folk_storgarden, utbilda_storgarden, folj, bok, tass, hem, retratt]

ZOOMS = (1,)


def build() -> dict[str, str]:
    ut = {f.__name__: varor.rita(f, 7000 + 13 * i) for i, f in enumerate(SYMBOLER)}
    for n in (1, 2, 3):
        ut[f"prioritet_{n}"] = varor.rita(lambda c, n=n: _prio(c, n), 7700)
    return ut
