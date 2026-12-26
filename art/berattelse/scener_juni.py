"""Juni och början av juli: freden. Uppdrag 1 till 3."""
from __future__ import annotations

import math

from berattelse import figurer as F
from berattelse import natur as N
from berattelse import ting as T
from berattelse.scen import H, W, pose
from goods.pensel import oval, stav

SOMMAR = ["#9dbfc9", "#c9dcd5", "#eee6c4"]
KVALL = ["#8fb0b8", "#d9d2b0", "#f2cf92", "#f4bb7c"]


def _lyfter(gar, F_=(.35, -1.02), B_=(-.05, -1.0), kropp=2, huvud=-4):
    """Går och bär något tungt över huvudet."""
    return pose(kropp=kropp, huvud=huvud, F=F_, B=B_, gar=gar)


def _bar_pa_axeln(gar, hander, px, y, k):
    """
    Går med en stång på den närmaste axeln. Händerna om stången läggs till i hander som (x, y, skala, bortre), för de
    ritas efter stången.
    """
    def efter(p):
        from people.rorelser import na
        x0 = 4                                          # där stången korsar axeln, i figurens rum
        lyft = -55
        na(p, "F", x0 + 9, lyft + 1)
        na(p, "B", x0 + 24, lyft + 1)
        for ben, bort in (("armF_u", False), ("armB_u", True)):
            m = p.sk.matt
            hx, hy = p.punkt(ben, 0, m.arm[1] + m.hand * .5)
            hander.append((px - 4 * k + hx * k, y + (lyft + (0 if not bort else -1)) * k, k * .98, bort))
    return pose(kropp=5, huvud=-2, gar=gar, extra=efter)


def _bank(s, *folk, y, skala, bild0=0, vy="fram") -> None:
    """Folk på rad bakom ett bord, framifrån."""
    for i, (figur, x, *mer) in enumerate(folk):
        s.folk(figur, x, y, skala * (mer[0] if mer else 1), "vila_fri", bild0 + i * 7 % 24, vy=vy, verktyg="", skugga=(0, 0, 0))


def _backe(x):
    """Åsen där Storgården ligger, till höger."""
    t = min(1, max(0, (x - 640) / 330))
    return 268 - 8 * math.sin(x / 240) - 46 * t * t * (3 - 2 * t)


