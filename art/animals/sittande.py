"""
Sixten och Major när de sitter, i de stora bilderna: bilden när spelet startar, slutscenen och kampanjens bilderbok.

I spelets storlek räcker det med få och enkla delar (sixten_major.py, och Majors "sitta" i djur.py). I en bild som fyller
skärmen syns varje skarv. Därför är kroppen här en enda form ihop med frambenet, låret ligger på den utan egen kontur
bakåt, och tassarna står platt på marken. Huvudena är spelets egna, så att det är samma katt och samma hund.

    samla()      lägger till figurerna i djurens rigg, för den som själv ställer tillbaka den (scen.py)
    inlagda()    detsamma så länge ett block varar (startbild.py, slutscen.py)

    sixten_stor   vila (ser rakt fram), stirra (huvudet lågt och fram), upp (tittar uppåt)
    major_stor    vila, sank (huvudet lågt), upp
    major_nosar   står med nosen i marken
    sixten_hanger  samma, med svansen ner för kanten av det han sitter på
    sixten_forband  samma, med förband om svansen
    sixten_pa_stang  sover hängande över en stång
"""
from __future__ import annotations

import math
from contextlib import contextmanager

from people.docka import Rorelse
from people.dockstil import Duk, mjuk, morkare, oval
from animals.sixten_major import BRUN, GRA, MORK, RAND, VIT, _rand, flyttad

GRA_BORT = morkare("#9a958b", 0.20)      # benen på andra sidan
BRUN_BORT = morkare("#9a6a3e", 0.22)


def _avsmalnande(linje, bredder) -> tuple[list, list]:
    """En form runt en mittlinje, med bredden i varje punkt. Ger formen och den tätt samplade mittlinjen."""
    mitt = mjuk(linje, closed=False, step=1.6)
    n = len(mitt) - 1
    v, h = [], []
    for i, (x, y) in enumerate(mitt):
        a, b = mitt[max(0, i - 1)], mitt[min(n, i + 1)]
        ln = math.hypot(b[0] - a[0], b[1] - a[1]) or 1
        nx, ny = -(b[1] - a[1]) / ln, (b[0] - a[0]) / ln
        t = i / n * (len(bredder) - 1)
        k = min(int(t), len(bredder) - 2)
        w = (bredder[k] + (bredder[k + 1] - bredder[k]) * (t - k)) / 2
        v.append((x + nx * w, y + ny * w))
        h.append((x - nx * w, y - ny * w))
    x, y = mitt[-1]
    dx, dy = mitt[-1][0] - mitt[-2][0], mitt[-1][1] - mitt[-2][1]
    ln = math.hypot(dx, dy) or 1
    spets = (x + dx / ln * bredder[-1] * .5, y + dy / ln * bredder[-1] * .5)
    return [*v[::3], spets, *h[::-3]], mitt


def _svans(c: Duk, linje, bredder, farg, ringar=(), ringfarg=RAND) -> None:
    """En svans som är tjockast på mitten, med ringar tvärs över."""
    form, mitt = _avsmalnande(linje, bredder)
    q = c.form(form, farg, 1.4, skugga=.2)
    with c.klipp(q):
        for t in ringar:
            i = max(1, min(len(mitt) - 2, round(t * (len(mitt) - 1))))
            (ax, ay), (x, y), (bx, by) = mitt[i - 1], mitt[i], mitt[i + 1]
            ln = math.hypot(bx - ax, by - ay) or 1
            dx, dy = (bx - ax) / ln, (by - ay) / ln
            c.strek([(x - dy * 5, y + dx * 5), (x + dx * 1.1, y + dy * 1.1), (x + dy * 5, y - dx * 5)], 2.5, ringfarg, .9, spets=False)


def _tar(c: Duk, x: float, y: float = 0) -> None:
    """Två korta streck mellan tårna. x är tassens framkant."""
    for dx in (3.0, 5.6):
        c.strek([(x - dx, y - 3.3), (x - dx + .5, y - .7)], .8, opacity=.75)


# --- Sixten ---------------------------------------------------------------

LIGGER = [(-19, -6), (-29, -3.2), (-39, -3.6), (-46, -8), (-45.5, -15), (-40, -17.5)]
HANGER = [(-18, -4.5), (-26, -3), (-31.5, 3), (-32, 12), (-29, 20), (-29.5, 27), (-35, 29.5)]


