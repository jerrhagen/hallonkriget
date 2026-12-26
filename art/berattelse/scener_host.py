"""Augusti och september: kriget och vändningen. Uppdrag 6 till 10."""
from __future__ import annotations

import math

from berattelse import figurer as F
from berattelse import natur as N
from berattelse import ting as T
from berattelse.scen import H, W, pose, sitshojd
from goods.pensel import oval, stav
from svglib import ellipse_points
from terrain.rit import tuft

LAG = {"mes": None, "rem": None, "rygg": None}


def kalla_natter_fore(s):
    """
    Natten till den första augusti. Gardet på Torpet fryser i ring kring en lykta; fem man delar på en filt och en
    vante. Algot håller ett garnnystan i den ena handen och ett får i den andra. På andra sidan dalen lyser det i ett
    enda fönster på Storgården, och där sitter någon uppe och skriver.
    """
    with s.duk() as c:
        N.himmel(c, ["#5f7fa0", "#86a3b4", "#b9c6bd"], 330)
        N.stjarnor(c, 110, 250)
        N.manen(c, 880, 170, 34)
        N.slojor(c, 850, 206, 300, "#d9dfe0")
        N.bryn(c, lambda x: 278 - 14 * math.sin(x / 270 + 1), farger=("#6f8590", "#4f6872"))
        N.angsmark(c, lambda x: 280 - 12 * math.sin(x / 280 + 1), "#94a87c", 440, 60)
    P = s.hus_bort("mangardsbyggnaden_storgarden", 1096, 302, 176, dis=.10, disfarg="#6f8590", gras=("#5f7f6a", "#4e6a5a", "#7d957c"))
    with s.duk(.7) as c:
        # Ljuset i Holgers kammare, och hans huvud i fönstret
        (x, y1), (x1, y) = P(281, 135), P(306, 171)
        b, h = x1 - x, y1 - y
        N.flat(c, [(x, y), (x1, y), (x1, y1), (x, y1)], "#ffd98a", 1)
        N.flat(c, oval(x + b * .52, y1 - h * .32, b * .22, h * .16), "#5a4634")
        N.flat(c, [(x + b * .1, y1 - h * .44), (x + b * .94, y1 - h * .44), (x + b * .74, y1 - h * .62), (x + b * .3, y1 - h * .62)], "#4a3a2c")
        N.flat(c, [(x + b * .14, y1), (x + b * .2, y1 - h * .16), (x + b * .84, y1 - h * .16), (x + b * .9, y1)], "#5a4634")
        c.ink([(x, y), (x1, y), (x1, y1), (x, y1)], closed=True, width=1.6, color="#e9e1cc")
        ljus = (x + b / 2, y + h / 2)
    s.hus("stickstugan_torpet", 206, 436, 226, dis=.0)
    s.hus("farhagen_torpet", 610, 420, 270, dis=.02)
    with s.duk() as c:
        # Dimman i dalen
        for x, y, b in ((820, 366, 520), (1060, 392, 420), (640, 350, 300)):
            c.glaze([(x - b / 2, y), (x - b * .2, y - 14), (x + b * .3, y - 10), (x + b / 2, y + 2), (x + b * .1, y + 14), (x - b * .3, y + 12)], "#dfe8e6", .5, 9)
        N.angsmark(c, lambda x: 414 - 6 * math.sin(x / 210), "#8ba05c", H, 230)
        N.gardsgard(c, (760, 440), (1300, 460), 66, 78)
    # Rimfrosten
    with s.duk() as c:
        r = c.rng
        for _ in range(240):
            x, y = r.uniform(0, W), r.uniform(440, 700)
            c.line((x, y), (x + r.uniform(-2, 3), y - r.uniform(4, 11)), 1.3, "#e9f1ef", opacity=.75)
    # Ringen kring lyktan
    s.folk("t_vedhuggare", 640, 534, 1.6, "sitta", 2, humor="ledsen", byt=LAG)
    s.folk("t_barare_3", 838, 536, 1.6, "sitta", 9, spegel=True, humor="ledsen", byt=LAG)
    s.folk("t_hogaffelgardet", 566, 590, 1.75, pose(sitter=True, kropp=12, huvud=6, F=(.66, .24), B=(.60, .30)), verktyg="", andra="", humor="ledsen", byt={"hatt": None})
    with s.duk(1.05) as c:
        # Filten över två av dem
        c.form([(846, 604), (838, 548), (858, 508), (898, 494), (944, 494), (984, 514), (1000, 560), (1004, 606), (930, 614)], "#7f6a86", 1.8, skugga=(-8, -5))
        for i in range(5):
            c.ink([(842 + i * 4, 596 - i * 22), (926, 604 - i * 24), (1000 - i * 5, 598 - i * 21)], width=4, color="#d8ab4e", opacity=.8)
    s.folk("t_rekryt", 892, 602, 1.75, pose(kropp=8, huvud=6, F=(.4, .2), B=(.4, .2)), verktyg="", humor="ledsen", spegel=True, byt=_BARA_HUVUD, skugga=(0, 0, 0), kontakt=0)
    s.folk("t_barare_2", 950, 604, 1.72, pose(kropp=8, huvud=8, F=(.4, .2), B=(.4, .2)), verktyg="", humor="ledsen", spegel=True, byt=_BARA_HUVUD, skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.0) as c:
        # Andedräkten
        for x, y in ((612, 470), (678, 440), (806, 440), (842, 470), (896, 470)):
            for i in range(3):
                c.wash(oval(x + i * 7, y - i * 6, 7 + i * 3, 5 + i * 2), "#eef4f2", opacity=.55 - i * .12, wet=1.4, solid=False)
        T.lykta(c, 742, 586, 1.7)
    # Algot med fåret
    s.djur("far", 252, 606, 1.75, "vila", 4)
    h = s.folk("t_gubben", 392, 604, 2.05, pose(kropp=6, huvud=4, F=(.70, .22), B=(.66, .42), brett=9), verktyg="")
    x, y = h("verktyg")
    with s.duk(1.0) as c:
        c.ink([(x + 8, y - 4), (x + 14, 540), (x - 6, 604), (420, 618), (336, 604), (290, 556)], width=2.6, color="#b8402f", amp=1.0)
    s.sak(_nystan, x + 4, y - 4, 2.3)
    s.grepp(x - 2, y + 4, 1.95, vrid=70, bort=True)
    s.djur("sixten_sover", 120, 626, 1.7, "vila")
    with s.duk() as c:
        N.tuvor(c, 634, 700, 40, (12, 24), ("#5f7f6a", "#4e6a5a", "#8aa38a"))
        N.marktuft(c, 714, farger=("#4e6a5a", "#5f7f6a", "#dfe9e4"))
    return {"ljus": "natt", "lampor": [(742, 556, 360, .95, "#ffd08a"), (*ljus, 60, .9, "#ffdc9a"), (196, 404, 130, .55, "#ffd08a")]}


_BARA_HUVUD = {k: None for k in ("kropp", "armB_o", "armB_u", "armF_o", "armF_u", "benB_o", "benB_u", "benF_o", "benF_u", "verktyg", "andra", "hals", "kjol", "mes", "rem", "rygg")}


def _nystan(c):
    """Ett rött nystan."""
    from people.dockstil import oval as o
    c.form(o(0, -5, 8, 7.4), "#b8402f", 1.2)
    for a in (-.6, 0, .6):
        c.strek([(-6.5, -2 + a * 4), (0, -8 + a * 6), (6.5, -6 + a * 5)], .8, "#7a2a20", opacity=.8)


