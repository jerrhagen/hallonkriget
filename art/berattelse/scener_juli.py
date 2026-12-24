"""Juli och den första augusti: det blir krig. Uppdrag 3 till 6."""
from __future__ import annotations

import math

from berattelse import figurer as F
from berattelse import natur as N
from berattelse import ting as T
from berattelse.scen import H, W, pose
from goods.pensel import oval, stav
from terrain.rit import tuft

LAG = {"mes": None, "rem": None, "rygg": None}


def _berget(c, x, y, b, h, fro=0) -> None:
    """Stenbacken: hällar och block på varandra, med ljung, en och mossa."""
    r = c.rng
    grund = [(x - b * .52, y), (x - b * .44, y - h * .26), (x - b * .30, y - h * .44), (x - b * .20, y - h * .74), (x - b * .02, y - h * .96), (x + b * .13, y - h * .90), (x + b * .22, y - h * .62), (x + b * .38, y - h * .46), (x + b * .46, y - h * .18), (x + b * .54, y)]
    N.yta(c, grund, "#8f8a80", .8, 1.2)
    def inne(px, py):
        u = (px - x) / b
        for (x0, y0), (x1, y1) in zip(grund, grund[1:]):
            if x0 <= px <= x1:
                return py > y0 + (y1 - y0) * (px - x0) / (x1 - x0)
        return False
    block = []
    for _ in range(150):
        px, py = x + r.uniform(-.5, .5) * b, y - r.random() * h
        if inne(px, py - 4):
            block.append((py, px, r.uniform(26, 52) * (.7 + .5 * (py - y + h) / h)))
    # Ett led längs kanten, så att backen inte tar slut i en slät yta
    for (x0, y0), (x1, y1) in zip(grund, grund[1:]):
        for i in range(max(1, round(math.dist((x0, y0), (x1, y1)) / 30))):
            u = (i + .5) / max(1, round(math.dist((x0, y0), (x1, y1)) / 30))
            block.append((y0 + (y1 - y0) * u + 12, x0 + (x1 - x0) * u + (8 if x0 < x else -8), r.uniform(22, 34)))
    for py, px, rx in sorted(block):
        N.sten(c, px, py, rx, rx * r.uniform(.52, .72), r.choice((*N.STENFARG, "#a39a8a", "#8c8a86")), 1.6, mossa=.4)
    for _ in range(18):
        py, px, rx = r.choice(block)
        tuft(c, px, py - rx * .4, r.uniform(10, 18), ("#9a7f94", "#6f8340", "#8a6f86", "#7d9149"), n=7, width=2)


def stenbacken_fore(s):
    """
    Stenbacken, och en gubbe på var sida. Holger mäter åt sin havre, med Major i andra änden av måttbandet. Torpets
    folk har redan börjat. Uppe på högsta stenen, vid en liten krokig tall, sover Sixten.
    """
    with s.duk() as c:
        N.himmel(c, ["#93b9c6", "#c4dbd6", "#e9e6c8"], 320)
        N.moln(c, 210, 84, 1.3)
        N.moln(c, 1060, 100, 1.1)
        N.bryn(c, lambda x: 268 - 10 * math.sin(x / 230))
        N.angsmark(c, lambda x: 270 - 8 * math.sin(x / 260 + 2), "#b9c07c", 440, 60)
    s.hus("stugan_torpet", 104, 330, 170, dis=.18)
    s.hus("mangardsbyggnaden_storgarden", 1190, 306, 150, dis=.22)
    with s.duk() as c:
        N.angsmark(c, lambda x: 376 - 14 * math.exp(-((x - 640) / 300) ** 2), "ang", H, 230)
        _berget(c, 640, 560, 620, 400)
        T.tall(c, 668, 190, 100)
    s.djur("sixten_sover", 588, 196, 1.45, "vila", kontakt=0, skugga=(0, 0, 0))
    # Holger mäter, och Major håller i andra änden
    s.folk("s_gubben", 1088, 580, 2.0, pose(kropp=12, huvud=2, F=(.80, .28), B=(-.2, .72), brett=12, kna=4), verktyg=F.mattband, spegel=True, humor="arg")
    s.djur("major", 822, 580, 1.75, "vila", 0)
    with s.duk(1.0) as c:
        band = [(918, 494), (940, 488), (962, 462), (978, 424), (988, 392)]
        c.ink(band, width=6, color="blck", taper=False, amp=.4)
        c.ink(band, width=3.8, color="#e3b62f", taper=False, amp=.4)
    with s.duk(1.0) as c:
        # Havren är redan på plats: en säck med ax
        c.form([(1186, 588), (1180, 530), (1192, 510), (1232, 508), (1246, 530), (1244, 588)], "#cbb27c", 1.8, skugga=(-5, -3))
        c.ink([(1190, 514), (1234, 512)], width=4, color="#8a6f45", taper=False)
        for i in range(7):
            x = 1194 + i * 6
            tx = x + (i - 3) * 8
            c.ink([(x, 512), (x + (i - 3) * 3, 480), (tx, 452 + abs(i - 3) * 4)], width=1.6, color="#a98a3c")
            for k in range(5):
                c.form(oval(tx - (i - 3) * k * 1.1 + (k % 2) * 6 - 3, 454 + abs(i - 3) * 4 + k * 6, 2.6, 4.6), "halmgult", .8, skugga=None)
    # Torpets lag
    s.folk("t_gubben", 218, 590, 1.95, pose(kropp=2, huvud=-14, F=(.18, .66), B=(.55, -.62), brett=8), verktyg="", andra="")
    s.folk("t_stenrojare", 356, 582, 1.75, "hugga", 5)
    s.folk("t_vedhuggare", 86, 606, 1.7, pose(gar=.2, kropp=10, F=(.8, .42), B=(.8, .36)), verktyg="", byt=LAG)
    with s.duk(1.0) as c:
        # Spettet som någon satt fast i en springa, och en hatt på det
        c.form(stav((452, 540), (424, 372), 7, 5), "#6d7078", 1.4, skugga=(-1, 0))
    s.folk("t_barare", 430, 396, 1.4, _hanger, verktyg="", byt=LAG, skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.0) as c:
        T.skottkarra(c, 250, 616, 1.0)
    with s.duk() as c:
        N.tuvor(c, 600, 690, 46, (12, 24))
        N.blommor(c, 606, 700, 44)
        N.marktuft(c, 714)
    return {"ljus": "dag"}


