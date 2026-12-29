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


def _berget(c, x, y, b, h, varv=9) -> tuple[float, float]:
    """
    Stenbacken: block på block i varv, de största underst, med en flat häll överst. Ger mitten på hällens ovansida.
    Mellan stenarna är det mörkt, så att de vilar mot varandra och inte svävar i en grå yta.
    """
    r = c.rng
    kant = [(-.54, 0), (-.47, .16), (-.38, .32), (-.29, .46), (-.24, .62), (-.17, .80), (-.12, .93)]
    hoger = [(.12, .93), (.20, .78), (.27, .60), (.36, .44), (.44, .26), (.54, 0)]
    c.glaze(oval(x + b * .06, y + 4, b * .58, h * .05), "#33351f", .45, 7)
    N.yta(c, [(x + u * b * .97, y - v * h * .98) for u, v in [*kant, *hoger]], "#6a655d", .5, .8)

    def bredd(v, sida):
        led = kant if sida < 0 else hoger[::-1]
        for (u0, v0), (u1, v1) in zip(led, led[1:]):
            if v0 <= v <= v1:
                return (u0 + (u1 - u0) * (v - v0) / (v1 - v0)) * b
        return led[-1][0] * b
    # Uppifrån och ner, så att varje varv lägger sig framför det ovanför
    stenar = []
    for i in range(varv):
        t = (varv - .5 - i) / varv * .93
        v0, v1 = bredd(t, -1), bredd(t, 1)
        ry = h / varv * (.86 - .22 * t)
        n = max(2, round((v1 - v0) / (ry * 3.0)))
        for k in sorted(range(n), key=lambda k: -abs(k - n / 2)):
            u = (k + .5 + r.uniform(-.12, .12) + (.18 if i % 2 else -.18)) / n
            stor = r.uniform(.86, 1.42)
            stenar.append((x + v0 + (v1 - v0) * min(1, max(0, u)), y - t * h + (r.uniform(-.55, .2) * ry if i < varv - 1 else 0), (v1 - v0) / n * r.uniform(.56, .74), ry * stor))
    # Några riktigt stora block, så att det inte ser murat ut
    for _ in range(varv // 2):
        t = r.uniform(.12, .62)
        stenar.append((x + r.uniform(.7, 1) * r.choice((bredd(t, -1) * .8, bredd(t, 1) * .74)), y - t * h, b * r.uniform(.10, .135), h / varv * r.uniform(1.25, 1.5)))
    for px, py, rx, ry in sorted(stenar, key=lambda q: q[1] + q[3] * .5):
        N.sten(c, px, py, rx, ry, r.choice((*N.STENFARG, "#a39a8a", "#8c8a86")), 1.6, mossa=.35)
    for px, py, rx, ry in r.sample(stenar, min(12, len(stenar))):
        tuft(c, px + r.uniform(-.6, .6) * rx, py - ry * .5, r.uniform(10, 18) * h / 400 + 3, ("#9a7f94", "#6f8340", "#8a6f86", "#7d9149"), n=7, width=2)
    # Hällen överst
    hy, hb = y - h * .95, b * .15
    fram = [(x - hb, hy + h * .012), (x - hb * .4, hy + h * .03), (x + hb * .4, hy + h * .026), (x + hb, hy + h * .008)]
    bak = [(x + hb * .86, hy - h * .026), (x, hy - h * .034), (x - hb * .88, hy - h * .024)]
    ner = [(x + hb * .92, hy + h * .07), (x + hb * .3, hy + h * .094), (x - hb * .4, hy + h * .096), (x - hb * .94, hy + h * .072)]
    N.yta(c, [*fram, *ner], "#8d8a88", .5, 1)
    N.yta(c, [*fram, *bak], "#b7b1a6", .4, .9)
    c.ink([*fram, *bak], closed=True, width=1.3)
    c.ink([fram[-1], *ner, fram[0]], width=1.8)
    return x, hy


def _havresack(c, x, y, s=1.0) -> None:
    """En säck havre med axen stickande upp."""
    for i in range(9):
        u = i - 4
        tx, ty = x + u * 10 * s, y - (150 - abs(u) * 5) * s
        c.ink([(x + u * 3 * s, y - 84 * s), (x + u * 5 * s, y - 116 * s), (tx, ty)], width=1.6, color="#a98a3c")
        for k in range(5):
            c.form(oval(tx - u * k * 1.3 * s + ((k % 2) * 6 - 3) * s, ty + k * 7 * s, 2.6 * s, 4.8 * s), "halmgult", .8, skugga=None)
    c.form([(x - 30 * s, y - 2 * s), (x - 36 * s, y - 30 * s), (x - 28 * s, y - 62 * s), (x - 15 * s, y - 80 * s), (x - 22 * s, y - 94 * s), (x, y - 90 * s), (x + 22 * s, y - 94 * s), (x + 15 * s, y - 80 * s), (x + 30 * s, y - 60 * s), (x + 37 * s, y - 28 * s), (x + 31 * s, y - 2 * s), (x, y + 2 * s)], "#cbb27c", 1.8, skugga=(-6, -4))
    c.ink([(x - 16 * s, y - 80 * s), (x, y - 77 * s), (x + 16 * s, y - 80 * s)], width=4 * s, color="#8a6f45", taper=False)
    for q in ([(-9, -74), (-14, -52), (-13, -34)], [(6, -74), (10, -50), (7, -30)], [(-22, -16), (-10, -10), (4, -12)]):
        c.ink([(x + a * s, y + d * s) for a, d in q], width=1, opacity=.5)


def stenbacken_fore(s):
    """
    Stenbacken, och en gubbe på var sida. Holger mäter åt sin havre, med Major i andra änden av måttbandet. Torpets
    folk har redan börjat: en hänger i spettet för att få loss en sten. Uppe på högsta hällen, vid en liten krokig
    tall, sover Sixten.
    """
    with s.duk() as c:
        N.himmel(c, ["#93b9c6", "#c4dbd6", "#e9e6c8"], 320)
        N.moln(c, 210, 84, 1.3)
        N.moln(c, 1060, 100, 1.1)
        N.bryn(c, lambda x: 268 - 10 * math.sin(x / 230))
        N.angsmark(c, lambda x: 270 - 8 * math.sin(x / 260 + 2), "#b9c07c", 440, 60)
    s.hus_bort("stugan_torpet", 104, 316, 150, rok=.4)
    s.hus_bort("mangardsbyggnaden_storgarden", 1186, 300, 124)
    with s.duk() as c:
        N.angsmark(c, lambda x: 376 - 14 * math.exp(-((x - 640) / 300) ** 2), "ang", H, 230)
    with s.duk() as c:
        hx, hy = _berget(c, 660, 568, 600, 400)
        T.tall(c, hx + 56, hy, 74)
    s.djur("sixten_sover", hx - 26, hy + 5, 1.45, "vila", kontakt=30, skugga=(0, 0, 0))
    # Holger mäter, och Major håller i andra änden
    h = s.folk("s_gubben", 1088, 580, 2.0, pose(kropp=12, huvud=2, F=(.80, .28), B=(-.2, .72), brett=12, kna=4), verktyg=F.mattband, spegel=True, humor="arg")
    s.djur("major", 822, 580, 1.75, "vila", 0)
    with s.duk(1.0) as c:
        x1, y1 = h("verktyg", 0, 9)
        band = [(921, 494), (x1 - (x1 - 921) * .62, y1 + (494 - y1) * .74), (x1 - (x1 - 921) * .26, y1 + (494 - y1) * .36), (x1, y1)]
        c.ink(band, width=6, color="blck", taper=False, amp=.4)
        c.ink(band, width=3.8, color="#e3b62f", taper=False, amp=.4)
        # Havren är redan på plats
        T.markskugga(c, 1174, 1244, 600)
        _havresack(c, 1208, 600, .98)
    # Torpets lag. Spettet sitter i en springa, och den lättaste hänger i änden på det.
    a, b = (512, 334), (366, 290)
    k = 1.42
    grepp = [(414, 304), (392, 297)]
    s.folk("t_barare", 402, 302 + 80 * k, k, _hanger, verktyg="", byt=LAG, F_vid=grepp[0], B_vid=grepp[1], skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.0) as c:
        c.form(stav(a, b, 7, 6), "#6d7078", 1.4, skugga=(-1, 0))
    for q in grepp[::-1]:
        s.grepp(*q, k, vrid=66, hud="#ecc49a")
    s.folk("t_stenrojare", 372, 586, 1.75, "hugga", 5)
    s.folk("t_gubben", 226, 580, 1.95, pose(kropp=-2, huvud=-10, F=(.97, -.14), B=(-.20, .74), brett=9), verktyg="", andra="")
    # Skottkärran med de första stenarna
    kx, ky = 232, 622
    hand = (kx - 126, ky - 47)
    with s.duk(1.0) as c:
        T.markskugga(c, 140, 250, 622)
        T.skottkarra(c, kx, ky, 1.0)
    s.folk("t_vedhuggare", 78, 622, 1.7, pose(gar=.2, kropp=10, huvud=-6), F_vid=hand, B_vid=(hand[0] - 6, hand[1] - 3), verktyg="", byt=LAG)
    s.grepp(*hand, 1.7, vrid=70, hud="#ecc49a")
    with s.duk() as c:
        N.tuvor(c, 610, 690, 46, (12, 24))
        N.blommor(c, 610, 700, 44)
        N.marktuft(c, 714)
    return {"ljus": "dag"}


def _hanger(p, t):
    """Hänger i händerna och sprattlar med benen."""
    p.vrid("benF_o", -30)
    p.vrid("benF_u", 46)
    p.vrid("benB_o", 14)
    p.vrid("benB_u", 34)
    p.vrid("kropp", 5)
    p.vrid("huvud", -8)


def stenbacken_efter(s):
    """
    Samma kväll. Backen är borta. Holger står kvar mitt på den tomma marken med måttbandet, och Major nosar i ett hål.
    På Torpet ligger en stenhög som ser bekant ut: tallen står på den, och Sixten sover i samma ställning på samma häll.
    """
    with s.duk() as c:
        N.himmel(c, ["#86a9b4", "#d3cfb2", "#f1cb90", "#f2b578"], 360)
        N.slojor(c, 820, 110, 420)
        N.slojor(c, 300, 60, 240)
        N.bryn(c, lambda x: 302 - 10 * math.sin(x / 230), farger=("#93998a", "#6c7f66"))
        N.angsmark(c, lambda x: 304 - 8 * math.sin(x / 260 + 2), "#b5b56e", 460, 60)
    s.hus_bort("mangardsbyggnaden_storgarden", 1186, 330, 124, dis=.10, disfarg="#f0cf9c")
    s.hus_bort("stugan_torpet", 104, 344, 172, dis=.04, disfarg="#f0cf9c")
    with s.duk() as c:
        N.angsmark(c, lambda x: 392 - 5 * math.sin(x / 200), "ang", H, 200)
        # Där backen låg: bar jord med hjulspår åt vänster
        plan = [(560, 470), (700, 440), (900, 430), (1100, 440), (1210, 476), (1190, 540), (1060, 588), (820, 600), (620, 580), (540, 526)]
        N.yta(c, plan, "#b59468", 1.6, 1.2)
        c.glaze([(640, 500), (860, 470), (1100, 500), (1000, 556), (760, 566)], "#8f7048", .4, 9)
        r = c.rng
        for dy in (0, 26):
            c.ink([(700, 520 + dy), (540, 516 + dy), (430, 508 + dy), (330, 500 + dy)], width=6, color="#a98a5e", opacity=.75, amp=2)
        for _ in range(26):
            x, y = r.uniform(580, 1160), r.uniform(460, 580)
            N.sten(c, x, y, r.uniform(3, 9), r.uniform(2, 6), r.choice(N.STENFARG), 1.0)
        for _ in range(30):
            x, y = r.uniform(570, 1180), r.uniform(456, 586)
            c.ink([(x, y), (x + r.uniform(8, 22), y + r.uniform(-3, 3))], width=1.4, color="#7a5c3a", opacity=.6)
        # Hålet
        N.yta(c, oval(960, 562, 46, 13), "#5d452f", .8)
        c.ink(oval(960, 562, 46, 13), closed=True, width=1.4, opacity=.7)
    s.hus("boden_torpet", 384, 432, 176, dis=.03)
    with s.duk() as c:
        # Stenhögen på Torpet, likadan men mindre
        hx, hy = _berget(c, 166, 566, 330, 196, varv=6)
        T.tall(c, hx + 32, hy, 76)
    s.djur("sixten_sover", hx - 12, hy + 3, 1.0, "vila", kontakt=20, skugga=(0, 0, 0))
    # Pysslingarna framför den, som om ingenting
    s.folk("t_stenrojare", 372, 596, 1.6, pose(kropp=-6, huvud=-16, F=(-.35, .72), B=(-.3, .76)), verktyg="", humor="glad")
    s.folk("t_barare", 462, 588, 1.6, pose(kropp=-4, huvud=-12, F=(-.3, .74), B=(-.28, .78)), verktyg="", byt=LAG)
    # Holger och Major
    h = s.folk("s_gubben", 806, 560, 2.0, pose(kropp=8, huvud=14, F=(.20, .92), B=(-.12, .92), brett=6), verktyg=F.mattband, spegel=True, humor="ledsen")
    with s.duk(1.0) as c:
        x1, y1 = h("verktyg", 0, 9)
        p = [(x1, y1), (x1 - 4, y1 + 40), (x1 - 2, 540), (x1 - 34, 566), (x1 - 84, 572), (x1 - 116, 562)]
        c.ink(p, width=5.4, color="blck", taper=False, amp=.5)
        c.ink(p, width=3.4, color="#e3b62f", taper=False, amp=.5)
    s.djur("major_nosar", 1074, 562, 1.7, "vila", spegel=True)
    with s.duk() as c:
        N.tuvor(c, 610, 690, 46, (12, 24))
        N.blommor(c, 612, 700, 30)
        N.marktuft(c, 714)
    return {"ljus": "kvall"}


def skrothogen_fore(s):
    """
    Lanthandeln, en lördag. Holger har köpt varje verktyg i affären och Major drar resten. På väggen är det bara
    målade skuggor kvar efter dem. Holger har stannat till vid brevlådan med gafflar och räfsor på axeln, och ur
    västfickan sticker ett kuvert.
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
    # Major med kärran
    s.djur("major", 716, 612, 1.9, _drar, 0, spegel=True)
    for rita, x, y, sk, v in ((A.rafsa, 868, 516, 1.5, 66), (A.spade, 880, 536, 1.4, 252), (A.lie, 852, 536, 1.35, 78), (A.hacka, 880, 548, 1.5, 58)):
        s.sak(rita, x, y, sk, vrid=v)
    with s.duk(1.0) as c:
        T.markskugga(c, 806, 916, 612)
        _dragkarra(c, 860, 612)
    # Holger: verktygen ligger på den bortre axeln och handen håller ihop skaften framför bröstet
    hand = (452, 440)
    for rita, sk, v, u in ((A.hogaffel, 1.62, 47, 10), (A.rafsa, 1.55, 55, 22), (A.slagga, 2.3, 41, 30)):
        w = math.radians(v)
        d = 42 * sk - u if rita is not A.slagga else 20 * sk - u + 6
        s.sak(rita, hand[0] + d * math.sin(w), hand[1] - d * math.cos(w), sk, vrid=v)
    h = s.folk("s_gubben", 520, 620, 2.12, pose(kropp=4, huvud=-2, F=(-.10, .93), gar=.16), verktyg="", B_vid=hand, spegel=True)
    s.grepp(*hand, 1.9, vrid=-40, spegel=True)
    x, y = h("verktyg")
    s.sak(A.bagsag, x - 2, y + 22, 1.5, vrid=-8, spegel=True)
    s.grepp(x, y, 2.0, vrid=8, spegel=True)
    x, y = h("kropp", 13, -20)
    s.sak(F.kuvert, x, y - 12, 1.15, vrid=-12)
    with s.duk(1.0) as c:
        # Västfickan framför kuvertet
        c.form([(x - 18, y - 6), (x + 17, y - 9), (x + 17, y + 13), (x + 2, y + 17), (x - 16, y + 14)], "#7a5a3a", 1.4, skugga=None)
        c.line((x - 17, y - 1), (x + 17, y - 4), 1, opacity=.6)
        # Brevlådan på väggen
        c.form([(296, 252), (352, 252), (352, 330), (296, 330)], "#e3b62f", 1.8, skugga=(-5, -3))
        c.form([(292, 244), (356, 244), (352, 254), (296, 254)], "#c98f1e", 1.5, skugga=None)
        c.line((304, 268), (344, 268), 4)
        c.form(oval(324, 298, 12, 10), "#48688f", 1.2, skugga=None)
        c.ink([(316, 296), (324, 303), (332, 296)], width=1.6, color="#fbf6e6")
    # Algot har kommit in och ser på den tomma tavlan
    s.folk("t_gubben", 128, 626, 2.08, pose(kropp=2, huvud=-16, F=(.36, .48), B=(.30, .60), brett=8), verktyg="", humor="ledsen")
    with s.duk(1.0) as c:
        T.fotogenlampa(c, 690, -34, 1.0)
        # Silltunnan, med en kund
        T.tunna(c, 268, 640, 104, 88, "bak")
    s.folk("t_barare_4", 268, 604, 1.5, "vila_fri", 0, vy="fram", verktyg="", byt=LAG, skugga=(0, 0, 0), kontakt=0)
    with s.duk(1.0) as c:
        T.tunna(c, 268, 640, 104, 88, "fram")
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
    """Hundkärran: lådan, skaklarna fram till selen, och hjulen utanpå."""
    c.ink([(x - 60, y - 34), (x - 120, y - 62), (x - 190, y - 74)], width=5, color="blck", taper=False)
    c.ink([(x - 60, y - 34), (x - 120, y - 62), (x - 190, y - 74)], width=3, color="#a37a48", taper=False)
    c.form([(x - 66, y - 52), (x + 66, y - 52), (x + 54, y - 18), (x - 54, y - 18)], "#a37a48", 1.7, skugga=(-4, -3))
    c.line((x - 62, y - 35), (x + 61, y - 35), 1, opacity=.5)
    for hx in (x - 32, x + 34):
        c.ink(oval(hx, y - 17, 16, 16), closed=True, width=6, color="#3b3027")
        for a in (.3, 1.35, 2.4):
            c.line((hx - 14 * math.cos(a), y - 17 - 14 * math.sin(a)), (hx + 14 * math.cos(a), y - 17 + 14 * math.sin(a)), 2.4, "#8a6f4c")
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
    s.hus("smedjan_torpet", 190, 452, 277, dis=.02, rok=.7)
    with s.duk() as c:
        N.angsmark(c, lambda x: 430 - 6 * math.sin(x / 190), "#8f9a56", H, 220)
        N.lavering(c, [(60, 470), (420, 440), (900, 460), (1100, 540), (800, 620), (240, 610)], "#a88a60", .7, 3, rund=True)
    # Skrothögen till höger
    for namn, x, y, sk in (("skrothog_2", 1262, 470, 1.6), ("skrothog_0", 1160, 486, 1.7), ("skrothog_3", 1236, 528, 1.7), ("skrothog_1", 1130, 520, 1.4), ("cykel", 1176, 566, 1.4), ("vagnshjul", 1246, 596, 1.4), ("stovel", 1096, 574, 1.3)):
        s.sprite(namn, x, y, sk)
    # Ässjan, och smeden vid bälgen
    with s.duk(1.05) as c:
        T.assja(c, 384, 536, 582, 92)
        T.markskugga(c, 640, 728, 594)
        T.stad(c, 690, 592, 1.25)
        # Gnistor
        for _ in range(38):
            a, d = c.rng.uniform(math.pi * 1.02, math.pi * 1.98), c.rng.uniform(16, 96)
            x, y = 694 + d * math.cos(a), 500 + d * .8 * math.sin(a)
            c.line((x, y), (x + 7 * math.cos(a), y + 7 * math.sin(a)), 2, c.rng.choice(("#ffe39a", "#f7b04a")))
    with s.duk(1.0) as c:
        T.markskugga(c, 306, 372, 596)
        for x in (316, 358):
            c.form(stav((x, 552), (x + (-5 if x < 330 else 3), 596), 8), "#94765a", 1.4, skugga=None)
        T.balg(c, (396, 514), (308, 508, 560), 1.0)
    hand = (278, 506)
    s.folk("t_smed", 218, 604, 1.75, pose(kropp=10, huvud=-4, brett=12, kna=5), F_vid=hand, B_vid=(hand[0] - 3, hand[1] - 1), verktyg="")
    s.grepp(*hand, 1.75, vrid=0, hud="#ecc49a")
    # Algot håller järnet med tången och slår
    h = s.folk("t_gubben", 584, 594, 2.0, pose(kropp=10, huvud=10, F=(.72, -.70), brett=13, kna=5, verktyg=38), verktyg="hammare", B_vid=(640, 470))
    x, y = h("andra")
    with s.duk(1.0) as c:
        for d in (-2.4, 2.4):
            c.ink([(x - 14, y - 9 + d * 1.6), (x + 12, y + 8 + d), (x + 24, y + 17 - d * .6), (674, 503 - d * 1.4)], width=5, color="blck", taper=False, amp=.3)
        for d in (-2.4, 2.4):
            c.ink([(x - 14, y - 9 + d * 1.6), (x + 12, y + 8 + d), (x + 24, y + 17 - d * .6), (674, 503 - d * 1.4)], width=3, color="#6d7078", taper=False, amp=.3)
    s.grepp(x, y, 1.95, vrid=32)
    # Verktygen på rad mot en bom
    with s.duk(1.0) as c:
        for x in (846, 1040):
            c.form(stav((x, 590), (x - 2, 496), 9), "#94765a", 1.4, skugga=(-2, 0))
        c.glaze([(836, 588), (1052, 588), (1070, 598), (850, 598)], "#33351f", .35, 5)
        c.form(stav((832, 504), (1054, 500), 9), "#a98a5e", 1.4, skugga=None)
    for rita, x, sk, v in ((A.spade, 868, 1.6, 4), (A.rafsa, 912, 1.3, -3), (A.yxa, 952, 1.5, 3), (A.hogaffel, 988, 1.3, 3), (A.slagga, 1026, 1.4, -4)):
        s.sak(rita, x, 530, sk, vrid=v)
    # Det sjätte
    s.sak(F.konstigt_verktyg, 936, 624, 1.15, vrid=82)
    s.djur("sixten_stor", 790, 632, 1.6, "stirra", 0)
    with s.duk() as c:
        N.tuvor(c, 630, 700, 40, (12, 24), ("#5f7639", "#4e6330", "#6b7a40"))
        N.marktuft(c, 714, farger=("#4e6330", "#5f7639", "#3f5230"))
    return {"ljus": "skymning", "lampor": [(460, 478, 470, .95, "#ffc277"), (694, 500, 330, .8, "#ffd08a"), (190, 380, 160, .6, "#ffd38a")]}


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
    s.hus_bort("stugan_torpet", 116, 330, 186, rok=.45)
    s.hus_bort("mangardsbyggnaden_storgarden", 1174, 318, 156, rok=.4)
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
    h = s.folk("t_gubben", 384, 588, 2.1, pose(kropp=8, huvud=-8, F=(.90, -.02), B=(.28, .86), brett=9), verktyg="", andra="baerhink")
    x, y = h("verktyg")
    s.sak(_hallonbar, x + 9, y - 4, 1.5)
    s.grepp(x, y, 2.05, vrid=74, bort=True)
    # Kuvertet hålls bakom ryggen: handen är framför det
    h = s.folk("s_gubben", 940, 592, 2.12, pose(kropp=14, huvud=6, F=(.90, .06), B=(-.40, .52), Bb=-1, brett=11, kna=3), knutna="F", verktyg="", andra="", spegel=True, humor="arg")
    x, y = h("verktyg")
    s.sak(F.pekhand(), x, y, 1.95, spegel=True, vrid=12)
    x, y = h("andra")
    s.sak(F.kuvert, x + 8, y + 10, 1.9, vrid=10)
    s.grepp(x, y, 2.0, vrid=30)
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


def gassen_efter(s, vakten=True):
    """
    Kvällen den 16 juli. Gässen går hem i oordning. Hönshuset står, hönorna tittar ut, och på taket sitter Sixten
    med förband om svansen. Algot serverar kaffe. Vid grinden bortom ängen väntar Holger med en filt.
    Tidningens foto (tidning.py) är samma kväll utan vakten: där syns bara Storgården, och då såg han ut att höra dit.
    """
    with s.duk() as c:
        N.himmel(c, ["#7fa2b0", "#cfd0b6", "#f3cd92", "#f2b27a"], 350)
        N.slojor(c, 420, 80, 420)
        N.slojor(c, 1020, 130, 300)
        N.bryn(c, lambda x: 284 - 10 * math.sin(x / 250 + 1), farger=("#93998a", "#6c7f66"))
        N.angsmark(c, lambda x: 286 - 8 * math.sin(x / 260), "#b5b56e", 440, 60)
    s.hus_bort("mangardsbyggnaden_storgarden", 1178, 300, 138, dis=.10, disfarg="#f0cf9c")
    with s.duk() as c:
        N.vag(c, [(1130, 318), (1060, 340), (930, 372), (760, 430), (640, 500), (560, 580)], [(1160, 322), (1110, 350), (1010, 388), (880, 454), (800, 530), (760, 620)], hjulspar=False)
        N.gardsgard(c, (884, 350), (1052, 322), 32, 28, tat=.5)
        N.gardsgard(c, (1180, 330), (1310, 344), 28, 30, tat=.5)
    s.folk("s_gubben", 1074, 372, .74, pose(kropp=8, huvud=6, F=(.80, .12), B=(.86, .06)), verktyg=_filt, spegel=True)
    s.djur("major_nosar", 1158, 384, .66, "vila", spegel=True)
    for x, y, sk, b, ror in ((1000, 392, .62, 1, "ga"), (956, 404, .70, 4, "ga"), (890, 420, .80, 2, "spring"), (930, 440, .86, 6, "ga"), (812, 462, 1.0, 3, "ga")):
        s.djur("gas", x, y, sk, ror if ror in _gasror() else "ga", b)
    s.djur("gas", 764, 508, 1.2, "ga", 5)
    s.djur("gas", 900, 548, 1.3, "ga", 1, spegel=True)
    s.hus("honshuset_torpet", 210, 520, 307, dis=.0)
    with s.duk() as c:
        N.angsmark(c, [(-20, 516), (300, 520), (480, 530), (600, 580), (760, 640), (1000, 652), (W + 20, 640)], "ang", H, 180)
        r = c.rng
        for _ in range(40):
            x, y = r.uniform(480, 1000), r.uniform(430, 640)
            fj = r.uniform(5, 10)
            rot = r.uniform(0, 6)
            N.flat(c, N.leaf((x, y), (x + fj * 1.6 * math.cos(rot), y + fj * math.sin(rot)), fj * .6), "#fbf6ea")
            c.ink([(x, y), (x + fj * 1.6 * math.cos(rot), y + fj * math.sin(rot))], width=.7, opacity=.5)
    with s.duk(.8) as c:
        c.glaze(oval(213, 287, 36, 4), "#2f3020", .5, 3)
    s.djur("sixten_forband", 212, 291, 1.15, "stirra", 0, skugga=(0, 0, 0), kontakt=0)
    # En höna i gluggen och en på väg ner för stegen
    s.djur("hona", 160, 426, .75, "vila", 2, skugga=(0, 0, 0), kontakt=0)
    s.djur("hona_brun", 206, 484, .95, "ata", 3)
    s.djur("hona", 96, 590, 1.3, "vila", 5)
    s.djur("hona_brun", 40, 604, 1.3, "vila", 9)
    # Vakten med räfsorna
    if vakten:
        s.folk("t_rafsbrigaden", 676, 598, 1.75, "vila_vapen", 3, humor="glad")
    s.folk("t_gubben", 276, 612, 2.0, pose(kropp=-4, huvud=-4, F=(.44, -.14), B=(.12, .66), brett=9), verktyg="kopp")
    s.folk("t_kaffedrangen", 452, 596, 1.75, pose(kropp=6, huvud=2, F=(.90, .30), B=(.62, .50)), verktyg="kopp")
    s.folk("t_rafsbrigaden", 566, 604, 1.8, "sitta", 4, humor="glad", verktyg="")
    s.sak(_rafsan, 568, 628, 1.2, vrid=87)
    with s.duk(1.0) as c:
        N.tuvor(c, 636, 700, 36, (12, 24))
        N.blommor(c, 640, 700, 30)
        N.marktuft(c, 714)
    return {"ljus": "kvall", "lampor": [(210, 430, 200, .4, "#ffd894")]}


def _gasror():
    from animals import djur
    return djur.RIGG.rorelser[djur.RIGG.figurer["gas"].skelett]


def _rafsan(c):
    from people import attribut as A
    A.rafsa(c)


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