def kalla_natter_efter(s):
    """
    Elsas kök i Norrköping. Hon stickar medan hon läser broderns brev en gång till. Utanför går spårvagnen. På bordet
    ligger mössor i fem storlekar, den minsta provad på ett ägg. På väggen hänger skolfotot: en lärare med vitt skägg
    på väg att komma, och längst bak en stor pojke med keps.
    """
    def gatan(c):
        N.himmel(c, ["#5f7690", "#93a3a6", "#d9bf98"], 400)
        for x, b, h, f in ((150, 110, 300, "#a8705a"), (262, 90, 350, "#c9a878"), (356, 120, 290, "#8f7a72"), (480, 100, 330, "#b5876a")):
            N.yta(c, [(x, 420), (x, 420 - h), (x + b / 2, 398 - h), (x + b, 420 - h), (x + b, 420)], f, .6, 1)
            c.ink([(x, 420), (x, 420 - h), (x + b / 2, 398 - h), (x + b, 420 - h), (x + b, 420)], width=1.3, opacity=.7)
            for i in range(3):
                for j in range(5):
                    tant = (i * 7 + j * 3 + x) % 5 < 2
                    N.flat(c, [(x + 14 + i * b * .3, 150 + j * 48), (x + 30 + i * b * .3, 150 + j * 48), (x + 30 + i * b * .3, 174 + j * 48), (x + 14 + i * b * .3, 174 + j * 48)], "#ffd98a" if tant else "#5a6470")
        N.yta(c, [(100, 386), (600, 386), (600, 440), (100, 440)], "#7d7a78")
        # Spårvagnen: gul, som de är i Norrköping
        c.line((100, 262), (600, 254), 1.4)
        c.line((330, 262), (356, 296), 2)
        c.form([(206, 296), (470, 296), (474, 304), (474, 384), (202, 384), (202, 304)], "#e3b62f", 1.7, skugga=(-4, -4))
        c.form([(202, 342), (474, 342), (474, 350), (202, 350)], "#fbf6e6", 1, skugga=None)
        for i in range(6):
            c.form([(214 + i * 43, 306), (246 + i * 43, 306), (246 + i * 43, 336), (214 + i * 43, 336)], "#ffe9a8", 1.2, skugga=None)
        for i in (1, 3, 4):
            N.flat(c, [(222 + i * 43, 336), (224 + i * 43, 322), (232 + i * 43, 314), (240 + i * 43, 322), (242 + i * 43, 336)], "#5a4a48")
        for x in (244, 432):
            c.form(oval(x, 386, 13, 13), "#3b3733", 1.3, skugga=None)
    with s.duk() as c:
        T.rum(c, 520, "#cdbf9f", "#a5825a", "#7f9a92", 392, 58)
        # Tapeten: små kvistar
        for i in range(24):
            for j in range(8):
                x, y = 30 + i * 56 + (j % 2) * 28, 26 + j * 46
                c.ink([(x, y + 8), (x + 1, y - 2)], width=1.1, color="#8a9a6a", opacity=.7)
                c.dot(x + 1, y - 5, 2.6, "#c07a6a", .8)
        T.fonster(c, 170, 124, 330, 226, gatan, kruka=True)
    with s.duk(1.0) as c:
        # Skolfotot
        with c.group("translate(0,26)"):
            c.form([(640, 96), (848, 96), (848, 232), (640, 232)], "#6d4a2c", 1.8, skugga=(-4, -4))
            c.form([(652, 108), (836, 108), (836, 220), (652, 220)], "#d9cba8", 1.1, skugga=None)
            c.form([(652, 108), (836, 108), (836, 150), (652, 150)], "#b5a684", .8, skugga=None)
            r = c.rng
            for rad, (y, n, k) in enumerate(((164, 6, 1.0), (184, 7, 1.05))):
                for i in range(n):
                    x = 690 + i * 20 - rad * 8
                    stor = rad == 0 and i == 5
                    kk = k * (1.35 if stor else r.uniform(.85, 1.0))
                    N.flat(c, [(x - 7 * kk, y + 22), (x - 6 * kk, y + 6), (x + 6 * kk, y + 6), (x + 7 * kk, y + 22)], r.choice(("#8a7a5c", "#a3946f", "#6d6048")))
                    c.form(oval(x, y, 5.6 * kk, 6.4 * kk), "#e6d9b8", 1.0, skugga=None)
                    if stor:
                        c.form([(x - 9, y - 4), (x - 7, y - 12), (x + 6, y - 12), (x + 11, y - 4)], "#5a4e3a", 1, skugga=None)
                        c.line((x - 3, y + 3), (x + 3, y + 3), 1)
                    elif i % 2:
                        c.ink([(x - 6 * kk, y - 1), (x - 4 * kk, y - 7 * kk), (x + 4 * kk, y - 7 * kk), (x + 6 * kk, y - 1)], width=2.4, color="#6d5a3c")
            # Magistern Algot, med svart skägg
            N.flat(c, [(658, 214), (660, 176), (682, 176), (684, 214)], "#4f4636")
            c.form(oval(671, 164, 7.4, 8.6), "#e6d9b8", 1.0, skugga=None)
            c.form([(664, 165), (671, 169), (679, 165), (678, 178), (671, 186), (664, 178)], "#3b3126", .9, skugga=None)
            # Väggklockan och järnspisen
            c.form(oval(930, 142, 34, 34), "#f3ecda", 1.8, skugga=(-3, -3))
            for i in range(12):
                a = i * math.tau / 12
                c.line((930 + 27 * math.cos(a), 142 + 27 * math.sin(a)), (930 + 31 * math.cos(a), 142 + 31 * math.sin(a)), 1.8)
            c.line((930, 142), (944, 128), 3)
            c.line((930, 142), (926, 166), 2)
        c.form([(1040, 560), (1040, 380), (1250, 380), (1250, 560)], "#f1ebdc", 1.9, skugga=None)
        c.form([(1030, 366), (1262, 366), (1262, 384), (1030, 384)], "#4b4846", 1.7, skugga=None)
        c.form([(1060, 408), (1140, 408), (1140, 470), (1060, 470)], "#e4dcc8", 1.5, skugga=None)
        c.form([(1158, 408), (1232, 408), (1232, 530), (1158, 530)], "#e4dcc8", 1.5, skugga=None)
        c.form([(1072, 422), (1128, 422), (1128, 432), (1072, 432)], "#f0903c", 1, skugga=None)
        c.form([(1186, -10), (1222, -10), (1222, 368), (1186, 368)], "#4b4846", 1.6, skugga=(-6, 0))
        # Kaffepannan på spisen
        c.form([(1070, 366), (1066, 326), (1120, 326), (1116, 366)], "#5d7ea6", 1.7, skugga=(-5, 0))
        c.form([(1070, 326), (1080, 314), (1106, 314), (1116, 326)], "#4f6f98", 1.4, skugga=None)
        c.ink([(1118, 332), (1134, 334), (1132, 354), (1117, 358)], width=4, taper=False)
        c.form([(1068, 344), (1048, 326), (1052, 322), (1070, 332)], "#5d7ea6", 1.4, skugga=None)
        for i in range(3):
            c.ink([(1050 - i * 3, 316 - i * 14), (1046 + i * 3, 306 - i * 14), (1052, 298 - i * 14)], width=3, color="#fbf6ea", opacity=.7)
        T.fotogenlampa(c, 592, -20, 1.15, sladd=104)
    # Trasmattan
    with s.duk(1.1) as c:
        c.form([(300, 610), (1000, 596), (1060, 650), (250, 666)], "#b8a27c", 1.4, skugga=None)
        for i in range(12):
            x0, x1 = 316 + i * 57, 270 + i * 65
            c.form([(x0, 609 - i * 1.2), (x0 + 24, 608 - i * 1.2), (x1 + 28, 665 - i * 1.2), (x1, 666 - i * 1.2)], ("#b8544a", "#5f7c96", "#d8ab4e", "#6d7b4a")[i % 4], .8, skugga=None)
    # Bordet, och Elsa framför det på sin stol med stickningen i knät
    with s.duk(1.05) as c:
        T.bord(c, 566, 940, 512, 34, 122, "#f3ead6", "#b8544a", ner=.34)
        with c.group("translate(26,2)"):
            # Broderns brev, uppfällt mot sockerskålen
            c.form([(616, 492), (622, 434), (668, 438), (664, 496)], "#fbf6e6", 1.5, skugga=(-2, -2))
            for i in range(5):
                c.line((628, 446 + i * 9), (628 + (34, 30, 35, 22, 28)[i], 448 + i * 9), 1.3, "#3f4f70", opacity=.75)
            c.form([(664, 494), (668, 470), (700, 470), (704, 494)], "#5d7ea6", 1.5, skugga=(-4, 0))
            c.form(oval(684, 470, 16, 4), "#fbf6e6", 1.1, skugga=None)
            T.kopp(c, 592, 494, 1.2)
            # Fem mössor, från stor till en som passar ett ägg
            for i, (x, k) in enumerate(((742, 1.0), (788, .84), (828, .70), (862, .58))):
                f = ("#b8402f", "#48688f", "#6d7b4a", "#d8ab4e")[i]
                c.form([(x - 24 * k, 492), (x - 22 * k, 470 - 14 * k), (x - 8 * k, 492 - 52 * k), (x + 8 * k, 492 - 52 * k), (x + 22 * k, 470 - 14 * k), (x + 24 * k, 492)], f, 1.5, skugga=(-4, 0))
                c.form([(x - 26 * k, 494), (x - 26 * k, 494 - 14 * k), (x + 26 * k, 494 - 14 * k), (x + 26 * k, 494)], "#f1e2bd", 1.4, skugga=None)
                c.form(oval(x, 492 - 55 * k, 7 * k, 6 * k), "#f1e2bd", 1.2, skugga=None)
            # Den femte sitter på ett ägg i en äggkopp
            c.form([(894, 494), (896, 482), (890, 474), (912, 474), (906, 482), (908, 494)], "#fbf6e6", 1.3, skugga=(-2, 0))
            c.form(oval(901, 466, 9, 11), "agg", 1.3, skugga=(-2, -2))
            c.form([(891, 464), (893, 454), (900, 446), (902, 446), (909, 454), (911, 464)], "#b8544a", 1.3, skugga=None)
            c.form(oval(901, 444, 3.4, 3), "#f1e2bd", 1, skugga=None)
            for i in range(2):
                c.dot(898 + i * 6, 470, 1.1)
    stol = (470, 640)
    k = 2.3
    from people.kroppsdelar import GUMMA
    with s.duk(1.0) as c:
        T.stol(c, *stol, sitshojd(GUMMA, k) / .475, farg="#7f6a5a")
    h = s.folk("x_elsa", stol[0] + 2, stol[1], k, pose(stol=True, kropp=6, huvud=10, F=(.52, .44), B=(.66, .36)), verktyg="stickning", byt={"hatt": None}, kontakt=0, skugga=(0, 0, 0))
    x, y = h("verktyg")
    with s.duk(1.0) as c:
        y += 12
        with c.group("translate(0,-12)"):
            # Garnkorgen på golvet, och tråden upp till stickorna
            T.markskugga(c, 700, 776, 660)
            c.ink([(x + 14, y + 16), (x + 24, 600), (x + 40, 652), (660, 664), (694, 640), (712, 606)], width=2.4, color="#b8402f", amp=1.0)
            for gx, gy, f in ((716, 604, "#b8402f"), (740, 598, "#48688f"), (762, 606, "#d8ab4e")):
                c.form(oval(gx, gy, 17, 15), f, 1.5, skugga=(-4, -4))
                for i in range(3):
                    c.ink([(gx - 12, gy + 6 - i * 6), (gx, gy - 4 - i * 4), (gx + 13, gy - i * 5)], width=1, opacity=.5)
            c.form([(704, 660), (692, 612), (778, 612), (766, 660)], "#cfa857", 1.7, skugga=(-6, -3))
            for i in range(4):
                c.line((697 + i * 2, 623 + i * 10), (773 - i * 2, 623 + i * 10), 1.1, opacity=.6)
    return {"ljus": "inne", "lampor": [(640, 90, 560, .5, "#ffe0a0"), (1100, 428, 200, .5, "#ffb870")]}