def _hanger(p, t):
    """Hänger i spettet med båda händerna och benen i vädret."""
    from people.rorelser import na_rel
    na_rel(p, "F", .15, -.98)
    na_rel(p, "B", .05, -.98)
    p.vrid("benF_o", -34)
    p.vrid("benF_u", 40)
    p.vrid("benB_o", 12)
    p.vrid("benB_u", 30)
    p.vrid("kropp", 6)
    p.vrid("huvud", -12)


def stenbacken_efter(s):
    """
    Samma kväll. Backen är borta. Holger står kvar mitt på den tomma marken med måttbandet, och Major nosar i ett hål.
    På Torpet ligger en stenhög som ser bekant ut: tallen står på den, och Sixten sover i samma ställning på samma sten.
    """
    with s.duk() as c:
        N.himmel(c, ["#86a9b4", "#d3cfb2", "#f1cb90", "#f2b578"], 360)
        N.slojor(c, 820, 110, 420)
        N.slojor(c, 300, 60, 240)
        N.bryn(c, lambda x: 302 - 10 * math.sin(x / 230), farger=("#93998a", "#6c7f66"))
        N.angsmark(c, lambda x: 304 - 8 * math.sin(x / 260 + 2), "#b5b56e", 460, 60)
    s.hus("mangardsbyggnaden_storgarden", 1190, 340, 150, dis=.26, disfarg="#f0cf9c")
    s.hus("stugan_torpet", 120, 372, 200, dis=.10, disfarg="#f0cf9c")
    with s.duk() as c:
        N.angsmark(c, lambda x: 392 - 5 * math.sin(x / 200), "ang", H, 200)
        # Där backen låg: bar jord med hjulspår åt vänster
        plan = [(560, 470), (700, 440), (900, 430), (1100, 440), (1210, 476), (1190, 540), (1060, 588), (820, 600), (620, 580), (540, 526)]
        N.yta(c, plan, "#b59468", 1.6, 1.2)
        N.lavering(c, [(640, 500), (860, 470), (1100, 500), (1000, 560), (760, 574)], "#8f7048", .5, 2)
        for dy in (0, 26):
            c.ink([(700, 520 + dy), (540, 512 + dy), (400, 500 + dy), (330, 488 + dy)], width=6, color="#a98a5e", opacity=.75, amp=2)
        r = c.rng
        for _ in range(26):
            x, y = r.uniform(580, 1160), r.uniform(460, 580)
            N.sten(c, x, y, r.uniform(3, 9), r.uniform(2, 6), r.choice(N.STENFARG), 1.0)
        for _ in range(30):
            x, y = r.uniform(570, 1180), r.uniform(456, 586)
            c.ink([(x, y), (x + r.uniform(8, 22), y + r.uniform(-3, 3))], width=1.4, color="#7a5c3a", opacity=.6)
        # Hålet
        N.yta(c, oval(1006, 538, 46, 13), "#5d452f", .8)
        c.ink(oval(1006, 538, 46, 13), closed=True, width=1.4, opacity=.7)
    s.hus("boden_torpet", 372, 424, 170, dis=.03)
    with s.duk() as c:
        # Stenhögen på Torpet, likadan men mindre
        _berget(c, 176, 560, 300, 190)
        T.tall(c, 198, 380, 80)
    s.djur("sixten_sover", 128, 398, 1.2, "vila", kontakt=0, skugga=(0, 0, 0))
    # Pysslingarna framför den, som om ingenting
    s.folk("t_stenrojare", 330, 590, 1.6, pose(kropp=-6, huvud=-16, F=(-.35, .72), B=(-.3, .76)), verktyg="", humor="glad")
    s.folk("t_barare", 416, 584, 1.6, pose(kropp=-4, huvud=-12, F=(-.3, .74), B=(-.28, .78)), verktyg="", byt=LAG)
    # Holger och Major
    s.folk("s_gubben", 830, 560, 2.0, pose(kropp=8, huvud=14, F=(.20, .92), B=(-.12, .92), brett=6), verktyg="", spegel=True, humor="ledsen")
    with s.duk(1.0) as c:
        p = [(812, 432), (806, 480), (800, 530), (770, 556), (720, 562), (690, 552)]
        c.ink(p, width=5.4, color="blck", taper=False, amp=.5)
        c.ink(p, width=3.4, color="#e3b62f", taper=False, amp=.5)
        c.form(oval(812, 430, 11, 11), "#8a5a34", 1.5, skugga=(-2, -2))
    s.djur("major", 1064, 560, 1.7, _nosar, spegel=True)
    with s.duk() as c:
        N.tuvor(c, 610, 690, 46, (12, 24))
        N.blommor(c, 612, 700, 30)
        N.marktuft(c, 714)
    return {"ljus": "kvall"}


