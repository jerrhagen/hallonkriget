"""
Gris, sugga, ko och får framifrån och bakifrån, och det de har på sig när de är ute i strid: suggans sadel och grimma, Rosas
trasmatta och krans. Från sidan står de i djur.py och armedjur.py.

Kon och suggan är långa: framifrån syns bakdelen som en mörkare kant runt bringan, och den som rider sitter bakom huvudet.
"""
from __future__ import annotations

import math

from animals.vyer import SKRITT, TAU, Rakt, beta, fot, gang, hall, haller, par, sprang, sta
from people.docka import Pose
from people.dockstil import Duk, ljusare, lurv, morkare, oval, tvarrandigt
from people.rorelser import nyckla


def _klov(c: Duk, x, y1, w, farg="#4a3b30", hov=5.0):
    """Klöven framifrån, med springan mitt i."""
    c.form([(x - w * 0.5, y1 - hov, 1), (x + w * 0.5, y1 - hov, 1), (x + w * 0.62, y1 + 0.4, 1), (x + 0.6, y1 + 0.8), (x, y1 - 1.6, 1), (x - 0.6, y1 + 0.8), (x - w * 0.62, y1 + 0.4, 1)], farg, 1.3, skugga=0.1)


def _ben(x, y0, y1, w, farg, under=None, hov=5.0, klov="#4a3b30", kna=0.0):
    """Ett ben rakt framifrån. under är färgen nedanför knäet, kna hur långt ovanför marken det sitter."""
    def rita(c: Duk):
        if under:
            c.lem(x, y0, y1 - kna, w * 1.24, w * 0.98, farg, topp=False, skugga=0.15)
            c.lem(x, y1 - kna - 1, y1 - hov, w * 0.92, w * 0.82, under, topp=False, skugga=0.14)
        else:
            c.lem(x, y0, y1 - hov, w * 1.2, w * 0.84, farg, topp=False, skugga=0.15)
        _klov(c, x, y1, w, klov, hov)
    return rita


# ---------------------------------------------------------------------------
# Gris och sugga


