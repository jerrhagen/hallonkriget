"""Juli och den första augusti: det blir krig. Uppdrag 3 till 6."""
from __future__ import annotations

import math

from berattelse import figurer as F
from berattelse import natur as N
from berattelse import ting as T
from berattelse.scen import H, W, pose
from goods.pensel import blanda, ljus, mork, oval, stav
from svglib import ellipse_points
from terrain.rit import flat, group_wash, tuft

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
        # Tallen på krönet
        N.lavering(c, [(600, 180), (640, 164), (660, 186)], "mossgront", .6)
        c.form([(664, 190), (668, 160), (656, 128), (670, 100), (676, 101), (664, 130), (676, 160), (676, 190)], "#9a6b48", 1.5, skugga=(-2, 0))
        for x, y, rx, ry in ((664, 92, 42, 15), (636, 112, 28, 10), (696, 112, 32, 12), (672, 74, 26, 10)):
            c.wash(oval(x, y, rx, ry), "#54704a", wet=1.0, solid=True)
            for k in range(26):
                a = c.rng.uniform(math.pi, math.tau)
                px, py = x + rx * c.rng.uniform(-.9, .9), y + ry * c.rng.uniform(-.5, .6)
                c.line((px, py), (px + 8 * math.cos(a), py + 8 * math.sin(a)), 1.1, opacity=.6)
    s.djur("sixten_sover", 588, 196, 1.45, "vila", kontakt=0, skugga=(0, 0, 0))
    # Holger mäter
    with s.duk(1.0) as c:
        c.ink([(1010, 452), (960, 470), (900, 478), (858, 472)], width=5.4, color="blck", taper=False, amp=.5)
        c.ink([(1010, 452), (960, 470), (900, 478), (858, 472)], width=3.4, color="#e3b62f", taper=False, amp=.5)
        for i in range(11):
            x = 868 + i * 13
            y = 474 + 5 * math.sin((x - 858) / 150 * math.pi) - (x - 900) * .12 * (x > 920)
            c.line((x, y - 2), (x, y + 2), 1)
    s.folk("s_gubben", 1078, 580, 2.0, pose(kropp=12, huvud=2, F=(.80, .28), B=(-.2, .72), brett=12, kna=4), verktyg=F.mattband, spegel=True, humor="arg")
    s.djur("major", 910, 572, 1.75, "vila", 0, spegel=True)
    with s.duk(1.0) as c:
        # Havren är redan på plats: en säck med ax
        c.form([(1186, 588), (1180, 530), (1192, 510), (1232, 508), (1246, 530), (1244, 588)], "#cbb27c", 1.8, skugga=(-5, -3))
        c.ink([(1190, 514), (1234, 512)], width=4, color="#8a6f45", taper=False)
        for i in range(7):
            x = 1196 + i * 6
            c.ink([(x, 512), (x + (i - 3) * 2, 486)], width=1.4, color="#b59a4a")
            for k in range(4):
                c.dot(x + (i - 3) * 2 + (k % 2) * 3 - 1.5, 486 + k * 4, 2, "halmgult", 1)
    # Torpets lag
    s.folk("t_gubben", 218, 590, 1.95, pose(kropp=2, huvud=-14, F=(.18, .66), B=(.55, -.62), brett=8), verktyg="", andra="")
    s.folk("t_stenrojare", 356, 582, 1.75, "hugga", 5)
    s.folk("t_vedhuggare", 98, 602, 1.7, pose(gar=.2, kropp=10, F=(.8, .42), B=(.8, .36)), verktyg="", byt=LAG)
    with s.duk(1.0) as c:
        # Spettet som någon satt fast i en springa, och en hatt på det
        c.form(stav((452, 540), (424, 372), 7, 5), "#6d7078", 1.4, skugga=(-1, 0))
    s.folk("t_barare", 430, 396, 1.4, _hanger, verktyg="", byt=LAG, skugga=(0, 0, 0), kontakt=0)
    s.sprite("karra", 160, 616, 1.4)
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
        c.form([(192, 380), (195, 356), (186, 330), (197, 306), (203, 307), (193, 332), (203, 356), (203, 380)], "#9a6b48", 1.4, skugga=(-2, 0))
        for x, y, rx, ry in ((192, 300, 34, 12), (170, 316, 22, 8), (218, 316, 26, 10), (198, 285, 21, 8)):
            c.wash(oval(x, y, rx, ry), "#54704a", wet=1.0, solid=True)
            for k in range(20):
                a = c.rng.uniform(math.pi, math.tau)
                px, py = x + rx * c.rng.uniform(-.9, .9), y + ry * c.rng.uniform(-.5, .6)
                c.line((px, py), (px + 7 * math.cos(a), py + 7 * math.sin(a)), 1.1, opacity=.6)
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


SCENER = {
    "stenbacken_fore": {"rita": stenbacken_fore, "fro": 205},
    "stenbacken_efter": {"rita": stenbacken_efter, "fro": 206, "skugga": (.9, .10, .30)},
}