def _kryper(p, t):
    """På alla fyra, med knäna och tårna i marken. Den bortre armen sträcker sig fram, och händerna sätts i scenen."""
    m = p.sk.matt
    p.vrid("rot", 0)
    p.vrid("benF_o", -8)
    p.vrid("benF_u", 94)
    p.vrid("benB_o", 12)
    p.vrid("benB_u", 74)
    p.vrid("kropp", 74)
    p.vrid("huvud", -62)
    p.vrid("hatt", -4)
    lag = max(p.punkt(f"ben{b}_u", 0, 0)[1] for b in "FB")
    p.v["rot"][2] -= lag + m.bentjock * .5


def hallonsnaret_fore(s):
    """
    Gryningen den 9 augusti. Algot kryper mot snåret från väster och Holger från öster, mot samma bär, och ingen av dem
    har sett den andre. Det har Sixten och Major. Bakom Algot står hans folk med tomma burkar.
    """
    with s.duk() as c:
        N.himmel(c, ["#a3bcc4", "#e0cfc0", "#f4d3a2", "#f7dcae"], 380)
        N.flat(c, oval(884, 292, 46, 46), "#fbe7b6")
        c.glaze(oval(884, 292, 100, 80), "#fbe7b6", .5, 24)
        N.slojor(c, 420, 96, 420, "#f7dcc0")
        N.slojor(c, 1080, 150, 260, "#f7dcc0")
        N.bryn(c, lambda x: 316 - 9 * math.sin(x / 260), farger=("#a5aaa0", "#7f9080"))
        N.angsmark(c, lambda x: 318 - 8 * math.sin(x / 250), "#bcc084", 460, 50)
    s.hus_bort("stugan_torpet", 96, 350, 138, dis=.12, disfarg="#f0dcc0")
    s.hus_bort("mangardsbyggnaden_storgarden", 1192, 346, 124, dis=.12, disfarg="#f0dcc0")
    with s.duk() as c:
        for x, y, b in ((420, 384, 560), (900, 380, 520), (640, 398, 480)):
            c.glaze([(x - b / 2, y), (x - b * .2, y - 13), (x + b * .3, y - 10), (x + b / 2, y + 2), (x + b * .1, y + 13), (x - b * .3, y + 12)], "#fbf3e0", .5, 9)
        N.angsmark(c, lambda x: 424 - 5 * math.sin(x / 230), "ang", H, 250)
        N.snar(c, 424, 866, 540, 270, 110, mogna=1.0)
    # Bäret: ett enda, större än de andra, på en kvist som hänger ut mellan dem
    bar = (644, 474)
    s.folk("t_gubben", 292, 590, 2.1, _kryper, F_vid=(430, 588), B_vid=(566, 494), verktyg="", andra="",
           byt={f"ben{b}_u": ("knavad_algot", 1, 0, 0) for b in "FB"})
    s.folk("s_gubben", 992, 594, 2.0, _kryper, F_vid=(858, 592), B_vid=(712, 486), verktyg="", spegel=True,
           byt={f"ben{b}_u": ("knavad_holger", 1, 0, 0) for b in "FB"})
    with s.duk(1.0) as c:
        kvist = [(664, 584), (656, 524), (664, 470), (676, 428), (660, 408), (644, 424), (bar[0], bar[1] - 22)]
        c.ink(kvist, width=5.4, color="blck", taper=False, amp=.4)
        c.ink(kvist, width=3.4, color="#a5784f", taper=False, amp=.4)
        for a, b in (((658, 530), (694, 512)), ((657, 524), (626, 540)), ((668, 456), (704, 446)), ((674, 432), (706, 414))):
            q = N._hallonblad(a, b, 19)
            N.flat(c, q, "#a4b268")
            c.ink(q, closed=True, width=1.2)
        N.hallon(c, bar[0], bar[1], 15)
        for dx in (-10, 0, 10):
            c.ink([(bar[0], bar[1] - 20), (bar[0] + dx, bar[1] - 11)], width=3, color="#5f7639")
        # Daggen
        for _ in range(40):
            c.dot(c.rng.uniform(440, 860), c.rng.uniform(300, 540), 1.5, "#ffffff", .85)
    s.djur("sixten_stor", 560, 640, 1.6, "upp", 0)
    s.djur("major_stor", 744, 640, 1.5, "upp", 0, spegel=True)
    # Folket bakom Algot, med en tom burk var och resten i gräset
    for f, x, y in (("t_barplockare", 54, 580), ("t_fiskare", 140, 586)):
        h = s.folk(f, x, y, 1.7, pose(kropp=8, huvud=-4, F=(.70, .16), B=(.74, .26)), verktyg="", byt=LAG | {"over": None}, humor="glad")
        hx, hy = h("verktyg")
        with s.duk(1.0) as c:
            _burk_tom(c, hx + 6, hy + 12, s=1.15)
        s.grepp(hx, hy + 1, 1.62, vrid=84, bort=True, hud="#ecc49a")
    with s.duk(1.0) as c:
        T.markskugga(c, 44, 196, 626)
        for i in range(8):
            _burk_tom(c, 54 + i * 19.6, 626 + (i % 2) * 4, s=.95)
        N.tuvor(c, 646, 700, 60, (14, 26))
        N.blommor(c, 644, 700, 34)
        N.marktuft(c, 714)
    return {"ljus": "morgon"}


def _burk_tom(c, x, y, fylld=False, s=1.0, etikett=True) -> None:
    c.form([(x - 10 * s, y - 24 * s), (x + 10 * s, y - 24 * s), (x + 11 * s, y), (x - 11 * s, y)], "#a8283c" if fylld else "#dfe8e4", 1.4, skugga=(-3 * s, 0) if fylld else None)
    c.form([(x - 11 * s, y - 31 * s), (x + 11 * s, y - 31 * s), (x + 11 * s, y - 24 * s), (x - 11 * s, y - 24 * s)], "#efe6d2" if fylld else "#c9ccd0", 1.2, skugga=None)
    if fylld and etikett:
        c.form([(x - 7 * s, y - 18 * s), (x + 7 * s, y - 18 * s), (x + 7 * s, y - 7 * s), (x - 7 * s, y - 7 * s)], "#fbf6e6", .9, skugga=None)
        c.line((x - 5 * s, y - 12.5 * s), (x + 5 * s, y - 12.8 * s), 1, "#3f4f70")
    if not fylld:
        c.line((x - 6 * s, y - 20 * s), (x - 6 * s, y - 5 * s), 1.8, "#ffffff")


