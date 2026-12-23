"""
Figurernas kroppsdelar: huvuden, kroppar, armar, ben och kjolar, för pysslingar, drängar och pigor
och de två gubbarna. Allt ritas efter ett mått (Matt), så att samma kod ger en kort rund pyssling
och en lång dräng.
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field, replace

from people.dockstil import Duk, blanda, lapp, ljusare, mjuk, morkare, oval, spegla

HUD = "hud"
HUDROD = "hud_rod"


@dataclass(frozen=True)
class Matt:
    """Alla mått i 1×-pixlar med fötterna i origo."""
    namn: str
    huvud: tuple[float, float]      # huvudets mitt, sidovy
    r: float                        # huvudets radie
    hals: tuple[float, float]       # där huvudet vrids
    topp: float                     # kroppens överkant
    fall: float                     # tunikans eller byxlivets nederkant
    bak: float                      # sidovyn: halva bredden bakåt
    fram: float                     # och framåt
    mage: float
    axelbredd: float                # framifrån: halva bredden upptill
    hoftbredd: float                # och nertill
    axel: tuple[float, float]       # armens fäste i sidovy
    axel_dx: float                  # och framifrån, åt sidan
    arm: tuple[float, float]        # överarmens och underarmens längd
    armtjock: float
    hoft_y: float
    ben_dx: float                   # benens avstånd från mitten i sidovy
    ben_dx_fram: float
    ben: tuple[float, float]        # lår och vad (till marken)
    bentjock: float
    sko: float
    hand: float
    midja: float = 0.62


PYSSLING = Matt("pyssling", (2.5, -71), 17.5, (0, -58), -59, -19, 16, 16, 2.5, 13.5, 20, (-1, -50.5), 14.5,
                (12.5, 11.5), 10.5, -23, 4.5, 8, (10, 13), 9.5, 17, 5.6)
MANNISKA = Matt("manniska", (2.5, -124.5), 18.5, (0, -108), -108, -50, 14.5, 15.5, 3, 16, 18.5, (-1, -99.5), 17,
                (21, 19), 12, -54, 4, 8.6, (25, 29), 14, 23, 6.6)
PIGA = replace(MANNISKA, bak=12.5, fram=14, mage=2.5, axelbredd=14, hoftbredd=16)
ALGOT = Matt("algot", (4, -111), 18, (1, -96), -98, -40, 21, 21, 7, 19, 27, (-2, -88), 21,
             (20, 18), 12, -44, 6, 10.5, (20, 24), 14, 23, 6.6)
HOLGER = Matt("holger", (4, -143), 17.5, (1, -128), -128, -58, 20, 21, 8, 23, 25, (-2, -118), 25,
              (26, 22), 13, -62, 5, 11, (29, 33), 14.5, 25, 7.0)


@dataclass(frozen=True)
class Drakt:
    """Kläderna. Allt utom färgen går att lämna tomt."""
    farg: str
    monster: object = None
    byxor: str = "#5f5648"
    byxmonster: object = None
    arm: str | None = None              # ärmens färg om den är en annan än tröjans
    armmonster: object = None
    bar_arm: bool = False               # uppkavlade ärmar
    sko: str = "#77573a"
    strumpa: str | None = None          # sockor upp på vaden
    byxliv: bool = False                # byxan går upp till midjan (människor)
    hangslen: str | None = None
    haklapp: bool = False               # snickarbyxans bröstlapp
    balte: str | None = None
    forklade: str | None = None
    forklademonster: object = None
    forkladebrost: bool = False         # förklädet går upp på bröstet
    vast: str | None = None
    scarf: str | None = None
    lapp: str | None = None
    kjol: str | None = None
    kjolmonster: object = None
    knappar: str | None = None
    flott: bool = False                 # mjöl, sot eller damm
    flottfarg: str = "#ffffff"
    extra: tuple = field(default_factory=tuple)


# ---------------------------------------------------------------------------
# Kroppen


def _sidkontur(m: Matt):
    h = m.fall - m.topp
    return [(1, m.topp - 2), (-m.bak * 0.5, m.topp + 0.5), (-m.bak * 0.93, m.topp + h * 0.24),
            (-m.bak * 0.98, m.topp + h * 0.6), (-m.bak * 1.06, m.fall - 1, 1), (0, m.fall + 1.8),
            (m.fram * 1.04, m.fall - 1, 1), (m.fram * 0.98 + m.mage, m.topp + h * 0.64),
            (m.fram * 0.9 + m.mage * 0.5, m.topp + h * 0.3), (m.fram * 0.55, m.topp + 1)]


def _framkontur(m: Matt):
    h = m.fall - m.topp
    a, b, g = m.axelbredd, m.hoftbredd, max(m.axelbredd, m.hoftbredd) + m.mage * 0.35
    half = [(m.axelbredd * 0.45, m.topp - 0.5), (a * 0.97, m.topp + h * 0.13), (a * 0.7 + g * 0.35, m.topp + h * 0.42),
            (g, m.topp + h * 0.72), (b, m.fall - 1, 1)]
    return [(0, m.topp - 1.5)] + half + [(0, m.fall + 1.8)] + spegla(half)[::-1]


def _rem(c: Duk, pts, bredd, farg):
    c.band(pts, bredd, farg, ink=0.8)


def kropp(c: Duk, m: Matt, d: Drakt, vy: str) -> None:
    side = vy == "sida"
    h = m.fall - m.topp
    mid = m.topp + h * m.midja
    fr = m.fram + m.mage
    pts = mjuk(_sidkontur(m) if side else _framkontur(m))
    x0, x1 = min(p[0] for p in pts) - 3, max(p[0] for p in pts) + 3
    c.yta(pts, d.farg)
    if d.monster:
        with c.klipp(pts):
            d.monster(c, pts)

    def falt(poly, farg, monster=None, ink=1.1):
        q = mjuk(poly)
        with c.klipp(pts):
            c.yta(q, farg, 0.35)
            if monster:
                with c.klipp(q):
                    monster(c, q)
            c.ink(q, closed=True, width=ink, amp=0.4, jitter=0.3)

    if d.vast:
        if side:
            falt([(x0 - 4, m.topp - 6, 1), (fr * 0.25, m.topp - 6, 1), (fr * 0.62, m.topp + h * 0.4), (fr * 0.75, m.fall + 6, 1),
                  (x0 - 4, m.fall + 6, 1)], d.vast)
        elif vy == "bak":
            falt([(x0 - 4, m.topp - 6, 1), (x1 + 4, m.topp - 6, 1), (x1 + 4, m.fall + 6, 1), (x0 - 4, m.fall + 6, 1)], d.vast)
        else:
            for s in (-1, 1):
                falt([(s * (x1 + 4), m.topp - 6, 1), (s * m.axelbredd * 0.45, m.topp - 6, 1), (s * m.axelbredd * 0.2, m.topp + h * 0.5),
                      (s * m.axelbredd * 0.28, m.fall + 6, 1), (s * (x1 + 4), m.fall + 6, 1)], d.vast)
    if d.byxliv:
        falt([(x0 - 4, mid, 1), (0, mid + 1.5), (x1 + 4, mid, 1), (x1 + 4, m.fall + 8, 1), (x0 - 4, m.fall + 8, 1)], d.byxor,
             d.byxmonster)
    if d.haklapp:
        if side:
            falt([(fr * 0.35, m.topp + h * 0.24, 1), (fr + 6, m.topp + h * 0.2, 1), (fr + 6, mid + 3, 1), (fr * 0.2, mid + 3, 1)], d.byxor,
                 d.byxmonster)
        elif vy == "fram":
            w = m.axelbredd * 0.62
            falt([(-w, m.topp + h * 0.24, 1), (w, m.topp + h * 0.24, 1), (w * 1.1, mid + 4, 1), (-w * 1.1, mid + 4, 1)], d.byxor, d.byxmonster)
    if d.hangslen:
        with c.klipp(pts):
            if side:
                _rem(c, [(-m.bak * 0.75, mid + 1), (-m.bak * 0.3, m.topp + h * 0.12), (m.fram * 0.3, m.topp - 1), (m.fram * 0.72, m.topp + h * 0.28),
                         (m.fram * 0.75, mid + 1)], 2.2, d.hangslen)
            elif vy == "fram":
                for s in (-1, 1):
                    y = m.topp + h * 0.27 if d.haklapp else mid + 1
                    _rem(c, [(s * m.axelbredd * 0.62, m.topp - 2), (s * m.axelbredd * 0.5, y)], 2.4, d.hangslen)
            else:
                for s in (-1, 1):
                    _rem(c, [(s * m.axelbredd * 0.62, m.topp - 2), (0, m.topp + h * 0.36), (0, mid)], 2.4, d.hangslen)
    if d.forklade:
        top = m.topp + h * 0.22 if d.forkladebrost else mid - 2
        if side:
            falt([(m.fram * 0.38, top, 1), (fr + 8, top - 1, 1), (fr + 8, m.fall + 8, 1), (-m.bak * 0.12, m.fall + 8, 1),
                  (m.fram * 0.02, mid)], d.forklade, d.forklademonster)
            with c.klipp(pts):
                _rem(c, [(-m.bak * 1.2, mid - 0.5), (m.fram * 0.1, mid + 0.5)], 1.6, d.forklade)
                if d.forkladebrost:
                    _rem(c, [(m.fram * 0.1, m.topp - 2), (m.fram * 0.52, top + 0.5)], 1.6, d.forklade)
        elif vy == "fram":
            w = m.axelbredd * 0.72
            poly = [(-m.hoftbredd * 0.74, m.fall + 8, 1), (-m.hoftbredd * 0.72, mid, 1)]
            if d.forkladebrost:
                poly += [(-w, top, 1), (w, top, 1)]
            poly += [(m.hoftbredd * 0.72, mid, 1), (m.hoftbredd * 0.74, m.fall + 8, 1)]
            with c.klipp(pts):
                _rem(c, [(x0, mid), (0, mid + 1), (x1, mid)], 1.6, d.forklade)
                if d.forkladebrost:
                    for s in (-1, 1):
                        _rem(c, [(s * w * 0.75, m.topp - 2), (s * w * 0.9, top)], 1.6, d.forklade)
            falt(poly, d.forklade, d.forklademonster)
        else:
            with c.klipp(pts):
                _rem(c, [(x0, mid), (0, mid + 1), (x1, mid)], 1.8, d.forklade)
                if d.forkladebrost:
                    for s in (-1, 1):
                        _rem(c, [(s * m.axelbredd * 0.6, m.topp - 2), (-s * m.axelbredd * 0.55, mid)], 1.6, d.forklade)
            for s in (-1, 1):
                c.form([(0, mid), (s * 6, mid - 4), (s * 7.5, mid + 1), (s * 1, mid + 1)], d.forklade, 0.9, skugga=0.1)
                c.strek([(0, mid + 1), (s * 2.5, mid + 9)], 1.5)
    if d.balte:
        with c.klipp(pts):
            _rem(c, [(x0, mid + 1), (0, mid + 2.6), (x1, mid + 1)], 2.6, d.balte)
    if d.knappar and vy != "bak":
        for t in (0.2, 0.36, 0.52):
            x = m.fram * 0.72 + m.mage * 0.5 if side else 0
            c.dot(x, m.topp + h * t, 1.3, color=d.knappar)
    if d.lapp and vy != "bak":
        lapp(c, m.fram * 0.45 if side else m.axelbredd * 0.45, m.topp + h * 0.8, 8, 7.5, d.lapp, 0.12)
    if d.lapp and vy == "bak":
        lapp(c, -m.axelbredd * 0.3, m.topp + h * 0.75, 8, 7.5, d.lapp, -0.15)
    c.skugga(pts, 0.34)
    # Veck i tyget, vid fållen
    for x in ((-m.bak * 0.55, -m.bak * 0.05) if side else (-m.hoftbredd * 0.62, m.hoftbredd * 0.55)):
        c.strek([(x, m.fall - 1), (x + 0.8, m.fall - h * 0.16)], 0.8, opacity=0.55)
    if d.flott:
        with c.klipp(pts):
            for i in range(5):
                c.glaze(oval(c.rng.uniform(x0 + 5, x1 - 5), c.rng.uniform(m.topp + 6, m.fall - 3), 4, 3), d.flottfarg, 0.6, 0.9)
    c.ink(pts, closed=True, width=1.55, amp=0.5, jitter=0.4)
    if d.scarf:
        halsduk(c, m, d.scarf, vy)


def halsduk(c: Duk, m: Matt, farg: str, vy: str) -> None:
    y = m.topp + 2
    if vy == "sida":
        c.form([(4, y + 5), (9, y + 15), (13.5, y + 14), (10, y + 3)], farg, 1.1)
        c.form([(-m.bak * 0.7, y - 2), (0, y + 1.5), (m.fram * 0.8, y - 3), (m.fram * 0.85, y + 4), (0, y + 8), (-m.bak * 0.75, y + 4)], farg, 1.3)
    else:
        w = m.axelbredd * 0.82
        if vy == "fram":
            c.form([(4, y + 5), (6, y + 17), (11, y + 16), (9, y + 4)], farg, 1.1)
        c.form([(-w, y - 3), (0, y + 1), (w, y - 3), (w, y + 3.5), (0, y + 8), (-w, y + 3.5)], farg, 1.3)


def kjol(c: Duk, m: Matt, d: Drakt, vy: str, langd: float) -> None:
    """Kjolen hänger från midjan och täcker låren. langd är nederkantens y."""
    y0 = m.fall - 5
    side = vy == "sida"
    wt = m.bak + 1 if side else m.hoftbredd * 0.98
    wb = wt + (6 if m.r > 17 else 8)
    f = 2 if side else 0
    pts = mjuk([(-wt + f, y0, 1), (wt + f, y0, 1), (wt + 3 + f, (y0 + langd) / 2), (wb + f, langd - 1, 1), (wb * 0.5, langd + 1.6), (0, langd),
                (-wb * 0.5, langd + 1.6), (-wb + f, langd - 1, 1), (-wt - 3 + f, (y0 + langd) / 2)])
    c.yta(pts, d.kjol)
    if d.kjolmonster:
        with c.klipp(pts):
            d.kjolmonster(c, pts)
    if d.forklade and vy != "bak":
        x0 = 0 if side else -wb * 0.6
        x1 = wb + 8 if side else wb * 0.6
        q = mjuk([(x0 + (1 if side else 3), y0 - 5, 1), (x1 - (0 if side else 3), y0 - 5, 1), (x1, langd - 6), ((x0 + x1) / 2, langd - 3.5), (x0, langd - 6)])
        with c.klipp(pts):
            c.yta(q, d.forklade, 0.35)
            if d.forklademonster:
                with c.klipp(q):
                    d.forklademonster(c, q)
            c.ink(q, closed=True, width=1.1, amp=0.4)
    c.skugga(pts, 0.32)
    for x in (-0.6, -0.15, 0.45):
        c.strek([(wb * x, langd - 1), (wb * x * 0.85, y0 + (langd - y0) * 0.45)], 0.8, opacity=0.5)
    c.ink(pts, closed=True, width=1.5, amp=0.5)


# ---------------------------------------------------------------------------
# Armar och ben. Ritade i vila, rakt ner från fästet, som är origo.


def overarm(c: Duk, m: Matt, d: Drakt) -> None:
    f = d.arm or d.farg
    c.lem(0, 1, m.arm[0], m.armtjock * 1.06, m.armtjock, f, botten=True, monster=d.armmonster or (d.monster if not d.arm else None))


def underarm(c: Duk, m: Matt, d: Drakt) -> None:
    f = d.arm or d.farg
    ln, t = m.arm[1], m.armtjock
    # Handen: en liten vante till näve med tumme
    r = m.hand
    c.form(oval(0.4, ln + r * 0.55, r * 0.92, r, n=12), HUD, 1.3, skugga=0.12)
    c.strek([(r * 0.75, ln - 0.5), (r * 1.05, ln + r * 0.35), (r * 0.45, ln + r * 0.7)], 1.0)
    if d.bar_arm:
        c.lem(0, 0, ln - 1, t * 0.72, t * 0.6, HUD, topp=False, skugga=0.12)
        c.form([(-t * 0.55, -2, 1), (t * 0.55, -2, 1), (t * 0.6, 3.5, 1), (-t * 0.6, 3.5, 1)], ljusare(f, 0.2), 1.1, skugga=0.1)
        return
    c.lem(0, 0, ln - 1.5, t, t * 0.94, f, topp=False, monster=d.armmonster or (d.monster if not d.arm else None))
    c.strek([(-t * 0.48, ln - 1.2), (0, ln + 0.2), (t * 0.48, ln - 1.2)], 1.3, spets=False)


def lar(c: Duk, m: Matt, d: Drakt) -> None:
    c.lem(0, 0, m.ben[0], m.bentjock * 1.08, m.bentjock, d.byxor, topp=False, botten=True, monster=d.byxmonster)


def vad(c: Duk, m: Matt, d: Drakt, vy: str) -> None:
    """Underbenet med skon. Sidovyns sko pekar åt höger."""
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h = s * 0.42
    if d.strumpa:
        c.lem(0, 0, ln - h * 0.7, t * 0.86, t * 0.72, d.strumpa, topp=False)
        c.lem(0, 0, ln * 0.2, t, t * 1.02, d.byxor, topp=False, monster=d.byxmonster)
        c.strek([(-t * 0.5, ln * 0.24), (0, ln * 0.24 + 1.4), (t * 0.5, ln * 0.24)], 1.2, spets=False)
    else:
        c.lem(0, 0, ln - h * 0.8, t, t * 0.95, d.byxor, topp=False, monster=d.byxmonster)
    if vy == "sida":
        pts = [(-t * 0.58, ln - h * 1.05, 1), (t * 0.5, ln - h * 1.05, 1), (t * 0.62, ln - h * 0.75), (s * 0.55, ln - h * 0.72), (s * 0.74, ln - h * 0.25),
               (s * 0.7, ln, 1), (-t * 0.62, ln, 1), (-t * 0.68, ln - h * 0.5)]
    else:
        w = t * 0.72
        dr = h * 0.22 if vy == "fram" else 0
        pts = [(-t * 0.5, ln - h * 1.05, 1), (t * 0.5, ln - h * 1.05, 1), (w, ln - h * 0.4), (w * 0.95, ln + dr, 1), (-w * 0.95, ln + dr, 1), (-w, ln - h * 0.4)]
    c.form(pts, d.sko, 1.4, skugga=0.25)
    if vy == "sida":
        c.strek([(-t * 0.6, ln - 1.6), (s * 0.3, ln - 1.4), (s * 0.71, ln - 1.6)], 0.8, opacity=0.6)


# ---------------------------------------------------------------------------
# Huvuden. Origo i huvudets mitt; måtten är för radien 17 och skalas till figurens.


@dataclass(frozen=True)
class Ansikte:
    skagg: str | None = "#ece7dc"
    skaggform: str = "rund"            # rund, spetsig, kort, stort, mustasch
    har: str = "#ece7dc"
    nasa: float = 1.0
    kvinna: bool = False
    flator: bool = False
    ung: bool = False
    frakn: bool = False
    glasogon: bool = False
    hud: str = HUD
    rod: float = 0.5


def _oga(c, x, y, r, humor):
    if humor == "ledsen":
        c.strek([(x - 2.2, y), (x, y + 1.3), (x + 2.2, y)], 1.3, spets=False)
    elif humor == "lycklig":
        c.strek([(x - 2.8, y + 1.2), (x, y - 1.6), (x + 2.8, y + 1.2)], 1.6, spets=False)
    else:
        c.dot(x, y, r, opacity=1.0)
        c.dot(x + 0.5, y - 0.6, r * 0.32, color="#ffffff", opacity=0.9)


def _bryn(c, x, y, s, humor, farg):
    """s är åt vilket håll näsan ligger."""
    lut = {"glad": 0.0, "ledsen": -1.7, "arg": 1.9, "lycklig": 0.0}[humor]
    if humor == "lycklig":
        y -= 2
    c.strek([(x - s * 2.8, y - lut * 0.6 + (0.6 if humor == "glad" else 0)), (x, y - 0.8), (x + s * 2.8, y + lut)], 1.7, farg, 0.95)


def huvud(c: Duk, a: Ansikte, vy: str, humor: str = "glad") -> None:
    if vy == "sida":
        _huvud_sida(c, a, humor)
    elif vy == "fram":
        _huvud_fram(c, a, humor)
    else:
        _huvud_bak(c, a)


def _huvud_sida(c, a, humor):
    r = 17
    morkhar = morkare(a.har, 0.35)
    if a.flator:
        c.form([(-9, 4), (-15, 9), (-17, 18), (-14, 25), (-10, 19), (-8, 11)], a.har, 1.3)
        for y in (11, 15.5, 20):
            c.strek([(-15.5, y), (-9.5, y + 2)], 0.8, opacity=0.7)
        c.form([(-16, 23), (-11, 23), (-10, 28), (-17, 28)], "mossa_rod", 0.9, skugga=0)
    # Håret bak
    if a.har and not a.kvinna:
        c.form([(-15, -6), (-16.5, 3), (-13, 10), (-6, 11), (-6, -6)], a.har, 1.2)
    # Ansiktet
    face = c.form([(-13, -8), (-13.5, 3), (-8, 12.5), (2, 16), (10.5, 13), (14.5, 5), (14.2, -3), (12, -11), (0, -16)], a.hud, 1.5, skugga=0.2)
    with c.klipp(face):
        c.glaze(oval(5.5, 5.5, 4.6, 3.6), HUDROD, a.rod, 1.2)
    # Örat
    c.form([(-7.5, -2.5), (-10.5, -3), (-11.5, 1.5), (-8.5, 5), (-6, 3)], a.hud, 1.1, skugga=0.1)
    if a.kvinna:
        c.form([(-14, -8), (-14.5, 3), (-11, 7), (-9, 0), (-5, -5), (4, -9), (11, -10), (5, -16), (-6, -16)], a.har, 1.2)
    # Skägg och mustasch
    if a.skagg:
        k = a.skagg
        if a.skaggform == "rund":
            c.form([(-9.5, 1.5), (-10, 8), (-6, 16), (2, 21), (10, 18.5), (15, 11), (15.5, 6), (11, 8), (5, 6.5), (-3, 5.5)], k, 1.3, skugga=0.18)
        elif a.skaggform == "spetsig":
            c.form([(-9, 2), (-9, 10), (-2, 17), (7, 28), (12, 17), (15.5, 7), (10, 7.5), (2, 7), (-4, 5)], k, 1.3, skugga=0.18)
        elif a.skaggform == "stort":
            c.form([(-10, 0), (-13, 10), (-10, 21), (-1, 28), (9, 26), (15, 17), (16, 7), (11, 8), (5, 6), (-3, 4)], k, 1.3, skugga=0.18)
        elif a.skaggform == "kort":
            c.form([(-9, 3), (-8, 11), (-1, 17), (8, 16.5), (14.5, 10), (13, 7), (6, 10), (-2, 8)], k, 1.2, skugga=0.15)
        if a.skaggform in ("rund", "spetsig", "stort"):
            for x, y in ((-4, 12), (2, 15), (7.5, 14)):
                c.strek([(x, y), (x + 1.2, y + 4.5)], 0.7, opacity=0.5)
        c.form([(3, 6), (9, 4), (16.5, 5.5), (17, 9), (11, 9.5), (5, 10.5), (0, 9)], ljusare(k, 0.15), 1.1, skugga=0.05)
    else:
        if humor == "ledsen":
            c.strek([(6.5, 11), (9.5, 9.2), (12.5, 10)], 1.2)
        elif humor == "arg":
            c.strek([(7, 10), (12.8, 9.4)], 1.4)
        elif humor == "lycklig":
            c.form([(4, 7.6), (13, 7.8), (11, 12.4), (6.6, 12)], "#7a3226", 1.1, skugga=0)
        else:
            c.strek([(6, 8.6), (9, 10.6), (12.8, 9.2)], 1.2)
    # Näsan
    n = a.nasa * (0.62 if a.kvinna or a.ung else 1.0)
    c.form(oval(15.2, 1.8, 6.6 * n, 5.7 * n), blanda(a.hud, HUDROD, 0.75), 1.35, skugga=0.12)
    c.dot(16.5, -0.2, 1.1 * n, "#fff3df", 0.7)
    _oga(c, 7.2, -4.2, 1.75, humor)
    _bryn(c, 7.6, -8.6, 1, humor, morkhar if a.har else "#6b4a30")
    if a.kvinna and humor != "ledsen":
        c.strek([(5.4, -5.2), (3.6, -6.6)], 0.8)
    if a.frakn:
        for x, y in ((4, 2.5), (6.5, 4.2), (8.2, 1.8), (3.2, 5)):
            c.dot(x, y, 0.65, "#a8623c", 0.8)
    if a.glasogon:
        c.ink(oval(8.6, -3.8, 4.8, 4.8), closed=True, width=1.1)
        c.strek([(4, -4.2), (-8, -3)], 1.0)


def _huvud_fram(c, a, humor):
    morkhar = morkare(a.har, 0.35)
    if a.flator:
        for s in (-1, 1):
            c.form([(s * 12, 5), (s * 17, 12), (s * 16.5, 22), (s * 12.5, 26), (s * 11, 14)], a.har, 1.3)
            for y in (12, 16.5, 21):
                c.strek([(s * 11.6, y), (s * 17, y + 1)], 0.8, opacity=0.7)
            c.form([(s * 11.5, 24), (s * 16.5, 24), (s * 17.5, 29), (s * 11, 29)], "mossa_rod", 0.9, skugga=0)
    for s in (-1, 1):
        if a.har and not a.kvinna:
            c.form([(s * 12, -8), (s * 17, -2), (s * 16, 8), (s * 10, 11)], a.har, 1.2)
        c.form([(s * 13.5, -3), (s * 18, -3.5), (s * 18.5, 2), (s * 14, 5)], a.hud, 1.1, skugga=0.1)
    face = c.form([(0, -16), (12, -11), (14.8, -2), (13.6, 7), (7.5, 14), (0, 16), (-7.5, 14), (-13.6, 7), (-14.8, -2), (-12, -11)], a.hud, 1.5, skugga=0.2)
    with c.klipp(face):
        for s in (-1, 1):
            c.glaze(oval(s * 9, 5, 4.2, 3.4), HUDROD, a.rod, 1.2)
    if a.kvinna:
        for s in (-1, 1):
            c.form([(0, -15), (s * 9, -14), (s * 15.5, -5), (s * 15, 4), (s * 11.5, -3), (s * 5, -9), (0, -10)], a.har, 1.2)
    if a.skagg:
        k = a.skagg
        half = {
            "rund": [(12.5, 2), (15, 8), (11.5, 16), (5.5, 20.5)],
            "spetsig": [(12.5, 2), (14, 9), (8.5, 17), (3, 26)],
            "stort": [(12.5, 1), (17, 9), (15.5, 20), (7, 27.5)],
            "kort": [(12.5, 4), (12.5, 10), (8, 15.5), (3, 18)],
            "mustasch": None,
        }[a.skaggform]
        if half:
            bot = {"rund": 21.5, "spetsig": 29, "stort": 29, "kort": 18}[a.skaggform]
            c.form([(6, 7)] + half + [(0, bot)] + spegla(half)[::-1] + [(-6, 7), (0, 8)], k, 1.3, skugga=0.18)
            if a.skaggform != "kort":
                for x in (-5, 0.5, 5.5):
                    c.strek([(x, 13), (x * 0.85, 18.5)], 0.7, opacity=0.5)
        for s in (-1, 1):
            c.form([(0, 7), (s * 5, 5.4), (s * 11.5, 8), (s * 12.5, 11), (s * 6, 11), (0, 10)], ljusare(k, 0.15), 1.1, skugga=0.05)
    else:
        if humor == "ledsen":
            c.strek([(-4, 11.6), (0, 9.6), (4, 11.6)], 1.2)
        elif humor == "arg":
            c.strek([(-4, 10.4), (4, 10)], 1.4)
        elif humor == "lycklig":
            c.form([(-6, 8.4), (6, 8.4), (3, 13), (-3, 13)], "#7a3226", 1.1, skugga=0)
        else:
            c.strek([(-4.5, 9), (0, 11.4), (4.5, 9)], 1.2)
    n = a.nasa * (0.6 if a.kvinna or a.ung else 1.0)
    c.form(oval(0, 3, 6.4 * n, 5.6 * n), blanda(a.hud, HUDROD, 0.75), 1.35, skugga=0.12)
    c.dot(1.6, 1, 1.1 * n, "#fff3df", 0.7)
    for s in (-1, 1):
        _oga(c, s * 6.4, -4, 1.75, humor)
        _bryn(c, s * 6.6, -8.4, -s, humor, morkhar if a.har else "#6b4a30")
        if a.frakn:
            for x, y in ((7, 1.8), (9.6, 3.2), (6.2, 4.6)):
                c.dot(s * x, y, 0.65, "#a8623c", 0.8)
        if a.glasogon:
            c.ink(oval(s * 6.6, -3.6, 4.8, 4.8), closed=True, width=1.1)
    if a.glasogon:
        c.strek([(-2, -4), (2, -4)], 1.0)


def _huvud_bak(c, a):
    if a.skagg and a.skaggform in ("stort", "rund"):
        for s in (-1, 1):
            c.form([(s * 10, 2), (s * 16, 6), (s * 14, 15), (s * 7, 15)], a.skagg, 1.2)
    for s in (-1, 1):
        c.form([(s * 13.5, -3), (s * 18, -3.5), (s * 18.5, 2), (s * 14, 5)], a.hud, 1.1, skugga=0.1)
    c.form([(0, -16), (12, -11), (14.8, -2), (13.6, 7), (7.5, 13), (0, 14.5), (-7.5, 13), (-13.6, 7), (-14.8, -2), (-12, -11)], a.hud, 1.5, skugga=0.2)
    har = [(0, -16.5), (12.5, -11), (15.4, -1), (12.5, 7), (6, 9.5), (0, 8), (-6, 9.5), (-12.5, 7), (-15.4, -1), (-12.5, -11)]
    c.form(har, a.har, 1.4)
    for x in (-7, -1, 6):
        c.strek([(x, 2), (x * 1.05, 7)], 0.7, opacity=0.5)
    if a.flator:
        for s in (-1, 1):
            c.form([(s * 7, 6), (s * 12.5, 12), (s * 12, 23), (s * 8.5, 26), (s * 6, 14)], a.har, 1.3)
            for y in (12, 16.5, 21):
                c.strek([(s * 6.6, y), (s * 12.4, y + 1)], 0.8, opacity=0.7)
            c.form([(s * 7, 24), (s * 12, 24), (s * 13, 29), (s * 6.5, 29)], "mossa_rod", 0.9, skugga=0)