def midsommar_fore(s):
    """
    Morgonen på midsommarafton. Fyra pysslingar bär majstången på axeln över gården, Algot dirigerar och Sixten har redan
    somnat på den. Långt borta, på Storgården, bär Holger ut en stol till ett bord som redan har en.
    """
    with s.duk() as c:
        N.himmel(c, SOMMAR, 330)
        N.moln(c, 520, 96, 1.2)
        N.moln(c, 1010, 62, .9)
        N.moln(c, 90, 60, .8)
        N.bryn(c, lambda x: _backe(x) - 2)
        N.angsmark(c, _backe, "#b3bd78", 420, 60)
        # Åkerlappar och en mur på håll
        N.lavering(c, [(430, 300), (640, 286), (690, 316), (470, 330)], "#dcc774", .8)
        N.lavering(c, [(700, 318), (900, 292), (960, 312), (760, 344)], "#9fb06a", .8)
    # Storgården uppe på åsen
    s.hus_bort("ladugarden_storgarden", 938, 262, 122)
    s.hus_bort("mangardsbyggnaden_storgarden", 1146, 258, 136, rok=.34)
    with s.duk() as c:
        for i in range(34):
            x = 690 + i * 18
            N.sten(c, x, 352 - i * 1.5 + c.rng.uniform(-2, 2), 9, 6, c.rng.choice(N.STENFARG), .9)
    # Bordet för två på Storgården
    with s.duk(.7) as c:
        c.glaze(oval(1040, 295, 48, 4), "#33351f", .4, 2)
        T.bord(c, 1008, 1064, 272, 7, 22, ner=.5, rand=None)
        T.stol(c, 998, 294, 38, farg="#6d6252")
        c.line((1036, 268), (1036, 260), 1.2, "#5f7639")
        c.dot(1036, 258, 3.0, "#c8452f", 1)
    s.folk("s_gubben", 1112, 298, .42, pose(gar=.12, kropp=4, F=(.55, .30), B=(.6, .34)), verktyg="", spegel=True, dis=.06)
    with s.duk(.7) as c:
        T.stol(c, 1088, 288, 34, spegel=True, farg="#6d6252")
    s.djur("major", 1160, 300, .36, "ga", 2, spegel=True, dis=.06)
    P = s.hus("stugan_torpet", 176, 404, 340, rok=.8)
    with s.duk(.9) as c:
        # Björkris på båda sidor om farstun
        for hx in (133, 214):
            x, y = P(hx, 88)
            N.buske(c, x, y + 4, 26, 74, n=80)
    with s.duk() as c:
        N.angsmark(c, lambda x: 408 - 7 * math.sin(x / 210), "ang", H, 260)
        # Tunet är upptrampat
        N.lavering(c, [(60, 424), (330, 414), (560, 452), (700, 560), (420, 580), (160, 520)], "#d2c08a", .55, 2)
        N.strack(c, 424, 470, 60)
    # Stången vilar på fyra axlar. Fötterna står där stångens höjd säger att de ska stå.
    fot, topp = (166, 470), (1078, 428)

    def stang(x):
        return fot[1] + (topp[1] - fot[1]) * (x - fot[0]) / (topp[0] - fot[0])
    barare = [("t_barare_3", 262, 2.06, .10), ("t_skogshuggare", 392, 2.06, .62), ("t_barare", 694, 2.06, .35), ("t_barare_2", 824, 2.06, .85)]
    hander = []
    for figur, x, k, gar in barare:
        px = x + 4 * k
        y = stang(px) + 55 * k
        p = _bar_pa_axeln(gar, hander, px, y, k)
        s.folk(figur, x, y, k, p, verktyg="", byt={"mes": None, "rem": None, "rygg": None})
    with s.duk(1.0) as c:
        T.majstang_buren(c, fot, topp, 1.25)
    for x, y, k, bort in hander:
        s.grepp(x, y, k, -3, bort=bort, hud="#ecc49a")
    s.djur("sixten_pa_stang", 552, stang(552) - 7, 1.9, "vila", kontakt=0, skugga=(0, 0, 0))
    # Algot går baklänges före och visar vägen
    s.folk("t_gubben", 1196, 588, 1.95, pose(kropp=-6, huvud=2, F=(.92, .02), B=(.72, -.70), brett=13, kna=5), verktyg="", spegel=True, humor="glad")
    with s.duk() as c:
        N.tuvor(c, 596, 690, 40, (12, 22))
        N.blommor(c, 592, 700, 46)
    # Hönorna följer efter i led; den sista har fått en krans
    for i, (d, x) in enumerate((("hona", 160), ("hona_brun", 96), ("hona", 34))):
        s.djur(d, x, 604 + i * 3, 1.35, "ga", i * 3)
    with s.duk(.8) as c:
        T.lovgirland(c, [(38, 540), (52, 534), (69, 538), (64, 546), (46, 548), (38, 540)], 3.2, 3.4)
        N.marktuft(c, 714)