def _gris(farg, flackar, sugga: bool, bak: bool) -> dict:
    mork = morkare(farg, 0.18)
    SKAR = morkare("#eaa598", 0.04)

    def kropp(c):
        q = c.form(par([(0, -60), (11, -58), (19, -49), (20.8, -34), (16, -17), (8, -11), (0, -10)]), farg, 1.7)
        if flackar:
            with c.klipp(q):
                for x, y, rx, ry in ((-16, -46, 9, 10), (15, -28, 9, 8), (5, -59, 9, 5)):
                    c.yta(oval(x, y, rx, ry), flackar)
            c.ink(q, closed=True, width=1.4, amp=0.4)
        if bak:
            c.strek([(-0.6, -37), (0.6, -28), (0, -19)], 1.0, opacity=0.6)
            for s in (-1, 1):
                c.strek([(s * 14.6, -42), (s * 16.4, -32), (s * 13.4, -22)], 0.9, opacity=0.5)
            if sugga:
                for s in (-1, 1):
                    c.form([(s * 5 - 2.2, -12), (s * 5 + 2.2, -12), (s * 5, -7)], ljusare(farg, 0.1), 1.0, skugga=0)

    def ora(c, s):
        if sugga:
            c.form([(s * 4.6, -55), (s * 12, -57.6), (s * 20, -49), (s * 19, -36), (s * 12.6, -40), (s * 7, -48)], morkare(farg, 0.1), 1.4)
        else:
            c.form([(s * 5.6, -54), (s * 12.6, -65, 1), (s * 16, -47)], morkare(farg, 0.08), 1.4)

    def huvud(c):
        if not sugga:
            for s in (-1, 1):
                ora(c, s)
        c.form(par([(0, -56), (8.6, -55), (14.8, -47), (15.4, -36), (10.6, -26), (0, -22.6)]), farg, 1.7)
        for s in (-1, 1):
            c.glaze(oval(s * 11, -34, 3.4, 3), "hud_rod", 0.5, 1.0)
            c.dot(s * 8.6, -44.4, 1.9)
            c.dot(s * 8.6 + 0.7, -45.2, 0.6, "#ffffff")
            c.strek([(s * 5.4, -48.4), (s * 8.8, -49.6), (s * 12, -48)], 1.2)
        c.strek([(-5.4, -26.8), (0, -25), (5.4, -26.8)], 1.1)
        c.form(oval(0, -35, 8.8, 7.2), SKAR, 1.4, skugga=0.12)
        for s in (-1, 1):
            c.form(oval(s * 3, -35, 1.3, 2), "blck", 0.3, skugga=0)
        if sugga:
            for s in (-1, 1):
                ora(c, s)

    def nacke(c):
        for s in (-1, 1):
            if sugga:
                c.form([(s * 5, -60), (s * 13, -62), (s * 20, -54), (s * 19, -42), (s * 12, -46)], morkare(farg, 0.1), 1.4)
            else:
                c.form([(s * 5, -60), (s * 11.6, -71, 1), (s * 15.4, -54)], morkare(farg, 0.08), 1.4)
        c.form(par([(0, -63), (9, -61.6), (14.6, -54), (14, -40), (0, -34)]), farg, 1.6)

    def svans(c):
        pts = [(0, -45), (-4, -48), (-6.4, -43.6), (-2, -40), (2.6, -43), (1.4, -49), (-3, -52.6), (-7, -51)]
        c.band(pts, 2.2, ljusare(farg, 0.06), 0.9)

    h = -1 if bak else 1
    d = {"kropp": (None, (0, -20), kropp)}
    for k, x, y1, w, f in (("ben1", -8.6, 0, 13.5, farg), ("ben2", 8.6, 0, 13.5, farg), ("ben3", -11.4, -5, 12.5, mork), ("ben4", 11.4, -5, 12.5, mork)):
        if bak:         # bakbenen är de närmaste
            y1, w, f = (-5, 12.5, mork) if k in ("ben1", "ben2") else (0, 14.5, farg)
            x = x * (0.8 if k in ("ben3", "ben4") else 1.3)
        d[k] = ("kropp", (h * x, -20), _ben(h * x, -21, y1, w, f))
    d |= {"huvud": ("kropp", (0, -40 if not bak else -46), nacke if bak else huvud), "svans": ("kropp", (0, -45), svans if bak else None),
          "sadel": ("kropp", (0, -58), None), "grimma": ("huvud", (0, -40), None), "sits": ("kropp", (0, -60 if bak else -59), None)}
    return d


ORDNING = {"fram": ["ben3", "ben4", "kropp", "sadel", "barn1", "ben1", "ben2", "huvud", "grimma"],
           "bak": ["huvud", "grimma", "ben1", "ben2", "barn1", "ben3", "ben4", "kropp", "sadel", "svans"]}


def grisen() -> Rakt:
    return Rakt({vy: (_gris("#e8b0a0", None, False, vy == "bak"), ORDNING[vy]) for vy in ("fram", "bak")}, (58, 23, -3))


def grisbyten(farg, flackar) -> dict:
    return {f"{vy}:kropp": _gris(farg, flackar, False, vy == "bak")["kropp"][2] for vy in ("fram", "bak")}


def suggan(farg, flackar, forstora) -> Rakt:
    return Rakt({vy: (forstora(_gris(farg, flackar, True, vy == "bak")), ORDNING[vy]) for vy in ("fram", "bak")}, (76, 30, -4))


def suggans_sele(vy: str) -> dict:
    """Sadel och grimma, i suggans egen storlek (1,32 gånger grisen)."""
    LADER, MORK = "#8a5a34", "#5e3d26"

    def sadel(c):
        if vy == "bak":
            c.form([(-17, -75), (-9, -82), (0, -84), (9, -82), (17, -75), (12, -72), (0, -71), (-12, -72)], LADER, 1.7)
            c.strek([(-11, -76), (0, -79), (11, -76)], 1.0, "#e0c48c", 0.9)
            return
        c.form([(-16, -74), (-8, -80), (0, -81.6), (8, -80), (16, -74), (24, -60), (27, -46), (20, -44), (15, -60), (0, -66), (-15, -60), (-20, -44), (-27, -46), (-24, -60)], LADER, 1.7)

    def grimma(c):
        c.band([(-15, -60), (-12.6, -47), (-8.6, -36)], 2.2, MORK, 0.9)
        c.band([(15, -60), (12.6, -47), (8.6, -36)], 2.2, MORK, 0.9)
        c.band([(-13.4, -55.6), (0, -58.6), (13.4, -55.6)], 2.6, MORK, 0.9)

    return {"sadel": sadel} | ({} if vy == "bak" else {"grimma": grimma})


