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


def _ringdans(s, dansare, par) -> None:
    """
    dansare: (figur, x, y, skala, spegelvänd), de bortre först. par: vilka två som håller varandra i handen. Händerna
    möts mitt emellan dem.
    """
    axel = [(x, y - 47 * k) for _, x, y, k, _ in dansare]
    mote = {}
    for a, b in par:
        (ax, ay), (bx, by) = axel[a], axel[b]
        q = ((ax + bx) / 2, (ay + by) / 2 + 5)
        mote.setdefault(a, []).append(q)
        mote.setdefault(b, []).append(q)
    for i, (figur, x, y, k, spegel) in enumerate(dansare):
        q = sorted(mote[i])
        fram, bak = (q[0], q[1]) if spegel else (q[1], q[0])
        s.folk(figur, x, y, k, pose(gar=(.3 + i * .37) % 1, kropp=(-3, 4)[i % 2], huvud=-4), verktyg="", spegel=spegel, F_vid=fram, B_vid=bak, Bb=-1, humor="glad",
               byt={"mes": None, "rem": None, "rygg": None})
        for j, (a, b) in enumerate(par):
            if max(a, b) == i:
                qx, qy = (axel[a][0] + axel[b][0]) / 2, (axel[a][1] + axel[b][1]) / 2 + 5
                s.grepp(qx, qy, k * .92, vrid=90, hud="#ecc49a")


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
    P = s.hus("stugan_torpet", 176, 404, 272, rok=.8)
    with s.duk(.9) as c:
        # Björkris på båda sidor om farstun
        for hx in (133, 214):
            x, y = P(hx, 88)
            N.buske(c, x, y + 4, 26, 74, n=80)
    with s.duk() as c:
        N.angsmark(c, lambda x: 408 - 7 * math.sin(x / 210), "ang", H, 260)
        # Tunet är upptrampat
        N.lavering(c, [(60, 424), (330, 414), (560, 452), (700, 560), (420, 580), (160, 520)], "#d2c08a", .5, 3, rund=True)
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
        N.vag(c, [(-20, 366), (420, 358), (900, 344), (1300, 336)], [(-20, 392), (420, 396), (900, 398), (1300, 402)], hjulspar=False)
    s.hus_bort("mangardsbyggnaden_storgarden", 1196, 304, 112, dis=.14, disfarg="#f0cf9c")
    s.hus("stugan_torpet", 164, 428, 294, dis=.03, disfarg="#f0cf9c")
    # Holger utanför staketet
    s.djur("major", 1104, 404, .98, "ga", 3, spegel=True)
    s.folk("s_gubben", 1000, 400, 1.28, pose(gar=.2, kropp=5, huvud=-6, F=(-.28, .74), B=(-.26, .78)), verktyg="", andra=F.kuvert, spegel=True)
    with s.duk() as c:
        N.angsmark(c, [(-20, 432), (300, 430), (700, 420), (W + 20, 416)], "ang", H, 240)
        N.lavering(c, [(300, 470), (760, 450), (1080, 480), (1020, 570), (600, 600), (280, 540)], "#cbbb7c", .45, 3, rund=True)
        N.staket(c, (640, 430), (1300, 420), 58, oppning=((.27, .42),))
        T.grind(c, 822, 428, 90, 54)
        N.lovtrad(c, 356, 438, 170, 2)
    with s.duk(1.0) as c:
        T.majstang(c, (590, 470), (590, 132), 1.12)
    # Dansen runt stången, hand i hand: först de bortre
    _ringdans(s, (("t_kokerska", 545, 478, 1.42, True), ("t_smed", 636, 478, 1.42, True), ("t_barare", 446, 506, 1.58, False), ("t_honsvakterska", 758, 506, 1.6, True),
                  ("t_barare_3", 535, 548, 1.78, False), ("t_ladugardspiga", 640, 552, 1.78, False)), ((2, 0), (0, 1), (1, 3), (2, 4), (4, 5), (5, 3)))
    # Algot spelar på en låda
    with s.duk(1.0) as c:
        T.markskugga(c, 66, 190, 608)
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
        T.markskugga(c, 744, 856, 632)
        c.form([(740, 596), (860, 596), (860, 606), (740, 606)], "#a37a48", 1.5, skugga=None)
        for x in (756, 844):
            c.form(stav((x, 605), (x, 632), 9), "#a37a48", 1.4, skugga=None)
        # Anteckningsboken
        c.form([(828, 593), (852, 590), (857, 598), (832, 601)], "#fbf6e6", 1.2, skugga=None)
        c.line((840, 592), (845, 600), 1)
        for i in range(3):
            c.line((831 + i, 594.6 + i * 2), (839 + i, 593.6 + i * 2), .7, "#3f4f70")
    s.djur("sixten_stor", 784, 599, 1.45, "stirra", 0, skugga=(0, 0, 0))
    s.djur("hona", 330, 612, 1.4, "sova", 3)
    s.djur("hona_brun", 268, 622, 1.4, "sova", 9, spegel=True)
    with s.duk() as c:
        N.marktuft(c, 714)
    return {"ljus": "kvall", "lampor": [(180, 380, 170, .5, "#ffdc9a"), (590, 420, 520, .35, "#ffe2b0")]}