def midsommar_efter(s):
    """
    Kvällen. Tolv ägg och sex knäckebröd på bordet, Algot spelar och pysslingarna dansar. Utanför grinden går Holger
    förbi, ensam, med Major. Han håller händerna på ryggen, och i dem ett kuvert.
    """
    with s.duk() as c:
        N.himmel(c, KVALL, 350)
        N.slojor(c, 330, 90, 320)
        N.slojor(c, 960, 60, 360)
        for x, y in ((610, 90), (640, 76), (672, 98), (420, 60)):
            N.fagel(c, x, y, .8)
        N.bryn(c, lambda x: 288 - 10 * math.sin(x / 220 + 1), farger=("#93998a", "#6f8268"))
        N.angsmark(c, lambda x: 290 - 8 * math.sin(x / 260), "#b3b56c", 430, 60)
        N.vag(c, [(700, 350), (900, 344), (1300, 336)], [(700, 394), (900, 396), (1300, 402)], hjulspar=False)
    s.hus("mangardsbyggnaden_storgarden", 1196, 306, 130, dis=.30, disfarg="#f0cf9c")
    s.hus("stugan_torpet", 170, 440, 360, dis=.03, disfarg="#f0cf9c")
    # Holger utanför staketet
    s.djur("major", 1104, 404, .98, "ga", 3, spegel=True)
    s.folk("s_gubben", 1000, 400, 1.28, pose(gar=.2, kropp=5, huvud=-6, F=(-.28, .74), B=(-.26, .78)), verktyg="", andra=F.kuvert, spegel=True)
    with s.duk() as c:
        N.angsmark(c, [(-20, 432), (300, 430), (700, 420), (W + 20, 416)], "ang", H, 240)
        N.lavering(c, [(300, 470), (760, 450), (1080, 480), (1020, 570), (600, 600), (280, 540)], "#cbbb7c", .45, 2)
        N.staket(c, (640, 430), (1300, 420), 58, oppning=((.27, .42),))
        T.grind(c, 822, 428, 96, 56, .55)
        N.lovtrad(c, 356, 438, 170, 2)
    with s.duk(1.0) as c:
        T.majstang(c, (590, 470), (590, 56), 1.25)
    # Dansen runt stången: de bakre först
    lag = {"mes": None, "rem": None, "rygg": None}
    s.folk("t_kokerska", 530, 476, 1.35, pose(gar=.3, F=(.75, -.25), B=(-.7, -.1), Bb=-1), verktyg="", spegel=True)
    s.folk("t_smed", 652, 478, 1.35, pose(gar=.8, F=(.75, -.3), B=(-.75, -.2), Bb=-1), verktyg="", spegel=True)
    s.folk("t_barare", 452, 502, 1.55, pose(gar=.62, kropp=4, F=(.7, -.5), B=(-.72, -.1), Bb=-1), verktyg="", byt=lag)
    s.folk("t_honsvakterska", 742, 504, 1.6, pose(gar=.15, kropp=-4, F=(.72, -.5), B=(-.7, 0), Bb=-1), verktyg="", spegel=True)
    s.folk("t_barare_3", 536, 540, 1.75, pose(gar=.4, kropp=6, F=(.8, -.1), B=(-.75, -.45), Bb=-1), verktyg="", byt=lag)
    s.folk("t_ladugardspiga", 664, 542, 1.75, pose(gar=.9, kropp=-2, F=(.8, -.35), B=(-.8, -.3), Bb=-1), verktyg="")
    # Algot spelar på en låda
    with s.duk(1.0) as c:
        c.form([(70, 566), (186, 566), (190, 608), (66, 608)], "#b98b54", 1.7, skugga=(-3, -3))
        for y in (580, 594):
            c.line((68, y), (188, y), 1, opacity=.5)
    s.folk("t_gubben", 122, 570, 1.9, _spelar, verktyg=_strake, andra=_fiol)
    # Bordet
    _bank(s, ("t_barare_2", 940), ("t_snickare", 1052), ("t_barare_4", 1158), y=588, skala=1.75)
    with s.duk(1.0) as c:
        T.bord(c, 868, 1240, 540, 26, 84, ner=.78)
        T.aggfat(c, 926, 533, .95)
        T.aggfat(c, 1184, 533, .95)
        T.knackebrod(c, 1002, 531, 6, .95)
        for x in (980, 1118):
            T.kopp(c, x, 539, 1.0)
        N.tuvor(c, 600, 690, 40, (12, 22))
        N.blommor(c, 600, 700, 40)
    # Sixten på bänken intill skriver upp det
    with s.duk(1.0) as c:
        c.form([(760, 596), (850, 596), (850, 606), (760, 606)], "#a37a48", 1.5, skugga=None)
        for x in (774, 838):
            c.form(stav((x, 605), (x, 632), 9), "#a37a48", 1.4, skugga=None)
        # Anteckningsboken
        c.form([(816, 594), (846, 590), (850, 598), (820, 602)], "#fbf6e6", 1.2, skugga=None)
        c.line((832, 592), (836, 600), 1)
    s.djur("sixten_sitter", 800, 598, 1.45, "stirra", 0)
    s.djur("hona", 330, 612, 1.4, "sova", 3)
    s.djur("hona_brun", 268, 622, 1.4, "sova", 9, spegel=True)
    with s.duk() as c:
        N.marktuft(c, 714)
    return {"ljus": "kvall", "lampor": [(180, 380, 170, .5, "#ffdc9a"), (590, 420, 520, .35, "#ffe2b0")]}