def _svansen(s=9.0, fart=2):
    def rita(p: Pose, t: float):
        if "svans" in p.b:
            p.lagg("svans", s * math.sin(TAU * t * fart))
    return rita


def _stoter(langd=7.0, nick=4.0, sats=0.6):
    """På med huvudet före."""
    def rita(p: Pose, t: float):
        a = nyckla(t, (0, 0.0), (0.28, -sats), (0.5, 1.0), (0.7, 0.8), (1, 0))
        h = hall(p)
        p.lagg("kropp", 0, 0, h * langd * a)
        for k in ("ben1", "ben2", "ben3", "ben4"):
            fot(p, k, 0.16 * a if k in ("ben1", "ben2") else -0.12 * a)
        p.lagg("huvud", 0, 0, (nick if h > 0 else -nick * 0.4) * a)
    return rita


def _bokar(p: Pose, t: float) -> None:
    """Suggan mellan stötarna: trynet i backen och ena klöven som krafsar."""
    skrap = nyckla((t * 3) % 1, (0, 0.0), (0.3, 1.0), (0.75, -1.0), (1, 0.0))
    p.lagg("huvud", 2 * math.sin(TAU * t * 2), 0, 8 + 1.5 * math.sin(TAU * t * 4))
    fot(p, "ben1", 0.12 * skrap, 0.08 + 0.06 * skrap)
    _svansen(14, 3)(p, t)


# Suggans krafs när en fiende är nära nog att storma: två drag, och sedan står hon
VAKEN = ((0, 0.0), (0.08, 1.0), (0.2, -1.0), (0.28, 1.0), (0.4, -1.0), (0.48, 0.0), (1, 0.0))


def _vaken(p: Pose, t: float) -> None:
    skrap = nyckla(t, *VAKEN)
    p.lagg("huvud", 1.2 * math.sin(TAU * t * 2), 0, 5)
    fot(p, "ben1", 0.1 * skrap, 0.05 * abs(skrap))
    _svansen(10, 4)(p, t)


def grisens(ror: dict, stor=False) -> None:
    rakt = {"ga": gang(0.15, 0.3, 2.4, 1.2, 1.0, inat=2, nick=1.1, mer=_svansen()), "vila": sta(1.0, 0.6, mer=_svansen()), "ata": beta(13 if not stor else 17, 1.0, mer=_svansen()),
            "sla": _stoter(7) if not stor else _stoter(8, 6, 0.2), "hotar": _bokar, "vaken": _vaken, "galopp": gang(0.2, 0.4, 3.0, 1.6, 4.0, inat=2, nick=2.0, mer=_svansen(14)), "storma": sprang(0.28, 10, 0.4, 0.05, mer=_svansen(16))}
    for k, r in rakt.items():
        if k in ror:
            ror[k].rita = haller(ror[k].rita, r)


# ---------------------------------------------------------------------------
# Ko


BRUN, VIT = "#a5593a", "#f1e9da"