def _katt(huvud):
    def bortre(c):
        c.form([(12, -30), (20, -31), (22.5, -18), (22, -7), (27, -4), (28, -1.4), (27, 0, 1), (17, 0, 1), (16.4, -8), (14, -18)], GRA_BORT, 1.3, skugga=.2)
        q = mjuk([(16.4, -8), (22, -8.6), (27.4, -4), (28, -1.4), (27, 0, 1), (17, 0, 1)])
        c.yta(q, morkare("#efe8da", .12))
        c.kontur(q, 1.1, utom=lambda x, y: y < -6)
        _tar(c, 27)

    def kropp(c):
        pts = [(5, -56), (-4, -49), (-12, -39), (-19, -27), (-24, -14), (-24.5, -4), (-20, 0), (-6, .4), (3, -1.6), (7.6, -8), (9.6, -16), (11.2, -8), (11, 0, 1), (20.4, 0, 1),
               (21.6, -1.8), (20, -4.6), (17.2, -6.6), (17.2, -15), (19.6, -25), (22, -36), (21, -47), (14, -56)]

        def paels(d, _):
            for s in ([(-13, -44), (-7, -36), (-5, -29)], [(-20, -33), (-13, -27), (-10, -21)], [(-3, -53), (1, -46), (3, -39)]):
                d.strek(list(s), 3.0, RAND, .9)
            # Bröstet och tassen går över i vitt utan kant
            d.yta(mjuk([(14, -50), (25, -50), (26, -32), (20, -20), (15.4, -26), (13.6, -38)]), VIT)
            d.yta(mjuk([(9, -9.4), (12.4, -10.8), (15, -9), (18.6, -10.6), (24, -6), (24, 2), (9, 2)]), VIT)
            for y, k in ((-16.6, 0), (-21.6, .6)):
                d.strek([(9 + k, y - .6), (12.4, y + 1), (15.4, y + .2)], 2.0, RAND, .85)
        c.form(pts, GRA, 1.6, monster=paels, skugga=0)
        # Skuggan ligger på bålen och inte på det vita benet
        c.skugga(mjuk([*pts[:9], (9.6, -14), (13, -19), *pts[15:]]), .2)
        c.strek([(9.4, -16), (8, -22), (8.8, -29)], .9, opacity=.6)
        _tar(c, 20.4)

    def lar(c):
        q = [(-23.4, -7), (-21, -17), (-13, -24.4), (-4, -23), (2.4, -15.6), (4, -7), (1, -3), (-9, .2), (-19, 0)]

        def rander(d, _):
            for s in ([(-13, -25), (-8.4, -19), (-9, -13)], [(-4.6, -24), (-1.4, -17.6), (-2.6, -11.4)], [(-20.6, -18), (-15.4, -14), (-15, -8.6)]):
                d.strek(list(s), 2.6, RAND, .9)
        # Bakåt är låret samma rygg som kroppen: ingen kontur där
        c.form(q, GRA, 1.4, monster=rander, skugga=.16, utom=lambda x, y: x < -13.5 or y > -4 and x < -4)

    def bakfot(c):
        c.form([(-2.6, -5.8, 1), (1, -6), (5.4, -5.4), (9.6, -3.6), (10.2, -1.2), (9.4, 0, 1), (-3.6, 0, 1), (-1.8, -3)], VIT, 1.25, skugga=.12, utom=lambda x, y: x < -1.6)
        c.strek([(-10, -4.4), (-6, -5.6), (-2, -5.8)], 1.1)
        _tar(c, 9.6)

    def svans(c):
        _svans(c, LIGGER, (6.4, 6.8, 7.0, 6.4, 4.4), GRA, (.30, .48, .66, .84))

    return {"kropp": (None, (0, 0), kropp), "bortre": ("kropp", (17, -28), bortre), "lar": ("kropp", (-8, -8), lar), "bakfot": ("kropp", (0, -3), bakfot),
            "svans": ("kropp", (-20, -4), svans), "huvud": ("kropp", (12, -50), flyttad(huvud, -6, -16))}


def svans_hanger(c: Duk) -> None:
    """Svansen ner för kanten, med en krok i änden."""
    _svans(c, HANGER, (6.4, 6.8, 7.0, 6.8, 6.2, 4.4), GRA, (.34, .48, .62, .76, .90))


def svans_forband(c: Duk) -> None:
    """Svansen med förband om den yttersta biten."""
    _svans(c, LIGGER, (6.4, 6.8, 7.0, 6.4, 4.4), GRA, (.30, .48))
    c.band([(-37, -3.6), (-42.6, -5), (-46, -9), (-45.8, -13)], 8.6, "#fbf6e6", 1.2, rund=True)
    for a, b in (((-39.4, -8.4), (-38.6, .6)), ((-43.6, -9.4), (-47.6, -2.6)), ((-42, -11), (-50, -11.6))):
        c.strek([a, b], .8, opacity=.6, spets=False)
    c.strek([(-46, -14), (-52, -18)], 1.8, "#fbf6e6")
    c.strek([(-46, -14), (-49, -21)], 1.8, "#fbf6e6")
    c.strek([(-46, -14), (-52, -18)], .8)
    c.strek([(-46, -14), (-49, -21)], .8)