def prasten_fore(s):
    """
    Söndagen efter högmässan. Prosten trampar från kyrkan med servetten redan knuten om halsen. På muren har Torpet
    ställt ut spaning: en pyssling uppe på en annan, med kikare. Oset från köksskorstenen går rakt till prostens näsa.
    """
    def vagkant(sida):
        # Vägen kommer från kyrkan, svänger runt bakom prosten och går förbi framför muren
        linje = [(1002, 256, 4), (1090, 266, 7), (1180, 286, 12), (1232, 318, 19), (1240, 360, 28), (1212, 414, 40), (1140, 474, 54), (1020, 528, 68), (860, 572, 80), (640, 606, 88), (380, 628, 94), (120, 640, 98), (-60, 646, 100)]
        ut = []
        for i, (x, y, b) in enumerate(linje):
            p, q = linje[max(0, i - 1)], linje[min(len(linje) - 1, i + 1)]
            ln = math.hypot(q[0] - p[0], q[1] - p[1])
            ut.append((x + sida * (q[1] - p[1]) / ln * b * .55, y - sida * (q[0] - p[0]) / ln * b * .36))
        return ut
    with s.duk() as c:
        N.himmel(c, SOMMAR, 300)
        N.moln(c, 240, 70, 1.0)
        N.moln(c, 660, 62, 1.1)
        N.moln(c, 1180, 50, .8)
        N.bryn(c, lambda x: 236 - 16 * math.sin(x / 300 + .6), (22, 44))
        N.angsmark(c, lambda x: 238 - 14 * math.sin(x / 300 + .8), "#b9c280", 440, 70)
        for pts, f in (([(430, 262), (640, 254), (680, 282), (460, 300)], "#dcc774"), ([(690, 330), (900, 318), (960, 350), (740, 372)], "#9fb06a")):
            N.lavering(c, pts, f, .85)
        N.bjork(c, 1172, 262, 150, -8)
        N.lovtrad(c, 890, 254, 78, 1)
        T.kyrka(c, 982, 254, 148)
        N.lovtrad(c, 1086, 262, 62, 0)
    with s.duk() as c:
        N.vag(c, vagkant(1), vagkant(-1))
        N.strack(c, 420, 700, 120)
    s.hus("stugan_torpet", 118, 380, 249, dis=.04)
    P = s.hus("koket_torpet", 326, 376, 160, dis=.04)
    with s.duk() as c:
        # Pannkaksoset: ett brett slingrande band från köksskorstenen till prostens näsa
        fran = P(*_skorsten("koket_torpet"))
        _os(c, [fran, (fran[0] + 4, fran[1] - 34), (356, 116), (430, 98), (520, 122), (600, 148), (680, 140), (744, 178), (800, 246), (848, 288)])
    # Prosten på cykeln: bortre benet, cykeln, och sedan resten av honom
    px, py, k, ck = 912, 574, 1.95, 1.75
    s_x, s_y = px + 21 * ck, py - 98 * ck                # sadeln
    vev = (px + 6 * ck, py - 30 * ck)
    ped = [(vev[0] - 9, vev[1] + 24), (vev[0] + 9, vev[1] - 24)]
    styre = (px - 15 * ck, py - 107 * ck)
    with s.duk(1.0) as c:
        c.glaze([(px - 120, py - 4), (px + 150, py - 8), (px + 170, py + 6), (px - 100, py + 9)], "#33351f", .4, 4)
    prost = dict(verktyg="", spegel=True, skugga=(0, 0, 0), kontakt=0, F_vid=styre, B_vid=(styre[0] - 8, styre[1] - 2), F_fot=ped[0], B_fot=ped[1])
    lage = (s_x - 2, s_y + 54 * k)
    s.folk("x_prosten_servett", *lage, k, _cyklar, bara=("benB_o", "benB_u", "armB_o", "armB_u"), **prost)
    with s.duk(1.0) as c:
        T.cykel(c, px, py, ck, spegel=True)
        T.pedal(c, *ped[1], ck)
        # Damm efter hjulen
        for i in range(5):
            c.wash(oval(px + 130 + i * 26, py - 8 - i * 4, 16 + i * 4, 8 + i * 2), "#e6d6ac", opacity=.6 - i * .09, wet=1.5, solid=False)
    s.folk("x_prosten_servett", *lage, k, _cyklar, knutna="F", byt={d: None for d in ("benB_o", "benB_u", "armB_o", "armB_u")}, **prost)
    with s.duk(1.0) as c:
        T.pedal(c, *ped[0], ck)
    s.djur("hona_brun", 610, 596, 1.4, "ga", 3, spegel=True)
    # Spaningen på muren
    with s.duk() as c:
        N.mur(c, (-20, 566), (500, 590), 84, 80)
        N.hallar(c, -20, 506, 484, 104, 17, 12, y1=506)
        N.tuvor(c, 582, 604, 16, (12, 20), x1=510)
    s.folk("t_vedhuggare", 428, 503, 1.85, pose(kropp=0, huvud=-4, F=(.84, .10), B=(.98, -.08), brett=10, kna=4), verktyg="", byt={"over": None, "mes": None, "rem": None, "rygg": None}, skugga=(0, 0, 0))
    hatt = (428 + 6 * 1.85, 503 - 101 * 1.85)
    s.folk("t_barare_4", hatt[0] - 2, hatt[1] + 3, 1.62, pose(kropp=6, huvud=2, F=(.80, -.62), B=(.62, -.55), brett=3), verktyg=F.kikare, byt={"mes": None, "rem": None}, skugga=(0, 0, 0), kontakt=0)
    s.folk("t_kokerska", 256, 497, 1.8, pose(kropp=4, huvud=-4, F=(.62, .16), B=(.30, .72), verktyg=24), verktyg="slev", skugga=(0, 0, 0))
    s.djur("sixten_stor", 108, 490, 1.5, "vila", 0, skugga=(0, 0, 0))
    with s.duk() as c:
        N.blommor(c, 664, 704, 44)
        N.marktuft(c, 714)