def _ko(bak: bool) -> dict:
    mork = morkare(BRUN, 0.25)

    def bog(c):
        q = c.form(par([(0, -103), (12, -102), (22.4, -94), (26, -76), (23, -56), (13, -43), (0, -38)]), VIT, 1.8)
        with c.klipp(q):
            for s in (-1, 1):
                c.yta([(s * 30, -106), (s * 8, -106), (s * 10, -84), (s * 16, -66), (s * 30, -58)], BRUN)
        c.skugga(q, 0.22)
        c.kontur(q, 1.65)
        c.strek([(-2, -62), (-1, -54), (1, -46)], 1.0, opacity=0.5)

    def hoft(c):
        if not bak:
            q = c.form(par([(0, -108), (13, -107), (27, -100), (32, -78), (28.6, -54), (16, -44), (0, -42)]), morkare(VIT, 0.12), 1.7)
            with c.klipp(q):
                for s in (-1, 1):
                    c.yta([(s * 36, -112), (s * 14, -112), (s * 22, -84), (s * 36, -70)], mork)
            c.kontur(q, 1.6)
            return
        # Höftbenen sticker ut upptill
        q = c.form(par([(0, -99), (10, -98), (20, -101.6), (27, -95), (28.6, -78), (26, -60), (16, -49), (0, -48)]), VIT, 1.8)
        with c.klipp(q):
            c.yta([(-32, -104), (-4, -104), (-8, -80), (-14, -62), (-32, -54)], BRUN)
            c.yta([(32, -104), (12, -104), (17, -86), (24, -74), (32, -72)], BRUN)
        c.skugga(q, 0.22)
        c.kontur(q, 1.65)
        for s in (-1, 1):
            c.strek([(s * 5, -92), (s * 6.4, -76), (s * 5, -60)], 1.0, opacity=0.45)

    def juver(c):
        c.form([(-10, -52), (10, -52), (11, -42), (6, -35), (-6, -35), (-11, -42)], "#eab5a4", 1.5)
        for x in (-5, 5):
            c.form([(x - 2, -37), (x + 2, -37), (x + 1.4, -29), (x - 1.4, -29)], "#eab5a4", 1.1, skugga=0)

    def horn(c, s, y=0.0):
        c.form([(s * 5.6, -114 + y), (s * 12, -117 + y), (s * 17.4, -124 + y), (s * 16, -133 + y), (s * 11, -125 + y), (s * 6, -120 + y)], "#e6dcc4", 1.4, skugga=0.1)

    def ora(c, s, y=0.0):
        c.form([(s * 10, -110 + y), (s * 18, -115 + y), (s * 26.6, -110 + y), (s * 22, -102.6 + y), (s * 12, -103 + y)], BRUN, 1.4)

    def huvud(c):
        for s in (-1, 1):
            horn(c, s)
            ora(c, s)
        q = c.form(par([(0, -119), (8.6, -118), (13.2, -110), (12, -98), (9.2, -88), (10, -80), (0, -72)]), BRUN, 1.8)
        with c.klipp(q):
            c.yta(par([(0, -115), (4.4, -111), (3.4, -98), (6.4, -88), (0, -84)]), VIT)
        c.kontur(q, 1.65)
        c.form(par([(0, -90), (8, -88.6), (11.6, -81.6), (8, -74), (0, -71.6)]), "#e9b9a6", 1.5, skugga=0.12)
        for s in (-1, 1):
            c.form(oval(s * 5.4, -83, 1.4, 2), "blck", 0.3, skugga=0)
            c.form(oval(s * 9.2, -103, 2.7, 3.3), "#ffffff", 1.0, skugga=0)
            c.dot(s * 9.4, -102.6, 1.8)
            c.strek([(s * 5.6, -105.6), (s * 9.4, -107.6), (s * 13, -105)], 1.5)
        c.strek([(-5, -76), (0, -74.6), (5, -76)], 1.1)

    def nacke(c):
        for s in (-1, 1):
            horn(c, s, -2)
            ora(c, s, -2)
        c.form(par([(0, -122), (8.6, -120.6), (13, -112), (12, -98), (0, -92)]), BRUN, 1.7)

    def skalla(c):
        """Klämman hänger mot bringan. Den sitter på kroppen, så att den syns när hon betar."""
        c.band([(-10, -80), (0, -70), (10, -80)], 3.4, "#6b4630", 1.0)
        c.form([(-4, -69, 1), (4, -69, 1), (6, -57, 1), (-6, -57, 1)], "#d0a64a", 1.4)
        c.dot(0, -55.6, 2)

    def svans(c):
        c.band([(0, -98), (0.6, -80), (-0.6, -62), (0.4, -50)], 3.4, VIT, 1.2)
        c.form([(-3, -52), (3, -52), (5, -40), (0, -31), (-5, -40)], BRUN, 1.4)

    def lar(x):
        s = 1 if x > 0 else -1

        def rita(c):
            c.form([(x - s * 9, -66), (x + s * 9, -64), (x + s * 8.4, -44), (x + s * 5, -27), (x - s * 5, -27), (x - s * 8, -44)], BRUN if x < 0 else VIT, 1.6, skugga=0.18)
            c.lem(x, -29, -8, 11.4, 9.8, VIT, topp=False, skugga=0.15)
            _klov(c, x, 0, 12, hov=8)
        return rita

    h = -1 if bak else 1
    d = {"kropp": (None, (0, -60), bog), "hoft": ("kropp", (0, -62), hoft), "juver": ("hoft", (0, -48), juver if bak else None)}
    if bak:
        for k, x in (("ben1", -12), ("ben2", 12)):
            d[k] = ("kropp", (-x, -54), _ben(-x, -56, -10, 11.4, mork, morkare(VIT, 0.16), 7, kna=22))
        for k, x in (("ben3", -14), ("ben4", 14)):
            d[k] = ("hoft", (-x, -56), lar(-x))
    else:
        for k, x in (("ben1", -12.6), ("ben2", 12.6)):
            d[k] = ("kropp", (x, -54), _ben(x, -58, 0, 12.6, BRUN, VIT, 8, kna=27))
        for k, x in (("ben3", -17), ("ben4", 17)):
            d[k] = ("hoft", (x, -56), _ben(x, -58, -10, 11.6, mork, morkare(VIT, 0.16), 7, kna=24))
    d |= {"huvud": ("kropp", (0, -98), nacke if bak else huvud), "skalla": ("kropp", (0, -80), None if bak else skalla), "svans": ("hoft", (0, -98), svans if bak else None),
          "tacke": ("kropp", (0, -100), None), "sits": ("kropp", (0, -101), None), "krans": ("huvud", (0, -114), None),
          "bete": ("kropp", (0, -132), None)}
    return d


