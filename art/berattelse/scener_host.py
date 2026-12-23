"""Augusti och september: kriget och vändningen. Uppdrag 6 till 10."""
from __future__ import annotations

import math

from berattelse import figurer as F
from berattelse import natur as N
from berattelse import ting as T
from berattelse.scen import H, W, pose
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
        N.manen(c, 742, 104, 40)
        N.slojor(c, 700, 150, 340, "#d9dfe0")
        N.bryn(c, lambda x: 278 - 14 * math.sin(x / 270 + 1), farger=("#6f8590", "#4f6872"))
        N.angsmark(c, lambda x: 280 - 12 * math.sin(x / 280 + 1), "#94a87c", 440, 60)
    s.hus("mangardsbyggnaden_storgarden", 1096, 318, 210, dis=.10, disfarg="#6f8590")
    with s.duk(.8) as c:
        # Ljuset i Holgers kammare, och hans huvud i fönstret
        x, y = 1130, 263
        N.ruta_i_fonster(c, x, y, 17, 25)
        N.flat(c, oval(x + 9, y + 19, 5, 6), "#5a4634")
        N.flat(c, [(x + 1, y + 15), (x + 17, y + 14), (x + 14, y + 10), (x + 5, y + 10)], "#4a3a2c")
    s.hus("stickstugan_torpet", 250, 408, 330, dis=.0)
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
    s.djur("far", 268, 606, 1.75, "vila", 4)
    s.folk("t_gubben", 392, 604, 2.05, pose(kropp=6, huvud=4, F=(.50, .02), B=(-.62, .52), Bb=-1, brett=9), verktyg=_nystan, spegel=False)
    with s.duk(1.0) as c:
        c.ink([(440, 446), (424, 520), (396, 560), (340, 556), (312, 528)], width=2.6, color="#b8402f", amp=1.4)
    s.djur("sixten_sover", 120, 626, 1.7, "vila")
    with s.duk() as c:
        N.tuvor(c, 634, 700, 40, (12, 24), ("#5f7f6a", "#4e6a5a", "#8aa38a"))
        N.marktuft(c, 714, farger=("#4e6a5a", "#5f7f6a", "#dfe9e4"))
    return {"ljus": "natt", "lampor": [(742, 556, 360, .95, "#ffd08a"), (1139, 276, 60, .9, "#ffdc9a"), (232, 370, 150, .55, "#ffd08a")]}


_BARA_HUVUD = {k: None for k in ("kropp", "armB_o", "armB_u", "armF_o", "armF_u", "benB_o", "benB_u", "benF_o", "benF_u", "verktyg", "andra", "hals", "kjol", "mes", "rem", "rygg")}