def hallonsnaret_efter(s):
    """
    Söndagen efter. Syltgrytan kokar, tio burkar står på muren och Sixten för protokoll. Alla nekar, med röda munnar.
    Från andra sidan muren kommer en stor hand i vit skjortärm, på väg mot den tionde burken. Algot tittar åt ett annat håll.
    """
    with s.duk() as c:
        N.himmel(c, ["#9fc0c8", "#d3ddcb", "#f1e2b4"], 330)
        N.moln(c, 300, 80, 1.1)
        N.moln(c, 900, 66, 1.3)
        N.bryn(c, lambda x: 270 - 9 * math.sin(x / 230))
        N.angsmark(c, lambda x: 272 - 8 * math.sin(x / 260 + 2), "#bcc07c", 440, 60)
        N.gardsgard(c, (430, 374), (930, 350), 52, 46, tat=.7)
        N.snar(c, 600, 780, 366, 76, 30)
    s.djur("major_stor", 1000, 372, .8, "vila", 0, spegel=True)
    s.hus("syltkoket_torpet" if _hus("syltkoket_torpet") else "koket_torpet", 190, 440, 279, dis=.02)
    with s.duk() as c:
        N.angsmark(c, lambda x: 430 - 6 * math.sin(x / 210), "ang", H, 230)
        N.lavering(c, [(200, 470), (520, 460), (700, 540), (520, 620), (220, 600)], "#c9b67c", .5, 3, rund=True)
    # Handen kommer upp bakom muren
    hand = (1128, 426)
    holger = dict(F_vid=hand, verktyg="", spegel=True, skugga=(0, 0, 0), kontakt=0, knutna="F")
    s.folk("s_gubben", 1214, 588, 2.1, pose(kropp=30, huvud=12, B=(.3, .8), brett=14, kna=12), **holger)
    with s.duk() as c:
        N.yta(c, [(704, 470), (1300, 470), (1300, 588), (704, 580)], "#6f6a60", .3)
        N.mur(c, (700, 590), (1310, 600), 130, 134)
        c.form([(690, 452), (1300, 456), (1300, 474), (690, 470)], "#c2b9aa", 1.6, skugga=None)
        for x in (780, 884, 990, 1100, 1190):
            c.line((x, 454), (x + 5, 472), 1.2)
        for i in range(10):
            _burk_tom(c, 812 + i * 33, 462, True, 1.12)
    s.grepp(hand[0] - 8, hand[1] + 6, 2.1, vrid=80, bort=True, spegel=True)
    # Gryta och glöd
    with s.duk(1.05) as c:
        for x in (330, 372, 414, 456, 498):
            N.sten(c, x, 600, 22, 14, c.rng.choice(N.STENFARG), 1.5, mossa=0)
        T.lagor(c, 414, 594, 118, 34)
        c.form([(342, 508), (350, 566), (374, 584), (454, 584), (478, 566), (486, 508)], "#b5653f", 1.9, skugga=(-9, -5))
        c.form(oval(414, 508, 73, 16), "#a8283c", 1.7, skugga=None)
        for _ in range(16):
            c.dot(c.rng.uniform(360, 468), c.rng.uniform(501, 515), c.rng.uniform(2, 5), c.rng.choice(("#c8475a", "#e9a0a8", "#7d1f30")), .95)
        for x in (340, 488):
            c.ink(ellipse_points(x, 520, 8, 11), closed=True, width=3.4)
        for i in range(4):
            x = 380 + i * 24
            c.ink([(x, 488), (x + 8, 466), (x - 6, 444), (x + 6, 420)], width=5, color="#fbf6ea", opacity=.55)
    # Sleven står ner i sylten. Hon står på en låda för att nå
    hand = (516, 484)
    with s.duk(1.0) as c:
        c.form(stav((hand[0] + 16, hand[1] - 13), (458, 511), 6.4), "#b98b54", 1.4, skugga=None)
        c.form(oval(455, 512, 12, 4.4), "#c8475a", 1.0, skugga=None)
        T.markskugga(c, 516, 602, 600)
        c.form([(522, 600), (522, 572), (598, 572), (598, 600)], "#a5784f", 1.6, skugga=(-5, 0))
        c.line((524, 586), (596, 586), 1.2, opacity=.6)
    s.folk("t_kokerska", 562, 574, 1.8, pose(kropp=8, huvud=4, B=(.6, .3)), F_vid=hand, verktyg="", spegel=True, skugga=(0, 0, 0))
    s.grepp(*hand, 1.75, vrid=-30, spegel=True, hud="#ecc49a")
    s.folk("t_gubben", 262, 604, 2.05, pose(kropp=-4, huvud=-18, F=(.46, .50), B=(-.2, .8), brett=8), verktyg="", spegel=True)
    for f, x, sp in (("t_barplockare", 628, False), ("t_barare", 694, True), ("t_barare_2", 764, True)):
        s.folk(f, x, 624, 1.72, "vila_fri", (x * 3) % 24, vy="fram", verktyg="", byt=LAG)
    with s.duk(1.0) as c:
        # Bevisen
        for x, y in ((634, 510), (698, 497), (769, 503)):
            c.wash(oval(x, y, 13, 6), "#b8324a", opacity=.9, wet=.8, solid=False)
            c.wash(oval(x + 9, y - 6, 4, 3), "#b8324a", opacity=.8, wet=.8, solid=False)
    s.djur("sixten_stor", 880, 640, 1.75, "stirra", 0, spegel=True)
    with s.duk(1.0) as c:
        c.form([(792, 640), (800, 626), (838, 624), (842, 638)], "#fbf6e6", 1.4, skugga=None)
        for i in range(3):
            c.line((804, 629 + i * 3), (832, 627 + i * 3), .9, "#3f4f70", opacity=.8)
        N.tuvor(c, 644, 700, 36, (12, 24))
        N.blommor(c, 648, 700, 30)
        N.marktuft(c, 714)
    return {"ljus": "eftermiddag", "lampor": [(414, 560, 190, .35, "#ffc27a")]}


def _hus(namn):
    from berattelse.scen import ROT
    return (ROT / "buildings" / f"{namn}.png").exists()


def flaskkavalleriet_fore(s):
    """
    Söndagsparad på Storgården. Tre suggor i kolonn, med lans och vimpel. Den tredje ryttaren sitter bakvänd och har
    inte fått ordern. Holger tar emot med handen vid hatten, i den andra står kuvertet. Major går först.
    """
    with s.duk() as c:
        N.himmel(c, ["#8fb6c4", "#c8dcd2", "#f0e6bf"], 340)
        N.moln(c, 210, 92, 1.3)
        N.moln(c, 640, 60, .9)
        N.bryn(c, lambda x: 292 - 8 * math.sin(x / 230))
        N.angsmark(c, lambda x: 294 - 8 * math.sin(x / 260 + 2), "#b9bf78", 440, 60)
    s.hus("grisstian_storgarden", 212, 414, 300, dis=.05)
    s.hus("mangardsbyggnaden_storgarden", 980, 424, 280, dis=.02, rok=.7)
    with s.duk() as c:
        N.angsmark(c, lambda x: 424 - 5 * math.sin(x / 230), "ang", H, 250)
        N.vag(c, [(-20, 490), (400, 488), (900, 490), (1300, 494)], [(-20, 640), (400, 642), (900, 646), (1300, 650)], hjulspar=True)
        # Vimplar mellan stängerna
        for x, x2 in ((60, 330), (330, 640)):
            c.ink([(x, 320), ((x + x2) / 2, 346), (x2, 318)], width=1.8, amp=.5)
            for i in range(7):
                u = (i + .5) / 7
                px, py = x + (x2 - x) * u, 319 + 26 * (1 - (2 * u - 1) ** 2)
                c.form([(px - 9, py), (px + 9, py), (px, py + 22)], ("#c8452f", "#e3b62f", "#48688f")[i % 3], 1.1, skugga=None)
        for x in (60, 330, 640):
            c.form(stav((x, 470), (x, 312), 6), TRA, 1.3, skugga=None)
            c.dot(x, 310, 5, "#c9a24a", 1)
    # Publiken bakom staketet
    for i, (f, x) in enumerate((("s_bagare", 70), ("s_kokerska", 262), ("s_honsvakterska", 400), ("s_ladugardspiga", 476), ("s_forare", 640))):
        s.folk(f, x, 484, 1.4, "heja" if i in (2, 3) else "vila_fri", i * 5, vy="sida", verktyg="", humor="glad")
    with s.duk() as c:
        N.staket(c, (-10, 494), (716, 494), 58, 58)
    # Kolonnen
    for i, (x, y, k, b) in enumerate(((640, 612, 1.50, 2), (404, 616, 1.54, 5), (150, 620, 1.58, 0))):
        _ryttare(s, x, y, k, b, bak=i == 2)
    s.djur("major", 868, 624, 1.75, "ga", 1)
    # Holger på bron: ena handen vid hatten, den andra bakom ryggen med kuvertet
    h = s.folk("s_gubben", 1068, 604, 2.12, pose(kropp=-6, huvud=-8, F=(.54, -.72), Fb=1, B=(-.46, .68), Bb=-1, brett=9), verktyg="", andra=F.kuvert, spegel=True)
    x, y = h("andra")
    s.grepp(x + 6, y - 2, 1.9, vrid=20, bort=True)
    with s.duk(1.0) as c:
        # Dammet
        for x in (40, 290, 524, 740):
            for i in range(4):
                c.wash(oval(x - i * 14, 624 - i * 5, 20 + i * 3, 10 + i * 2), "#e6d6ac", opacity=.42 - i * .07, wet=2, solid=False)
        N.tuvor(c, 656, 700, 30, (12, 22))
        N.blommor(c, 660, 700, 30)
        N.marktuft(c, 714)
    return {"ljus": "dag"}