def _skorsten(hus):
    """Skorstenens mynning i husets egna mått."""
    import json

    import husmatt
    return json.loads(husmatt.OUT.read_text(encoding="utf-8"))[hus]["rok"][0][:2]


def _os(c, linje) -> None:
    """Matos i ett brett band: mjukt och nästan genomskinligt, med två tunna virvlar inuti."""
    from svglib import densify
    from people.dockstil import mjuk
    linje = mjuk(linje, closed=False, step=9)
    n = len(linje)
    for br, op in ((17, .30), (11, .42), (6, .55)):
        over = [(x, y - br * (.35 + .65 * math.sin(math.pi * min(1, (i + .6) / n)))) for i, (x, y) in enumerate(linje)]
        under = [(x, y + br * (.25 + .60 * math.sin(math.pi * min(1, (i + .6) / n)))) for i, (x, y) in enumerate(linje)]
        c.glaze(densify(over, False, 16) + densify(under, False, 16)[::-1], "#fff6df", op, 3.2)
    for d in (-4, 5):
        c.ink(densify([(x, y + d * math.sin(i * .17)) for i, (x, y) in enumerate(linje)], False, 24), width=2.0, color="#c98f4a", opacity=.55, amp=.8)


def _cyklar(p, t):
    """På sadeln, framåtlutad. Händerna och fötterna sätts i scenen."""
    p.vrid("kropp", 22)
    p.vrid("huvud", -14)
    p.vrid("hatt", -6)