def _nosar(p, t):
    """Major med nosen i marken och svansen rakt ut."""
    p.vrid("kropp", 8)
    p.vrid("ben1", 24)
    p.vrid("ben2", 14)
    p.vrid("ben1u", -30)
    p.vrid("ben2u", -20)
    p.vrid("ben3", -10)
    p.vrid("ben4", -4)
    p.lagg("huvud", 46, 0, 16)
    p.vrid("svans", -24)
    if "skall" in p.v:
        p.skala("skall", .01, .01)


def skrothogen_fore(s):
    """
    Lanthandeln, en lördag. Holger har köpt varje verktyg i affären och Major drar resten. På väggen är det bara
    målade skuggor kvar efter dem. Holger har stannat till vid brevlådan, och ur västfickan sticker ett kuvert.
    """
    from people import attribut as A
    def ute(c):
        N.himmel(c, SOMMAR_, 330)
        N.bryn(c, lambda x: 236, (20, 40))
        N.yta(c, [(0, 234), (400, 230), (400, 420), (0, 420)], "#b3bd78")
        N.vag(c, [(150, 260), (120, 420)], [(176, 260), (230, 420)], hjulspar=False)
    with s.duk() as c:
        T.rum(c, 470, "#e2d6b4", "#ab875a", "#8fa08a", 352)
        T.fonster(c, 60, 116, 190, 200, ute)
    # Hyllorna bakom disken
    with s.duk(1.0) as c:
        r = c.rng
        for y in (96, 176, 256):
            T.hylla(c, 846, 1262, y, 11)
        x = 868
        while x < 1246:
            b = r.uniform(24, 38)
            T.burk(c, x, 95, b, r.uniform(30, 52), r.choice(("#b8402f", "#48688f", "#4f6b50", "#c9a24a", "#7a3b34")))
            x += b + r.uniform(3, 9)
        for i, f in enumerate((("#c8452f", "#fbf6e6"), ("#e3b62f", "#c98f1e"), ("#4f6b50", "#9fb06a"), ("#3b3027", "#5a4030"), ("#d98aa0", "#fbf6e6"))):
            T.glasburk(c, 878 + i * 48, 175, 36, 54, f)
        for i in range(4):
            x = 1124 + i * 36
            c.form([(x - 13, 175), (x - 13, 142), (x, 124), (x + 13, 142), (x + 13, 175)], "#48688f", 1.3, skugga=(-3, 0))
            c.form([(x - 8, 142), (x, 124), (x + 8, 142)], "#fbf6e6", 1, skugga=None)
        x = 872
        while x < 1246:
            b = r.uniform(26, 44)
            h = r.uniform(18, 46)
            c.form([(x - b / 2, 255 - h), (x + b / 2, 255 - h), (x + b / 2, 255), (x - b / 2, 255)], r.choice(("#d8c49a", "#c9b48a", "#b98b54", "#a5b0a0", "#cfd6d8")), 1.3, skugga=(-3, 0))
            c.line((x, 255 - h), (x, 255), .9, opacity=.5)
            c.line((x - b / 2, 255 - h / 2), (x + b / 2, 255 - h / 2), .9, opacity=.5)
            x += b + r.uniform(3, 8)
    # Verktygstavlan: tom, med skuggorna kvar
    with s.duk(1.0) as c:
        c.form([(372, 74), (806, 74), (806, 306), (372, 306)], "#b99a6a", 1.8, skugga=(-3, -3))
        for y in (132, 190, 248):
            c.line((374, y), (804, y), 1, opacity=.35)
    for i, (rita, x, y, sk, v) in enumerate(((A.yxa, 420, 210, 1.5, 0), (A.bagsag, 500, 196, 1.35, 0), (A.slagga, 584, 208, 1.4, 0), (A.spade, 650, 188, 1.25, 180), (A.hacka, 716, 206, 1.45, 0), (A.skiftnyckel, 772, 190, 1.7, 0))):
        _skugga_av(s, rita, x, y, sk, v)
        with s.duk(1.0) as c:
            c.ink([(x - 5, 92), (x - 5, 100), (x + 4, 101), (x + 6, 95)], width=2.6, color="#5c5f66", taper=False)
    # Handlaren bakom disken
    s.folk("s_handlare", 1046, 500, 2.05, "vila_fri", 0, vy="fram", verktyg="", skugga=(0, 0, 0))
    with s.duk(1.05) as c:
        c.form([(836, 414), (1290, 414), (1290, 590), (836, 590)], "#8a6a48", 1.9, skugga=(-6, -4))
        for i in range(4):
            x = 854 + i * 112
            c.form([(x, 440), (x + 92, 440), (x + 92, 570), (x, 570)], "#9b7a54", 1.4, skugga=(-4, -4))
        c.form([(822, 396), (1296, 396), (1296, 418), (822, 418)], "#c9a064", 1.8, skugga=None)
        # Vågen och kaffekvarnen
        c.form([(1160, 396), (1168, 372), (1236, 372), (1244, 396)], "#b8402f", 1.5, skugga=(-4, 0))
        c.form(oval(1202, 384, 9, 8), "#fbf6e6", 1.1, skugga=None)
        c.line((1202, 372), (1202, 356), 3, "#8d9096")
        for x in (1172, 1232):
            c.form([(x - 24, 350), (x + 24, 350), (x + 15, 360), (x - 15, 360)], "#c9a24a", 1.3, skugga=None)
        c.ink([(1172, 360), (1202, 354), (1232, 360)], width=3, color="#8d9096", taper=False)
        T.glasburk(c, 1130, 396, 34, 50, ("#c8452f", "#e3b62f", "#4f6b50"))
        # Kvittot: hela sommarens längsta
        T.kvitto(c, [(938, 392), (930, 400), (922, 430), (926, 480), (918, 530), (922, 580), (900, 604), (862, 608), (820, 602)], 30)
    # Holger med famnen full
    s.djur("major", 716, 612, 1.9, _drar, 0, spegel=True)
    with s.duk(1.0) as c:
        _dragkarra(c, 846, 612)
    for rita, x, y, sk, v in ((A.rafsa, 868, 520, 1.5, 66), (A.spade, 880, 540, 1.4, 252), (A.lie, 852, 540, 1.35, 78), (A.hacka, 880, 552, 1.5, 58)):
        s.sak(rita, x, y, sk, vrid=v)
    with s.duk(1.0) as c:
        c.form([(796, 566), (926, 566), (914, 598), (808, 598)], "#a37a48", 1.7, skugga=(-4, -3))
        c.line((800, 582), (922, 582), 1, opacity=.5)
    for rita, x, y, sk, v in ((A.hogaffel, 540, 360, 1.5, 28), (A.spade, 556, 352, 1.4, 196), (A.rafsa, 548, 366, 1.45, 44), (A.yxa, 536, 392, 1.5, 34)):
        s.sak(rita, x, y, sk, vrid=v)
    s.folk("s_gubben", 520, 620, 2.12, pose(kropp=4, huvud=-2, F=(.50, .30), B=(.62, .26), gar=.16), verktyg="", spegel=True)
    s.sak(A.bagsag, 444, 420, 1.55, vrid=98)
    s.sak(F.kuvert, 494, 436, 1.25, vrid=-14)
    with s.duk(1.0) as c:
        # Västfickan framför kuvertet
        c.form([(476, 440), (514, 434), (516, 458), (480, 464)], "#7a5a3a", 1.4, skugga=None)
        # Brevlådan på väggen
        c.form([(296, 252), (352, 252), (352, 330), (296, 330)], "#e3b62f", 1.8, skugga=(-5, -3))
        c.form([(292, 244), (356, 244), (352, 254), (296, 254)], "#c98f1e", 1.5, skugga=None)
        c.line((304, 268), (344, 268), 4)
        c.form(oval(324, 298, 12, 10), "#48688f", 1.2, skugga=None)
        c.ink([(316, 296), (324, 303), (332, 296)], width=1.6, color="#fbf6e6")
    # Algot har kommit in och tar av sig mössan inför den tomma tavlan
    s.folk("t_gubben", 128, 626, 2.08, pose(kropp=2, huvud=-16, F=(.36, .48), B=(.30, .60), brett=8), verktyg="", humor="ledsen")
    with s.duk(1.0) as c:
        T.fotogenlampa(c, 690, -34, 1.0)
        # Silltunnan, med en kund
        c.form([(226, 640), (216, 590), (226, 540), (306, 540), (316, 590), (306, 640)], "#94765a", 1.8, skugga=(-6, 0))
    s.folk("t_barare_4", 268, 604, 1.5, "vila_fri", 0, vy="fram", verktyg="", byt=LAG, skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.0) as c:
        c.form([(226, 640), (216, 590), (222, 556), (310, 556), (316, 590), (306, 640)], "#94765a", 1.8, skugga=(-6, 0))
        for y in (572, 622):
            c.ink([(218, y), (266, y + 7), (314, y)], width=5, color="#5c5f66", taper=False)
        for x in (240, 266, 292):
            c.line((x, 558), (x, 638), 1, opacity=.45)
    return {"ljus": "inne", "lampor": [(690, 70, 420, .4, "#ffe6b0"), (150, 220, 300, .35, "#fff3d6")]}