def _nystan(c):
    """Ett rött nystan."""
    from people.dockstil import oval as o
    c.form(o(0, 0, 12, 11), "#b8402f", 1.4)
    for a in (-.6, 0, .6):
        c.strek([(-10, 5 + a * 6), (0, -4 + a * 9), (10, -2 + a * 8)], 1.0, "#7a2a20", opacity=.8)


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
        T.fonster(c, 170, 86, 330, 262, gatan, kruka=True)
    with s.duk(1.0) as c:
        # Skolfotot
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
        c.form([(1040, 560), (1040, 380), (1250, 380), (1250, 560)], "#f1ebdc", 1.9, skugga=(-8, -4))
        c.form([(1030, 366), (1262, 366), (1262, 384), (1030, 384)], "#4b4846", 1.7, skugga=None)
        c.form([(1060, 408), (1140, 408), (1140, 470), (1060, 470)], "#e4dcc8", 1.5, skugga=(-3, -3))
        c.form([(1158, 408), (1232, 408), (1232, 530), (1158, 530)], "#e4dcc8", 1.5, skugga=(-3, -3))
        c.form([(1072, 422), (1128, 422), (1128, 432), (1072, 432)], "#f0903c", 1, skugga=None)
        c.form([(1186, -10), (1222, -10), (1222, 368), (1186, 368)], "#4b4846", 1.6, skugga=(-6, 0))
        # Kaffepannan på spisen
        c.form([(1070, 366), (1066, 326), (1120, 326), (1116, 366)], "#5d7ea6", 1.7, skugga=(-5, 0))
        c.form([(1070, 326), (1080, 314), (1106, 314), (1116, 326)], "#4f6f98", 1.4, skugga=None)
        c.ink([(1118, 332), (1134, 334), (1132, 354), (1117, 358)], width=4, taper=False)
        c.form([(1068, 344), (1048, 326), (1052, 322), (1070, 332)], "#5d7ea6", 1.4, skugga=None)
        for i in range(3):
            c.ink([(1050 - i * 3, 316 - i * 14), (1046 + i * 3, 306 - i * 14), (1052, 298 - i * 14)], width=3, color="#fbf6ea", opacity=.7)
        T.fotogenlampa(c, 640, -20, 1.15)
    # Trasmattan
    with s.duk(1.1) as c:
        c.form([(300, 610), (1000, 596), (1060, 650), (250, 666)], "#b8a27c", 1.4, skugga=None)
        for i in range(12):
            x0, x1 = 316 + i * 57, 270 + i * 65
            c.form([(x0, 609 - i * 1.2), (x0 + 24, 608 - i * 1.2), (x1 + 28, 665 - i * 1.2), (x1, 666 - i * 1.2)], ("#b8544a", "#5f7c96", "#d8ab4e", "#6d7b4a")[i % 4], .8, skugga=None)
    # Elsa vid bordet
    with s.duk(1.0) as c:
        T.stol(c, 474, 640, 210, farg="#7f6a5a")
    s.folk("x_elsa", 490, 600, 2.3, pose(sitter=True, kropp=8, huvud=8, F=(.62, .30), B=(.66, .22)), verktyg="stickning", byt={"hatt": None}, kontakt=0, skugga=(0, 0, 0))
    with s.duk(1.05) as c:
        T.bord(c, 566, 940, 500, 34, 140, "#f3ead6", "#b8544a", ner=.36)
        # Broderns brev, uppfällt mot sockerskålen
        c.form([(616, 492), (622, 434), (668, 438), (664, 496)], "#fbf6e6", 1.5, skugga=(-2, -2))
        for i in range(5):
            c.line((628, 446 + i * 9), (628 + (34, 30, 35, 22, 28)[i], 448 + i * 9), 1.3, "#3f4f70", opacity=.75)
        c.form([(664, 494), (668, 470), (700, 470), (704, 494)], "#5d7ea6", 1.5, skugga=(-4, 0))
        c.form(oval(684, 470, 16, 4), "#fbf6e6", 1.1, skugga=None)
        T.kopp(c, 592, 494, 1.2)
        # Fem mössor, från stor till en för en person på elva centimeter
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
        # Garnkorgen på golvet
        c.form([(962, 636), (950, 590), (1032, 590), (1020, 636)], "#cfa857", 1.7, skugga=(-6, -3))
        for i in range(4):
            c.line((954 + i * 2, 600 + i * 10), (1028 - i * 2, 600 + i * 10), 1.1, opacity=.6)
        for x, y, f in ((972, 582, "#b8402f"), (998, 576, "#48688f"), (1018, 584, "#d8ab4e")):
            c.form(oval(x, y, 17, 15), f, 1.5, skugga=(-4, -4))
            for k in range(3):
                c.ink([(x - 12, y + 6 - k * 6), (x, y - 4 - k * 4), (x + 13, y - k * 5)], width=1, opacity=.5)
        c.ink([(960, 588), (900, 640), (760, 650), (640, 632), (600, 560), (560, 480)], width=2.4, color="#b8402f", amp=2)
    return {"ljus": "inne", "lampor": [(640, 90, 560, .5, "#ffe0a0"), (1100, 428, 200, .5, "#ffb870")]}