TRA = "#a98a5e"


def _ryttare(s, x, y, k, bild, bak=False) -> None:
    """En dräng grensle på sin sugga, som i spelet. bak: vänd åt fel håll."""
    from dataclasses import replace

    from animals import djur
    # Suggan och ryttaren var för sig: i spelets bild av ekipaget är lansens spets avklippt
    djur.RIGG.figurer["sadlad"] = replace(djur.RIGG.figurer["flaskkavalleriet"], namn="sadlad", barn=[])
    s.djur("sadlad", x, y, k, "ga", bild)
    s.folk("s_ryttare", x - 11 * k, y - 76 * k, k, "rida_still", 0, spegel=bak, humor="ledsen" if bak else None, skugga=(0, 0, 0), kontakt=0)


def flaskkavalleriet_efter(s):
    """
    Skymning, samma kväll. Suggorna gick rakt genom snåret, åt båda hållen. Algot och Holger står var för sig med
    mössorna i händerna. Mellan dem står prosten. En gren står kvar, med ett bär.
    """
    with s.duk() as c:
        N.himmel(c, ["#6f8fa4", "#b9b8a6", "#ecc08c", "#eda578"], 372)
        N.slojor(c, 380, 96, 420, "#f0bf98")
        N.slojor(c, 960, 140, 300, "#f0bf98")
        N.bryn(c, lambda x: 306 - 9 * math.sin(x / 250), farger=("#7f8580", "#5f7060"))
        N.angsmark(c, lambda x: 308 - 8 * math.sin(x / 260), "#a8a866", 440, 60)
    s.hus_bort("stugan_torpet", 96, 346, 148, dis=.08, disfarg="#d9b08a")
    s.hus_bort("mangardsbyggnaden_storgarden", 1190, 338, 132, dis=.10, disfarg="#d9b08a")
    for x, y, k in ((1040, 380, .60), (1088, 374, .56), (1000, 390, .66)):
        s.djur("sugga", x, y, k, "ga", x % 6, dis=.1)
    with s.duk() as c:
        N.angsmark(c, lambda x: 414 - 5 * math.sin(x / 230), "#9fa65c", H, 250)
        # Spåret rakt igenom
        spar = [(1040, 388), (1084, 390), (1010, 430), (920, 480), (820, 544), (640, 598), (420, 640), (250, 662), (150, 654), (180, 626), (420, 566), (640, 490), (840, 432), (960, 402)]
        c.glaze(spar, "#8f7350", .55, 9)
        N.yta(c, spar, "#8f7350", 1.8, 1.4)
        r = c.rng
        for _ in range(70):
            u = r.random()
            x, y = 1050 - u * 830 + r.uniform(-50, 50) * (.4 + u), 400 + u * 240 + r.uniform(-14, 14) * (.5 + u)
            c.form(oval(x, y, 3 + 4 * u, 2 + 2.4 * u), "#5f4a34", .7, skugga=None, wet=.3)
        # Resterna av snåret: brutna käppar åt alla håll, nedtrampade blad
        for _ in range(150):
            x, y = r.uniform(400, 890), r.uniform(500, 566)
            a = r.uniform(-.5, .5) + (math.pi if r.random() < .5 else 0)
            q = r.uniform(18, 52)
            c.ink([(x, y), (x + q * .5 * math.cos(a), y - r.uniform(3, 12)), (x + q * math.cos(a), y + r.uniform(-3, 4))], width=r.uniform(1.8, 3.2), color=r.choice(("#86603f", "#6d4a2c", "#9a7a50")))
        for _ in range(120):
            x, y = r.uniform(390, 900), r.uniform(500, 574)
            a = r.uniform(0, math.tau)
            q = N._hallonblad((x, y), (x + 20 * math.cos(a), y + 9 * math.sin(a)), r.uniform(8, 13))
            N.flat(c, q, r.choice(("#6f8a4c", "#8d9f58", "#5a7340", "#a89a5c")))
            c.ink(q, closed=True, width=.9, opacity=.8)
        for _ in range(40):
            x, y = r.uniform(400, 890), r.uniform(512, 574)
            c.wash(oval(x, y, r.uniform(4, 8), r.uniform(2, 4)), "#a8283c", opacity=.75, wet=.8, solid=False)
        # Den enda grenen
        c.ink([(770, 566), (764, 520), (772, 470), (758, 428)], width=5.4, color="blck", taper=False)
        c.ink([(770, 566), (764, 520), (772, 470), (758, 428)], width=3.4, color="#b98b5a", taper=False)
        for a, b, l in (((764, 520), (732, 500), 24), ((770, 490), (806, 474), 24), ((768, 462), (736, 444), 20), ((760, 436), (782, 412), 18)):
            q = N._hallonblad(a, b, l)
            N.flat(c, q, "#8fa85a")
            c.ink(q, closed=True, width=1.3)
        c.ink([(758, 428), (748, 414), (736, 416), (733, 432)], width=3, color="#86603f", taper=False)
        N.hallon(c, 733, 444, 11)
        for dx in (-7, 0, 7):
            c.ink([(733, 430), (733 + dx, 437)], width=2.4, color="#5f7639")
    # Prosten och gubbarna
    s.folk("x_prosten", 640, 606, 2.05, pose(kropp=6, huvud=12, F=(.46, .42), B=(.42, .46), brett=6, verktyg=16), verktyg=F.hatten, byt={"hatt": None})
    s.folk("t_gubben", 372, 612, 2.08, pose(kropp=8, huvud=16, F=(.44, .50), B=(.40, .54), brett=7, verktyg=10), verktyg=_kepsen, byt={"hatt": None}, humor="ledsen")
    s.folk("s_gubben", 918, 614, 2.1, pose(kropp=8, huvud=14, F=(.44, .50), B=(.40, .54), brett=7, verktyg=16), verktyg=F.holgers_hatt, byt={"hatt": None}, spegel=True, humor="ledsen")
    s.djur("sixten_stor", 236, 632, 1.7, "stirra", 0)
    s.djur("major_ligger", 1070, 634, 1.75, "vila", 0, spegel=True)
    with s.duk() as c:
        N.tuvor(c, 646, 700, 40, (12, 24), ("#6b7a40", "#5f7639", "#8a8a50"))
        N.marktuft(c, 714, farger=("#5f7639", "#4e6330", "#6b7a40"))
    return {"ljus": "skymning", "lampor": [(757, 446, 130, .35, "#ffd9a0")]}


def _kepsen(c):
    """Algots mössa, i handen."""
    c.form([(-15, 2), (-13, -8), (-2, -12), (12, -8), (15, 1), (4, 5)], "#48688f", 1.4)
    c.form([(8, 0), (24, 3), (22, 7), (6, 6)], "#3f5a80", 1.2)