SOMMAR_ = ["#9dbfc9", "#c9dcd5", "#eee6c4"]


def _skugga_av(s, rita, x, y, skala, vrid) -> None:
    """Den målade skuggan efter ett verktyg på tavlan."""
    fore = s.bild
    from PIL import Image
    tom = Image.new("RGBA", fore.size)
    s.bild = tom
    s.sak(rita, x, y, skala, vrid=vrid)
    s.bild = fore
    lager = Image.new("RGBA", fore.size, "#8a6f4a")
    lager.putalpha(tom.getchannel("A").point(lambda a: int(a * .72)))
    fore.alpha_composite(lager)


def _drar(p, t):
    """Major drar kärran: framåtlutad med huvudet lågt."""
    p.vrid("kropp", 4)
    p.vrid("ben1", -24)
    p.vrid("ben2", 16)
    p.vrid("ben3", 26)
    p.vrid("ben4", -12)
    p.vrid("huvud", 14)
    p.vrid("svans", -20)
    p.skala("skall", .01, .01)


def _dragkarra(c, x, y) -> None:
    c.ink([(x - 60, y - 34), (x - 120, y - 62), (x - 176, y - 74)], width=5, color="#6d4a2c", taper=False)
    for hx in (x - 24, x + 52):
        c.ink(oval(hx, y - 17, 17, 17), closed=True, width=6, color="#3b3027")
        for a in (.3, 1.35, 2.4):
            c.line((hx - 15 * math.cos(a), y - 17 - 15 * math.sin(a)), (hx + 15 * math.cos(a), y - 17 + 15 * math.sin(a)), 2, "#8a6f4c")
        c.dot(hx, y - 17, 3.4, "#8d9096", 1)