def _pa_stang(huvud):
    """
    Sover på en stång, som på en gren: magen mot den, ett ben på var sida och svansen rakt ner. y = 0 är stångens
    ovansida, och benen hänger framför den.
    """
    def kropp(c):
        q = c.form([(-29, -5), (-28, -14), (-19, -20.5), (-4, -21), (10, -19), (20, -13), (21, -3), (12, 1.4), (-6, 2.2), (-22, 2)], GRA, 1.6, skugga=.2)
        with c.klipp(q):
            _rand(c, [(-20, -23), (-17, -13)], [(-12, -23), (-9.6, -13)], [(-4, -24), (-2, -13.6)], [(4, -24), (4.6, -13.6)], bredd=3)
        c.ink(q, closed=True, width=1.4, amp=.4)

    def ben(x, y0, langd, bred):
        def rita(c):
            q = c.form([(x - bred, y0), (x - bred * .4, y0 - 8), (x + bred * .6, y0 - 8), (x + bred, y0), (x + 4.4, y0 + 10), (x + 4, langd - 6), (x + 4.6, langd - 1.6), (x + 1, langd + .8), (x - 3.4, langd - .4), (x - 3.6, langd - 6),
                         (x - 4, y0 + 10)], GRA, 1.5, skugga=.14, utom=lambda px, py: py < y0 - 5)
            with c.klipp(q):
                c.yta(mjuk([(x - 6, langd - 9), (x, langd - 10.4), (x + 7, langd - 8.6), (x + 7, langd + 3), (x - 6, langd + 3)]), VIT)
                for y in (y0 + 5, y0 + 10):
                    c.strek([(x - 5.4, y - .6), (x - 1, y + .9), (x + 1.4, y + .2)], 2.2, RAND, .85)
            for dx in (-1.2, 1.4):
                c.strek([(x + dx, langd - 3.4), (x + dx - .1, langd - .2)], .8, opacity=.75)
        return rita

    def svans(c):
        _svans(c, [(-26, -8), (-32, -4), (-34.5, 5), (-33.5, 15), (-35, 24), (-40.5, 28)], (6.0, 6.6, 6.8, 6.6, 6.0, 4.2), GRA, (.32, .47, .62, .77, .90))

    return {"kropp": (None, (0, 0), kropp), "svans": ("kropp", (-26, -8), svans), "bak": ("kropp", (-17, -6), ben(-17, -5, 19, 9)),
            "fram": ("kropp", (11, -4), ben(12, -4, 21, 6.5)), "huvud": ("kropp", (18, -4), flyttad(huvud, 7, -1.5))}


# --- Major ----------------------------------------------------------------


def _majors_huvud(c):
    """Samma huvud som i djur.py, men halsen går ner i bröstet utan kant."""
    c.form([(15, -46), (20, -60), (28, -70), (40, -72), (48, -65), (46, -57), (37, -50), (33, -42), (30, -36), (18, -36)], BRUN, 1.7, utom=lambda x, y: y > -43)
    c.form([(43, -66), (53, -62), (61, -58), (60, -52), (50, -49), (41, -52), (39, -59)], VIT, 1.5, skugga=.14)
    c.form([(56, -62), (62, -61.5), (62.5, -57), (57.5, -57)], "nos", 1.2, skugga=0)
    c.strek([(59, -52.5), (52, -52), (47, -54)], 1.1)
    c.dot(43, -63.5, 2.0)
    c.dot(43.8, -64.3, .6, "#ffffff")
    c.strek([(39, -67), (43, -69), (47, -67)], 2.0, MORK)
    c.form([(27, -70), (34, -71), (35, -60), (31, -49), (24, -50), (23, -60)], MORK, 1.5)
    c.band([(15.6, -46), (20, -42), (27, -40), (34.6, -42)], 4.6, "halsband", 1.1)
    c.form(oval(29, -35.4, 3.6, 3.8), "#e0b84a", 1.1, skugga=0)