def prasten_fore(s):
    """
    Söndagen efter högmässan. Prosten trampar uppför backen från kyrkan med servetten redan knuten om halsen. På muren
    har Torpet ställt ut spaning: en pyssling på en annan, med kikare. Röken från köksskorstenen går rakt mot prosten.
    """
    def vagkant(sida):
        # Vägen slingrar sig från kyrkan ner till vänster
        linje = [(556, 262, 5), (640, 272, 7), (740, 284, 10), (820, 302, 14), (838, 326, 20), (780, 354, 28), (690, 388, 38), (628, 430, 52), (640, 482, 66), (730, 534, 82), (880, 580, 100), (1080, 622, 120), (1300, 664, 140)]
        return [(x + sida * b * .22, y + sida * b * .40) for x, y, b in linje]
    with s.duk() as c:
        N.himmel(c, SOMMAR, 300)
        N.moln(c, 240, 70, 1.0)
        N.moln(c, 860, 90, 1.4)
        N.moln(c, 1180, 50, .8)
        N.bryn(c, lambda x: 236 - 16 * math.sin(x / 300 + .6), (22, 44))
        N.angsmark(c, lambda x: 238 - 14 * math.sin(x / 300 + .8), "#b9c280", 440, 70)
        for pts, f in (([(80, 268), (330, 252), (380, 284), (120, 306)], "#dcc774"), ([(960, 268), (1240, 288), (1260, 330), (1010, 306)], "#d9c06c"), ([(1000, 330), (1290, 350), (1290, 384), (1040, 362)], "#9fb06a")):
            N.lavering(c, pts, f, .85)
            for k in range(1, 6):
                u = k / 6
                c.line((pts[0][0] + (pts[3][0] - pts[0][0]) * u, pts[0][1] + (pts[3][1] - pts[0][1]) * u), (pts[1][0] + (pts[2][0] - pts[1][0]) * u, pts[1][1] + (pts[2][1] - pts[1][1]) * u), .8, opacity=.3)
        T.kyrka(c, 540, 262, 150)
        N.lovtrad(c, 470, 268, 80, 1)
        N.lovtrad(c, 640, 262, 66, 0)
    with s.duk() as c:
        N.vag(c, vagkant(-1), vagkant(1))
        for i in range(16):
            x, y = 880 + i * 27, 372 + i * 6
            N.sten(c, x, y, 13, 9, c.rng.choice(N.STENFARG), 1.0)
        N.bjork(c, 1120, 470, 330, -14)
        N.bjork(c, 1210, 486, 280, 10)
        N.strack(c, 420, 700, 160)
    s.hus("stugan_torpet", 116, 380, 300, dis=.04)
    s.hus("koket_torpet", 316, 366, 130, dis=.08)
    with s.duk() as c:
        N.angsmark(c, [(-20, 372), (240, 374), (420, 392), (520, 440), (560, 500), (620, 580), (800, 650), (1100, 740)], "ang", H, 170)
        # Pannkaksoset: ett långt slingrande band från köket till prostens näsa
        band = [(352, 214), (380, 178), (440, 190), (480, 160), (560, 168), (620, 196), (700, 178), (780, 214), (840, 256)]
        from svglib import densify
        for br, op in ((18, .28), (10, .40), (3, .75)):
            c.ink(densify(band, False, 30), width=br, color="#fbf2dc", opacity=op, amp=2.5)
    # Prosten på cykeln
    px, py = 900, 560
    with s.duk(1.0) as c:
        c.glaze([(px - 110, py - 4), (px + 150, py - 10), (px + 170, py + 6), (px - 90, py + 10)], "#33351f", .35, 4)
    s.folk("x_prosten_servett", px + 34, py - 38, 1.95, _cyklar, spegel=True, skugga=(0, 0, 0), kontakt=0, verktyg="")
    with s.duk(1.0) as c:
        T.cykel(c, px, py, 1.75, spegel=True)
        # Damm efter hjulen
        for i in range(5):
            c.wash(oval(px + 130 + i * 26, py - 8 - i * 4, 16 + i * 4, 8 + i * 2), "#e6d6ac", opacity=.6 - i * .09, wet=1.5, solid=False)
    s.folk("x_prosten_servett", px + 34, py - 38, 1.95, _cyklar_ben, spegel=True, skugga=(0, 0, 0), kontakt=0, verktyg="", byt=_BARA_BEN)
    s.djur("hona_brun", 640, 604, 1.4, "ga", 3, spegel=True)
    # Spaningen på muren
    with s.duk() as c:
        N.mur(c, (-20, 560), (470, 590), 92, 86)
        N.tuvor(c, 580, 640, 26, (14, 24), x1=560)
    s.folk("t_vattenbarare", 412, 500, 1.85, pose(kropp=0, huvud=-6, F=(.3, -.75), B=(.2, -.78), brett=9, kna=5), verktyg="", byt={"over": None}, skugga=(0, 0, 0))
    s.folk("t_barare_4", 404, 380, 1.75, pose(kropp=6, huvud=2, F=(.86, -.42), B=(.62, -.40), brett=4), verktyg=F.kikare, byt={"mes": None, "rem": None}, skugga=(0, 0, 0), kontakt=0)
    s.folk("t_kokerska", 232, 506, 1.8, pose(kropp=4, huvud=-4, F=(.62, .0), B=(.3, .6)), verktyg="slev", skugga=(0, 0, 0))
    s.djur("sixten_sitter", 90, 510, 1.5, "stirra", 0, skugga=(0, 0, 0))
    with s.duk() as c:
        N.blommor(c, 600, 700, 40, x1=700)
        N.blommor(c, 660, 706, 16, x0=700)
        N.marktuft(c, 714)