def skrothogen_efter(s):
    """
    Skymning vid skrothögen. Fem verktyg står på rad och det sjätte granskas av Sixten. Algot slår på ett till.
    Uppe på åsen drar Holger och Major hem alla verktyg i hela bygden.
    """
    from people import attribut as A
    with s.duk() as c:
        N.himmel(c, ["#5f7f92", "#a9b3a6", "#e5c08a", "#f0a66a"], 360)
        N.slojor(c, 900, 90, 380, "#f3c79a")
        N.slojor(c, 240, 130, 260, "#f0bd90")
        N.stjarnor(c, 14, 90)
        N.bryn(c, lambda x: 268 - 30 * math.sin(x / 420 + .4), farger=("#6f7a70", "#4f6152"))
        N.angsmark(c, lambda x: 270 - 30 * math.sin(x / 420 + .5), "#98a060", 470, 60)
    # Silhuetterna på åsen
    s.folk("s_gubben", 902, 262, .52, pose(gar=.16, kropp=8, huvud=4, F=(.5, .3), B=(-.5, .4), Bb=-1), verktyg="", mork=.86, skugga=(0, 0, 0), kontakt=0)
    with s.duk(.8) as c:
        _dragkarra_liten(c, 822, 266)
    for rita, x, y, v in ((A.rafsa, 818, 236, 60), (A.spade, 822, 240, 246), (A.lie, 812, 240, 70), (A.hogaffel, 826, 238, 40), (A.bagsag, 806, 246, 100)):
        s.sak(rita, x, y, .5, vrid=v, mork=.86)
    s.djur("major", 748, 264, .5, _knuffar, mork=.86, skugga=(0, 0, 0), kontakt=0)
    s.hus("smedjan_torpet", 214, 452, 330, dis=.02)
    with s.duk() as c:
        N.rok(c, 262, 190, .8, "#b8ab9c")
        N.angsmark(c, lambda x: 430 - 6 * math.sin(x / 190), "#8f9a56", H, 220)
        N.lavering(c, [(60, 470), (420, 440), (900, 460), (1100, 540), (800, 620), (240, 610)], "#a88a60", .7, 2)
    # Skrothögen till höger
    for namn, x, y, sk in (("skrothog_2", 1240, 470, 1.6), ("skrothog_0", 1110, 486, 1.7), ("skrothog_3", 1210, 528, 1.7), ("skrothog_1", 1050, 520, 1.5), ("cykel", 1130, 556, 1.4), ("vagnshjul", 1236, 580, 1.4), ("stovel", 1040, 566, 1.3)):
        s.sprite(namn, x, y, sk)
    # Ässjan och bälgen
    with s.duk(1.05) as c:
        for i in range(5):
            for j in range(3):
                N.sten(c, 372 + i * 32 + (j % 2) * 10, 566 - j * 30, 18, 15, c.rng.choice(N.STENFARG), 1.4, mossa=0)
        N.yta(c, [(356, 492), (530, 492), (522, 474), (364, 474)], "#3b322c", .5)
        for _ in range(34):
            x = c.rng.uniform(376, 512)
            c.dot(x, c.rng.uniform(470, 486), c.rng.uniform(3, 7), c.rng.choice(("#f0903c", "#f7c35a", "#d9552c", "#5a3a2c")), 1)
        T.lagor(c, 444, 480, 96, 62)
        T.stad(c, 690, 592, 1.25)
        # Gnistor
        for _ in range(38):
            a, d = c.rng.uniform(math.pi * 1.02, math.pi * 1.98), c.rng.uniform(16, 96)
            x, y = 694 + d * math.cos(a), 500 + d * .8 * math.sin(a)
            c.line((x, y), (x + 7 * math.cos(a), y + 7 * math.sin(a)), 2, c.rng.choice(("#ffe39a", "#f7b04a")))
    s.folk("t_gubben", 584, 594, 2.0, pose(kropp=10, huvud=10, F=(.72, -.70), B=(.86, .34), brett=13, kna=5, verktyg=38), verktyg="hammare")
    s.folk("t_smed", 318, 600, 1.7, pose(kropp=16, huvud=-6, F=(.9, .1), B=(.85, .2), brett=12, kna=4), verktyg="")
    # Verktygen på rad mot en bom
    with s.duk(1.0) as c:
        for x in (806, 1000):
            c.form(stav((x, 588), (x - 2, 494), 9), "#94765a", 1.4, skugga=(-2, 0))
        c.form(stav((792, 502), (1014, 498), 9), "#a98a5e", 1.4, skugga=None)
    for rita, x, sk, v in ((A.spade, 822, 1.3, 184), (A.rafsa, 860, 1.3, 4), (A.yxa, 902, 1.35, -3), (A.hogaffel, 942, 1.3, 3), (A.slagga, 984, 1.25, -4)):
        s.sak(rita, x, 520, sk, vrid=v)
    # Det sjätte
    s.sak(F.konstigt_verktyg, 900, 604, 1.15, vrid=82)
    s.djur("sixten_sitter", 806, 628, 1.6, "stirra", 0)
    with s.duk() as c:
        N.tuvor(c, 630, 700, 40, (12, 24), ("#5f7639", "#4e6330", "#6b7a40"))
        N.marktuft(c, 714, farger=("#4e6330", "#5f7639", "#3f5230"))
    return {"ljus": "skymning", "lampor": [(450, 478, 470, .95, "#ffc277"), (694, 500, 330, .8, "#ffd08a"), (214, 380, 160, .6, "#ffd38a")]}