def kaffebrist_fore(s):
    """
    Köket på Torpet den 29 augusti. Den sista bönan ligger på ett fat, under en kupa. Alla har kommit för att se den.
    Algot har hängt av sig mössan. Kaffeburken står öppen och tom, och Sixten håller vakt om bönan.
    """
    def ute(c):
        N.himmel(c, ["#93a8b0", "#b9c2bb", "#d3d0b8"], 340)
        N.moln(c, 1010, 150, 1.0, "#d9d8d0", "#8d9499")
        N.bryn(c, lambda x: 262, (24, 44))
        N.yta(c, [(860, 260), (1260, 256), (1260, 420), (860, 420)], "#a5ad6c")
        for _ in range(60):
            x, y = c.rng.uniform(900, 1200), c.rng.uniform(90, 330)
            c.line((x, y), (x - 5, y + 20), 1, "#e9eef0", opacity=.7)
    with s.duk() as c:
        T.rum(c, 486, "#dccb9c", "#a37c50", "#a3b08a", 366, 50)
        T.fonster(c, 930, 122, 230, 202, ute)
        # Vedspisen till vänster
        c.form([(-20, 566), (-20, 330), (214, 330), (214, 566)], "#e9e1cc", 1.9, skugga=None)
        c.form([(-20, 314), (228, 314), (228, 336), (-20, 336)], "#4b4846", 1.7, skugga=None)
        c.form([(30, 380), (150, 380), (150, 470), (30, 470)], "#4b4846", 1.6, skugga=None)
        c.form([(46, 396), (134, 396), (134, 408), (46, 408)], "#5a3a2c", 1, skugga=None)
        c.form([(-20, -10), (120, -10), (150, 180), (-20, 180)], "#e9e1cc", 1.8, skugga=None)
        c.form([(-20, 176), (168, 176), (168, 194), (-20, 194)], "#c9b48a", 1.5, skugga=None)
        # Pannan, upp och ned: ingen vits
        c.form([(52, 314), (62, 268), (112, 268), (122, 314)], "#5d7ea6", 1.7, skugga=(-5, 0))
        c.ink([(116, 300), (138, 298), (134, 278), (112, 276)], width=4, taper=False)
        # Hyllan med allt det andra som inte är kaffe
        T.hylla(c, 300, 534, 176)
        r = c.rng
        for i, f in enumerate(("#b8402f", "#4f6b50", "#c9a24a", "#48688f")):
            T.burk(c, 326 + i * 44, 175, 34, 46 - i * 4, f)
        for i in range(3):
            c.form(oval(510 + i * 6, 156, 5, 18), "#e9eef0", 1.2, skugga=None)
        # Algots mössa på kroken
        c.form(oval(588, 184, 5, 5), "#8a6f4c", 1.3, skugga=None)
        c.form([(562, 240), (560, 210), (574, 192), (590, 188), (606, 194), (614, 214), (612, 240), (586, 246)], "#48688f", 1.6, skugga=(-4, -2))
        c.form([(564, 238), (586, 246), (610, 238), (604, 256), (584, 262), (566, 254)], "#3f5a80", 1.4, skugga=None)
        with c.group("translate(0,14)"):
            # Almanackan: ett blad med kryss för varje kopp
            c.form([(742, 116), (838, 116), (838, 246), (742, 246)], "#fbf6e6", 1.6, skugga=(-3, -3))
            c.form([(742, 116), (838, 116), (838, 142), (742, 142)], "#b8402f", 1.2, skugga=None)
            for i in range(5):
                for j in range(6):
                    x, y = 754 + j * 15, 158 + i * 18
                    if i * 6 + j < 28:
                        c.line((x - 4, y - 4), (x + 4, y + 4), 1.3, "#3f4f70")
                        c.line((x - 4, y + 4), (x + 4, y - 4), 1.3, "#3f4f70")
        T.fotogenlampa(c, 676, -26, 1.2, sladd=84)
    # Bakom bordet
    rad = (("t_barare", 420), ("t_vedhuggare", 504), ("t_kokerska", 588), ("t_barplockare", 700), ("t_smed", 786), ("t_stickerska", 868))
    for i, (f, x) in enumerate(rad):
        s.folk(f, x, 520 + (i % 2) * 4, 1.75, "vila_fri", i * 7 % 24, vy="fram", verktyg="", byt=LAG, humor="ledsen", skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.05) as c:
        T.bord(c, 372, 924, 490, 46, 128, "#f3ead6", "#48688f", ner=.42)
        with c.group("translate(0,-20)"):
            # Bönan
            T.fat(c, 640, 492, 40)
            c.form(oval(640, 484, 9, 6), "#5a3a26", 1.5, skugga=None)
            c.ink([(633, 485), (638, 482), (642, 486), (647, 483)], width=1.4, color="#2c1c12")
            c.wash([(604, 494), (604, 452), (616, 430), (640, 421), (664, 430), (676, 452), (676, 494)], "#dfe8e4", opacity=.35, wet=.4, solid=False)
            c.ink([(604, 494), (604, 452), (616, 430), (640, 421), (664, 430), (676, 452), (676, 494)], width=2.2, opacity=.75)
            c.form(oval(640, 416, 6, 5), "#c9d6d4", 1.3, skugga=None)
            c.ink([(613, 480), (613, 454), (622, 438)], width=3, color="#ffffff", opacity=.8)
            # Tomma koppar på rad, och burken med locket bredvid
            for i in range(4):
                T.kopp(c, 430 + i * 38, 496, .95, anga=False)
            c.form([(792, 496), (792, 452), (846, 452), (846, 496)], "#c9a24a", 1.6, skugga=(-6, 0))
            c.form(oval(819, 452, 27, 6), "#3b3027", 1.3, skugga=None)
            c.form([(808, 482), (808, 464), (830, 464), (830, 482)], "#fbf6e6", 1, skugga=None)
            c.form(oval(876, 494, 22, 5), "#c9a24a", 1.4, skugga=None)
    s.folk("t_gubben", 270, 622, 2.12, pose(kropp=10, huvud=12, F=(.44, .46), B=(.40, .50), brett=7), verktyg="", byt={"hatt": None}, humor="ledsen")
    s.folk("t_kaffedrangen", 990, 622, 1.85, pose(kropp=8, huvud=14, F=(.34, .72), B=(.40, .60), verktyg=0), verktyg=F.panna, humor="ledsen", spegel=True, byt={"rygg": None})
    s.djur("sixten_stor", 540, 640, 1.75, "stirra", 0)
    return {"ljus": "inne", "lampor": [(676, 128, 380, .55, "#ffe6b0"), (640, 456, 120, .5, "#fff0c8")]}


def kaffebrist_efter(s):
    """
    Mjölkpallen före gryningen. Mejeribilen har stannat och Evert har klivit ur. Hönorna har syfingerborgar på huvudet
    och kaffet är ute på vägen. På pallen, under en sten, ligger ett kuvert med blått frimärke. Sixten har läst det.
    """
    with s.duk() as c:
        N.himmel(c, ["#5f7c94", "#a3adae", "#e6c49c", "#f2bd88"], 372)
        N.stjarnor(c, 16, 100)
        N.slojor(c, 300, 130, 400, "#f1c8a8")
        N.bryn(c, lambda x: 306 - 9 * math.sin(x / 240 + 1), farger=("#8b9290", "#64766c"))
        N.angsmark(c, lambda x: 308 - 8 * math.sin(x / 250 + 1), "#a8ac70", 440, 60)
        for x, y, b in ((260, 356, 600), (820, 346, 520), (1150, 372, 420)):
            c.glaze([(x - b / 2, y), (x - b * .2, y - 12), (x + b * .3, y - 10), (x + b / 2, y + 2), (x + b * .1, y + 12), (x - b * .3, y + 11)], "#f0e6d6", .55, 9)
    s.hus_bort("mangardsbyggnaden_storgarden", 1196, 330, 106, dis=.16, disfarg="#e6c49c")
    with s.duk() as c:
        N.angsmark(c, lambda x: 412 - 5 * math.sin(x / 230), "#98a45a", H, 250)
        N.vag(c, [(-20, 456), (400, 452), (900, 456), (1300, 450)], [(-20, 574), (400, 578), (900, 582), (1300, 576)], hjulspar=True)
        T.markskugga(c, 84, 500, 556)
        _mejeribil(c, 300, 556)
    s.folk("x_evert", 566, 576, 2.05, pose(kropp=-2, huvud=-2, F=(.50, .12), B=(-.05, .95), brett=8), verktyg="kopp", knutna="F")
    # Mjölkpallen
    with s.duk(1.05) as c:
        for x in (716, 916):
            c.form(stav((x, 604), (x, 500), 13), "#94765a", 1.5, skugga=(-3, 0))
        for x in (732, 900):
            c.form(stav((x, 584), (x, 496), 10), "#7f6548", 1.3, skugga=None)
        for i in range(3):
            c.form([(690 + i * 5, 508 - i * 13), (942 + i * 5, 508 - i * 13), (944 + i * 5, 495 - i * 13), (694 + i * 5, 495 - i * 13)], ("#b9986a", "#c4a578", "#cfb288")[i], 1.4, skugga=None)
        c.form([(690, 508), (942, 508), (942, 518), (690, 518)], "#94765a", 1.4, skugga=None)
        for x, k in ((736, 1.0), (786, 1.0)):
            y = 484
            c.form([(x - 21 * k, y), (x - 21 * k, y - 50 * k), (x - 12 * k, y - 66 * k), (x + 12 * k, y - 66 * k), (x + 21 * k, y - 50 * k), (x + 21 * k, y)], "#aeb6bc", 1.8, skugga=(-8, 0))
            c.form([(x - 14 * k, y - 66 * k), (x - 14 * k, y - 78 * k), (x + 14 * k, y - 78 * k), (x + 14 * k, y - 66 * k)], "#c9ced2", 1.5, skugga=None)
            c.ink([(x - 20 * k, y - 48 * k), (x - 28 * k, y - 40 * k), (x - 21 * k, y - 32 * k)], width=3)
        # Brevet under stenen
        c.form([(836, 492), (846, 474), (904, 476), (900, 494)], "#fbf6e6", 1.6, skugga=(-2, -1))
        c.line((846, 475), (872, 486), 1, opacity=.6)
        c.line((904, 477), (872, 486), 1, opacity=.6)
        c.form([(886, 478), (899, 478), (898, 487), (886, 487)], "#48688f", 1, skugga=None)
        N.sten(c, 860, 478, 15, 10, "granit", 1.5, mossa=0)
    s.djur("sixten_stor", 1002, 616, 1.8, "stirra", 0, spegel=True)
    # Hönorna med fingerborgar, och kaffesäcken
    for x, y, k, sp, b in ((1106, 566, 1.35, True, 2), (1170, 600, 1.45, True, 8), (1236, 560, 1.3, True, 14)):
        s.djur("hona" if x != 1170 else "hona_brun", x, y, k, "vila", b, spegel=sp)
        with s.duk(1.0) as c:
            hx, hy = x - 16 * k, y - 41 * k
            c.form([(hx - 7 * k, hy + 1), (hx - 5 * k, hy - 11 * k), (hx + 5 * k, hy - 11 * k), (hx + 7 * k, hy + 1)], "#c9ced2", 1.3, skugga=(-2, 0))
            for i in range(2):
                c.line((hx - 5 * k, hy - 3 * k - i * 3.4 * k), (hx + 5 * k, hy - 3 * k - i * 3.4 * k), .8, opacity=.6)
    # Pysslingen med säcken på ryggen, och hålet i den. Säcken hänger bakom honom, så att man ser vem som bär
    with s.duk(1.05) as c:
        c.form([(104, 520), (118, 508), (140, 506), (166, 516), (184, 538), (188, 566), (176, 588), (150, 594), (126, 584), (112, 560), (104, 538)], "#c9a877", 1.8, skugga=(-4, -5))
        for q in ([(118, 516), (136, 520), (150, 532)], [(116, 526), (128, 546), (134, 566)], [(160, 520), (174, 542), (172, 562)]):
            c.ink(q, width=1, opacity=.5)
        c.form([(140, 540), (160, 536), (164, 554), (144, 558)], "#b8925c", 1.1, skugga=None)
        for q in ([(143, 538), (141, 543)], [(152, 536), (151, 541)], [(160, 535), (159, 540)], [(146, 556), (147, 561)], [(157, 553), (158, 558)]):
            c.ink(q, width=1.1, opacity=.8)
        c.form(oval(170, 584, 6, 4), "#5a4634", 1.2, skugga=None)
        for x, y in ((173, 594), (177, 604), (180, 614), (186, 623)):
            c.form(oval(x, y, 4, 2.8), "#5a3a26", .9, skugga=None)
    h = s.folk("t_barare_3", 92, 628, 1.75, pose(kropp=16, huvud=4, F=(.50, -.10), B=(.58, -.02), gar=.1), verktyg="", byt=LAG, humor="glad", spegel=True)
    x, y = h("verktyg")
    with s.duk(1.0) as c:
        # Säckens hals över axeln, fram till händerna
        c.form([(x - 5, y - 7), (x + 8, y - 7), (x + 26, y - 13), (x + 46, y - 12), (x + 64, y - 5), (x + 80, y + 6), (x + 82, y + 16), (x + 70, y + 24), (x + 60, y + 18), (x + 48, y + 5), (x + 30, y + 2),
                (x + 10, y + 6), (x - 4, y + 7)], "#c9a877", 1.6, skugga=(-2, -3))
        c.ink([(x + 4, y - 1), (x + 24, y - 6), (x + 44, y - 4), (x + 60, y + 6)], width=1, opacity=.5)
    s.grepp(x, y, 1.75, vrid=-20, spegel=True, hud="#ecc49a")
    with s.duk(1.0) as c:
        for i in range(9):
            c.form(oval(214 + i * 26 + c.rng.uniform(-6, 6), 622 + c.rng.uniform(-5, 6), 4, 2.6), "#5a3a26", .9, skugga=None)
        N.tuvor(c, 640, 700, 44, (12, 24), ("#6b7a40", "#5f7639", "#8a8a50"))
        N.blommor(c, 646, 700, 24)
        N.marktuft(c, 714)
    return {"ljus": "morgon", "lampor": [(516, 510, 150, .5, "#ffe6a8")]}