def _kryper(fram=.0):
    """På alla fyra, med ena handen framme efter bäret."""
    def rita(p, t):
        from people.rorelser import na_rel
        p.vrid("rot", 0)
        p.vrid("benF_o", -10)
        p.vrid("benF_u", 92)
        p.vrid("benB_o", 14)
        p.vrid("benB_u", 74)
        p.vrid("kropp", 74)
        p.vrid("huvud", -58)
        p.vrid("hatt", -4)
        lag = max(p.punkt("benF_u", 0, 0)[1], p.punkt("benB_u", 0, 0)[1])
        p.v["rot"][2] -= lag + 4
        na_rel(p, "B", .12, .96)
        na_rel(p, "F", .96, -.10 + fram)
    return rita


def hallonsnaret_fore(s):
    """
    Gryningen den 9 augusti. Algot kryper mot snåret från väster och Holger från öster, mot samma bär, och ingen av dem
    har sett den andre. Det har Sixten och Major. Bakom Algot ligger hans folk i gräset med tio tomma burkar.
    """
    with s.duk() as c:
        N.himmel(c, ["#a3bcc4", "#e0cfc0", "#f4d3a2", "#f7dcae"], 380)
        N.flat(c, oval(884, 292, 46, 46), "#fbe7b6")
        c.glaze(oval(884, 292, 100, 80), "#fbe7b6", .5, 24)
        N.slojor(c, 420, 96, 420, "#f7dcc0")
        N.slojor(c, 1080, 150, 260, "#f7dcc0")
        N.bryn(c, lambda x: 316 - 9 * math.sin(x / 260), farger=("#a5aaa0", "#7f9080"))
        N.angsmark(c, lambda x: 318 - 8 * math.sin(x / 250), "#bcc084", 460, 50)
        for x, y, b in ((300, 366, 560), (900, 356, 620), (620, 392, 480)):
            c.glaze([(x - b / 2, y), (x - b * .2, y - 13), (x + b * .3, y - 10), (x + b / 2, y + 2), (x + b * .1, y + 13), (x - b * .3, y + 12)], "#fbf3e0", .6, 9)
    s.hus("stugan_torpet", 96, 372, 160, dis=.28, disfarg="#f0dcc0")
    s.hus("mangardsbyggnaden_storgarden", 1200, 366, 150, dis=.30, disfarg="#f0dcc0")
    with s.duk() as c:
        N.angsmark(c, lambda x: 424 - 5 * math.sin(x / 230), "ang", H, 250)
        N.snar(c, 404, 876, 540, 270, 130, mogna=1.0)
    # Bäret: ett enda, större än de andra, på en kvist som sticker ut
    s.folk("t_gubben", 300, 594, 2.1, _kryper(), verktyg="", andra="")
    s.folk("s_gubben", 992, 598, 2.0, _kryper(.02), verktyg="", spegel=True)
    with s.duk(1.0) as c:
        c.ink([(626, 570), (632, 530), (650, 500), (644, 482)], width=3.2, color="#86603f")
        for a, b in (((632, 530), (604, 520)), ((632, 530), (660, 528)), ((650, 500), (678, 492))):
            q = N._hallonblad(a, b, 18)
            N.flat(c, q, "#a4b268")
            c.ink(q, closed=True, width=1.2)
        N.hallon(c, 643, 498, 13)
        # Daggen
        for _ in range(50):
            c.dot(c.rng.uniform(400, 880), c.rng.uniform(300, 540), 1.5, "#ffffff", .85)
    s.djur("sixten_sitter", 548, 640, 1.75, "stirra", 0)
    s.djur("major", 754, 640, 1.65, "sitta", 0, spegel=True)
    # Folket i gräset
    with s.duk(1.0) as c:
        for i in range(5):
            _burk_tom(c, 40 + i * 25, 604)
    for i, (f, x, y) in enumerate((("t_barplockare", 54, 672), ("t_fiskare", 150, 676))):
        s.folk(f, x, y, 1.7, pose(kropp=10, huvud=-6, F=(.8, .3), B=(.7, .3)), verktyg="", byt=LAG | {"over": None}, humor="glad")
    with s.duk() as c:
        N.tuvor(c, 640, 700, 60, (16, 30))
        for i in range(46):
            tuft(c, 230 * c.rng.random(), 676 + c.rng.uniform(-6, 24), c.rng.uniform(26, 48), N.GRON, n=8, width=2.6)
        N.blommor(c, 640, 700, 30, x0=240)
        N.marktuft(c, 714)
    # På Storgårdssidan väntar drängarna på bussen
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
        N.gardsgard(c, (470, 372), (900, 352), 50, 44)
        N.snar(c, 600, 780, 366, 76, 30)
    s.djur("major", 1000, 372, .8, "sitta", 0, spegel=True)
    s.hus("syltkoket_torpet" if _hus("syltkoket_torpet") else "koket_torpet", 190, 440, 330, dis=.02)
    with s.duk() as c:
        N.angsmark(c, lambda x: 430 - 6 * math.sin(x / 210), "ang", H, 230)
        N.lavering(c, [(200, 470), (520, 460), (700, 540), (520, 620), (220, 600)], "#c9b67c", .55, 2)
    # Handen kommer upp bakom muren
    s.folk("s_gubben", 1212, 628, 2.1, pose(kropp=24, huvud=20, F=(.94, -.22), B=(.3, .8)), verktyg="", spegel=True, skugga=(0, 0, 0), kontakt=0, byt={"huvud": None})
    with s.duk() as c:
        N.mur(c, (700, 590), (1310, 600), 130, 134)
        c.form([(690, 452), (1300, 456), (1300, 474), (690, 470)], "#c2b9aa", 1.6, skugga=None)
        for x in (780, 884, 990, 1100, 1190):
            c.line((x, 454), (x + 5, 472), 1.2)
        for i in range(10):
            _burk_tom(c, 740 + i * 38, 462, True, 1.12)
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
    s.folk("t_kokerska", 532, 596, 1.8, pose(kropp=8, huvud=4, F=(.80, .12), B=(.6, .3), verktyg=150), verktyg="slev", spegel=True)
    s.folk("t_gubben", 262, 604, 2.05, pose(kropp=-4, huvud=-18, F=(.46, .50), B=(-.2, .8), brett=8), verktyg="", spegel=True)
    for f, x, sp in (("t_barplockare", 616, False), ("t_barare", 684, True), ("t_barare_2", 758, True)):
        s.folk(f, x, 624, 1.72, "vila_fri", (x * 3) % 24, vy="fram", verktyg="", byt=LAG)
    with s.duk(1.0) as c:
        # Bevisen
        for x, y in ((622, 510), (688, 497), (763, 503)):
            c.wash(oval(x, y, 13, 6), "#b8324a", opacity=.9, wet=.8, solid=False)
            c.wash(oval(x + 9, y - 6, 4, 3), "#b8324a", opacity=.8, wet=.8, solid=False)
    s.djur("sixten_sitter", 880, 640, 1.75, "stirra", 0, spegel=True)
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


SCENER = {
    "kalla_natter_fore": {"rita": kalla_natter_fore, "fro": 211, "skugga": (-.35, .10, .34)},
    "kalla_natter_efter": {"rita": kalla_natter_efter, "fro": 212, "skugga": (.2, .05, .2)},
    "hallonsnaret_fore": {"rita": hallonsnaret_fore, "fro": 213, "skugga": (-.4, .10, .24)},
    "hallonsnaret_efter": {"rita": hallonsnaret_efter, "fro": 214},
}
