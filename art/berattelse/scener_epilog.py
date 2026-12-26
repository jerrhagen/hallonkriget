"""Efter kriget: kaffet, skördefesten och ett rotskott i maj."""
from __future__ import annotations

import math

from berattelse import figurer as F
from berattelse import natur as N
from berattelse import ting as T
from berattelse.scen import H, W, pose, sitshojd
from goods.pensel import oval, stav
from people.kroppsdelar import ALGOT, HOLGER
from terrain.rit import tuft

LAG = {"mes": None, "rem": None, "rygg": None}
TRA = "#a98a5e"


def epilog_kaffet(s):
    """
    Kvällen den 6 september. Algot och Holger sitter vid gärdsgården med var sin kopp och ett bord emellan. Där står
    termosen, och kuvertet ligger öppet bredvid. Framför dem ligger Sixten och Major på samma filt. Bakom Algot står
    den sista grenen av snåret, med en egen liten gärdsgård.
    """
    with s.duk() as c:
        N.himmel(c, ["#6f8ea2", "#b9bfae", "#efcd96", "#f3b57c"], 380)
        N.slojor(c, 330, 92, 460, "#f5cfa4")
        N.slojor(c, 930, 134, 340, "#f5cfa4")
        N.flat(c, oval(640, 306, 40, 40), "#fbe0a4")
        c.glaze(oval(640, 306, 110, 80), "#fbe0a4", .5, 26)
        N.bryn(c, lambda x: 322 - 9 * math.sin(x / 250), farger=("#8f9184", "#6d7d68"))
        N.angsmark(c, lambda x: 324 - 8 * math.sin(x / 260), "#b5b06c", 440, 60)
    s.hus_bort("stugan_torpet", 120, 372, 190, dis=.08, disfarg="#efcd96", rok=.6)
    s.hus_bort("mangardsbyggnaden_storgarden", 1174, 368, 172, dis=.10, disfarg="#efcd96")
    # Härarna äter tillsammans på Storgårdens gräs
    for i, (f, x) in enumerate((("t_barare", 890), ("s_barare", 926), ("t_kokerska", 960), ("s_bagare", 996), ("t_barplockare", 1030), ("s_ryttare", 1064))):
        s.folk(f, x, 408, .62, "vila_fri", i * 4, vy="fram", verktyg="", byt=LAG, humor="glad", skugga=(0, 0, 0), kontakt=0)
    with s.duk(.8) as c:
        T.bord(c, 866, 1088, 390, 16, 36, "#f7f1e2", "#48688f", ner=.34)
        for x in (900, 954, 1010, 1056):
            T.pannkakor(c, x, 386, 9, 3)
    with s.duk() as c:
        N.angsmark(c, lambda x: 434 - 5 * math.sin(x / 230), "#a5a860", H, 250)
        # Gärdsgården de har satt sig vid
        with c.group("translate(0,-28)"):
            N.gardsgard(c, (-30, 540), (1310, 540), 82, 82)
            # Grenen med egen gärdsgård
            c.glaze([(262, 594), (384, 594), (384, 604), (262, 604)], "#33351f", .4, 5)
            kvist = [(322, 596), (318, 552), (328, 512), (318, 476), (302, 470), (296, 482)]
            c.ink(kvist, width=5.6, color="blck", taper=False)
            c.ink(kvist, width=3.4, color="#b98b5a", taper=False)
            for a, b, l in (((318, 552), (290, 536), 20), ((325, 524), (356, 508), 20), ((320, 480), (342, 460), 16)):
                q = N._hallonblad(a, b, l)
                N.flat(c, q, "#a4bc68")
                c.ink(q, closed=True, width=1.4)
            N.hallon(c, 296, 496, 10)
            for dx in (-6, 0, 6):
                c.ink([(296, 482), (296 + dx, 490)], width=2.4, color="#5f7639")
            N.gardsgard(c, (272, 604), (378, 604), 34, 34, tat=1.3)
            # Bordet: en planka på två stolpar
            T.markskugga(c, 552, 730, 614)
            for x in (574, 708):
                c.form(stav((x, 614), (x, 510), 12), "#94765a", 1.5, skugga=(-3, 0))
    # Kubbarna de sitter på
    golv, ka, kh = 588, 2.1, 2.12
    ha, hh = sitshojd(ALGOT, ka), sitshojd(HOLGER, kh)
    with s.duk(1.05) as c:
        for x, h in ((452, ha), (828, hh)):
            T.markskugga(c, x - 44, x + 44, golv)
            c.form([(x - 37, golv), (x - 34, golv - h), (x + 34, golv - h), (x + 37, golv)], "#94765a", 1.8, skugga=(-8, 0))
            c.form(oval(x, golv - h, 34, 8), "#d8b983", 1.4, skugga=None)
            c.ink(oval(x, golv - h, 19, 4.6), closed=True, width=1, opacity=.6)
    s.folk("t_gubben", 452, golv, ka, pose(stol=True, kropp=4, huvud=-4, F=(.60, .14), B=(.44, .60)), verktyg="kopp", humor="glad", kontakt=0, skugga=(0, 0, 0))
    s.folk("s_gubben", 828, golv, kh, pose(stol=True, kropp=4, huvud=2, F=(.58, .16), B=(.44, .60)), verktyg="kopp", spegel=True, humor="glad", kontakt=0, skugga=(0, 0, 0))
    with s.duk(1.05) as c:
        with c.group("translate(0,-28)"):
            c.form([(546, 508), (556, 494), (726, 493), (736, 507)], "#cfb288", 1.6, skugga=None)
            c.form([(546, 508), (736, 507), (737, 517), (545, 518)], "#b59668", 1.6, skugga=None)
            c.line((562, 501), (724, 500), 1, opacity=.5)
            # Kuvertet, öppnat
            c.form([(690, 484), (694, 460), (718, 462), (716, 484)], "#fffaf0", 1.2, skugga=None)
            c.form([(672, 502), (678, 482), (728, 482), (724, 502)], "#fbf6e6", 1.5, skugga=None)
            c.form([(714, 486), (724, 486), (723, 494), (713, 494)], "#48688f", .9, skugga=None)
            for x in (576, 592, 606):
                c.form(oval(x, 501, 9, 3.4), "#c98f4a", 1.1, skugga=None)
            c.form(oval(591, 496, 9, 3.4), "#d8a45c", 1.1, skugga=None)
    s.sak(F.termos, 640, 448, 1.75)
    # Filten med de båda på, framför
    with s.duk(1.0) as c:
        with c.group("translate(0,-28)"):
            c.form([(536, 632), (756, 628), (782, 668), (510, 674)], "#b8544a", 1.6, skugga=None)
            for i in range(8):
                c.line((552 + i * 27.5, 632), (532 + i * 32.5, 672), 2.4, "#efe0c0", opacity=.8)
            for i in range(3):
                c.line((529 - i * 5, 640 + i * 11), (762 + i * 6, 637 + i * 11), 2.4, "#efe0c0", opacity=.8)
    s.djur("major_ligger", 694, 634, 1.45, "sova", 0, spegel=True)
    s.djur("sixten_sover", 580, 634, 1.5, "vila")
    with s.duk() as c:
        N.tuvor(c, 656, 700, 36, (12, 24), ("#7d8548", "#5f7639", "#94924e"))
        N.blommor(c, 660, 700, 20)
        N.marktuft(c, 714, farger=("#5f7639", "#6b7a40", "#4e6330"))
    return {"ljus": "kvall", "lampor": [(640, 320, 420, .4, "#ffe3a0")]}