def _mejeribil(c, x, y) -> None:
    """Mejeriets bil, åt höger: rund hytt i blått och krämvitt, och ett flak fullt av kannor."""
    k = 1.0

    def P(dx, dy):
        return x + dx * k, y - dy * k
    # Flaket
    for i in range(6):
        bx = -196 + i * 44
        c.form([P(bx - 17, 60), P(bx - 17, 104), P(bx - 9, 118), P(bx + 9, 118), P(bx + 17, 104), P(bx + 17, 60)], "#aeb6bc", 1.6, skugga=(-6, 0))
        c.form([P(bx - 11, 117), P(bx - 11, 127), P(bx + 11, 127), P(bx + 11, 117)], "#c9ced2", 1.3, skugga=None)
    c.form([P(-226, 92), P(54, 92), P(54, 80), P(-226, 80)], "#a3805a", 1.4, skugga=None)
    c.form([P(-226, 72), P(54, 72), P(54, 44), P(-226, 44)], "#a3805a", 1.6, skugga=(-4, -3))
    for i in range(6):
        c.line(P(-218 + i * 52, 92), P(-218 + i * 52, 46), 3, "#6d4a2c")
    # Hytten
    c.form([P(56, 34), P(56, 150), P(72, 166), P(122, 166), P(146, 146), P(156, 104), P(196, 96), P(214, 78), P(216, 34)], "#5d7ea6", 2.0, skugga=(-6, -5))
    c.form([P(58, 104), P(154, 104), P(196, 95), P(210, 80), P(58, 80)], "#efe8d6", 1.2, skugga=None)
    c.form([P(78, 146), P(84, 154), P(116, 154), P(132, 142), P(138, 108), P(78, 108)], "#dfe8e4", 1.5, skugga=None)
    c.line(P(108, 154), P(108, 108), 3, "#4f6f98")
    c.line(P(62, 100), P(62, 42), 1.3, opacity=.7)
    c.ink([P(66, 90), P(76, 90)], width=3.4)
    for i in range(4):
        c.line(P(170 + i * 9, 74 - i * 1), P(170 + i * 9, 50), 1.4, opacity=.7)
    c.form(oval(*P(208, 66), 11, 12), "#ffe9a8", 1.6, skugga=None)
    c.form([P(204, 40), P(230, 40), P(230, 32), P(204, 32)], "#c9ced2", 1.4, skugga=None)
    # Skärmar och hjul
    for hx in (-140, 156):
        c.form([P(hx - 40, 32), P(hx - 32, 56), P(hx, 66), P(hx + 32, 56), P(hx + 40, 32)], "#4f6f98", 1.7, skugga=None)
        c.form(oval(*P(hx, 24), 28, 28), "#3b3733", 1.8, skugga=None)
        c.form(oval(*P(hx, 24), 14, 14), "#efe8d6", 1.4, skugga=None)
        c.dot(*P(hx, 24), 4, "#8d9096", 1)


def mobilisering_fore(s):
    """
    Morgonen den 6 september. Bakom Algot står allt han har: rafsor, katapult, gäss och slangbellor. Själv packar han
    en korg. I den ena handen har han en termos och i den andra ett brev, läst två gånger. I korgen ligger två koppar.
    """
    with s.duk() as c:
        N.himmel(c, ["#8fb0bc", "#cbd5c6", "#f3e2ae"], 340)
        N.moln(c, 1040, 84, 1.3)
        N.moln(c, 560, 64, .9)
        N.bryn(c, lambda x: 288 - 9 * math.sin(x / 240), farger=("#a5ab88", "#7f9068"))
        N.angsmark(c, lambda x: 290 - 8 * math.sin(x / 250), "#c2b872", 440, 60)
        for i in range(12):
            x = 760 + i * 34
            c.glaze([(x - 12, 309), (x + 8, 309), (x + 2, 315), (x - 24, 314)], "#33351f", .45, 1.6)
            c.form([(x - 9, 312), (x - 6, 294), (x, 286), (x + 6, 294), (x + 9, 312)], "halmgult", 1, skugga=(-3, 0))
    s.hus("stugan_torpet", 158, 430, 296, dis=.0)
    with s.duk() as c:
        N.angsmark(c, lambda x: 420 - 5 * math.sin(x / 230), "ang", H, 250)
    # Hären: tre led
    for i in range(7):
        s.folk(("t_barare", "t_vedhuggare", "t_barare_2", "t_smed", "t_barare_3", "t_mjolnare", "t_barare_4")[i], 560 + i * 98, 470, 1.32, "vila_vapen", i * 7 % 24, byt=LAG)
    s.djur("vedkatapulten", 1130, 548, 1.5, "vila", 0)
    for i in range(5):
        s.folk("t_rafsbrigaden", 590 + i * 88, 536, 1.5, "vila_vapen", i * 5 % 24)
    for i, x in enumerate((604, 676, 748, 820)):
        s.djur("gas", x + 80, 606, 1.35, "vila", i * 6)
    s.folk("t_skytt", 1022, 612, 1.65, "vila_vapen", 3)
    s.folk("t_slangbellepojkarna", 1098, 616, 1.62, "vila_vapen", 9)
    s.folk("t_hogaffelgardet", 1190, 620, 1.7, "vila_vapen", 14)
    # Bordet med korgen
    with s.duk(1.05) as c:
        T.bord(c, 412, 604, 512, 30, 98, "#f3ead6", "#b8544a", ner=.45)
        c.ink([(474, 460), (494, 416), (554, 416), (576, 460)], width=6.4, color="blck", taper=False)
        c.ink([(474, 460), (494, 416), (554, 416), (576, 460)], width=4, color="#a37a48", taper=False)
        for x in (508, 542):
            T.kopp(c, x, 466, 1.0, anga=False)
        c.form([(474, 502), (464, 458), (584, 458), (574, 502)], "#cfa857", 1.8, skugga=(-6, -3))
        for i in range(4):
            c.line((468 + i * 2, 467 + i * 9), (580 - i * 2, 467 + i * 9), 1.1, opacity=.6)
        c.form([(556, 452), (580, 450), (592, 462), (586, 484), (572, 474), (560, 464)], "#b8544a", 1.3, skugga=None)
    s.sak(F.termos, 438, 478, 1.7)
    h = s.folk("t_gubben", 322, 612, 2.12, pose(kropp=4, huvud=14, F=(.72, .06), B=(.74, .30), brett=8), verktyg="")
    x, y = h("verktyg")
    s.sak(F.brev, x + 10, y - 6, 2.0, vrid=8)
    s.grepp(x, y, 2.0, vrid=70, bort=True)
    s.djur("sixten_stor", 180, 634, 1.7, "vila", 0)
    with s.duk() as c:
        N.tuvor(c, 646, 700, 40, (12, 24))
        N.blommor(c, 650, 700, 24)
        N.marktuft(c, 714)
    return {"ljus": "morgon"}