KOORDNING = {"fram": ["ben3", "ben4", "hoft", "tacke", "barn1", "ben1", "ben2", "kropp", "skalla", "bete", "huvud", "krans"],
             "bak": ["bete", "huvud", "krans", "ben1", "ben2", "kropp", "tacke", "barn1", "juver", "ben3", "ben4", "hoft", "svans"]}


def kon() -> Rakt:
    return Rakt({vy: (_ko(vy == "bak"), KOORDNING[vy]) for vy in ("fram", "bak")}, (84, 34, -6))


def _tuggar(t):
    return math.sin(TAU * t * 5)


def kons(ror: dict) -> None:
    def svans(p, t):
        p.lagg("svans", 9 * math.sin(TAU * t) + 5 * math.sin(TAU * t * 2 + 1))

    rakt = {"ga": gang(0.1, 0.17, 1.4, 1.8, 0.0, faser=SKRITT, inat=2, rump=2.4, nick=1.6, mer=svans), "vila": sta(1.2, 0.5, mer=svans),
            "ata": beta(52, 1.0, mer=svans), "sla": _stoter(8, 8)}
    for k, r in rakt.items():
        ror[k].rita = haller(ror[k].rita, r)


def stangar(p: Pose, t: float) -> None:
    """Sänker hornen, tar ett kliv och lyfter."""
    a = nyckla(t, (0, 0.0), (0.26, -0.3), (0.48, 1.0), (0.66, 0.9), (1, 0.0))
    ner = nyckla(t, (0, 0.6), (0.26, 1.0), (0.42, 1.0), (0.56, -0.9), (0.74, -0.7), (1, 0.6))
    h = hall(p)
    p.lagg("kropp", 0, 0, h * 8 * a)
    for k in ("ben1", "ben2"):
        fot(p, k, 0.13 * a)
    for k in ("ben3", "ben4"):
        fot(p, k, -0.09 * a)
    p.lagg("huvud", 0, 0, (17 if h > 0 else 9) * ner + (4 if h > 0 else -2) * a)
    p.lagg("svans", 24 * a)


def krafsar(p: Pose, t: float) -> None:
    """Mellan stötarna: hornen lågt, och ena framklöven krafsar i backen."""
    skrap = nyckla((t * 3) % 1, (0, 0.0), (0.3, 1.0), (0.75, -1.0), (1, 0.0))
    h = hall(p)
    p.lagg("huvud", 1.5 * math.sin(TAU * t), 0, 12 if h > 0 else 6)
    fot(p, "ben1", 0.12 * skrap, 0.08 + 0.06 * skrap)
    p.lagg("svans", 20 * math.sin(TAU * t * 2))


def vagrar(p: Pose, t: float) -> None:
    """Spjärnar emot med alla fyra och tuggar vidare."""
    h = hall(p)
    p.lagg("kropp", 0, 0.7 * math.sin(TAU * t), -h * 2.5)
    for k in ("ben1", "ben2", "ben3", "ben4"):
        fot(p, k, 0.09, 0, 6)
    p.lagg("huvud", 1.6 * _tuggar(t), 1.0 * _tuggar(t), -3)
    p.lagg("svans", 14 * math.sin(TAU * t * 2))


