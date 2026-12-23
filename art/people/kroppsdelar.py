"""
Figurernas kroppsdelar: kroppar, armar, ben, kjolar och huvuden. Allt ritas efter ett mått (Matt), så att
samma kod ger den gängliga drängen, den runda mjölnaren och pysslingen under golvet. Ansiktena beskrivs
med näsa, haka, kinder, bryn och skägg (Ansikte), så att ingen blir en annan i ny hatt.

Människorna är fyra och ett halvt till fem huvuden höga, med lite krum rygg, långa armar och stora händer
och fötter. Pysslingen är två och ett halvt huvud hög: ett barn i för stora kläder, med
runda kinder, stora ögon, mjuka öron och en trubbig liten palsternacka till näsa.
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field, replace

from people.dockstil import Duk, blanda, lapp, ljusare, lurv, mjuk, morkare, oval, spegla

HUD = "hud"
HUDROD = "hud_rod"


@dataclass(frozen=True)
class Matt:
    """Alla mått i 1×-pixlar med fötterna i origo."""
    namn: str                       # släktet, som rörelserna frågar efter: pyssling, manniska, algot, holger
    typ: str                        # kroppen; varje typ har sitt eget skelett
    huvud: tuple[float, float]      # huvudets mitt, sidovy
    r: float                        # huvudets radie: huvudena är ritade för 17
    hals: tuple[float, float]       # där huvudet vrids
    topp: float                     # kroppens överkant
    fall: float                     # tröjans fåll eller byxornas gren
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
    midja: float = 0.66
    kut: float = 3                  # hur krum ryggen är
    barm: float = 0
    kjol: float = -17               # kjolens nederkant
    hatt: float = 1.08              # hattarna är lite för stora, så att yrket syns på håll


# Människorna. Alla är av släktet manniska och delar rörelser; kropparna skiljer.
MANNISKA = Matt("manniska", "manniska", (9.5, -130), 14, (4.5, -111), -112, -57, 11, 10.5, 2.5, 15, 13.4, (-2.5, -102), 13.6,
                (25, 23), 9.6, -62, 3.2, 7.2, (29, 33), 11.6, 28, 7.8, kut=5)
LANG = replace(MANNISKA, typ="lang", huvud=(11, -139), hals=(5, -120), topp=-120, fall=-63, bak=9.5, fram=9.5, mage=1, axelbredd=13.6, hoftbredd=12, axel=(-3, -110), axel_dx=12.4,
               arm=(27, 25), armtjock=8.6, hoft_y=-68, ben_dx_fram=6.6, ben=(32, 36), bentjock=10.4, sko=29, kut=6.5)
BRED = replace(MANNISKA, typ="bred", huvud=(9, -125), r=14.4, hals=(3, -107), topp=-108, fall=-52, bak=15, fram=15, mage=4, axelbredd=21, hoftbredd=16.4, axel=(-3, -97), axel_dx=19.4,
               arm=(24, 22), armtjock=13, hoft_y=-57, ben_dx=4, ben_dx_fram=8.6, ben=(27, 30), bentjock=13.4, sko=29, hand=9, kut=6)
RUND = replace(MANNISKA, typ="rund", huvud=(7, -122), r=14.4, hals=(2.5, -104), topp=-104, fall=-49, bak=15, fram=15.5, mage=11, axelbredd=16.4, hoftbredd=20.5, axel=(-3, -94), axel_dx=15.4,
               arm=(22.5, 21), armtjock=10.8, hoft_y=-54, ben_dx=4, ben_dx_fram=9.4, ben=(25, 29), bentjock=12.6, sko=27, kut=2, midja=0.7)
POJKE = replace(MANNISKA, typ="pojke", huvud=(7, -112), r=13.8, hals=(3.4, -95), topp=-95, fall=-50, bak=9, fram=8.6, mage=1, axelbredd=12, hoftbredd=11, axel=(-2, -87), axel_dx=11,
                arm=(21, 20), armtjock=8, hoft_y=-54, ben_dx_fram=6, ben=(25, 29), bentjock=9.6, sko=27, hand=7.4, kut=3)
STADIG = Matt("manniska", "stadig", (7, -122), 14, (3, -105), -105, -50, 17, 15.5, 10, 18.5, 23.5, (-2, -96), 17.5,
              (22.5, 21), 12, -56, 3.5, 7, (26, 30), 11, 24, 7.2, kut=3, barm=7, kjol=-15)
SMAL = replace(STADIG, typ="smal", huvud=(7.5, -123), r=13.6, hals=(3, -106), topp=-106, bak=11, fram=10.5, mage=2, axelbredd=13, hoftbredd=16, axel=(-2, -97), axel_dx=12.4, arm=(23, 21.5), armtjock=9, barm=4.5, sko=23, hand=6.8)
GUMMA = replace(STADIG, typ="gumma", huvud=(14, -106), r=13.8, hals=(8, -91), topp=-92, fall=-45, bak=13.5, fram=12, mage=5, axelbredd=14, hoftbredd=18.5, axel=(0, -83), axel_dx=13.4, arm=(20.5, 19), armtjock=9.8, hoft_y=-50,
                ben=(23, 27), kut=9, barm=5, kjol=-13)
ALGOT = Matt("algot", "algot", (11, -113), 15.5, (6, -96), -95, -41, 15, 14, 9, 16.5, 19, (-1, -87), 16,
             (22, 20.5), 10.6, -46, 4, 8.6, (21, 25), 12.5, 28, 8.0, kut=7)
HOLGER = Matt("holger", "holger", (7, -143), 16, (3, -124), -124, -61, 17, 18, 15, 21.5, 22.5, (-4, -113), 20.5,
              (27, 24.5), 12.4, -66, 4.5, 9.6, (31, 35), 13, 28, 8.6, kut=2, midja=0.7)


# Pysslingarna: som barn i för stora kläder.
PYSSLING = Matt("pyssling", "pyssling", (3.5, -72), 17, (1.5, -57), -57, -22, 13, 13, 3, 11.5, 17.5, (-1, -49), 12,
                (15.5, 14.5), 8.2, -29, 4, 6.2, (13.5, 15.5), 6.6, 19, 6.6, kut=2.5, kjol=-11, hatt=0.96)
P_RUND = replace(PYSSLING, typ="p_rund", bak=17, fram=17, mage=7, axelbredd=15, hoftbredd=22.5, axel_dx=15.6, armtjock=9.6, ben_dx_fram=7.6, bentjock=7.6, hand=7.2)
P_LANG = replace(PYSSLING, typ="p_lang", huvud=(4.5, -80), r=16, hals=(2, -66), topp=-66, fall=-26, bak=11, fram=10.5, mage=1.5, axelbredd=10, hoftbredd=14.5, axel=(-1, -58), axel_dx=10.6, arm=(18, 17),
                 armtjock=7.4, hoft_y=-34, ben=(16, 18), bentjock=6)
P_LITEN = replace(PYSSLING, typ="p_liten", huvud=(3, -62), r=16.4, hals=(1.4, -48), topp=-48, fall=-21, bak=10.5, fram=10.5, mage=2, axelbredd=9.6, hoftbredd=13, axel=(-1, -41.5), axel_dx=10, arm=(13, 12.5),
                  armtjock=7, hoft_y=-25, ben=(11.5, 13.5), bentjock=6.6, sko=17.5, hand=6)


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
    skor: str = "kanga"                 # kanga, stovel, trasko, bar
    sko: str = "#5d432f"
    strumpa: str | None = None          # sockor upp på vaden
    byxliv: bool = False                # byxan går upp till midjan (människor)
    hangslen: str | None = None
    ett_hangsle: bool = False
    haklapp: bool = False               # snickarbyxans bröstlapp
    balte: str | None = None
    snore: bool = False                 # ett snöre i stället för bälte
    forklade: str | None = None
    forklademonster: object = None
    forkladebrost: bool = False         # förklädet går upp på bröstet
    vast: str | None = None
    scarf: str | None = None
    lapp: str | None = None
    knalapp: str | None = None
    kjol: str | None = None
    kjolmonster: object = None
    knappar: str | None = None
    krage: str | None = None
    ficka: str | None = None            # nasduk, tumstock, klocka
    rand: str | None = None             # stickad mudd i halsen och nertill
    flott: bool = False                 # mjöl, sot eller damm
    flottfarg: str = "#ffffff"
    bindel: bool = False                # uppbådets armbindel
    stor_bindel: bool = False           # sydd åt en vuxen
    extra: tuple = field(default_factory=tuple)


# ---------------------------------------------------------------------------
# Kroppen


def _sidkontur(m: Matt, oppen: bool):
    """Krum rygg, svank och mage. oppen: byxbak som går ner i benen, annars en fåll."""
    t, f = m.topp, m.fall
    h = f - t
    hx = m.hals[0]
    rygg = [(hx - 4.5, t - 1), (-m.bak * 0.62 - m.kut * 0.6, t + h * 0.08), (-m.bak * 0.86 - m.kut, t + h * 0.25), (-m.bak * 0.9 - m.kut * 0.6, t + h * 0.45),
            (-m.bak * 0.84, t + h * 0.66)]
    mage = [(m.fram * 0.86 + m.mage, t + h * 0.66), (m.fram * 0.84 + m.mage * 0.72 + m.barm * 0.55, t + h * 0.5), (m.fram * 0.8 + m.mage * 0.2 + m.barm, t + h * 0.32),
            (m.fram * 0.7 + m.barm * 0.3, t + h * 0.14), (hx + 5, t)]
    if oppen:
        ner = [(-m.bak * 0.98, t + h * 0.84), (-m.bak * 0.8, f + 2), (0, f + 5), (m.fram * 0.62, f + 2), (m.fram * 0.82 + m.mage * 0.55, t + h * 0.84)]
    else:
        ner = [(-m.bak * 1.02, t + h * 0.84), (-m.bak * 1.16, f - 1, 1), (-m.bak * 0.4, f + 1.6), (m.fram * 0.4, f + 0.4), (m.fram * 1.12 + m.mage * 0.8, f - 1.6, 1),
               (m.fram * 0.98 + m.mage, t + h * 0.84)]
    return rygg + ner + mage


def _framkontur(m: Matt, oppen: bool):
    t, f = m.topp, m.fall
    h = f - t
    a, b = m.axelbredd, m.hoftbredd
    g = max(b * 0.92, a * 0.86) + m.mage * 0.35
    ovan = [(5, t - 0.5), (a * 0.66, t + h * 0.05), (a * 0.98, t + h * 0.17), (a * 0.94, t + h * 0.34), (g * 0.96, t + h * 0.56), (g, t + h * 0.72)]
    if oppen:
        half = ovan + [(b, t + h * 0.88), (b * 0.86, f + 3)]
        return [(0, t + 0.5)] + half + [(0, f + 1)] + spegla(half)[::-1]
    half = ovan + [(max(b, g) * 1.03, f - 1.4, 1)]
    return [(0, t + 0.5)] + half + [(b * 0.4, f + 1.4), (-b * 0.3, f + 0.2)] + spegla(half)[::-1]


def _rem(c: Duk, pts, bredd, farg):
    c.band(pts, bredd, farg, ink=0.7)


def _hals(c: Duk, m: Matt, vy: str, hud: str):
    """Halsen hör till kroppen; huvudet ligger ovanpå och täcker dess överkant."""
    b = m.r * 0.36
    hx, hy = (m.huvud[0], m.huvud[1]) if vy == "sida" else (0, m.huvud[1])
    x0 = m.hals[0] if vy == "sida" else 0
    c.lank([(hx - b - 1, hy + 4), (x0 - b - 0.6, m.topp + 2)], [(hx + b - 1, hy + 4), (x0 + b + 0.6, m.topp + 3)], hud, 1.2, skugga=0.3)


def kropp(c: Duk, m: Matt, d: Drakt, vy: str, hud: str = HUD) -> None:
    side = vy == "sida"
    t, f = m.topp, m.fall
    h = f - t
    mid = t + h * m.midja
    fr = m.fram + m.mage
    if m.namn != "pyssling":
        _hals(c, m, vy, hud)
    oppen = d.byxliv and not d.kjol
    slapp = oppen or bool(d.kjol)          # nederkanten går ihop med byxbenen eller kjolen
    pts = mjuk(_sidkontur(m, oppen) if side else _framkontur(m, oppen))
    x0, x1 = min(p[0] for p in pts) - 3, max(p[0] for p in pts) + 3
    # Färgen ända ut i nederkanten, annars syns skarven mot benen
    hel = [(x - 0.5, y + (9 if y > f - 5 else 0.5)) for x, y in pts] if slapp else None
    if oppen:
        # Skjortan slutar under linningen, annars lyser den fram i byxbakens kant
        c.yta(pts, d.byxor, fyll=hel)
        with c.klipp(pts):
            c.yta([(x0 - 4, t - 8), (x1 + 4, t - 8), (x1 + 4, mid + 6), (x0 - 4, mid + 6)], d.farg)
    else:
        c.yta(pts, d.farg, fyll=hel)
    if d.monster:
        with c.klipp(pts):
            d.monster(c, pts)

    def falt(poly, farg, monster=None, ink=1.0, skugga=0.0):
        q = mjuk(poly)
        with c.klipp(pts):
            c.yta(q, farg, 0.35, fyll=[(x - 0.4, y + (9 if y > f - 5 else 0)) for x, y in q] if slapp else None)
            if monster:
                with c.klipp(q):
                    monster(c, q)
            if skugga:
                c.skugga(q, skugga)
            c.kontur(q, ink)

    def veck(*streck, bredd=0.75, opacity=0.6):
        with c.klipp(pts):
            for s in streck:
                c.strek(s, bredd, opacity=opacity)

    if d.vast:
        if side:
            falt([(x0 - 4, t - 6, 1), (fr * 0.3, t - 6, 1), (fr * 0.55, t + h * 0.3), (fr * 0.74, t + h * 0.55), (fr * 0.62, mid + 5, 1), (x0 - 4, mid + 3, 1)], d.vast)
        elif vy == "bak":
            falt([(x0 - 4, t - 6, 1), (x1 + 4, t - 6, 1), (x1 + 4, mid + 4, 1), (0, mid + 5), (x0 - 4, mid + 4, 1)], d.vast)
        else:
            for s in (-1, 1):
                falt([(s * (x1 + 4), t - 6, 1), (s * 6, t - 6, 1), (s * 2.2, t + h * 0.4), (s * 3.4, mid + 5, 1), (s * (x1 + 4), mid + 2, 1)], d.vast)
    if d.byxliv:
        # Skjortan påsar sig lite över linningen
        falt([(x0 - 4, mid + 1, 1), (x0 * 0.4, mid + 2.4), (x1 * 0.4, mid + 1), (x1 + 4, mid + 0.4, 1), (x1 + 4, f + 12, 1), (x0 - 4, f + 12, 1)], d.byxor, d.byxmonster)
        if side:
            veck([(m.fram * 0.55 + m.mage * 0.5, mid + 3), (m.fram * 0.3, f - 5)], [(-m.bak * 0.72, f - 5), (-m.bak * 0.2, f - 1)], [(m.fram * 0.1, mid + 2), (0, mid + 7)])
        elif vy == "fram":
            veck([(0.4, mid + 2), (0, f + 1)], [(-m.hoftbredd * 0.5, f - 2), (-1.5, f - 6)], [(m.hoftbredd * 0.55, f - 1), (2, f - 5)], bredd=0.85)
        else:
            veck([(0, mid + 3), (0.4, f + 1)], [(-m.hoftbredd * 0.75, mid + 6), (-m.hoftbredd * 0.3, mid + 7), (-m.hoftbredd * 0.32, f - 3)], bredd=0.85)
    if d.haklapp:
        if side:
            falt([(fr * 0.42, t + h * 0.27, 1), (fr + 6, t + h * 0.24, 1), (fr + 6, mid + 4, 1), (fr * 0.1, mid + 4, 1)], d.byxor, d.byxmonster)
        elif vy == "fram":
            w = m.axelbredd * 0.6
            falt([(-w, t + h * 0.27, 1), (w, t + h * 0.25, 1), (w * 1.2, mid + 4, 1), (-w * 1.2, mid + 4, 1)], d.byxor, d.byxmonster)
            falt([(-w * 0.45, t + h * 0.38, 1), (w * 0.5, t + h * 0.38, 1), (w * 0.45, t + h * 0.55), (-w * 0.4, t + h * 0.55)], ljusare(d.byxor, 0.12), ink=0.7)
    # Tyget: veck från armhålan, över magen och där tröjan påsar sig
    if side:
        veck([(-m.bak * 0.1, t + h * 0.2), (m.fram * 0.45, t + h * 0.34)], [(-m.bak * 0.7, mid - 1), (-m.bak * 0.25, mid - 4.5)], [(m.fram * 0.7 + m.mage * 0.6, mid - 1.5), (m.fram * 0.25, mid - 4)])
    else:
        veck([(-m.axelbredd * 0.8, t + h * 0.24), (-m.axelbredd * 0.45, t + h * 0.36)], [(m.axelbredd * 0.8, t + h * 0.24), (m.axelbredd * 0.5, t + h * 0.34)],
             [(m.hoftbredd * 0.6, mid - 1), (m.hoftbredd * 0.3, mid - 5)], [(-m.hoftbredd * 0.7, mid - 1), (-m.hoftbredd * 0.45, mid - 4)])
    if d.hangslen:
        with c.klipp(pts):
            if side:
                bak = [(-m.bak * 0.7, mid + 3), (-m.bak * 0.6 - m.kut * .4, t + h * 0.3), (m.hals[0] - 3, t - 1)]
                _rem(c, bak + [(m.fram * 0.62, t + h * 0.18), (m.fram * 0.62 + m.mage * 0.45, t + h * 0.4), (m.fram * 0.6 + m.mage * 0.6, mid + 3 if not d.haklapp else t + h * 0.3)], 2.0, d.hangslen)
            elif vy == "fram":
                for s in ((1,) if d.ett_hangsle else (-1, 1)):
                    y = t + h * 0.3 if d.haklapp else mid + 3
                    _rem(c, [(s * m.axelbredd * 0.55, t - 2), (s * m.axelbredd * 0.62, t + h * 0.3), (s * m.axelbredd * 0.48, y)], 2.1, d.hangslen)
                    c.dot(s * m.axelbredd * 0.48, y, 1.2, "#d9c08a")
            else:
                for s in ((1,) if d.ett_hangsle else (-1, 1)):
                    _rem(c, [(s * m.axelbredd * 0.55, t - 2), (0, t + h * 0.42), (-s * m.hoftbredd * 0.45, mid + 3)], 2.1, d.hangslen)
    if d.forklade:
        _forklade_liv(c, m, d, vy, pts, falt, mid, x0, x1, fr)
    if d.balte:
        with c.klipp(pts):
            y = mid + (3.4 if d.byxliv else 1)
            _rem(c, [(x0, y), (0, y + 1.6), (x1, y)], 2.4, d.balte)
            if vy != "bak":
                x = fr * 0.8 if side else 1
                c.form([(x - 2, y - 0.5, 1), (x + 2, y - 0.5, 1), (x + 2, y + 3.4, 1), (x - 2, y + 3.4, 1)], "#c9a24a", 0.8, skugga=0)
    if d.snore:
        y = mid + (3.2 if d.byxliv else 0)
        with c.klipp(pts):
            c.band([(x0, y), (0, y + 1.8), (x1, y - 0.4)], 1.5, "#cdb27a", 0.7)
        if vy != "bak":
            x = m.fram * 0.45 + m.mage * 0.5 if side else 2
            for dx, dy in ((-3.4, 6.5), (1.5, 8)):
                c.band([(x, y + 1.4), (x + dx * 0.6, y + dy * 0.5), (x + dx, y + dy)], 1.2, "#cdb27a", 0.6)
            for s in (-1, 1):
                c.strek([(x, y + 1), (x + s * 3.6, y - 2), (x + s * 4, y + 1.6), (x, y + 1.6)], 1.2, "#8a6f42")
    if d.knappar and vy != "bak":
        for q in (0.18, 0.33, 0.48):
            x = m.fram * 0.72 + m.mage * 0.2 + (m.mage * 0.7 + m.barm) * (q - 0.1) if side else 0.6
            c.dot(x, t + h * q, 1.15, color=d.knappar)
    if d.ficka == "klocka" and vy != "bak":
        x = fr * 0.42 if side else -m.axelbredd * 0.35
        c.strek([(x + (fr * 0.42 if side else m.axelbredd * 0.35), mid - 9), (x + 4, mid - 3.5), (x, mid - 5)], 1.5, "#d6a53a", spets=False)
    if d.lapp:
        x, y = (m.fram * 0.3, t + h * 0.82) if side else (m.axelbredd * 0.42, t + h * 0.8) if vy == "fram" else (-m.axelbredd * 0.36, t + h * 0.76)
        s = 1.0 if m.r > 14.8 or m.namn != "pyssling" else 0.8
        lapp(c, x, y, 7.5 * s, 7 * s, d.lapp, 0.14 if vy != "bak" else -0.16)
    if d.rand and not oppen:
        with c.klipp(pts):
            for q in mjuk([(x0, f - 3.4), (0, f - 2), (x1, f - 4)], closed=False, step=2.6):
                c.strek([(q[0], q[1] - 0.8), (q[0] - 0.2, q[1] + 5)], 0.65, opacity=0.65, spets=False)
            c.strek([(x0, f - 5), (0, f - 3.4), (x1, f - 5.4)], 0.8)
    if d.flott:
        with c.klipp(pts):
            for i in range(6):
                c.glaze(oval(c.rng.uniform(x0 + 5, x1 - 5), c.rng.uniform(t + 6, f - 3), 4, 3), d.flottfarg, 0.55, 0.9)
    if slapp:
        with c.klipp(pts):
            c.skugga([(x, y + (14 if y > f - 5 else 0)) for x, y in pts], 0.32, dy=0.0)
    else:
        c.skugga(pts, 0.32)
    if d.vast and side:
        c.strek([(-m.bak * .3, t + h * .1), (-m.bak * .62, t + h * .3), (m.fram * .1, t + h * .34)], 0.8, opacity=0.5)
    c.kontur(pts, 1.45 * 0.86, utom=(lambda x, y: y > f + 0.5) if slapp else None)
    if d.krage:
        y = t + 1
        if side:
            c.form([(m.hals[0] - 6, y - 3), (m.hals[0] + 1, y + 0.5), (m.hals[0] + 7, y - 1.5), (m.hals[0] + 8, y + 4, 1), (m.hals[0] + 1, y + 4), (m.hals[0] - 7, y + 1.5)], d.krage, 1.1, skugga=0.1)
        elif vy == "fram":
            for s in (-1, 1):
                c.form([(s * 6.5, y - 3), (s * 0.6, y + 2), (s * 3.4, y + 6.5, 1), (s * 8.5, y + 1.5)], d.krage, 1.1, skugga=0.1)
        else:
            c.form([(-7, y - 3), (0, y - 4), (7, y - 3), (7.5, y + 1), (0, y + 2.4), (-7.5, y + 1)], d.krage, 1.1, skugga=0.1)
    if d.ficka == "nasduk":
        x, y = {"sida": (-m.bak * 0.5, mid + 6), "fram": (-m.hoftbredd * 0.72, mid + 6), "bak": (m.hoftbredd * 0.5, mid + 6)}[vy]
        c.form([(x - 3, y), (x - 4.5, y + 8, 1), (x - 1, y + 6), (x + 1.5, y + 10, 1), (x + 3, y + 1)], "#b8402f", 0.9, skugga=0.1)
        c.dot(x - 1, y + 3, 0.6, "#fbf3e2")
        c.dot(x + 1, y + 6, 0.6, "#fbf3e2")
    if d.ficka == "tumstock" and vy != "bak":
        x, y = (m.fram * 0.62 + m.mage * 0.3, t + h * 0.45) if side else (m.axelbredd * 0.14, t + h * 0.45)
        c.form([(x - 1.6, y - 9, 1), (x + 1.8, y - 9.4, 1), (x + 1.8, y, 1), (x - 1.4, y, 1)], "#e6bf45", 0.8, skugga=0)
        for i in range(3):
            c.dot(x, y - 7 + i * 2.6, 0.4)
    if d.scarf:
        halsduk(c, m, d.scarf, vy)
    for e in d.extra:
        e(c, m, vy)


def _forklade_liv(c, m, d, vy, pts, falt, mid, x0, x1, fr):
    t, f = m.topp, m.fall
    h = f - t
    top = t + h * 0.24 if d.forkladebrost else mid - 2
    if vy == "sida":
        falt([(m.fram * 0.4, top, 1), (fr + 8, top - 1, 1), (fr + 8, f + 12, 1), (-m.bak * 0.16, f + 12, 1), (m.fram * 0.02, mid)], d.forklade, d.forklademonster)
        with c.klipp(pts):
            _rem(c, [(-m.bak * 1.3, mid - 0.5), (m.fram * 0.1, mid + 0.8)], 1.5, d.forklade)
            if d.forkladebrost:
                _rem(c, [(m.hals[0] - 1, t - 2), (m.fram * 0.55, top + 0.5)], 1.5, d.forklade)
    elif vy == "fram":
        w = m.axelbredd * 0.66
        poly = [(-m.hoftbredd * 0.78, f + 12, 1), (-m.hoftbredd * 0.74, mid, 1)]
        if d.forkladebrost:
            poly += [(-w, top, 1), (w, top - 1, 1)]
        poly += [(m.hoftbredd * 0.74, mid, 1), (m.hoftbredd * 0.78, f + 12, 1)]
        with c.klipp(pts):
            _rem(c, [(x0, mid), (0, mid + 1), (x1, mid)], 1.5, d.forklade)
            if d.forkladebrost:
                for s in (-1, 1):
                    _rem(c, [(s * 6, t - 2), (s * w * 0.9, top)], 1.5, d.forklade)
        falt(poly, d.forklade, d.forklademonster)
    else:
        with c.klipp(pts):
            _rem(c, [(x0, mid), (0, mid + 1), (x1, mid)], 1.7, d.forklade)
            if d.forkladebrost:
                for s in (-1, 1):
                    _rem(c, [(s * m.axelbredd * 0.5, t - 2), (-s * m.axelbredd * 0.5, mid)], 1.5, d.forklade)
        for s in (-1, 1):
            c.form([(0, mid), (s * 6, mid - 4), (s * 7.5, mid + 1.5), (s * 1, mid + 1)], d.forklade, 0.9, skugga=0.1)
            c.strek([(0, mid + 1), (s * 3, mid + 10)], 1.4)


def halsduk(c: Duk, m: Matt, farg: str, vy: str) -> None:
    y, k = m.topp + 1, 0.72 if m.namn == "pyssling" else 1
    hx = m.hals[0]
    if vy == "sida":
        c.form([(hx + 2 * k, y + 4 * k), (hx + 5 * k, y + 17 * k, 1), (hx + 11 * k, y + 15 * k, 1), (hx + 8 * k, y + 3 * k)], farg, 1.1)
        c.form([(hx - 8 * k, y - 4 * k), (hx, y - 1.5 * k), (hx + 7.5 * k, y - 4 * k), (hx + 9 * k, y + 2.5 * k), (hx + 1, y + 6 * k), (hx - 10 * k, y + 2 * k)], farg, 1.3)
        c.strek([(hx - 7 * k, y), (hx, y + 2 * k), (hx + 6 * k, y)], 0.7, opacity=0.6)
    else:
        if vy == "fram":
            c.form([(2 * k, y + 4 * k), (4 * k, y + 19 * k, 1), (11 * k, y + 17 * k, 1), (8 * k, y + 3 * k)], farg, 1.1)
        c.form([(-9 * k, y - 4 * k), (0, y - 1 * k), (9 * k, y - 4 * k), (11 * k, y + 2 * k), (0, y + 6.5 * k), (-11 * k, y + 2 * k)], farg, 1.3)
        c.strek([(-8 * k, y), (0, y + 2.4 * k), (8 * k, y)], 0.7, opacity=0.6)


def kjol(c: Duk, m: Matt, d: Drakt, vy: str) -> None:
    """Kjolen hänger från midjan och täcker låren."""
    y0, langd = m.fall - 6, m.kjol
    side = vy == "sida"
    wt = m.bak * 1.06 if side else m.hoftbredd * 1.04
    wf = m.fram * 1.04 + m.mage * 0.8 if side else wt
    wb = 5 if m.namn == "pyssling" else 7
    pts = mjuk([(-wt, y0, 1), (wf, y0, 1), (wf + 2.5, (y0 + langd) / 2), (wf + wb, langd - 1, 1), ((wf + wb) * 0.55, langd + 2), (1, langd - 0.4),
                (-(wt + wb) * 0.5, langd + 1.8), (-wt - wb, langd - 1.4, 1), (-wt - 3, (y0 + langd) / 2)])
    c.yta(pts, d.kjol)
    if d.kjolmonster:
        with c.klipp(pts):
            d.kjolmonster(c, pts)
    if d.forklade and vy != "bak":
        a0 = -m.bak * 0.16 if side else -m.hoftbredd * 0.78
        a1 = wf + wb + 6 if side else m.hoftbredd * 0.78
        q = mjuk([(a0, y0 - 5, 1), (a1, y0 - 5, 1), (a1 + (0 if side else 2), langd - 7, 1), ((a0 * 0.4 + a1 * 0.6), langd - 4.5), (a0 * 0.7 + a1 * 0.3, langd - 6), (a0 - (2 if not side else 1), langd - 5, 1)])
        with c.klipp(pts):
            c.yta(q, d.forklade, 0.35)
            if d.forklademonster:
                with c.klipp(q):
                    d.forklademonster(c, q)
            c.kontur(q, 1.0)
            for x in (0.3, 0.7):
                xx = a0 + (min(a1, wf + wb) - a0) * x
                c.strek([(xx, langd - 6), (xx - 0.8, y0 + (langd - y0) * 0.35)], 0.7, opacity=0.5)
    c.skugga(pts, 0.3)
    for x, k in ((-0.85, 0.5), (-0.5, 0.3), (0.3 if vy == "bak" else 0.88, 0.4)):
        xx = (wt + wb if x < 0 else wf + wb) * x
        c.strek([(xx, langd - 1), (xx * 0.86, y0 + (langd - y0) * k)], 0.8, opacity=0.55)
    c.kontur(pts, 1.25, utom=lambda x, y: y < y0 + 1)


# ---------------------------------------------------------------------------
# Armar och ben. Ritade i vila, rakt ner från fästet, som är origo.


def overarm(c: Duk, m: Matt, d: Drakt, vy: str = "sida") -> None:
    """Från sidan går axeln ihop med tröjan. Framifrån och bakifrån ligger armen utanpå och har en axelsöm."""
    f = d.arm or d.farg
    ln, t = m.arm[0], m.armtjock
    c.lank([(-t * 0.5, 0), (-t * 0.6, ln * 0.45), (-t * 0.52, ln)], [(t * 0.52, 0), (t * 0.5, ln * 0.5), (t * 0.5, ln)], f, 1.4,
           monster=d.armmonster or (d.monster if not d.arm else None), botten=1.0, topp=1.1 if d.vast or vy != "sida" else None)
    c.strek([(-t * 0.5, ln * 0.8), (t * 0.05, ln * 0.7)], 0.7, opacity=0.6)
    c.strek([(t * 0.46, ln * 0.86), (-t * 0.02, ln * 0.92)], 0.7, opacity=0.55)
    if d.bindel:
        from people.armedelar import bindel
        bindel(c, ln, t, d.stor_bindel)


def _hand(c: Duk, m: Matt, ln: float, hud: str, oppen: bool) -> None:
    """Stora händer. Öppen hänger den med fingrarna lite krökta; annars är den knuten om det den håller."""
    r = m.hand
    if oppen:
        c.form([(-r * 0.4, ln - 2), (-r * 0.72, ln + r * 0.5), (-r * 0.55, ln + r * 1.15), (-r * 0.1, ln + r * 1.72), (r * 0.28, ln + r * 1.7), (r * 0.52, ln + r * 1.2),
                (r * 0.62, ln + r * 0.55), (r * 0.4, ln - 2)], hud, 1.2, skugga=0.12, utom=lambda x, y: y < ln + 0.6)
        for x in (-0.28, 0.02, 0.28):
            c.strek([(r * x, ln + r * 0.95), (r * (x + 0.06), ln + r * 1.6)], 0.7, opacity=0.75)
        c.form([(r * 0.3, ln + r * 0.05), (r * 0.98, ln + r * 0.5), (r * 1.05, ln + r * 1.05), (r * 0.72, ln + r * 1.08), (r * 0.42, ln + r * 0.62)], hud, 1.0, skugga=0)
    else:
        c.form([(-r * 0.4, ln - 2), (-r * 0.82, ln + r * 0.35), (-r * 0.72, ln + r * 0.95), (-r * 0.15, ln + r * 1.2), (r * 0.5, ln + r * 1.12), (r * 0.85, ln + r * 0.7),
                (r * 0.7, ln + r * 0.1), (r * 0.4, ln - 2)], hud, 1.2, skugga=0.14, utom=lambda x, y: y < ln + 0.6)
        for x in (-0.32, 0.04, 0.4):
            c.strek([(r * x, ln + r * 0.62), (r * (x + 0.02), ln + r * 1.1)], 0.7, opacity=0.8)
        c.form([(-r * 0.2, ln + r * 0.12), (r * 0.55, ln + r * 0.2), (r * 0.62, ln + r * 0.52), (-r * 0.1, ln + r * 0.52)], hud, 0.85, skugga=0)


def underarm(c: Duk, m: Matt, d: Drakt, hud: str = HUD, oppen: bool = False) -> None:
    f = d.arm or d.farg
    ln, t = m.arm[1], m.armtjock
    if m.namn == "pyssling":
        t *= 0.95
    if d.bar_arm:
        c.lank([(-t * 0.36, 0), (-t * 0.42, ln * 0.35), (-t * 0.3, ln)], [(t * 0.36, 0), (t * 0.38, ln * 0.4), (t * 0.28, ln)], hud, 1.2, skugga=0.2)
        for y in (0.45, 0.6, 0.72):
            c.strek([(-t * 0.1, ln * y), (t * 0.08, ln * y + 1.8)], 0.55, opacity=0.5)
        _hand(c, m, ln, hud, oppen)
        c.lank([(-t * 0.46, 0), (-t * 0.46, 1.5)], [(t * 0.46, 0), (t * 0.46, 1.5)], f, 0.9, skugga=0, rak=True)
        c.form([(-t * 0.62, -2.5, 1), (t * 0.6, -2.5, 1), (t * 0.64, 3, 1), (0, 4.4), (-t * 0.62, 3.4, 1)], ljusare(f, 0.18), 1.1, skugga=0.2)
        return
    _hand(c, m, ln, hud, oppen)
    c.lank([(-t * 0.5, 0), (-t * 0.56, ln * 0.4), (-t * 0.44, ln - 2)], [(t * 0.5, 0), (t * 0.5, ln * 0.4), (t * 0.46, ln - 2)], f, 1.4,
           monster=d.armmonster or (d.monster if not d.arm else None))
    c.form([(-t * 0.5, ln - 4, 1), (t * 0.5, ln - 4.2, 1), (t * 0.5, ln, 1), (-t * 0.5, ln + 0.3, 1)], ljusare(f, 0.12), 1.0, skugga=0.1)
    c.strek([(-t * 0.5, 2.5), (t * 0.02, 4)], 0.7, opacity=0.6)


def lar(c: Duk, m: Matt, d: Drakt) -> None:
    ln, t = m.ben[0], m.bentjock
    if d.kjol and m.namn != "pyssling":
        t *= 0.8
    c.lank([(-t * 0.68, -2), (-t * 0.64, ln * 0.4), (-t * 0.5, ln)], [(t * 0.68, -2), (t * 0.63, ln * 0.5), (t * 0.5, ln)], d.byxor, 1.4, monster=d.byxmonster, botten=0.9)
    c.strek([(t * 0.5, ln * 0.84), (0, ln * 0.92)], 0.7, opacity=0.6)
    c.strek([(-t * 0.5, ln * 0.7), (-t * 0.1, ln * 0.8)], 0.7, opacity=0.5)


def vad(c: Duk, m: Matt, d: Drakt, vy: str, hud: str = HUD) -> None:
    """Underbenet med skon. Sidovyns sko pekar åt höger."""
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h = s * 0.34
    tunn = t * 0.56 if m.namn != "pyssling" else t * 0.72
    if d.skor == "stovel":
        c.lank([(-t * 0.5, 0), (-t * 0.52, ln * 0.3)], [(t * 0.5, 0), (t * 0.5, ln * 0.3)], d.byxor, 1.4, monster=d.byxmonster)
        _stovel(c, m, d, vy)
        return
    if d.skor == "bar" or d.strumpa:
        under = hud if d.skor == "bar" else d.strumpa
        c.lank([(-tunn * 0.55, 0), (-tunn * 0.62, ln * 0.4), (-tunn * 0.44, ln - h * 0.6)], [(tunn * 0.5, 0), (tunn * 0.5, ln * 0.4), (tunn * 0.42, ln - h * 0.6)], under, 1.2, skugga=0.2)
        if d.strumpa and d.skor != "bar":
            for y in (0.58, 0.72):
                c.strek([(-tunn * 0.5, ln * y), (tunn * 0.1, ln * y + 1.2), (tunn * 0.46, ln * y - 0.4)], 0.7, opacity=0.6)
        if not d.kjol:
            k = 0.3
            c.lank([(-t * 0.5, 0), (-t * 0.56, ln * k)], [(t * 0.5, 0), (t * 0.56, ln * k)], d.byxor, 1.3, monster=d.byxmonster, botten=1.0)
        _sko(c, m, d, vy, hud)
        return
    _sko(c, m, d, vy, hud)
    # Byxbenet är för långt och lägger sig i veck över skon
    kant = ln - h * 0.95
    fram = 0.72 if vy == "sida" else 0.62
    q = c.lank([(-t * 0.5, 0), (-t * 0.46, ln * 0.28), (-t * 0.56, ln * 0.5), (-t * 0.48, ln * 0.64), (-t * 0.62, ln * 0.76), (-t * 0.6, kant)],
               [(t * 0.5, 0), (t * 0.5, ln * 0.2), (t * 0.42, ln * 0.42), (t * 0.54, ln * 0.62), (t * 0.48, ln * 0.7), (t * fram, kant + 0.6)], d.byxor, 1.4, monster=d.byxmonster, rak=True)
    with c.klipp(q):
        c.strek([(-t * 0.6, ln * 0.56), (0, ln * 0.62), (t * 0.35, ln * 0.55)], 0.75, opacity=0.65)
        c.strek([(t * 0.6, ln * 0.7), (0, ln * 0.74)], 0.75, opacity=0.65)
    c.strek([(-t * 0.64, kant), (-t * 0.1, kant + 2.4), (t * fram, kant + 0.6)], 1.1, spets=False)
    if d.knalapp:
        lapp(c, t * 0.06, 3.4, t * 0.66, 7, d.knalapp, 0.1)


def _sko(c, m, d, vy, hud):
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h = s * 0.34
    b = t * 0.5 if m.namn != "pyssling" else t * 0.6
    if d.skor == "bar":
        b *= 0.9
        if vy == "sida":
            c.form([(-b * 0.75, ln - h * 1.1), (b * 0.6, ln - h * 1.1), (s * 0.34, ln - h * 0.62), (s * 0.62, ln - h * 0.66), (s * 0.72, ln - h * 0.25), (s * 0.66, ln, 1),
                    (-b * 0.9, ln, 1), (-b * 1.15, ln - h * 0.4)], hud, 1.2, skugga=0.2)
            for x in (0.5, 0.6):
                c.strek([(s * x, ln - h * 0.62), (s * (x + 0.02), ln - h * 0.18)], 0.75)
        else:
            w = b * 1.55
            dr = h * 0.3 if vy == "fram" else 0
            c.form([(-b * 0.7, ln - h * 1.1), (b * 0.7, ln - h * 1.1), (w, ln - h * 0.2), (w * 0.8, ln + dr), (-w * 0.8, ln + dr), (-w, ln - h * 0.2)], hud, 1.2, skugga=0.15)
            if vy == "fram":
                for x in (-0.4, 0, 0.4):
                    c.strek([(w * x, ln - h * 0.1), (w * x, ln + dr)], 0.75)
        return
    if d.skor == "trasko":
        tra = "#cda269"
        if vy == "sida":
            c.form([(-b * 1.1, ln - h * 0.9), (b * 0.5, ln - h * 0.7), (s * 0.3, ln - h * 1.12), (s * 0.56, ln - h * 0.95), (s * 0.8, ln - h * 0.98), (s * 0.74, ln - h * 0.4), (s * 0.5, ln, 1),
                    (s * 0.2, ln - 1.6), (0, ln, 1), (-b * 1.2, ln, 1)], tra, 1.3, skugga=0.25)
            c.strek([(s * 0.1, ln - h * 0.5), (s * 0.5, ln - h * 0.55)], 0.6, "#8a6438", 0.8)
        else:
            w = b * 1.5
            dr = h * 0.25 if vy == "fram" else 0
            c.form([(-w * 0.8, ln - h * 0.95), (w * 0.8, ln - h * 0.95), (w, ln - h * 0.3), (w * 0.7, ln + dr, 1), (-w * 0.7, ln + dr, 1), (-w, ln - h * 0.3)], tra, 1.3, skugga=0.25)
        return
    if vy == "sida":
        c.form([(-b * 1.05, ln - h * 1.5), (b * 0.9, ln - h * 1.5), (b * 1.1, ln - h * 0.95), (s * 0.46, ln - h * 0.8), (s * 0.7, ln - h * 0.62), (s * 0.76, ln - h * 0.18), (s * 0.7, ln, 1),
                (-b * 1.2, ln, 1), (-b * 1.3, ln - h * 0.5)], d.sko, 1.3, skugga=0.25)
        c.strek([(-b * 1.2, ln - 1.8), (s * 0.3, ln - 1.6), (s * 0.73, ln - 1.9)], 0.8, opacity=0.7)
        for x in (0.24, 0.34):
            c.strek([(s * x, ln - h * 1.0), (s * (x + 0.05), ln - h * 0.68)], 0.7, "#d9c9a8", 0.8)
    else:
        w = b * 1.45
        dr = h * 0.25 if vy == "fram" else 0
        c.form([(-b, ln - h * 1.4), (b, ln - h * 1.4), (w, ln - h * 0.4), (w * 0.92, ln + dr, 1), (-w * 0.92, ln + dr, 1), (-w, ln - h * 0.4)], d.sko, 1.3, skugga=0.25)


def _stovel(c, m, d, vy):
    """För stora stövlar: skaftet står ut runt vaden."""
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h = s * 0.34
    y = ln * 0.2
    if vy == "sida":
        q = c.form([(-t * 0.62, y, 1), (0, y + 1.6), (t * 0.62, y - 0.6, 1), (t * 0.5, ln * 0.5), (t * 0.56, ln - h * 1.25), (s * 0.46, ln - h * 0.85), (s * 0.74, ln - h * 0.62), (s * 0.8, ln - h * 0.15),
                    (s * 0.74, ln, 1), (-t * 0.6, ln, 1), (-t * 0.66, ln - h * 0.6), (-t * 0.46, ln * 0.6), (-t * 0.6, ln * 0.42)], d.sko, 1.4, skugga=0.25)
        with c.klipp(q):
            c.strek([(-t * 0.5, ln * 0.64), (t * 0.1, ln * 0.7), (t * 0.5, ln * 0.63)], 0.8, ljusare(d.sko, 0.3), 0.8)
            c.strek([(-t * 0.2, ln * 0.3), (-t * 0.16, ln * 0.55)], 1.4, ljusare(d.sko, 0.4), 0.6)
            c.strek([(-t * 0.6, ln - 2), (s * 0.3, ln - 1.7), (s * 0.77, ln - 2.1)], 0.8, ljusare(d.sko, 0.25), 0.8)
    else:
        w = t * 0.72
        dr = h * 0.25 if vy == "fram" else 0
        c.form([(-t * 0.6, y, 1), (0, y + 1.5), (t * 0.6, y, 1), (t * 0.48, ln * 0.6), (w, ln - h * 0.4), (w * 0.92, ln + dr, 1), (-w * 0.92, ln + dr, 1), (-w, ln - h * 0.4), (-t * 0.48, ln * 0.6)],
               d.sko, 1.4, skugga=0.25)
        c.strek([(-t * 0.2, ln * 0.32), (-t * 0.18, ln * 0.6)], 1.3, ljusare(d.sko, 0.4), 0.6)


# ---------------------------------------------------------------------------
# Huvudena. Origo i huvudets mitt; måtten är för radien 17 och skalas till figurens.


@dataclass(frozen=True)
class Ansikte:
    nasa: str = "lang"                 # lang, krok, potatis, spets, upp, trubb
    naslangd: float = 1.0
    haka: float = 0.0                  # -1 flyr, 1 skjuter fram
    kind: float = 0.0                  # -1 insjunken, 1 rund
    lang: float = 0.0                  # ansiktets längd, i enheter nedåt
    har: str | None = "#8a6a4c"
    harform: str = "kort"              # kort, rufs, knut, flator, flint
    bryn: float = 1.0                  # 0,6 tunna, 1,6 buskiga
    skagg: str | None = None
    skaggform: str = ""                # stort, kort, krans, get, stubb, valross, borst, vax, polis
    kvinna: bool = False
    glasogon: bool = False
    frakn: bool = False
    rynkor: int = 1                    # 0 barn, 1 vuxen, 2 gammal
    hud: str = HUD
    rod: float = 0.45
    penna: bool = False                # bakom örat
    plaster: bool = False
    pyssling: bool = False


MORK = "#3a2c22"


def _harstreck(c, linjer, farg, bredd=0.65, opacity=0.6):
    for q in linjer:
        c.strek(q, bredd, morkare(farg, 0.5), opacity)


def _oga(c, x, y, humor, s=1, rynkor=1, r=1.45):
    """Ett litet svart öga med lock och påse. s är åt vilket håll näsan ligger."""
    if humor == "ledsen":
        c.strek([(x - 2.4, y + 0.2), (x, y + 1.4), (x + 2.4, y + 0.2)], 1.2, spets=False)
    elif humor == "lycklig":
        c.strek([(x - 2.8, y + 1.2), (x, y - 1.4), (x + 2.8, y + 1.2)], 1.5, spets=False)
    else:
        c.dot(x, y, r, opacity=1.0)
        lut = 1.1 * s if humor == "arg" else -0.4 * s
        c.strek([(x - 2.6, y - 1.7 - lut), (x, y - 2.3), (x + 2.6, y - 1.5 + lut)], 0.85)
    if rynkor:
        c.strek([(x - 2.2, y + 3.1), (x + 0.3, y + 3.9), (x + 2.4, y + 3.0)], 0.65, opacity=0.65)


def _bryn(c, x, y, s, humor, farg, tjock):
    """Buskiga bryn av korta hår. s är åt vilket håll näsan ligger."""
    lut = {"glad": -0.4, "ledsen": -2.0, "arg": 2.2, "lycklig": -0.4}[humor]
    y -= 1.8 if humor == "lycklig" else 0
    n = 5
    for i in range(n):
        u = i / (n - 1) * 2 - 1
        px, py = x + s * u * 3.6, y + lut * u * 0.8 + 0.7 * u * u
        c.strek([(px - s * 1.4, py + 0.9), (px + s * 0.9, py - 1.1 * tjock)], 1.15 * tjock, farg, 0.95)


NASOR_SIDA = {
    "lang": [(10, -7), (13.5, -4), (18.5, 0.5), (23.5, 5), (24.4, 8.2), (21, 9.6), (15.5, 8.2), (11, 8.5)],
    "krok": [(10, -8), (15, -8), (20, -4.4), (22.6, 1), (23, 6.2), (20.4, 8.8), (17.4, 6.8), (11, 8)],
    "potatis": [(10, -5), (14, -4.2), (18, -2.4), (22.4, -0.6), (24.2, 3.6), (22, 7.8), (17, 9.2), (11, 7.8)],
    "spets": [(10, -5), (15, -2.4), (21, 0.2), (28, 2.2), (28.6, 4.2), (22, 6.4), (16, 7.6), (11, 7.4)],
    "upp": [(10, -4.5), (14, -1.5), (18.4, -1.8), (21.6, -1.4), (22, 2), (18.4, 5.2), (14, 6.4), (11, 6.2)],
    "trubb": [(10, -5), (14.4, -2.6), (18.8, 1), (20.8, 4.4), (19, 7.6), (15, 8), (11, 7.4)],
}
NASOR_FRAM = {       # (halva bredden vid roten, på mitten, vid tippen, tippens y)
    "lang": (2.0, 2.9, 4.0, 11.5), "krok": (2.6, 3.7, 4.0, 10.5), "potatis": (2.2, 4.4, 6.0, 9.5), "spets": (1.7, 2.6, 2.7, 10.0), "upp": (1.8, 2.8, 4.1, 6.5), "trubb": (2.0, 3.5, 4.8, 8.6),
}


def _nasa_sida(c, a):
    k = a.naslangd * (0.8 if a.kvinna else 1)
    p = [(10 + (x - 10) * k, y * (0.92 if a.kvinna else 1)) for x, y in NASOR_SIDA[a.nasa]]
    c.form(p, blanda(a.hud, HUDROD, 0.34), 1.35, skugga=0.12, utom=lambda x, y: x < 11.6)
    tip = max(p, key=lambda q: q[0])
    c.strek([(p[-2][0] + 0.6, p[-2][1] - 3), (p[-2][0] + 2.4, p[-2][1] - 3.6), (p[-2][0] + 3, p[-2][1] - 1.6)], 0.8, opacity=0.8)
    if a.nasa == "krok":
        c.strek([(p[1][0] - 1, p[1][1] + 1.6), (p[2][0] - 2.2, p[2][1] + 1)], 0.6, opacity=0.5)
    if a.plaster:
        c.form([(-1.6, 3.4, 1), (5.6, 1.6, 1), (6.4, 4.8, 1), (-0.8, 6.6, 1)], "#f4e3c8", 0.8, skugga=0)
        c.dot(2.4, 4.1, 0.5, "#a8623c", 0.7)
    return tip


def _nasa_fram(c, a):
    rot, mitt, bred, y1 = NASOR_FRAM[a.nasa]
    k = 0.8 if a.kvinna else 1
    y1 = -3 + (y1 + 3) * (0.8 + 0.2 * a.naslangd) * (0.9 if a.kvinna else 1)
    s = 1.2                         # näsan pekar lite åt sidan: ingen är symmetrisk
    c.form([(0, -7), (rot * k, -5), (mitt * k + s * .3, y1 * 0.35), (bred * k + s, y1 * 0.78), (s, y1), (-bred * k + s, y1 * 0.8), (-mitt * k + s * .3, y1 * 0.35), (-rot * k, -5)],
           blanda(a.hud, HUDROD, 0.34), 1.3, skugga=0.14, utom=lambda x, y: y < -2.5)
    for q in (-1, 1):
        c.strek([(s + q * bred * k * 0.5, y1 * 0.84), (s + q * bred * k * 0.2, y1 * 0.8)], 0.8, opacity=0.75)
    if a.plaster:
        c.form([(5.4, 4.2, 1), (11.4, 2.4, 1), (12.2, 5.4, 1), (6.2, 7.4, 1)], "#f4e3c8", 0.8, skugga=0)


def _mun_sida(c, y, x, humor):
    if humor == "ledsen":
        c.strek([(x - 5, y + 2), (x - 2, y), (x + 1, y + 0.6)], 1.0)
    elif humor == "arg":
        c.strek([(x - 5.5, y + 0.8), (x + 0.6, y)], 1.2)
    elif humor == "lycklig":
        c.form([(x - 7, y - 2), (x + 1.4, y - 1), (x - 0.4, y + 2.6), (x - 4.4, y + 2.6)], "#7a3226", 1.0, skugga=0)
    else:
        c.strek([(x - 6, y - 1.4), (x - 3, y + 0.8), (x + 0.8, y)], 1.0)


def huvud(c: Duk, a: Ansikte, vy: str, humor: str = "glad") -> None:
    if a.pyssling:
        {"sida": _pyssling_sida, "fram": _pyssling_fram, "bak": _pyssling_bak}[vy](c, a, humor)
    else:
        {"sida": _huvud_sida, "fram": _huvud_fram, "bak": _huvud_bak}[vy](c, a, humor)


def _huvud_sida(c, a, humor):
    ln, hk, kd = a.lang, a.haka, a.kind
    har = a.har or "#8a6a4c"
    bryn = morkare(har, 0.25) if a.har else "#6b4a30"
    if a.harform == "flator":
        c.form([(-9, 5), (-14, 11), (-16, 22), (-14, 31), (-10.5, 24), (-8, 12)], har, 1.2)
        for y in (13, 17.5, 22):
            c.strek([(-14.5, y), (-9.5, y + 2.4)], 0.8, opacity=0.7)
        c.strek([(-15.5, 27), (-11, 26)], 1.8, "mossa_rod", spets=False)
    if a.harform == "knut":
        c.form(lurv([(-12, -3), (-19, -4), (-22, 2), (-18, 8), (-11, 6)], 1.4, c.rng), har, 1.2)
        c.strek([(-19, 0), (-15, 4)], 0.7, opacity=0.6)
    if a.har and a.harform in ("kort", "rufs"):
        k = 3.4 if a.harform == "rufs" else 1.8
        c.form(lurv([(-13, -10), (-16, -2), (-14.5, 7), (-9, 12), (-4, 6), (-5, -8)], k, c.rng), har, 1.15)
    # Ansiktet: panna, bryn, mun, haka och käke i en linje
    haka = [(12.6 + hk * 0.6, 11.6 + ln * 0.6), (13 + hk * 3.4, 15 + ln), (9.6 + hk * 2, 18.6 + ln), (3, 18.4 + ln * 0.8 + kd), (-4.5, 14 + ln * 0.5 + kd * 1.6)]
    face = c.form([(-13.5, -8), (-13.8, 2), (-10, 9.5), *haka[::-1], (12.4, 9), (12.4, 4), (11.8, -2), (12.4, -7), (10.4, -13), (0, -16.5), (-9, -14)], a.hud, 0, skugga=0)
    c.skugga(face, 0.22, streck=not a.kvinna and a.rynkor > 0)      # streck på en kind ser ut som skäggstubb
    c.kontur(face, 1.25)
    with c.klipp(face):
        c.glaze(oval(5, 7, 4.2, 3.0), HUDROD, a.rod, 1.4)
        if kd > 0.4:
            c.strek([(1, 14 + ln * .6), (5, 15.6 + ln * .7), (9, 14.4 + ln * .7)], 0.7, opacity=0.6)
        if a.rynkor:
            c.strek([(8.4, 5.4), (7.0, 8.4), (7.6, 11)], 0.7, opacity=0.6)
        if a.rynkor > 1:
            c.strek([(2.2, -5.2), (0.2, -6.4)], 0.6, opacity=0.6)
            c.strek([(2, -3.6), (-0.4, -3.4)], 0.6, opacity=0.6)
            c.strek([(1.4, 9), (2.4, 12.5)], 0.6, opacity=0.5)
    if a.skaggform == "stubb":
        for _ in range(24):
            x, y = c.rng.uniform(-6, 13), c.rng.uniform(8.6, 17.5 + ln)
            if y > 14 + ln and x < 0:
                continue
            c.strek([(x, y), (x + 0.3, y + 1.0)], 0.6, morkare(har, 0.3), 0.7)
    # Örat, stort
    c.form([(-5.4, -4.4), (-9.6, -5.6), (-12, -1.6), (-10.6, 3.6), (-7.4, 6), (-5.2, 2.6)], blanda(a.hud, HUDROD, 0.2), 1.15, skugga=0.12)
    c.strek([(-7, -2.6), (-9.6, -1.4), (-8, 2)], 0.7, opacity=0.7)
    if a.har and a.harform in ("kort", "rufs", "flint") and not a.kvinna:
        c.form(lurv([(-6, -11), (-6.5, -5), (-3.6, 1.6), (-1.2, -3), (-1, -11)], 0.8, c.rng), har, 0.9, skugga=0.1)     # polisongen
    if a.kvinna:
        c.form([(-14, -9), (-14, 1), (-9, -3), (-3, -5), (4, -10), (10.6, -11.5), (4, -17), (-6, -17)], har, 1.15)
        _harstreck(c, [[(-11, -4), (-5, -9), (3, -13)], [(-12, -8), (-5, -13)]], har)
    if a.penna:
        c.band([(-13, -3.5), (5, -8.5)], 1.7, "#d9a22e", 0.8)
        c.dot(5.6, -8.7, 0.9)
    _skagg_sida(c, a, humor)
    _nasa_sida(c, a)
    if a.skaggform in ("stort", "valross", "borst", "vax"):
        _mustasch_sida(c, a)
    _oga(c, 7.9, -3.4, humor, 1, a.rynkor)
    if a.kvinna and humor != "ledsen":
        c.strek([(5.4, -4.6), (3.4, -5.8)], 0.8)
    _bryn(c, 8.2, -8, 1, humor, bryn, a.bryn)
    if a.frakn:
        for x, y in ((3.4, 3.5), (6, 5), (8, 2.6), (2.4, 6)):
            c.dot(x, y, 0.6, "#a8623c", 0.8)
    if a.glasogon:
        c.ink([(4, -6.6), (12.6, -6), (12.2, 0), (4.6, -0.4)], closed=True, width=0.95)
        c.strek([(4, -5), (-8, -3.4)], 0.9)


def _skagg_sida(c, a, humor):
    k, ln, hk = a.skagg, a.lang, a.haka
    if a.skaggform == "stort":
        c.form(lurv([(-9, 1), (-10.5, 9), (-9, 18 + ln), (-3, 28 + ln), (6, 32 + ln), (13, 27 + ln), (17, 18 + ln), (15.5, 9), (9, 8), (2, 8.5), (-4, 4)], 2.4, c.rng), k, 1.2, skugga=0.2)
        _harstreck(c, [[(-5, 10), (-4, 18), (0, 25 + ln)], [(1, 13), (3, 20), (5, 28 + ln)], [(8, 14), (9.6, 21), (10, 26 + ln)], [(-7, 6), (-7, 13)], [(12, 13), (13.4, 20)]], k)
    elif a.skaggform == "kort":
        c.form(lurv([(-7.5, 1), (-7, 10), (-2, 17.6 + ln), (6, 21.5 + ln), (13.5 + hk * 2, 19 + ln), (14.6 + hk * 2, 12 + ln), (9, 13), (5, 9.6), (0, 9), (-4.4, 3)], 1.4, c.rng), k, 1.1, skugga=0.15)
        _harstreck(c, [[(-3, 11), (-1, 15)], [(3, 14), (4.6, 19)], [(9, 15.6), (10, 19)]], k)
        _mun_sida(c, 11.4 + ln * 0.5, 12, humor)
    elif a.skaggform == "krans":
        c.form(lurv([(-7.5, 0), (-8.5, 9), (-4, 18 + ln), (4, 24 + ln), (12 + hk * 2, 22.5 + ln), (13 + hk * 2, 17 + ln), (6, 16.4 + ln), (0, 13), (-4, 4)], 2.2, c.rng), k, 1.15, skugga=0.15)
        _harstreck(c, [[(-5, 9), (-3, 15)], [(1, 17), (3, 22)], [(8, 18 + ln), (9, 22 + ln)]], k)
        _mun_sida(c, 11.4 + ln * 0.5, 12, humor)
    elif a.skaggform == "get":
        c.form(lurv([(5, 16 + ln), (6, 22 + ln), (11, 31 + ln), (14 + hk * 2, 22 + ln), (13.6 + hk * 3, 14.4 + ln)], 1.4, c.rng), k, 1.1, skugga=0.12)
        _mun_sida(c, 11.4 + ln * 0.5, 12, humor)
    elif a.skaggform == "polis":
        c.form(lurv([(-7, -4), (-8, 6), (-4, 13), (3, 14), (4, 9), (-1, 6), (-3, -4)], 2.0, c.rng), k, 1.1, skugga=0.12)
        _mun_sida(c, 11.4 + ln * 0.5, 12, humor)
    elif a.skaggform in ("", "stubb"):
        _mun_sida(c, 11.4 + ln * 0.5, 12, humor)


def _mustasch_sida(c, a):
    k = ljusare(a.skagg, 0.12)
    if a.skaggform in ("stort", "valross"):
        c.form(lurv([(17.5, 7), (11, 6.4), (5, 9), (1.4, 16), (5, 17.4), (10, 14), (15.5, 15), (18.6, 11)], 1.3, c.rng), k, 1.1, skugga=0.12)
        _harstreck(c, [[(13, 8.5), (8, 11), (5, 15)], [(15, 9), (13, 12.6)]], k)
    elif a.skaggform == "borst":
        c.form(lurv([(16.4, 7.4), (10, 7), (6.6, 11.6), (11, 12.4), (16.6, 11.8)], 1.0, c.rng), k, 1.1, skugga=0.1)
    else:
        c.form([(16.5, 8), (10, 8.4), (4, 11), (-1.6, 7, 1), (3, 13), (10, 12.6), (16.5, 11.4)], k, 1.05, skugga=0.1)


def _huvud_fram(c, a, humor):
    ln, hk, kd = a.lang, a.haka, a.kind
    har = a.har or "#8a6a4c"
    bryn = morkare(har, 0.25) if a.har else "#6b4a30"
    if a.harform == "flator":
        for s in (-1, 1):
            c.form([(s * 10, 6), (s * 15, 13), (s * 15, 24), (s * 12.5, 32), (s * 10, 24), (s * 9, 13)], har, 1.2)
            for y in (14, 18.5, 23):
                c.strek([(s * 10, y), (s * 14.6, y + 1.6)], 0.8, opacity=0.7)
            c.strek([(s * 10.6, 28), (s * 14.6, 28)], 1.8, "mossa_rod", spets=False)
    for s in (-1, 1):
        if a.har and not a.kvinna and a.harform != "flint":
            c.form(lurv([(s * 10, -11), (s * 14.6, -5), (s * 14.4, 4), (s * 10, 7)], 2.6 if a.harform == "rufs" else 1.3, c.rng), har, 1.1)
        c.form([(s * 11.4, -4.6), (s * 15.6, -5.6), (s * 17.2, -1.4), (s * 15.4, 3.6), (s * 11.8, 5)], blanda(a.hud, HUDROD, 0.2), 1.1, skugga=0.12)
        c.strek([(s * 13, -2.6), (s * 15.2, -1.6), (s * 13.8, 1.6)], 0.65, opacity=0.65)
    b = 12.4 + kd * 1.2
    half = [(9.4, -14), (12.8, -7), (b, 2), (b - 1 + kd * 0.8, 9 + ln * 0.4), (8 + kd * 1.4, 15.4 + ln * 0.8)]
    face = c.form([(0, -16.5), *half, (3.4, 19 + ln), (-3, 19.2 + ln), *[(-x, y + 0.4) for x, y in half][::-1]], a.hud, 0, skugga=0)
    c.skugga(face, 0.22, streck=not a.kvinna and a.rynkor > 0)
    c.kontur(face, 1.25)
    with c.klipp(face):
        for s in (-1, 1):
            c.glaze(oval(s * 7.6, 6.5, 3.6, 2.8), HUDROD, a.rod, 1.4)
            if a.rynkor:
                c.strek([(s * 5.4, 6), (s * 7, 9), (s * 6.4, 11.6)], 0.7, opacity=0.6)
            if a.rynkor > 1:
                c.strek([(s * 9.6, -3.4), (s * 12, -4.4)], 0.6, opacity=0.6)
                c.strek([(s * 9.8, -2), (s * 12, -1.6)], 0.6, opacity=0.6)
    if a.skaggform == "stubb":
        for _ in range(28):
            x, y = c.rng.uniform(-9.5, 9.5), c.rng.uniform(9, 18 + ln)
            if abs(x) + (y - 9) * 0.6 < 11:
                c.strek([(x, y), (x + 0.2, y + 1.0)], 0.6, morkare(har, 0.3), 0.7)
    if a.kvinna:
        for s in (-1, 1):
            c.form([(0, -16.5), (s * 9, -15), (s * 13.6, -6), (s * 12.6, 2), (s * 10.5, -4), (s * 5, -10), (0, -12)], har, 1.1)
            _harstreck(c, [[(s * 2, -14), (s * 8, -11), (s * 11.6, -5)]], har)
    if a.penna:
        c.band([(-17.4, -9), (-13.4, 1)], 1.7, "#d9a22e", 0.8)
    _skagg_fram(c, a, humor)
    _nasa_fram(c, a)
    if a.skaggform in ("stort", "valross", "borst", "vax"):
        k = ljusare(a.skagg, 0.12)
        for s in (-1, 1):
            if a.skaggform in ("stort", "valross"):
                c.form(lurv([(0.6, 9), (s * 5, 8.4), (s * 9.6, 12), (s * 10.6, 18), (s * 7, 18.4), (s * 3.6, 14.4), (0.6, 14)], 1.2, c.rng), k, 1.1, skugga=0.12)
                _harstreck(c, [[(s * 3, 10.6), (s * 7, 13), (s * 8.4, 16.6)]], k)
            elif a.skaggform == "borst":
                c.form(lurv([(0.6, 9), (s * 4, 8.8), (s * 6.4, 13), (0.6, 13.4)], 0.9, c.rng), k, 1.1, skugga=0.1)
            else:
                c.form([(0.6, 9.6), (s * 5, 9.4), (s * 10, 11.4), (s * 14, 7.6, 1), (s * 10, 14), (s * 4, 13.6), (0.6, 12.6)], k, 1.05, skugga=0.1)
    for s in (-1, 1):
        _oga(c, s * 4.9, -3.4, humor, -s, a.rynkor)
        if a.kvinna and humor != "ledsen":
            c.strek([(s * 7.2, -4.6), (s * 9, -5.8)], 0.8)
        _bryn(c, s * 5.6, -8, -s, humor, bryn, a.bryn)
        if a.frakn:
            for x, y in ((6.4, 3), (8.8, 4.2), (5.6, 5.4)):
                c.dot(s * x, y, 0.6, "#a8623c", 0.8)
        if a.glasogon:
            c.ink(oval(s * 5.4, -3.0, 4.4, 4.0, n=10), closed=True, width=0.95)
    if a.glasogon:
        c.strek([(-1.4, -3.4), (1.4, -3.4)], 0.95)


def _skagg_fram(c, a, humor):
    k, ln = a.skagg, a.lang
    y = 13 + ln * 0.5
    if a.skaggform == "stort":
        half = [(11.6, 1), (14.4, 10), (14, 20 + ln), (8.6, 29 + ln)]
        c.form(lurv([(0, 11), (6, 9.4)] + half + [(0, 33 + ln)] + spegla(half)[::-1] + [(-6, 9.4)], 2.4, c.rng), k, 1.2, skugga=0.2)
        _harstreck(c, [[(-8, 13), (-8, 21), (-5, 27 + ln)], [(-2, 18), (-1.6, 28 + ln)], [(4, 18), (3.4, 28 + ln)], [(9, 12), (9.4, 20), (6.6, 26 + ln)]], k)
        return
    if a.skaggform in ("kort", "krans"):
        ner = 21.5 if a.skaggform == "kort" else 24
        ovan = 9 if a.skaggform == "kort" else 15
        half = [(12, 0), (12.6, 9), (9.6, 17 + ln), (4.6, ner - 1 + ln)]
        c.form(lurv([(0, ovan + 6), (5, ovan + 4), (9, 7), (10.6, 0)] + half + [(0, ner + ln)] + spegla(half)[::-1] + [(-10.6, 0), (-9, 7), (-5, ovan + 4)], 1.5, c.rng), k, 1.1, skugga=0.15)
        _harstreck(c, [[(-9, 9), (-7, 15)], [(0, 18), (0.4, 21 + ln)], [(8.6, 10), (7, 16)]], k)
    elif a.skaggform == "get":
        c.form(lurv([(-4.4, 16 + ln), (0, 15 + ln), (4.4, 16 + ln), (3.4, 24 + ln), (0.6, 31 + ln), (-3, 24 + ln)], 1.3, c.rng), k, 1.1, skugga=0.12)
    elif a.skaggform == "polis":
        for s in (-1, 1):
            c.form(lurv([(s * 12, -5), (s * 14, 5), (s * 10.6, 13), (s * 7.4, 12), (s * 9.6, 4), (s * 10.4, -5)], 1.8, c.rng), k, 1.1, skugga=0.12)
    if a.skaggform in ("valross", "borst", "vax"):
        return
    if humor == "ledsen":
        c.strek([(-4, y + 1.6), (0, y), (4, y + 1.6)], 1.0)
    elif humor == "arg":
        c.strek([(-4.4, y + 0.6), (4.4, y)], 1.2)
    elif humor == "lycklig":
        c.form([(-5.4, y - 1.4), (5.4, y - 1.6), (2.8, y + 3), (-2.8, y + 3)], "#7a3226", 1.0, skugga=0)
    else:
        c.strek([(-4.8, y - 1), (0, y + 1), (4.8, y - 1.2)], 1.0)


def _huvud_bak(c, a, humor):
    ln, kd = a.lang, a.kind
    har = a.har or "#8a6a4c"
    if a.skaggform == "stort":
        for s in (-1, 1):
            c.form(lurv([(s * 9, 4), (s * 14, 9), (s * 13, 19), (s * 7, 17)], 2.0, c.rng), a.skagg, 1.1)
    for s in (-1, 1):
        c.form([(s * 11.4, -4.6), (s * 15.6, -5.6), (s * 17.2, -1.4), (s * 15.4, 3.6), (s * 11.8, 5)], blanda(a.hud, HUDROD, 0.2), 1.1, skugga=0.12)
    half = [(9.4, -14), (12.8, -7), (12.4 + kd, 2), (10.6 + kd, 9), (6, 14)]
    c.form([(0, -16.5), *half, (0, 15), *spegla(half)[::-1]], a.hud, 1.4, skugga=0.22)
    if a.har:
        half = [(9.8, -14), (13.6, -6), (12.8, 2), (9, 8.6), (3, 9.6)] if a.harform != "flint" else [(12.4, -3), (13, 2), (9, 8.4), (3, 9)]
        topp = -17 if a.harform != "flint" else 1
        c.form(lurv([(0, topp), *half, (0, 8.4), *spegla(half)[::-1]], 2.6 if a.harform == "rufs" else 1.2, c.rng), har, 1.2)
        _harstreck(c, [[(x, 0), (x * 1.06, 6.4)] for x in (-8, -3, 2.5, 7.5)], har)
    if a.harform == "knut":
        c.form(lurv([(-6, 1), (0, -3), (6, 1), (5, 8), (0, 10), (-5, 8)], 1.2, c.rng), har, 1.2)
        c.strek([(-3, 3), (1, 5), (3, 2)], 0.7, opacity=0.6)
    if a.harform == "flator":
        for s in (-1, 1):
            c.form([(s * 5, 6), (s * 11, 13), (s * 11, 24), (s * 8.5, 31), (s * 6, 23), (s * 5, 13)], har, 1.2)
            for y in (13, 17.5, 22):
                c.strek([(s * 6, y), (s * 10.6, y + 1.6)], 0.8, opacity=0.7)
            c.strek([(s * 6.4, 27), (s * 10.6, 27)], 1.8, "mossa_rod", spets=False)


# ---------------------------------------------------------------------------
# Pysslingen: bor under golvet och är nyfiken på allt. Runda ögon, runda kinder och en trubbig liten palsternacka till näsa


def _runt_oga(c, x, y, humor, s=1):
    """Stort runt öga med glimt. s är åt vilket håll näsan ligger."""
    if humor == "ledsen":
        c.dot(x, y + 0.6, 2.7, "#2f241c", 1)
        c.dot(x + 0.8, y - 0.1, 0.75, "#ffffff", 1)
        c.strek([(x - 3.4, y - 0.4), (x, y - 1.8), (x + 3.4, y - 0.6)], 1.0)
        return
    if humor == "lycklig":
        c.strek([(x - 3.4, y + 1.6), (x, y - 1.8), (x + 3.4, y + 1.6)], 1.7, spets=False)
        return
    c.dot(x, y, 3.2, "#2f241c", 1)
    c.dot(x + 0.9, y - 1.2, 1.0, "#ffffff", 1)
    if humor == "arg":
        c.strek([(x - s * 3.4, y - 3.6), (x + s * 3.2, y - 1.6)], 1.3)


def _latta_bryn(c, x, y, s, humor, farg, tjock):
    lut = {"glad": -0.6, "ledsen": -2.0, "arg": 1.8, "lycklig": -0.6}[humor]
    y -= 1.6 if humor == "lycklig" else 0
    c.strek([(x - s * 3.2, y - lut * 0.7 + 0.8), (x, y - 0.8), (x + s * 3.2, y + lut * 0.7 + 0.4)], 1.7 * tjock, farg, 0.95)


def _oron(c, pts, inre, hud):
    c.form(pts, hud, 1.2, skugga=0.12)
    c.glaze(oval(*inre), HUDROD, 0.45, 0.8)


def _tuss(c, a, pts, langd, bredd=1.05):
    if a.har:
        c.form(lurv(pts, langd, c.rng), a.har, bredd, skugga=0.12)


def _pyssling_mun(c, humor, y, sida: bool):
    if sida:
        if humor == "ledsen":
            c.strek([(4.4, y + 1.6), (7.4, y), (10.6, y + 1)], 1.0)
        elif humor == "arg":
            c.strek([(4, y + 0.6), (10.8, y)], 1.2)
        elif humor == "lycklig":
            c.form([(2.4, y - 2.6), (11, y - 1.4), (9, y + 2.8), (5, y + 2.6)], "#7a3226", 1.0, skugga=0)
        else:
            c.strek([(2.6, y - 2.4), (5.4, y + 0.6), (10.6, y)], 1.05)
            c.strek([(1.8, y - 3.2), (2.6, y - 1.6)], 0.8)
    elif humor == "ledsen":
        c.strek([(-4, y + 1.6), (0, y), (4, y + 1.6)], 1.0)
    elif humor == "arg":
        c.strek([(-4.4, y + 0.6), (4.4, y)], 1.2)
    elif humor == "lycklig":
        c.form([(-6.4, y - 2.2), (6.4, y - 2.4), (3.4, y + 3), (-3.4, y + 3)], "#7a3226", 1.0, skugga=0)
    else:
        c.strek([(-6, y - 2), (0, y + 1.4), (6, y - 2.2)], 1.05)
        for s in (-1, 1):
            c.strek([(s * 6.8, y - 2.6), (s * 5.6, y - 1.4)], 0.8)


def _pyssling_sida(c, a, humor):
    har = a.har or "#c4ab74"
    _tuss(c, a, [(-8, -12), (-16, -7), (-16.6, 3), (-12, 10), (-4, 8), (-4, -8)], 3.2)
    f = mjuk([(-13.6, -7), (-14, 2), (-10.4, 10), (-3, 14.4), (4.6, 14.6), (10.6, 11), (13.2, 5), (12.6, -1), (12.8, -7), (9.4, -13.4), (0, -16.5), (-9, -14)])
    c.yta(f, a.hud)
    c.skugga(f, 0.18, streck=False)
    c.kontur(f, 1.25)
    with c.klipp(f):
        c.glaze(oval(4.6, 6.4, 4.4, 3.6), HUDROD, 0.8, 1.2)
    _oron(c, [(-3.6, 0), (-4.6, -6), (-9.4, -10), (-15.4, -9.6), (-18.4, -5), (-16.4, 1), (-10, 4)], (-11.4, -3.6, 4.2, 3.4), a.hud)
    c.strek([(-6, -2.4), (-10.6, -4.6), (-13.8, -3)], 0.7, opacity=0.6)
    _tuss(c, a, [(-6, -14), (-5, -6), (-1.6, 0), (0.4, -6), (3, -13)], 1.8, 0.95)
    _pyssling_mun(c, humor, 9.6, True)
    k = a.naslangd
    p = [(10.4, -2.6), (14.6 * k, -2.2), (19.4 * k, -1.6), (22 * k, 0.8), (21 * k, 4), (16.6 * k, 5.4), (10.8, 5.2)]
    c.form(p, blanda(a.hud, HUDROD, 0.3), 1.2, skugga=0.12, utom=lambda x, y: x < 11.8)
    c.strek([(16.4 * k, -1.4), (17 * k, 0.8)], 0.65, opacity=0.6)
    _runt_oga(c, 7.4, -3.4, humor, 1)
    _latta_bryn(c, 7.2, -9, 1, humor, morkare(har, 0.35), a.bryn)
    if a.frakn:
        for x, y in ((2.4, 3.6), (4.8, 5.4), (6.8, 3), (3.4, 7)):
            c.dot(x, y, 0.65, "#a8623c", 0.8)
    if a.glasogon:
        c.ink(oval(7.6, -3.2, 5, 5, n=12), closed=True, width=0.95)
        c.strek([(2.8, -3.8), (-6, -3)], 0.9)
    if a.harform == "flator":
        c.form([(-10, 6), (-15, 12), (-16, 21), (-12.6, 25), (-10.6, 17)], har, 1.1)
        c.strek([(-15.4, 21), (-11.6, 20.4)], 1.7, "mossa_rod", spets=False)


def _pyssling_fram(c, a, humor):
    har = a.har or "#c4ab74"
    for s in (-1, 1):
        lut = 1.2 if s > 0 else 0
        _oron(c, [(s * 11, 2.6), (s * 11.6, -4), (s * 15.4, -8 + lut), (s * 20.6, -7.4 + lut), (s * 22.6, -2.6 + lut), (s * 19.8, 2.6 + lut), (s * 14.6, 4.4)], (s * 17.4, -2.2 + lut, 3.8, 3.4), a.hud)
        c.strek([(s * 13.4, 0.6), (s * 16.6, -2.4), (s * 19.4, -4)], 0.65, opacity=0.6)
        _tuss(c, a, [(s * 7, -13), (s * 13.6, -9), (s * 14.4, -1), (s * 11.6, 5), (s * 9.4, -1)], 2.2, 1.0)
        if a.harform == "flator":
            c.form([(s * 11.6, 6), (s * 16.4, 12), (s * 17, 20), (s * 13.8, 25), (s * 12, 17)], har, 1.1)
            c.strek([(s * 13, 20.6), (s * 17, 20.6)], 1.7, "mossa_rod", spets=False)
    half = [(9, -14), (12.8, -7), (13.4, 1), (12, 8.6), (6.6, 14)]
    f = mjuk([(0, -16.5), *half, (0, 15.4), *spegla(half)[::-1]])
    c.yta(f, a.hud)
    c.skugga(f, 0.16, streck=False)
    c.kontur(f, 1.25)
    with c.klipp(f):
        for s in (-1, 1):
            c.glaze(oval(s * 8.4, 5.4, 3.8, 3.2), HUDROD, 0.8, 1.2)
    _pyssling_mun(c, humor, 10, False)
    k = a.naslangd
    c.form([(-2.2, -2), (2.6, -2), (4.4, 1.4), (5.8 * k, 4.4), (3.8 * k, 7), (-0.4, 7.2), (-3.4, 5), (-3.2, 1)], blanda(a.hud, HUDROD, 0.3), 1.15, skugga=0.12, utom=lambda x, y: y < -0.6)
    c.strek([(-1, 1.6), (1.4, 2)], 0.65, opacity=0.55)
    for s in (-1, 1):
        _runt_oga(c, s * 6, -3.2, humor, -s)
        _latta_bryn(c, s * 6.6, -9, -s, humor, morkare(har, 0.35), a.bryn)
        if a.frakn:
            for x, y in ((6.6, 3.4), (9.2, 4.8), (8, 6.8)):
                c.dot(s * x, y, 0.65, "#a8623c", 0.8)
        if a.glasogon:
            c.ink(oval(s * 6, -3, 4.9, 4.9, n=12), closed=True, width=0.95)
    if a.glasogon:
        c.strek([(-1.4, -3.4), (1.4, -3.4)], 0.95)


def _pyssling_bak(c, a, humor):
    har = a.har or "#c4ab74"
    for s in (-1, 1):
        c.form([(s * 11, 2.6), (s * 11.6, -4), (s * 15.4, -8), (s * 20.6, -7.4), (s * 22.6, -2.6), (s * 19.8, 2.6), (s * 14.6, 4.4)], a.hud, 1.2, skugga=0.22)
    half = [(9, -14), (13, -7), (13.4, 2), (10.4, 9.4), (4.4, 13)]
    c.form(lurv([(0, -16.5), *half, (0, 13.4), *spegla(half)[::-1]], 2.8, c.rng), har, 1.25)
    _harstreck(c, [[(x, -2), (x * 1.1, 8)] for x in (-8, -4, 0, 4.5, 8)], har)
    if a.harform == "flator":
        for s in (-1, 1):
            c.form([(s * 7, 6), (s * 12.4, 12), (s * 13, 20), (s * 9.8, 25), (s * 7.4, 17)], har, 1.1)
            c.strek([(s * 8.4, 20.6), (s * 12.8, 20.6)], 1.7, "mossa_rod", spets=False)