_BARA_BEN = {k: None for k in ("kropp", "huvud", "hatt", "armB_o", "armB_u", "armF_o", "armF_u", "benB_o", "benB_u", "verktyg", "andra", "hals", "kjol")}


def _cyklar(p, t):
    """På sadeln: framåtlutad, händerna på styret, ett ben uppe och ett nere."""
    from people.rorelser import na_rel
    p.vrid("benB_o", -62)
    p.vrid("benB_u", 74)
    p.vrid("benF_o", -26)
    p.vrid("benF_u", 26)
    p.vrid("kropp", 20)
    p.vrid("huvud", -13)
    p.vrid("hatt", -6)
    na_rel(p, "F", .80, .50)
    na_rel(p, "B", .86, .46)


_cyklar_ben = _cyklar


def prasten_efter(s):
    """
    Efteråt, under plommonträdet. Prosten ligger på kökssoffan med servetten kvar, tallrikarna står i trave och
    Sixten sitter mitt emot och räknar. Algot hyssjar. En pyssling provar cykeln.
    """
    with s.duk() as c:
        N.himmel(c, ["#a7c2c4", "#d9dcc2", "#f3dfae"], 300)
        N.moln(c, 1040, 74, 1.1)
        N.moln(c, 120, 100, .7)
        N.bryn(c, lambda x: 244 - 9 * math.sin(x / 210))
        N.angsmark(c, lambda x: 246 - 8 * math.sin(x / 240 + 1), "#b8bf7c", 420, 60)
    s.hus("koket_torpet", 1090, 372, 250, dis=.05)
    with s.duk() as c:
        N.rok(c, 1104, 118, .5)
        N.angsmark(c, lambda x: 356 - 6 * math.sin(x / 170), "ang", H, 260)
        N.gardsgard(c, (-20, 384), (470, 372), 58, 54)
        N.lavering(c, [(300, 470), (700, 440), (1120, 470), (1150, 590), (700, 630), (280, 590)], "#a3a85e", .5, 2)
        N.lovtrad(c, 520, 446, 420, 2)
    # Pysslingen på cykeln: når inte ner
    with s.duk(1.0) as c:
        T.cykel(c, 212, 452, 1.15)
    s.folk("t_barare_4", 196, 366, 1.15, pose(sitter=True, kropp=20, huvud=-8, F=(.95, .16), B=(.95, .12)), verktyg="", byt={"mes": None, "rem": None}, skugga=(0, 0, 0), kontakt=0, vrid=0)
    s.folk("t_barare_2", 86, 456, 1.2, pose(gar=.3, kropp=14, F=(.95, -.25), B=(.9, -.2)), verktyg="", byt={"mes": None, "rem": None})
    # Prosten på soffan
    with s.duk(1.1) as c:
        c.glaze([(560, 560), (1010, 552), (1060, 570), (580, 582)], "#33351f", .45, 6)
        T.soffa(c, 590, 990, 572, 176)
    s.folk("x_prosten_servett", 912, 506, 1.95, _ligger, verktyg="", skugga=(0, 0, 0), kontakt=0, vrid=-84, byt={"hatt": None}, ram=(440, 440, 220, 220))
    with s.duk(1.0) as c:
        # Kudden
        c.form([(590, 452), (650, 446), (662, 492), (600, 500)], "#f3ead6", 1.6, skugga=(-3, -4))
    # Hatten vilar på magen
    s.sak(F.hatten, 800, 446, 1.9)
    # Bordet med traven
    with s.duk(1.0) as c:
        T.bord(c, 330, 560, 520, 24, 96, ner=.42)
        x, y = T.tallrikstrave(c, 416, 508, 38, 19, .10)
        T.fat(c, 512, 512, 30)
        T.pannkakor(c, 512, 508, 25, 1)
        T.kopp(c, 356, 516, 1.05)
        c.form([(470, 500), (474, 496), (478, 500), (476, 514), (472, 514)], "#c9ccd0", 1, skugga=None)
    with s.duk(1.0) as c:
        T.stol(c, 262, 622, 150, farg="#7f9a92")
    s.djur("sixten_sitter", 262, 560, 1.75, "stirra", 0, skugga=(0, 0, 0), kontakt=0)
    # Algot hyssjar
    s.folk("t_gubben", 1112, 588, 1.95, pose(kropp=10, huvud=4, F=(.42, -.30), B=(.60, .50), brett=11, kna=6), verktyg="", andra=F.panna, spegel=True)
    s.folk("t_kokerska", 1212, 566, 1.6, "sur", 0, spegel=True, verktyg="slev", humor="glad")
    with s.duk() as c:
        N.tuvor(c, 612, 690, 40, (12, 22))
        N.blommor(c, 606, 700, 40)
        N.marktuft(c, 714)
    return {"ljus": "eftermiddag"}