def _dragkarra_liten(c, x, y) -> None:
    c.ink([(x + 26, y - 14), (x + 60, y - 24)], width=2, color="#3a3634", taper=False)
    N.flat(c, [(x - 26, y - 22), (x + 28, y - 22), (x + 24, y - 9), (x - 22, y - 9)], "#3a3634")
    for hx in (x - 14, x + 16):
        c.ink(oval(hx, y - 6, 6, 6), closed=True, width=2.4, color="#3a3634")


def _knuffar(p, t):
    p.vrid("kropp", 3)
    p.vrid("ben1", -26)
    p.vrid("ben2", 14)
    p.vrid("ben3", 24)
    p.vrid("ben4", -14)
    p.vrid("huvud", 6)
    p.skala("skall", .01, .01)


def gassen_fore(s):
    """
    Den 14 juli. Snåret står i full kart på gränsen. Algot har handen i det, Holger pekar över det och håller den andra
    handen, med kuvertet, bakom ryggen. Framför dem biter Major Sixten i svansen. Bakom Algot har pannkakorna stannat.
    """
    with s.duk() as c:
        N.himmel(c, ["#7fb0c4", "#b9d8d8", "#ecebcb"], 330)
        N.moln(c, 180, 90, 1.0)
        N.moln(c, 720, 60, .8)
        # Åskmolnet som växer bakom Storgården
        for dx, dy, k in ((1180, 196, 1.9), (1090, 214, 1.3), (1250, 140, 1.5), (1170, 118, 1.2)):
            N.moln(c, dx, dy, k, "#e8e2d2", "#8d9199")
        N.bryn(c, lambda x: 286 - 9 * math.sin(x / 240))
        N.angsmark(c, lambda x: 288 - 8 * math.sin(x / 260 + 2), "#bcc27a", 440, 60)
    s.hus("stugan_torpet", 120, 356, 210, dis=.12)
    s.hus("mangardsbyggnaden_storgarden", 1170, 344, 190, dis=.14)
    with s.duk() as c:
        N.angsmark(c, lambda x: 400 - 6 * math.sin(x / 230), "ang", H, 250)
        # Gränsen: en rad gamla råstenar
        for x, y, k in ((646, 398, .5), (650, 420, .7)):
            N.sten(c, x, y, 16 * k, 20 * k, "granit", 1.2)
    # Födelsedagsbordet
    with s.duk(1.0) as c:
        T.bord(c, 58, 214, 470, 18, 66, ner=.7)
        for x in (84, 190):
            T.kopp(c, x, 466, .9, anga=False)
    s.folk("t_kokerska", 262, 540, 1.65, pose(gar=.2, kropp=-6, huvud=-6, F=(.72, .02), B=(.70, .06), verktyg=0), verktyg=F.pannkakstarta, humor="ledsen")
    s.folk("t_barare", 40, 548, 1.6, pose(kropp=-4, huvud=-4, F=(.3, -.7), B=(-.2, -.75)), verktyg="", byt=LAG, humor="ledsen")
    # Snåret
    with s.duk() as c:
        N.snar(c, 420, 880, 530, 236, 90, mogna=.86)
    # Gubbarna
    s.folk("t_gubben", 384, 588, 2.1, pose(kropp=8, huvud=-8, F=(.90, -.02), B=(.28, .86), brett=9), verktyg="", andra="baerhink")
    s.folk("s_gubben", 940, 592, 2.12, pose(kropp=14, huvud=6, F=(.93, -.18), B=(-.34, .62), brett=11, kna=3), verktyg="", andra=F.kuvert, spegel=True, humor="arg")
    s.sak(_hallonbar, 470, 408, 1.5)
    # Bettet: svansen ligger över Majors käke
    s.djur("major", 806, 618, 2.0, _biter, spegel=True)
    s.djur("sixten", 566, 634, 2.0, _flyger, spegel=True, byt={"huvud": ("sixten_skrik", 1, -16, 36), "svans": ("yvig_svans", 1, 24, 33)}, kontakt=34)
    with s.duk(1.0) as c:
        # Tofsar i luften, och strecken som säger att det hördes
        for _ in range(12):
            x, y = 690 + c.rng.uniform(-26, 26), 494 + c.rng.uniform(-40, 20)
            c.ink([(x, y), (x + c.rng.uniform(-5, 5), y - c.rng.uniform(5, 10))], width=2.2, color="katt_gra")
        for a in (-2.6, -2.2, -1.8, -1.4):
            c.line((476 + 70 * math.cos(a), 540 + 60 * math.sin(a)), (476 + 96 * math.cos(a), 540 + 84 * math.sin(a)), 3)
        N.tuvor(c, 634, 694, 40, (12, 24))
        N.blommor(c, 630, 700, 40)
        N.marktuft(c, 714)
    return {"ljus": "dag"}