def epilog_festen(s):
    """
    Skördefesten den 20 september. Långbordet står tvärs över gränsen, halva på Torpet och halva på Storgården, och på
    mitten växer snåret upp genom bordsskivan. Någon har sågat ett hål för det. Elsa har kommit med tåget.
    """
    with s.duk() as c:
        N.himmel(c, ["#51708c", "#8fa0a2", "#dcb78c", "#e8a878"], 340)
        N.stjarnor(c, 46, 170)
        N.manen(c, 812, 152, 22)
        N.bryn(c, lambda x: 292 - 8 * math.sin(x / 240), farger=("#6f7f80", "#4f6358"))
        N.angsmark(c, lambda x: 294 - 8 * math.sin(x / 250), "#a59c5c", 440, 60)
        for i in range(26):
            x = 40 + i * 48
            c.glaze([(x - 12, 319), (x + 8, 319), (x + 2, 325), (x - 24, 324)], "#33351f", .45, 1.6)
            c.form([(x - 9, 322), (x - 6, 304), (x, 294), (x + 6, 304), (x + 9, 322)], "halmgult", 1, skugga=(-3, 0))
    s.hus("stugan_torpet", 142, 408, 275, dis=.0)
    s.hus("mangardsbyggnaden_storgarden", 1140, 404, 261, dis=.0)
    with s.duk() as c:
        N.angsmark(c, lambda x: 408, "#8f9a56", H, 250)
        # Lyktorna på lina, från Torpets stolpe till Storgårdens
        for x in (300, 640, 980):
            c.form(stav((x, 470), (x, 190), 8), TRA, 1.4, skugga=(-2, 0))
        for x0, x1 in ((300, 640), (640, 980)):
            c.ink([(x0, 196), ((x0 + x1) / 2, 236), (x1, 196)], width=1.8, amp=.5)
            for i in range(5):
                u = (i + .5) / 5
                px, py = x0 + (x1 - x0) * u, 196 + 40 * (1 - (2 * u - 1) ** 2)
                c.form(oval(px, py + 17, 12, 15), ("#f0a83c", "#e8745a", "#f7d978")[i % 3], 1.3, skugga=None)
                for q in (-5, 0, 5):
                    c.line((px + q, py + 5), (px + q, py + 29), .8, opacity=.4)
                N.flat(c, [(px - 5, py), (px + 5, py), (px + 5, py + 4), (px - 5, py + 4)], "#5a4a3a")
    # Bakom bordet: varannan från varje gård
    rad = (("t_kokerska", 226), ("s_bagare", 304), ("x_prosten", 506), ("t_barplockare", 582), ("s_handlare", 712), ("t_vedhuggare", 782), ("x_evert", 952), ("t_barare", 1020), ("s_kokerska", 1088))
    for i, (f, x) in enumerate(rad):
        lang = f[0] in "sx"
        s.folk(f, x, 540 if lang else 524, 1.62 if lang else 1.55, "vila_fri", i * 5 % 24, vy="fram", verktyg="", byt=LAG, humor="glad", skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.05) as c:
        T.bord(c, 172, 1126, 514, 58, 112, "#f7f1e2", "#b8544a", ner=.36)
        # Snåret genom hålet i bordet
        c.form(oval(640, 492, 30, 9), "#4a3a2a", 1.5, skugga=None)
        for k in ([(640, 494), (636, 460), (646, 420), (634, 380)], [(646, 494), (656, 466), (676, 440), (692, 442), (694, 452)], [(634, 494), (622, 470), (604, 450)]):
            c.ink(k, width=5, color="blck", taper=False)
            c.ink(k, width=3, color="#b98b5a", taper=False)
        for a, b, l in (((638, 470), (610, 462), 18), ((644, 430), (674, 418), 20), ((640, 400), (614, 388), 17), ((636, 382), (654, 364), 15), ((604, 450), (584, 440), 15), ((656, 466), (686, 476), 15)):
            q = N._hallonblad(a, b, l)
            N.flat(c, q, "#8fa85a")
            c.ink(q, closed=True, width=1.2)
        N.hallon(c, 694, 464, 8)
        for dx in (-5, 0, 5):
            c.ink([(694, 452), (694 + dx, 459)], width=2, color="#5f7639")
        # Maten står på skivan
        for x in (262, 484, 776, 1040):
            T.pannkakor(c, x, 494, 26, 5)
        T.fat(c, 340, 504, 24)
        for i in range(4):
            c.form(oval(327 + i * 9, 499 - (i % 2) * 3, 8, 4.4), "#a8653f", 1.1, skugga=None)
        for x in (540, 562, 936, 958):
            c.form([(x - 9, 500), (x - 8, 480), (x + 8, 480), (x + 9, 500)], "#a8283c", 1.3, skugga=(-3, 0))
            c.form([(x - 9, 480), (x - 9, 474), (x + 9, 474), (x + 9, 480)], "#efe6d2", 1, skugga=None)
        for x in (216, 304, 380, 520, 826, 996, 1078):
            T.kopp(c, x, 506, .85, anga=False)
        T.lykta(c, 588, 506, .95)
        T.lykta(c, 734, 506, .95)
    # Framför: gubbarna, och Elsa med stickningen
    s.folk("t_gubben", 416, 636, 2.0, pose(kropp=-2, huvud=-4, F=(.60, -.02), B=(.1, .8), brett=8), verktyg="kopp", humor="glad")
    s.folk("s_gubben", 876, 638, 2.02, pose(kropp=0, huvud=2, F=(.60, .04), B=(.1, .8), brett=8), verktyg="kopp", spegel=True, humor="glad")
    s.folk("x_elsa", 988, 640, 1.95, pose(kropp=6, huvud=4, F=(.5, .44), B=(.62, .38), brett=6), verktyg="stickning", byt={"hatt": None}, spegel=True)
    s.djur("sixten_stor", 556, 648, 1.6, "vila", 0)
    s.djur("major_stor", 734, 648, 1.5, "vila", 0, spegel=True)
    s.folk("x_fotografen", 104, 642, 1.9, pose(kropp=6, huvud=2, F=(.62, -.42), B=(.66, -.30), brett=10, kna=6, verktyg=0), verktyg=F.kamera)
    s.djur("sugga", 1172, 646, 1.42, "vila", 3, spegel=True)
    with s.duk() as c:
        N.tuvor(c, 656, 700, 36, (12, 24), ("#6b7a40", "#5f7639", "#8a8a50"))
        N.marktuft(c, 714, farger=("#5f7639", "#4e6330", "#6b7a40"))
    return {"ljus": "skymning", "lampor": [(470, 240, 330, .6, "#ffcf8a"), (810, 240, 330, .6, "#ffcf8a"), (588, 486, 170, .5, "#ffd89a"), (734, 486, 170, .5, "#ffd89a")]}