def _ligger(p, t):
    """Ligger på rygg med händerna på magen. Hela figuren vrids i scenen."""
    from people.rorelser import na_rel
    p.vrid("benF_o", -8)
    p.vrid("benF_u", 10)
    p.vrid("benB_o", -3)
    p.vrid("benB_u", 4)
    p.vrid("huvud", 12)
    na_rel(p, "F", .62, .52)
    na_rel(p, "B", .60, .36)


def _spelar(p, t):
    from people.rorelser import na_rel, rikta, sta
    sta(p, 8, 2)
    p.vrid("kropp", 2)
    p.vrid("huvud", 9)
    na_rel(p, "B", .86, -.08)
    rikta(p, 82, "andra")
    na_rel(p, "F", .5, .3)
    rikta(p, 24)


def _fiol(c) -> None:
    """Fiolen med halsen i handen och kroppen in mot hakan."""
    c.band([(0, 3), (0, 12)], 3, "#4a3020", 1.0)
    c.form([(-5, 12), (-7, 18), (-4.5, 23), (-8, 30), (-5, 36), (5, 36), (8, 30), (4.5, 23), (7, 18), (5, 12)], "#a8582c", 1.4)
    c.strek([(-1, -2), (-1, 32)], .7, "#f1e2bd", spets=False)
    c.strek([(1, -2), (1, 32)], .7, "#f1e2bd", spets=False)
    c.band([(0, 3), (-1, -6), (2, -9)], 2.6, "#4a3020", 1.0)


def _strake(c) -> None:
    c.band([(0, 6), (0, -44)], 1.5, "#7a4a2c", .8)
    c.strek([(3, 4), (2.4, -42)], .9, "#f1e2bd", spets=False)


SCENER = {
    "midsommar_fore": {"rita": midsommar_fore, "fro": 201, "ljus": "morgon"},
    "prasten_fore": {"rita": prasten_fore, "fro": 203, "ljus": "dag"},
    "prasten_efter": {"rita": prasten_efter, "fro": 204, "ljus": "eftermiddag"},
    "midsommar_efter": {"rita": midsommar_efter, "fro": 202, "ljus": "kvall", "skugga": (.8, .10, .30)},
}