def rosas(vy: str, blomma) -> dict:
    """Trasmattan över ryggen och midsommarkransen om hornen."""
    RAND = [("#b8402f", 5), ("#4f6f98", 4), ("#efe3c8", 3), ("#6d7b4a", 5), ("#d8a53e", 4), ("#efe3c8", 3), ("#b8402f", 5), ("#4f6f98", 3)]

    def matta(c: Duk):
        # Mattan ligger tvärs över ryggen, så framifrån och bakifrån syns en kant på var sida och ränderna löper längs den
        dy = 0 if vy == "bak" else -5
        pts = [(-31, -58 + dy, 1), (-31, -84 + dy), (-26, -100 + dy), (-12, -106 + dy), (0, -107 + dy), (12, -106 + dy), (26, -100 + dy), (31, -84 + dy), (31, -58 + dy, 1), (22, -57 + dy, 1), (20, -82 + dy), (12, -94 + dy),
               (0, -96 + dy), (-12, -94 + dy), (-20, -82 + dy), (-22, -57 + dy, 1)]

        def tyg(k, p):
            for i, (farg, b) in enumerate(RAND):
                r = 1 + 0.0 * i
                u = -10.6 + i * 1.6
                k.ink([(-(20 - u) * r, -56 + dy), (-(20 - u) * r, -82 + dy), (-(12 - u * .7), -95 + u * .8 + dy), (0, -97 + u * .8 + dy), (12 - u * .7, -95 + u * .8 + dy), ((20 - u) * r, -82 + dy), ((20 - u) * r, -56 + dy)],
                      width=1.7, color=farg, opacity=0.95, taper=False, amp=0.4)
            tvarrandigt("blck", 3.4, 0.5, 0.3)(k, p)
        c.form(pts, "#e6d9bb", 1.6, monster=tyg, skugga=0.2)
        for s in (-1, 1):
            for i in range(4):
                x = s * (23 + i * 2.5)
                c.strek([(x, -57.4 + dy), (x + c.rng.uniform(-1, 1), -52 + dy)], 1.2, "#efe3c8", spets=False)

    def krans(c: Duk):
        dy = -2 if vy == "bak" else 0
        for x, y, v in ((-15, -112, -1.0), (-10, -117, -.6), (-4, -119.6, -.2), (4, -119.6, .2), (10, -117, .6), (15, -112, 1.0)):
            for d in (-.8, .5):
                c.form(oval(x + 3 * math.cos(v + d), y + dy - 3 * math.sin(d), 5.4, 2.4, v + d), "#6d8a46", 0.8, skugga=0.1)
        for x, y, f in ((-14, -114, "#f7f1e2"), (-7.4, -119, "#5b7fb8"), (0, -121, "#f7f1e2"), (7.4, -119, "#c8405a"), (14, -114, "#5b7fb8")):
            blomma(c, x, y + dy, f)

    def bete(c: Duk):
        """Metspöet pekar mot oss (eller från oss) och är kort; hötappen hänger bredvid mulen, så att ansiktet syns."""
        s = 1 if vy == "fram" else -1
        x, y = s * 27, (-126 if vy == "fram" else -146)
        c.band([(s * 12, -108), (s * 20, -124), (x, y)] if vy == "fram" else [(s * 5, -136), (s * 14, -146), (x, y)], 2.6, "#c9a65c", 1.0)
        ner = 0 if vy == "fram" else 8
        c.strek([(x, y), (x + 0.6, y + 26 + ner)], 0.9)
        q = [(2.6, 24), (6, 17, 1), (0, 18), (-4, 15, 1), (-2.6, 24), (-10, 34), (-15, 47, 1), (-8, 42), (-7, 52, 1), (0, 45), (6, 53, 1), (8, 42), (15, 48, 1), (10, 34)]
        c.form([(x + a, y + ner + b, *r) for a, b, *r in q], "#d8bb62", 1.3, skugga=0.2)
        for k in (-10, -5, 0, 5, 10):
            c.strek([(x + k * .24, y + ner + 27), (x + k, y + ner + 43)], 0.8, "#8f7430")
        c.strek([(x - 4, y + ner + 24), (x + 4.4, y + ner + 24.6)], 2.4, "#a8382c", spets=False)

    return {"tacke": matta, "krans": krans, "bete": bete}