def mobilisering_efter(s):
    """
    Kvällen den 6 september. Boden är tagen; vimpeln på taket är Torpets. Algot står på bron till mangårdsbyggnaden med
    mössan i handen och knackar. I fönstret lyser det, och på bordet innanför står redan två koppar. Vid staketet väntar
    båda härarna tillsammans, och fotografen från tidningen har tagit fel på vad som är viktigt.
    """
    with s.duk() as c:
        N.himmel(c, ["#5f7c94", "#a8acaa", "#e6bd90", "#f0a878"], 372)
        N.slojor(c, 260, 100, 420, "#f1c29c")
        N.stjarnor(c, 14, 90)
        N.bryn(c, lambda x: 300 - 8 * math.sin(x / 240), farger=("#7f8a88", "#5c6e64"))
        N.angsmark(c, lambda x: 302 - 8 * math.sin(x / 250), "#a3a466", 440, 60)
    s.hus("boden_storgarden", 236, 424, 232, dis=.05)
    with s.duk(.9) as c:
        c.line((256, 192), (256, 126), 3.6)
        c.form([(258, 128), (314, 139), (258, 154)], "#b8402f", 1.6, skugga=None)
        c.dot(256, 124, 3.6, "#c9a24a", 1)
    # Fasaden, nära
    with s.duk(1.1) as c:
        N.angsmark(c, lambda x: 414, "#98a058", H, 250)
        N.yta(c, [(760, -10), (1300, -10), (1300, 560), (760, 560)], "#dedbd0", .5, 1)
        for i in range(24):
            c.line((768 + i * 24, -8), (768 + i * 24, 540), 1.2, opacity=.35)
        c.form([(744, -10), (772, -10), (772, 560), (744, 560)], "#f5f1e4", 1.8, skugga=(-3, 0))
        c.form([(744, 540), (1300, 540), (1300, 590), (744, 590)], "#8d9096", 1.6, skugga=None)
        for i in range(7):
            c.line((790 + i * 80, 541), (796 + i * 80, 589), 1.2, opacity=.6)
        # Fönstret
        N.yta(c, [(1040, 170), (1236, 170), (1236, 400), (1040, 400)], "#ffd98a", .4)
        N.yta(c, [(1040, 336), (1236, 336), (1236, 400), (1040, 400)], "#c98f5a", .4)
        c.form(oval(1138, 342, 74, 9), "#f7f1e2", 1.6, skugga=None)
        for x in (1106, 1168):
            T.kopp(c, x, 342, 1.05)
        T.fotogenlampa(c, 1138, 168, .82)
        for k, x0 in ((1, 1040), (-1, 1236)):
            c.form([(x0, 170), (x0 + k * 58, 170), (x0 + k * 44, 260), (x0 + k * 14, 330), (x0 + k * 20, 400), (x0, 400)], "#f3e4c0", 1.4, skugga=None)
            for q in (.35, .7):
                c.ink([(x0 + k * 58 * q, 172), (x0 + k * 44 * q, 260), (x0 + k * 14 * q, 328)], width=1, opacity=.4)
        for x0, y0, x1, y1 in ((1024, 154, 1252, 172), (1024, 398, 1252, 418), (1024, 154, 1042, 418), (1234, 154, 1252, 418), (1133, 172, 1143, 398), (1042, 246, 1234, 254)):
            c.form([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], "#f5f1e4", 1.6, skugga=None)
        # Dörren
        c.form([(806, 146), (984, 146), (984, 542), (806, 542)], "#f5f1e4", 1.8, skugga=None)
        c.form([(828, 168), (962, 168), (962, 540), (828, 540)], "#5f7a68", 1.8, skugga=(-5, 0))
        for x0, y0, x1, y1 in ((844, 330, 888, 516), (902, 330, 946, 516)):
            c.form([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], "#6d8a76", 1.4, skugga=(-3, -3))
        c.form([(846, 188), (944, 188), (944, 300), (846, 300)], "#ffe3a0", 1.5, skugga=None)
        c.line((895, 188), (895, 300), 4, "#5f7a68")
        c.line((846, 244), (944, 244), 4, "#5f7a68")
        # Holgers skugga på väg till dörren
        N.flat(c, [(906, 298), (904, 262), (914, 252), (914, 240), (908, 232), (944, 232), (944, 298)], "#a5784a", .55)
        N.flat(c, [(896, 236), (944, 232), (944, 226), (930, 222), (926, 208), (944, 206), (912, 210), (910, 228)], "#a5784a", .55)
        c.dot(946, 384, 6, "#c9a24a", 1)
        # Trappan
        for i in range(3):
            c.form([(766 - i * 26, 546 + i * 20), (1006 + i * 26, 546 + i * 20), (1010 + i * 26, 566 + i * 20), (762 - i * 26, 566 + i * 20)], N.STENFARG[i % len(N.STENFARG)], 1.6, skugga=None)
    s.sak(F.termos, 1016, 544, 1.7)
    h = s.folk("t_gubben", 760, 566, 2.08, pose(kropp=3, huvud=-2, B=(.30, .86), brett=6), F_vid=(850, 392), knutna="F", verktyg="", andra=_kepsen, byt={"hatt": None})
    x, y = h("andra")
    s.grepp(x, y, 2.0, vrid=30, bort=True)
    with s.duk(1.0) as c:
        # Det knackar
        for a in (-.7, 0, .7):
            c.line((854 + 20 * math.cos(a), 392 + 20 * math.sin(a)), (854 + 33 * math.cos(a), 392 + 33 * math.sin(a)), 2.6)
    s.djur("sixten_stor", 640, 634, 1.75, "stirra", 0)
    s.djur("major_stor", 500, 638, 1.6, "vila", 0)
    # Båda härarna vid staketet
    for i, (f, x, y, sp) in enumerate((("t_rafsbrigaden", 136, 590, False), ("s_rafsbrigaden", 200, 594, False), ("t_barare", 288, 590, False), ("s_barare", 348, 594, False), ("s_hogaffelgardet", 416, 590, False))):
        s.folk(f, x, y, 1.6, "vila_vapen" if "gard" in f or "bri" in f else "vila_fri", i * 6, spegel=sp, byt=LAG if "barare" in f else None)
    s.folk("x_fotografen", 42, 640, 1.8, pose(kropp=6, huvud=2, F=(.62, -.42), B=(.66, -.30), brett=10, kna=6, verktyg=0), verktyg=F.kamera)
    with s.duk() as c:
        N.tuvor(c, 650, 700, 40, (12, 24), ("#6b7a40", "#5f7639", "#8a8a50"))
        N.marktuft(c, 714, farger=("#5f7639", "#4e6330", "#6b7a40"))
    return {"ljus": "skymning", "lampor": [(1138, 290, 300, .8, "#ffd690"), (895, 244, 170, .6, "#ffd690")]}


SCENER = {
    "kalla_natter_fore": {"rita": kalla_natter_fore, "fro": 211, "skugga": (-.35, .10, .34)},
    "kalla_natter_efter": {"rita": kalla_natter_efter, "fro": 212, "skugga": (.2, .05, .2)},
    "hallonsnaret_fore": {"rita": hallonsnaret_fore, "fro": 213, "skugga": (-.4, .10, .24)},
    "hallonsnaret_efter": {"rita": hallonsnaret_efter, "fro": 214},
    "flaskkavalleriet_fore": {"rita": flaskkavalleriet_fore, "fro": 215},
    "flaskkavalleriet_efter": {"rita": flaskkavalleriet_efter, "fro": 216, "skugga": (.8, .10, .30)},
    "kaffebrist_fore": {"rita": kaffebrist_fore, "fro": 217, "skugga": (.2, .05, .2)},
    "kaffebrist_efter": {"rita": kaffebrist_efter, "fro": 218, "skugga": (-.6, .10, .26)},
    "mobilisering_fore": {"rita": mobilisering_fore, "fro": 219, "skugga": (-.4, .10, .24)},
    "mobilisering_efter": {"rita": mobilisering_efter, "fro": 220, "skugga": (-.6, .08, .28)},
}