def prasten_efter(s):
    """
    Efteråt, under plommonträdet. Prosten ligger på kökssoffan med servetten kvar, tallrikarna står i trave och
    Sixten sitter mitt emot och räknar. Kokerskan kommer med mer, och Algot håller upp handen. En pyssling provar cykeln.
    """
    with s.duk() as c:
        N.himmel(c, ["#a7c2c4", "#d9dcc2", "#f3dfae"], 300)
        N.moln(c, 850, 70, 1.1)
        N.moln(c, 120, 100, .7)
        N.bryn(c, lambda x: 244 - 9 * math.sin(x / 210))
        N.angsmark(c, lambda x: 246 - 8 * math.sin(x / 240 + 1), "#b8bf7c", 420, 60)
    s.hus("koket_torpet", 1090, 372, 219, dis=.05, rok=.5)
    with s.duk() as c:
        N.angsmark(c, lambda x: 356 - 6 * math.sin(x / 170), "ang", H, 260)
        N.gardsgard(c, (-20, 384), (512, 372), 58, 54)
        N.lavering(c, [(300, 470), (700, 440), (1120, 470), (1150, 590), (700, 630), (280, 590)], "#a3a85e", .5, 3, rund=True)
        N.lovtrad(c, 520, 446, 420, 2)
    # Pysslingen på cykeln: når inte ner
    with s.duk(1.0) as c:
        T.markskugga(c, 130, 290, 452)
        T.cykel(c, 212, 452, 1.15)
    s.folk("t_barare_4", 196, 339, 1.12, pose(sitter=True, kropp=30, huvud=-16), verktyg="", knutna="FB", F_vid=(229, 332), B_vid=(233, 331), F_fot=(202, 376), B_fot=(212, 374), byt={"mes": None, "rem": None},
           skugga=(0, 0, 0), kontakt=0)
    s.folk("t_barare_2", 96, 456, 1.2, pose(gar=.3, kropp=14, huvud=-8), F_vid=(128, 380), B_vid=(134, 378), verktyg="", byt={"mes": None, "rem": None})
    # Prosten på soffan: huvudet på kudden, magen i vädret, hatten på ena knäet och ena benet över kanten
    with s.duk(1.1) as c:
        c.glaze([(560, 560), (1010, 552), (1060, 570), (580, 582)], "#33351f", .45, 6)
        T.soffa(c, 590, 990, 572, 158, sitt=60)
        c.form([(604, 512), (600, 486), (608, 468), (640, 462), (690, 470), (716, 484), (722, 502), (704, 514)], "#f3ead6", 1.6, skugga=(-3, -4))
        c.ink([(614, 498), (634, 488), (648, 491)], width=1, opacity=.4)
    h = s.folk("x_prosten_servett", 800, 572, 1.95, _ligger, verktyg="", humor="lycklig", skugga=(0, 0, 0), kontakt=0, byt={"hatt": None, "kropp": ("prosten_matt", 1, 0, 54)}, ram=(440, 440, 220, 330))
    x, y = h("benB_u")
    s.sak(F.hatten, x + 2, y - 8, 1.75, vrid=8)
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
    s.djur("sixten_stor", 262, 560, 1.75, "stirra", 0, skugga=(0, 0, 0), kontakt=0)
    # Kokerskan kommer med mer. Algot håller upp handen: tyst, han sover
    s.folk("t_kokerska", 1210, 560, 1.7, pose(kropp=3, huvud=2, F=(.56, .22), B=(.30, .70), verktyg=20), spegel=True, verktyg="slev")
    s.folk("t_gubben", 1062, 588, 1.95, pose(kropp=4, huvud=4, F=(.36, .72), B=(.90, -.28), brett=11, kna=5), knutna="F", verktyg="")
    with s.duk() as c:
        N.tuvor(c, 612, 690, 40, (12, 22))
        N.blommor(c, 606, 700, 40)
        N.marktuft(c, 714)
    return {"ljus": "eftermiddag"}


def _ligger(p, t):
    """Ligger på rygg med huvudet till vänster: ena knäet uppe, andra benet över soffkanten och händerna på magen."""
    from people.rorelser import na_rel
    m = p.sk.matt
    p.vrid("benB_o", -124)
    p.vrid("benB_u", 122)
    p.vrid("benF_o", -60)
    p.vrid("benF_u", 58)
    p.vrid("kropp", -84)
    p.vrid("huvud", 26)
    p.v["rot"][2] = -m.hoft_y - 60 / 1.95 - m.bak
    na_rel(p, "F", .74, -.58)
    na_rel(p, "B", .82, -.70)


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