# ---------------------------------------------------------------------------
# Får


ULL, MORK = "#ddd5c2", "#51473f"


def _far(bak: bool) -> dict:
    def lockar(c, pts):
        for _ in range(17):
            x, y = c.rng.uniform(-19, 19), c.rng.uniform(-60, -20)
            c.strek([(x - 3, y), (x - 1, y - 3), (x + 2, y - 1.5), (x + 1, y + 1.4)], 0.9, opacity=0.45)

    def kropp(c):
        bub = []
        for i in range(11):
            a = TAU * i / 11 + 0.14
            for da, r in ((0, 1.0), (0.28, 0.89)):
                bub.append((22.6 * r * math.cos(a + da), -39 + 23.6 * r * math.sin(a + da)))
        c.form(bub, ULL, 1.7, monster=lockar)

    def tuss(c, dy=0.0):
        c.form([(-9, -56 + dy), (-10, -62 + dy), (-5, -66 + dy), (0, -65 + dy), (5, -67 + dy), (10, -62 + dy), (9, -56 + dy), (4, -53 + dy), (-4, -53 + dy)], ULL, 1.5)

    def oron(c, dy=0.0):
        for s in (-1, 1):
            c.form([(s * 7, -55 + dy), (s * 15, -57 + dy), (s * 19, -52 + dy), (s * 14, -49 + dy), (s * 7.4, -50 + dy)], MORK, 1.3)

    def huvud(c):
        oron(c)
        c.form(par([(0, -59), (7, -57.4), (8.6, -50), (6, -39), (3.4, -34), (0, -33)]), MORK, 1.6)
        tuss(c)
        for s in (-1, 1):
            c.dot(s * 5.2, -48.6, 2.2, "#f4ecd9", 1)
            c.dot(s * 5.2, -48.2, 1.3)
            c.strek([(s * 1.8, -37.6), (s * 3, -39)], 0.9, "#e6dcc4")
        c.strek([(-2.6, -35), (0, -36.2), (2.6, -35)], 1.0, "#e6dcc4")

    def nacke(c):
        oron(c, -4)
        c.form(par([(0, -63), (7, -61), (8, -54), (0, -48)]), MORK, 1.5)
        tuss(c, -4)

    def svans(c):
        c.form([(-5, -48), (5, -48), (6, -38), (3, -29), (-3, -29), (-6, -38)], ULL, 1.5)
        c.strek([(-1.4, -42), (0.6, -39), (-0.6, -34)], 0.9, opacity=0.45)

    h = -1 if bak else 1
    d = {"kropp": (None, (0, -24), kropp)}
    for k, x in (("ben1", -7.4), ("ben2", 7.4), ("ben3", -9.6), ("ben4", 9.6)):
        nara = (k in ("ben1", "ben2")) != bak
        x *= 1 if nara == (k in ("ben1", "ben2")) else 1
        d[k] = ("kropp", (h * x, -22), _ben(h * x, -24, 0 if nara else -5, 8.4 if nara else 7.6, MORK if nara else morkare(MORK, 0.3), hov=4, klov="#2e2722"))
    d |= {"huvud": ("kropp", (0, -46), nacke if bak else huvud), "svans": ("kropp", (0, -46), svans if bak else None)}
    return d


def faret() -> Rakt:
    return Rakt({"fram": (_far(False), ["ben3", "ben4", "ben1", "ben2", "kropp", "huvud"]), "bak": (_far(True), ["huvud", "ben1", "ben2", "ben3", "ben4", "kropp", "svans"])}, (50, 20, -3))


def farets(ror: dict) -> None:
    rakt = {"ga": gang(0.17, 0.3, 2.2, 1.0, 1.4, inat=2, nick=1.2, mer=_svansen(8)), "vila": sta(1.0, 0.5, mer=_svansen(8, 3)), "ata": beta(20, 1.0, mer=_svansen(7, 3)), "sla": _stoter(8, 7)}
    for k, r in rakt.items():
        ror[k].rita = haller(ror[k].rita, r)