def _hallonbar(c):
    """Det första hallonet, i Algots hand."""
    N.hallon(c, 0, 0, 7)


def _flyger(p, t):
    """Sixten i luften med alla fyra benen rakt ut."""
    p.lagg("kropp", -16, 0, -26)
    p.vrid("ben1", -62)
    p.vrid("ben2", -78)
    p.vrid("ben3", 48)
    p.vrid("ben4", 66)
    for k in ("ben1u", "ben2u"):
        p.vrid(k, -10)
    for k in ("ben3u", "ben4u"):
        p.vrid(k, 16)
    p.vrid("huvud", -10)
    p.vrid("svans", 10)


def _biter(p, t):
    """Major med svansen i munnen och frambenen spjärnande."""
    p.lagg("kropp", 6, 0, 4)
    p.vrid("ben1", -38)
    p.vrid("ben2", -28)
    p.vrid("ben1u", 12)
    p.vrid("ben2u", 10)
    p.vrid("ben3", 12)
    p.vrid("ben4", 24)
    p.vrid("huvud", -14)
    p.vrid("kaft", 12)
    p.vrid("svans", 24)
    p.skala("skall", .01, .01)


def gassen_efter(s):
    """
    Kvällen den 16 juli. Gässen går hem i oordning. Hönshuset står, hönorna tittar ut, och på taket sitter Sixten
    med förband om svansen. Algot serverar kaffe. Vid grinden bortom ängen väntar Holger med en filt.
    """
    with s.duk() as c:
        N.himmel(c, ["#7fa2b0", "#cfd0b6", "#f3cd92", "#f2b27a"], 350)
        N.slojor(c, 420, 80, 420)
        N.slojor(c, 1020, 130, 300)
        N.bryn(c, lambda x: 284 - 10 * math.sin(x / 250 + 1), farger=("#93998a", "#6c7f66"))
        N.angsmark(c, lambda x: 286 - 8 * math.sin(x / 260), "#b5b56e", 440, 60)
    s.hus("mangardsbyggnaden_storgarden", 1176, 316, 170, dis=.22, disfarg="#f0cf9c")
    with s.duk() as c:
        N.vag(c, [(1130, 318), (1060, 340), (930, 372), (760, 430), (640, 500), (560, 580)], [(1160, 322), (1110, 350), (1010, 388), (880, 454), (800, 530), (760, 620)], hjulspar=False)
        N.gardsgard(c, (900, 348), (1052, 322), 30, 26)
        N.gardsgard(c, (1176, 332), (1300, 344), 28, 30)
    s.folk("s_gubben", 1074, 372, .74, pose(kropp=8, huvud=6, F=(.80, .12), B=(.86, .06)), verktyg=_filt, spegel=True)
    s.djur("major", 1150, 380, .66, _nosar, spegel=True)
    for x, y, sk, b, ror in ((1000, 392, .62, 1, "ga"), (956, 404, .70, 4, "ga"), (890, 420, .80, 2, "spring"), (930, 440, .86, 6, "ga"), (812, 462, 1.0, 3, "ga")):
        s.djur("gas", x, y, sk, ror if ror in _gasror() else "ga", b)
    s.djur("gas", 742, 520, 1.25, "ga", 5)
    s.djur("gas", 668, 482, 1.1, "ga", 1, spegel=True)
    s.hus("honshuset_torpet", 210, 520, 380, dis=.0)
    with s.duk() as c:
        N.angsmark(c, [(-20, 516), (300, 520), (480, 530), (600, 580), (760, 640), (1000, 652), (W + 20, 640)], "ang", H, 180)
        r = c.rng
        for _ in range(40):
            x, y = r.uniform(480, 1000), r.uniform(430, 640)
            fj = r.uniform(5, 10)
            rot = r.uniform(0, 6)
            N.flat(c, N.leaf((x, y), (x + fj * 1.6 * math.cos(rot), y + fj * math.sin(rot)), fj * .6), "#fbf6ea")
            c.ink([(x, y), (x + fj * 1.6 * math.cos(rot), y + fj * math.sin(rot))], width=.7, opacity=.5)
    s.djur("sixten_sitter", 232, 226, 1.35, "stirra", 0, byt=None, skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.0) as c:
        # Förbandet
        c.form([(176, 206), (190, 202), (192, 216), (178, 220)], "#fbf6e6", 1.4, skugga=None)
        c.line((178, 212), (191, 208), 1, opacity=.6)
        c.line((177, 206), (168, 198), 3)
        c.line((177, 207), (166, 206), 3)
    s.djur("hona", 96, 590, 1.3, "vila", 5)
    s.djur("hona_brun", 40, 604, 1.3, "vila", 9)
    # Vakten med räfsorna
    s.folk("t_rafsbrigaden", 590, 604, 1.75, "vila_vapen", 3, humor="glad")
    s.folk("t_rafsbrigaden", 500, 616, 1.8, "sitta", 4, humor="glad")
    s.folk("t_kaffedrangen", 414, 596, 1.75, "bjud", 5)
    s.folk("t_gubben", 306, 612, 2.0, pose(kropp=-4, huvud=-4, F=(.44, -.14), B=(.12, .66), brett=9), verktyg="kopp")
    with s.duk(1.0) as c:
        c.form(stav((534, 612), (640, 640), 5, 4), "#b08a5c", 1.3, skugga=None)
        N.tuvor(c, 636, 700, 36, (12, 24))
        N.blommor(c, 640, 700, 30)
        N.marktuft(c, 714)
    return {"ljus": "kvall", "lampor": [(210, 430, 200, .4, "#ffd894")]}


def _gasror():
    from animals import djur
    return djur.RIGG.rorelser[djur.RIGG.figurer["gas"].skelett]


def _filt(c):
    """En rutig filt, utbredd."""
    from people.dockstil import rutigt
    c.form([(-30, -10, 1), (34, -14, 1), (36, 44, 1), (4, 49), (-28, 46, 1)], "#b8544a", 1.5, monster=rutigt("#efe0c0", 13, 2.6))


SCENER = {
    "stenbacken_fore": {"rita": stenbacken_fore, "fro": 205},
    "stenbacken_efter": {"rita": stenbacken_efter, "fro": 206, "skugga": (.9, .10, .30)},
    "skrothogen_fore": {"rita": skrothogen_fore, "fro": 207, "skugga": (.25, .06, .22)},
    "skrothogen_efter": {"rita": skrothogen_efter, "fro": 208, "skugga": (.5, .10, .34)},
    "gassen_fore": {"rita": gassen_fore, "fro": 209},
    "gassen_efter": {"rita": gassen_efter, "fro": 210, "skugga": (.9, .10, .30)},
}