def _hund(huvud):
    def bortre(c):
        c.form([(13, -36), (22, -37), (24.4, -22), (23.6, -8), (29.6, -4.6), (31, -1.6), (30, 0, 1), (18, 0, 1), (17.4, -10), (15, -22)], BRUN_BORT, 1.4, skugga=.2)
        q = mjuk([(16.6, -17), (24, -18), (23.6, -8), (29.6, -4.6), (31, -1.6), (30, 0, 1), (18, 0, 1), (17.4, -10)])
        c.yta(q, morkare("#efe8da", .12))
        c.kontur(q, 1.2, utom=lambda x, y: y < -14)
        _tar(c, 30)

    def kropp(c):
        pts = [(6, -64), (-3, -54), (-12, -42), (-21, -28), (-28, -14), (-29, -4), (-24, 0), (-8, .4), (2, -2), (6.6, -10), (8.6, -20), (11, -10), (10.6, 0, 1), (22, 0, 1),
               (23.6, -2.2), (21.6, -5.4), (18.6, -7.6), (18.8, -18), (21.8, -30), (25.4, -42), (25, -55), (18, -64)]

        def paels(d, _):
            d.yta(mjuk([(16, -58), (29, -58), (30, -38), (22, -24), (16.6, -30), (14.6, -44)]), VIT)
            d.yta(mjuk([(7, -17), (11, -20), (15, -17.6), (20.6, -20), (27, -10), (26, 2), (8, 2)]), VIT)
            for a in ([(-9, -44), (-12, -38)], [(-4, -36), (-7, -30)], [(3, -46), (0, -40)], [(5, -34), (3, -28)]):
                d.strek(a, .8, opacity=.4)
        c.form(pts, BRUN, 1.7, monster=paels, skugga=0)
        c.skugga(mjuk([*pts[:9], (8.6, -18), (13, -24), *pts[15:]]), .22)
        c.strek([(8.4, -20), (6.8, -27), (8, -35)], 1.0, opacity=.6)
        _tar(c, 22)

    def lar(c):
        q = [(-28, -8), (-25, -20), (-16, -28.4), (-5, -26.6), (2.6, -17.4), (4, -8), (0, -3), (-10, .2), (-23, 0)]
        c.form(q, BRUN, 1.5, skugga=.18, utom=lambda x, y: x < -16.5 or y > -4 and x < -4)

    def bakfot(c):
        c.form([(-3.2, -6.9, 1), (1, -7), (6.4, -6.2), (11, -4), (11.8, -1.4), (11, 0, 1), (-4.4, 0, 1), (-2.4, -3.4)], VIT, 1.35, skugga=.12, utom=lambda x, y: x < -2.2)
        c.strek([(-11, -5.2), (-7, -6.6), (-2.6, -6.9)], 1.2)
        _tar(c, 11)

    def svans(c):
        _svans(c, [(-23, -7), (-34, -4), (-45, -5), (-54, -11), (-58, -20)], (8.6, 7.6, 6.6, 5.2, 2.6), BRUN)

    return {"kropp": (None, (0, 0), kropp), "bortre": ("kropp", (18, -34), bortre), "lar": ("kropp", (-9, -9), lar), "bakfot": ("kropp", (0, -3), bakfot),
            "svans": ("kropp", (-24, -6), svans), "huvud": ("kropp", (14, -56), flyttad(huvud, -9, -14))}


