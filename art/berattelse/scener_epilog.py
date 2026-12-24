"""Efter kriget: kaffet, skördefesten och ett rotskott i maj."""
from __future__ import annotations

import math

from berattelse import figurer as F
from berattelse import natur as N
from berattelse import ting as T
from berattelse.scen import H, W, pose
from goods.pensel import oval, stav
from terrain.rit import tuft

LAG = {"mes": None, "rem": None, "rygg": None}
TRA = "#a98a5e"


def epilog_kaffet(s):
    """
    Kvällen den 6 september. Algot och Holger sitter på var sin sida om gärdsgården med var sin kopp. Termosen står på
    stolpen, och kuvertet ligger öppet bredvid. Under dem ligger Sixten och Major på samma filt. Tre stolpar bort lyser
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
    s.hus("stugan_torpet", 120, 396, 220, dis=.12, disfarg="#efcd96")
    s.hus("mangardsbyggnaden_storgarden", 1160, 390, 210, dis=.14, disfarg="#efcd96")
    # Härarna äter tillsammans på Storgårdens gräs
    with s.duk(.8) as c:
        T.bord(c, 800, 1010, 384, 12, 30, "#f7f1e2", "#48688f", ner=.6)
    for i, (f, x) in enumerate((("t_barare", 816), ("s_barare", 850), ("t_kokerska", 884), ("s_bagare", 920), ("t_barplockare", 954), ("s_ryttare", 990))):
        s.folk(f, x, 404, .62, "vila_fri", i * 4, vy="fram", verktyg="", byt=LAG, humor="glad", skugga=(0, 0, 0), kontakt=0)
    with s.duk(.8) as c:
        T.bord(c, 790, 1020, 390, 12, 30, "#f7f1e2", "#48688f", ner=.6)
        for x in (826, 880, 940, 990):
            T.pannkakor(c, x, 396, 9, 3)
    with s.duk() as c:
        N.angsmark(c, lambda x: 434 - 5 * math.sin(x / 230), "#a5a860", H, 250)
        # Grenen med egen gärdsgård
        c.ink([(330, 506), (326, 470), (334, 440), (324, 410)], width=4.6, color="blck", taper=False)
        c.ink([(330, 506), (326, 470), (334, 440), (324, 410)], width=2.8, color="#b98b5a", taper=False)
        for a, b, l in (((326, 470), (302, 456), 18), ((332, 450), (358, 438), 18), ((326, 416), (344, 400), 14), ((325, 412), (306, 402), 14)):
            q = N._hallonblad(a, b, l)
            N.flat(c, q, "#8fa85a")
            c.ink(q, closed=True, width=1.2)
        N.hallon(c, 308, 432, 7)
        N.gardsgard(c, (286, 516), (376, 516), 30, 30, tat=1.6)
        # Gärdsgården mellan dem
        N.gardsgard(c, (706, 404), (640, 512), 34, 74)
        # Locket: en planka över gärdsgården, som blivit bord
        for x in (566, 716):
            c.form(stav((x, 606), (x, 508), 12), "#94765a", 1.5, skugga=(-3, 0))
    # Pallarna de sitter på
    with s.duk(1.05) as c:
        for x in (454, 824):
            c.form([(x - 38, 616), (x - 34, 560), (x + 34, 560), (x + 38, 616)], "#94765a", 1.8, skugga=(-8, 0))
            c.form(oval(x, 560, 34, 8), "#d8b983", 1.4, skugga=None)
            c.ink(oval(x, 560, 19, 4.6), closed=True, width=1, opacity=.6)
    s.folk("t_gubben", 452, 562, 2.1, pose(sitter=True, kropp=4, huvud=-4, F=(.60, .14), B=(.30, .62), ben=(-80, 78, -86, 84)), verktyg="kopp", humor="glad", kontakt=0, skugga=(0, 0, 0))
    s.folk("s_gubben", 828, 562, 2.12, pose(sitter=True, kropp=4, huvud=2, F=(.58, .16), B=(.30, .62), ben=(-80, 78, -86, 84)), verktyg="kopp", spegel=True, humor="glad", kontakt=0, skugga=(0, 0, 0))
    with s.duk(1.05) as c:
        c.form([(546, 502), (736, 500), (740, 514), (544, 516)], "#cfb288", 1.7, skugga=(-3, -2))
        c.line((560, 508), (724, 507), 1, opacity=.5)
        # Kuvertet, öppnat
        c.form([(672, 500), (678, 480), (728, 480), (724, 501)], "#fbf6e6", 1.5, skugga=None)
        c.form([(678, 480), (702, 464), (728, 480)], "#f1e9d2", 1.4, skugga=None)
        c.form([(690, 482), (694, 460), (718, 462), (716, 482)], "#fffaf0", 1.2, skugga=None)
        c.form([(714, 484), (724, 484), (723, 492), (713, 492)], "#48688f", .9, skugga=None)
        for x in (580, 596, 610):
            c.form(oval(x, 497, 9, 3.4), "#c98f4a", 1.1, skugga=None)
        c.form(oval(595, 492, 9, 3.4), "#d8a45c", 1.1, skugga=None)
    s.sak(F.termos, 640, 470, 1.75)
    # Filten med de båda under
    with s.duk(1.0) as c:
        c.form([(540, 626), (752, 622), (776, 658), (516, 664)], "#b8544a", 1.6, skugga=None)
        for i in range(8):
            c.line((556 + i * 27, 626), (538 + i * 31, 662), 2.4, "#efe0c0", opacity=.8)
        for i in range(3):
            c.line((534 - i * 5, 634 + i * 10), (758 + i * 6, 631 + i * 10), 2.4, "#efe0c0", opacity=.8)
    s.djur("major_ligger", 690, 652, 1.5, "sova", 0, spegel=True)
    s.djur("sixten_sover", 592, 650, 1.55, "vila")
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
        N.manen(c, 1060, 96, 26)
        N.bryn(c, lambda x: 292 - 8 * math.sin(x / 240), farger=("#6f7f80", "#4f6358"))
        N.angsmark(c, lambda x: 294 - 8 * math.sin(x / 250), "#a59c5c", 440, 60)
        for i in range(26):
            x = 40 + i * 48
            c.form([(x - 9, 322), (x - 6, 304), (x, 294), (x + 6, 304), (x + 9, 322)], "halmgult", 1, skugga=(-3, 0))
    s.hus("stugan_torpet", 150, 408, 330, dis=.0)
    s.hus("mangardsbyggnaden_storgarden", 1140, 404, 300, dis=.0)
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
    rad = (("t_kokerska", 236), ("s_bagare", 316), ("t_smed", 392), ("x_prosten", 474), ("t_barplockare", 548), ("s_handlare", 748), ("t_vedhuggare", 824), ("x_evert", 908), ("t_barare", 984), ("s_kokerska", 1060))
    for i, (f, x) in enumerate(rad):
        lang = f[0] in "sx"
        s.folk(f, x, 540 if lang else 524, 1.62 if lang else 1.55, "vila_fri", i * 5 % 24, vy="fram", verktyg="", byt=LAG, humor="glad", skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.05) as c:
        T.bord(c, 180, 1106, 500, 34, 112, "#f7f1e2", "#b8544a", ner=.42)
        # Snåret genom bordet
        c.form(oval(640, 516, 30, 9), "#5a4a38", 1.5, skugga=None)
        for k in ([(640, 516), (636, 470), (646, 430), (634, 390)], [(646, 516), (656, 480), (676, 452)], [(634, 516), (622, 484), (604, 462)]):
            c.ink(k, width=4.8, color="blck", taper=False)
            c.ink(k, width=2.8, color="#b98b5a", taper=False)
        for a, b, l in (((638, 480), (610, 470), 20), ((644, 440), (674, 428), 20), ((640, 410), (614, 398), 17), ((636, 392), (654, 374), 15), ((676, 452), (698, 446), 15), ((604, 462), (584, 452), 15), ((656, 480), (684, 482), 16)):
            q = N._hallonblad(a, b, l)
            N.flat(c, q, "#8fa85a")
            c.ink(q, closed=True, width=1.2)
        N.hallon(c, 676, 466, 8)
        # Maten
        for x in (250, 470, 800, 1040):
            T.pannkakor(c, x, 518, 28, 6)
        for x in (330, 900):
            T.fat(c, x, 520, 30)
            for i in range(4):
                c.form(oval(x - 14 + i * 9, 514 - (i % 2) * 3, 8, 4.4), "#a8653f", 1.1, skugga=None)
        for i, x in enumerate((388, 412, 740, 764, 962, 985)):
            c.form([(x - 9, 520), (x - 8, 500), (x + 8, 500), (x + 9, 520)], "#a8283c", 1.3, skugga=(-3, 0))
            c.form([(x - 9, 500), (x - 9, 494), (x + 9, 494), (x + 9, 500)], "#efe6d2", 1, skugga=None)
        for x in (208, 294, 432, 520, 700, 850, 940, 1078):
            T.kopp(c, x, 524, .85, anga=False)
        T.lykta(c, 566, 522, .95)
        T.lykta(c, 714, 522, .95)
    # Framför: gubbarna med ryggen halvt mot oss, Elsa i mitten
    s.folk("t_gubben", 420, 636, 2.0, pose(kropp=-4, huvud=-6, F=(.62, -.28), B=(.1, .7), brett=8), verktyg="kopp", humor="glad")
    s.folk("s_gubben", 860, 638, 2.02, pose(kropp=-2, huvud=0, F=(.62, -.24), B=(.1, .7), brett=8), verktyg="kopp", spegel=True, humor="glad")
    s.folk("x_elsa", 968, 640, 1.95, pose(kropp=6, huvud=4, F=(.5, .3), B=(.45, .36), brett=6), verktyg="stickning", byt={"hatt": None}, spegel=True)
    s.djur("sixten_sitter", 566, 648, 1.6, "stirra", 0)
    s.djur("major", 744, 648, 1.6, "sitta", 0, spegel=True)
    s.folk("x_fotografen", 150, 642, 1.9, pose(kropp=8, huvud=4, F=(.55, -.20), B=(.60, -.16), brett=10, kna=6), verktyg=F.kamera)
    s.djur("sugga", 1200, 640, 1.5, "vila", 3, spegel=True)
    with s.duk() as c:
        N.tuvor(c, 656, 700, 36, (12, 24), ("#6b7a40", "#5f7639", "#8a8a50"))
        N.marktuft(c, 714, farger=("#5f7639", "#4e6330", "#6b7a40"))
    return {"ljus": "skymning", "lampor": [(470, 240, 330, .6, "#ffcf8a"), (810, 240, 330, .6, "#ffcf8a"), (566, 500, 170, .5, "#ffd89a"), (714, 500, 170, .5, "#ffd89a")]}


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
    s.hus("stugan_torpet", 92, 372, 150, dis=.16)
    s.hus("mangardsbyggnaden_storgarden", 1190, 366, 150, dis=.18)
    with s.duk(.8) as c:
        # Gärdsgården har en öppning med en bänk i
        N.gardsgard(c, (300, 402), (528, 398), 32, 32)
        N.gardsgard(c, (744, 398), (1010, 404), 32, 32)
        c.form([(572, 392), (706, 392), (708, 399), (570, 399)], "#a97c4c", 1.3, skugga=None)
        for x in (582, 696):
            c.line((x, 399), (x, 416), 4, "#6d4a2c")
        c.form([(576, 366), (702, 366), (702, 374), (576, 374)], "#a97c4c", 1.2, skugga=None)
    s.folk("t_gubben", 598, 416, .80, pose(sitter=True, kropp=0, huvud=0, F=(.60, .10), B=(.2, .6)), verktyg="kopp", humor="glad", kontakt=0, skugga=(0, 0, 0))
    s.folk("s_gubben", 684, 416, .80, pose(sitter=True, kropp=0, huvud=2, F=(.60, .12), B=(.2, .6)), verktyg="kopp", spegel=True, humor="glad", kontakt=0, skugga=(0, 0, 0))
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
    s.djur("sixten_sitter", 452, 634, 2.5, "stirra", 0)
    s.djur("major", 838, 636, 2.45, "sitta", 0, spegel=True)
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