def epilog_varen(s):
    """
    Den 4 maj 1959. Mitt i det nya gräset, en halvmeter från där det brukade stå, har ett skott kommit upp med två blad.
    Sixten sitter på ena sidan och Major på den andra. Långt bort sitter två gubbar på samma bänk.
    """
    with s.duk() as c:
        N.himmel(c, ["#8fbccb", "#c9e0dc", "#f1efd2"], 350)
        N.moln(c, 250, 96, 1.4)
        N.moln(c, 900, 70, 1.1)
        N.moln(c, 1160, 140, .8)
        for x, y in ((560, 120), (590, 108), (624, 126)):
            c.ink([(x - 9, y - 3), (x - 3, y - 5), (x, y), (x + 3, y - 5), (x + 9, y - 3)], width=1.8)
        N.bryn(c, lambda x: 306 - 9 * math.sin(x / 250), farger=("#a9bd98", "#86a37c"))
        N.angsmark(c, lambda x: 308 - 8 * math.sin(x / 260), "#c0cf86", 440, 60)
        N.bjork(c, 226, 402, 210)
    s.hus_bort("stugan_torpet", 92, 352, 134, dis=.08, rok=.5)
    s.hus_bort("mangardsbyggnaden_storgarden", 1190, 350, 124, dis=.10)
    with s.duk(.8) as c:
        # Gärdsgården har en öppning med en bänk i
        N.gardsgard(c, (262, 402), (544, 396), 32, 32, tat=.6)
        N.gardsgard(c, (736, 396), (1130, 384), 32, 28, tat=.6)
        T.markskugga(c, 558, 722, 414)
        sits = 392
        c.form([(562, 366), (718, 366), (718, 375), (562, 375)], "#a97c4c", 1.2, skugga=None)
        for x in (574, 706):
            c.line((x, 374), (x, 414), 4.4, "#6d4a2c")
        c.form([(560, sits - 3), (720, sits - 3), (722, sits + 4), (558, sits + 4)], "#a97c4c", 1.3, skugga=None)
    # Bänken är för hög för Algot och för låg för Holger, men fötterna når marken
    for f, m, x, sp in (("t_gubben", ALGOT, 584, False), ("s_gubben", HOLGER, 696, True)):
        d = -1 if sp else 1
        s.folk(f, x, 414 + sitshojd(m, .80) - 22, .80, pose(stol=True, kropp=0, huvud=0, F=(.60, .10), B=(.44, .60)), verktyg="kopp", spegel=sp, humor="glad", kontakt=0, skugga=(0, 0, 0), F_fot=(x + d * 25, 414), B_fot=(x + d * 31, 412))
    with s.duk() as c:
        N.angsmark(c, lambda x: 440 - 5 * math.sin(x / 230), "#b2c674", H, 250)
        N.blommor(c, 452, 540, 60, slag=("prastkrage", "smorblomma"), s=.6)
        # Där det brukade stå: fjolårets käppar
        r = c.rng
        for i in range(7):
            x = 872 + i * 13
            c.ink([(x, 548), (x + r.uniform(-5, 5), 520), (x + r.uniform(-10, 10), 500 + r.uniform(-10, 14))], width=3, color="#a08a68")
        for i in range(12):
            x = 866 + r.uniform(0, 92)
            tuft(c, x, 552 + r.uniform(-3, 4), r.uniform(10, 18), ("#c9b878", "#b0a468"), n=5, width=2)
    s.djur("sixten_stor", 470, 634, 2.5, "vila", 0)
    s.djur("major_stor", 822, 636, 2.35, "sank", 0, spegel=True)
    with s.duk(1.15) as c:
        # Skottet
        c.form([(610, 624), (618, 610), (640, 604), (662, 610), (672, 624), (640, 630)], "#7d5f42", 1.6, skugga=(-3, 0))
        for x, y in ((622, 616), (654, 615), (640, 622)):
            c.dot(x, y, 2, "#5a4430", 1)
        c.ink([(640, 612), (638, 586), (643, 560)], width=5.6, color="blck", taper=False)
        c.ink([(640, 612), (638, 586), (643, 560)], width=3.4, color="#b5c86a", taper=False)
        for a, b, l in (((639, 588), (606, 566), 24), ((641, 574), (678, 558), 24), ((643, 562), (636, 534), 15)):
            q = N._hallonblad(a, b, l)
            N.flat(c, q, "#b9d06e")
            c.ink(q, closed=True, width=1.7)
            c.ink([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 - 1), b], width=1.1)
        c.dot(612, 562, 3, "#ffffff", .9)
        c.dot(672, 556, 2.6, "#ffffff", .9)
        N.tuvor(c, 648, 700, 40, (14, 26), ("#8fae4e", "#7d9d44", "#a8c060"))
        N.blommor(c, 652, 700, 46)
        N.marktuft(c, 714, farger=("#8fae4e", "#7d9d44", "#6d8c3c"))
    return {"ljus": "dag", "lampor": [(640, 570, 190, .3, "#fff3c4")]}


SCENER = {
    "epilog_kaffet": {"rita": epilog_kaffet, "fro": 221, "skugga": (.0, .10, .28)},
    "epilog_festen": {"rita": epilog_festen, "fro": 222, "skugga": (.2, .08, .26)},
    "epilog_varen": {"rita": epilog_varen, "fro": 223},
}