def _hund_nosar():
    """Står med nosen i marken. Halsen är samma form som ryggen, och huvudet vrids ner i änden på den."""
    def ben(x, bort):
        farg, vit = (BRUN_BORT, morkare("#efe8da", .12)) if bort else (BRUN, VIT)
        bak = x < 0

        def rita(c):
            b = 9 if bak else 6.4
            q = c.form([(x - b, -36), (x + b - 1, -36), (x + 5, -20), (x + 3.6, -8), (x + 8.4, -3.6), (x + 8.8, -1.4), (x + 8, 0, 1), (x - 4.2, 0, 1), (x - 4.2, -8), (x - 5, -20)], farg, 1.5, skugga=.16, utom=lambda px, py: py < -30)
            with c.klipp(q):
                c.yta(mjuk([(x - 9, -17), (x - 1, -19), (x + 9, -17), (x + 12, 2), (x - 9, 2)]), vit)
            c.kontur(q, 1.4, utom=lambda px, py: py < -30)
            _tar(c, x + 8.4)
        return rita

    def kropp(c):
        pts = [(-35, -38), (-31, -49), (-14, -51), (4, -49), (19, -46), (32, -37), (43, -25), (41, -15), (31, -17), (22, -25), (8, -25), (-12, -30), (-27, -26), (-35.4, -31)]
        c.form(pts, BRUN, 1.7, skugga=.2)
        for a in ([(-22, -42), (-26, -36)], [(-14, -40), (-18, -34)], [(8, -36), (4, -30)], [(16, -34), (12, -28)]):
            c.strek(a, .8, opacity=.4)

    def huvud(c):
        ca, sa = math.cos(math.radians(40)), math.sin(math.radians(40))

        def R(pts):
            # Huvudet i djur.py, vridet runt nacken
            return [(41 + (x - 31) * ca - (y + 60) * sa, -24.4 + (x - 31) * sa + (y + 60) * ca, *m) for x, y, *m in pts]
        c.band([(27, -15.6), (30.6, -23), (36, -31.4)], 4.6, "halsband", 1.1)
        c.form(oval(25.6, -13.4, 3.6, 3.8), "#e0b84a", 1.1, skugga=0)
        c.form(R([(27, -68), (33, -72), (41, -72), (48, -65), (46, -57), (39, -50), (30, -50), (25, -58)]), BRUN, 1.7, utom=lambda x, y: x < 36.5 and y > -29)
        c.form(R([(43, -66), (53, -62), (61, -58), (60, -52), (50, -49), (41, -52), (39, -59)]), VIT, 1.5, skugga=.14)
        c.form(R([(56, -62), (62, -61.5), (62.5, -57), (57.5, -57)]), "nos", 1.2, skugga=0)
        c.strek(R([(59, -52.5), (52, -52), (47, -54)]), 1.1)
        (x, y), (x1, y1) = R([(43, -63.5), (43.8, -64.3)])
        c.dot(x, y, 2.0)
        c.dot(x1, y1, .6, "#ffffff")
        c.strek(R([(39, -67), (43, -69), (47, -67)]), 2.0, MORK)
        c.form([(38, -30), (45, -30), (46, -20), (44, -9), (38, -7.4), (34.6, -15), (35, -24)], MORK, 1.5)

    def svans(c):
        _svans(c, [(-31, -46), (-42, -51), (-52, -58), (-59, -68)], (8.2, 7.0, 5.6, 2.8), BRUN)

    return {"kropp": (None, (0, 0), kropp), "svans": ("kropp", (-31, -46), svans), "ben2": ("kropp", (13, -34), ben(13, True)), "ben4": ("kropp", (-33, -34), ben(-32, True)),
            "ben1": ("kropp", (22, -34), ben(23, False)), "ben3": ("kropp", (-24, -34), ben(-23, False)), "huvud": ("kropp", (40, -23), huvud)}


ORDNING = ["svans", "bortre", "kropp", "lar", "bakfot", "huvud"]


def _huvudet(vrid, fram=0.0, ner=0.0):
    def rita(p, t):
        p.lagg("huvud", vrid, fram, ner)
    return Rorelse(rita, 1, vyer=("sida",))


def samla() -> None:
    from animals import djur
    if "sixten_stor" in djur.RIGG.figurer:
        return
    djur.docka("sixten_stor", _katt(djur.RIGG.delar["sixten_huvud"][0]), ORDNING, {"vila": _huvudet(0), "stirra": _huvudet(9, 1.5, 1.5), "upp": _huvudet(-14, -1)},
               74, {"sixten_stor": {}, "sixten_hanger": {"svans": svans_hanger}, "sixten_forband": {"svans": svans_forband}}, arbete="vila", slag="vila", skugga=56, skugga_x=-3)
    djur.docka("sixten_pa_stang", _pa_stang(djur.RIGG.delar["sixten_sover_huvud"][0]), ["svans", "kropp", "bak", "fram", "huvud"], {"vila": Rorelse(lambda p, t: None, 1, vyer=("sida",))},
               30, arbete="vila", slag="vila", skugga=1)
    djur.docka("major_stor", _hund(_majors_huvud), ORDNING, {"vila": _huvudet(4), "sank": _huvudet(17, 2, 2), "upp": _huvudet(-9, -1)},
               86, arbete="vila", slag="vila", skugga=66, skugga_x=-4)
    djur.docka("major_nosar", _hund_nosar(), ["svans", "ben2", "ben4", "kropp", "ben3", "ben1", "huvud"], {"vila": Rorelse(lambda p, t: None, 1, vyer=("sida",))}, 80, arbete="vila", slag="vila", skugga=88)


@contextmanager
def inlagda():
    """Figurerna finns i riggen så länge blocket varar, och hamnar aldrig i spelets ark."""
    from animals import djur
    r = djur.RIGG
    fore = dict(r.delar), dict(r.figurer), dict(r.skelett), dict(r.rorelser)
    samla()
    try:
        yield
    finally:
        r.delar, r.figurer, r.skelett, r.rorelser = fore
