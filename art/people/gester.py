"""
Småsakerna folk gör när de står och väntar: kliar sig, drar upp byxorna, tittar upp mot himlen.

En gest rör bara några ben (Rorelse.ben) och läggs ovanpå viloläget, så att samma gest passar den som står med
händerna fria och den som har en yxa på axeln. Handen heter F eller B: `kli_f` är för den som har båda händerna
fria, `kli_b` för den som håller något i den ena. Gester utan bokstav behöver inga händer. Vyn väljer
(game/View/Fidgets.cs).

Varje gest börjar och slutar med hängande arm och rak rygg.
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse
from people.rorelser import TAU, armlangd, axel, marken, na, nyckla, sta

KROPP = ("kropp", "huvud", "hatt")
BEN = ("rot", "benF_o", "benF_u", "benB_o", "benB_u", "kjol")


def arm(sidor: str) -> tuple:
    return tuple(f"arm{s}_{d}" for s in sidor for d in "ou")


def _ut(p: Pose, s: str) -> int:
    """Åt vilket håll i bilden handen s sitter, framifrån och bakifrån."""
    f = -1 if p.vy == "fram" else 1
    return f if s == "F" else -f


def pa_huvudet(p: Pose, x: float, y: float):
    """En punkt på huvudet, i radier från dess mitt. I sidovy är x framåt."""
    m = p.sk.matt
    side = p.vy == "sida"
    return p.punkt("huvud", (m.huvud[0] - m.hals[0] if side else 0) + x * m.r, m.huvud[1] - m.hals[1] + y * m.r)


def hand(p: Pose, s: str, mal, a: float, bage: float = 0.12, boj: int | None = None) -> None:
    """Handen på väg från höften (a 0) till målet (a 1), i en liten båge utåt."""
    L = armlangd(p.sk.matt)
    x, y = axel(p, s)
    side = p.vy == "sida"
    u = 1 if side else _ut(p, s)
    x0, y0 = x + u * 0.14 * L, y + 0.94 * L
    b = math.sin(math.pi * a) * bage * L * u
    if boj is None:
        boj = 1 if side else -u
    na(p, s, x0 + (mal[0] - x0) * a + b, y0 + (mal[1] - y0) * a, boj)


def _strack(t, in_=0.2, ut=0.8):
    return nyckla(t, (0, 0.0), (in_, 1.0), (ut, 1.0), (1.0, 0.0))


def _luta(p: Pose, kropp: float, huvud: float, hatt: float = 0.0, ner: float = 0.0) -> None:
    """Framåt i sidovy. Framifrån sjunker huvudet i stället (ner i pixlar)."""
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + kropp)
        p.vrid("huvud", huvud)
    else:
        p.lagg("huvud", 0, 0, ner if ner else (kropp + huvud) * 0.09 * (1 if p.vy == "fram" else -0.5))
    p.vrid("hatt", hatt)


# --- med en hand ---------------------------------------------------------------

def kli(s):
    def rita(p: Pose, t: float):
        a = _strack(t)
        k = math.sin(TAU * t * 6) * (a > 0.95)
        _luta(p, 3 * a, 11 * a + 1.5 * k, 3 * a)
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy != "sida":
            p.vrid("huvud", -u * 7 * a)
        hand(p, s, pa_huvudet(p, -0.78 if p.vy == "sida" else u * 0.72, 0.42 + 0.1 * k), a, bage=-0.3 if p.vy == "sida" else 0.4)
    return rita


def panna(s):
    """Torkar svetten ur pannan med armen och skakar av handen."""
    def rita(p: Pose, t: float):
        a = nyckla(t, (0, 0.0), (0.2, 1.0), (0.55, 1.0), (0.72, 0.0), (1.0, 0.0))
        drag = nyckla(t, (0, 0.0), (0.24, 0.0), (0.5, 1.0), (1.0, 1.0))
        skak = math.sin(TAU * t * 9) if 0.72 < t < 0.88 else 0
        _luta(p, -3 * a, -6 * a, -7 * a)
        u = 1 if p.vy == "sida" else _ut(p, s)
        mal = pa_huvudet(p, (0.95 - 0.7 * drag) if p.vy == "sida" else u * (-0.45 + 1.0 * drag), -0.38)
        hand(p, s, mal, a, bage=0.35)
        p.lagg(f"arm{s}_u", 12 * skak)
    return rita


def mossa(s):
    """Rättar till mössan."""
    def rita(p: Pose, t: float):
        a = _strack(t, 0.25, 0.75)
        vrid = nyckla(t, (0, 0.0), (0.28, 0.0), (0.4, -13.0), (0.52, 8.0), (0.64, -3.0), (0.75, 0.0), (1.0, 0.0))
        _luta(p, 1 * a, 6 * a)
        p.vrid("hatt", vrid)
        u = 1 if p.vy == "sida" else _ut(p, s)
        hand(p, s, pa_huvudet(p, 0.78 if p.vy == "sida" else u * 0.82, -0.52 + vrid * 0.012), a, bage=0.35)
    return rita


def gaspa(s):
    def rita(p: Pose, t: float):
        a = _strack(t, 0.22, 0.72)
        gap = nyckla(t, (0, 0.0), (0.15, 0.0), (0.4, 1.0), (0.62, 1.0), (0.78, 0.0), (1.0, 0.0))
        _luta(p, -6 * gap, -15 * gap, -5 * gap)
        p.skala("huvud", 1 - 0.03 * gap, 1 + 0.06 * gap)
        p.lagg("kropp", 0, 0, -1.8 * gap)
        hand(p, s, pa_huvudet(p, 0.98 if p.vy == "sida" else 0, 0.5), a, bage=0.25)
    return rita


def skugga(s):
    """Handen över ögonen: någon kommer längs stigen, eller drar det ihop sig till regn?"""
    def rita(p: Pose, t: float):
        a = _strack(t, 0.16, 0.86)
        sok = nyckla(t, (0, 0.0), (0.25, 0.0), (0.45, 1.0), (0.6, 1.0), (0.78, -0.6), (1.0, 0.0))
        _luta(p, 7 * a, -5 * a + 5 * sok)
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy != "sida":
            p.lagg("huvud", 4 * sok, 2 * sok, 0)
        hand(p, s, pa_huvudet(p, 0.92 if p.vy == "sida" else u * 0.35, -0.42), a, bage=0.4)
    return rita


def himmel(s):
    """Tittar upp mot molnen."""
    def rita(p: Pose, t: float):
        a = _strack(t, 0.18, 0.84)
        _luta(p, -6 * a, -19 * a + 2 * math.sin(TAU * t * 2) * a, -4 * a, ner=-2.6 * a)
        if s:
            u = 1 if p.vy == "sida" else _ut(p, s)
            hand(p, s, pa_huvudet(p, 0.9 if p.vy == "sida" else u * 0.4, -0.5), a, bage=0.4)
    return rita


def vinka(s):
    def rita(p: Pose, t: float):
        a = _strack(t, 0.18, 0.84)
        v = math.sin(TAU * t * 5) * (a > 0.9)
        _luta(p, -2 * a, -5 * a)
        L = armlangd(p.sk.matt)
        x, y = axel(p, s)
        u = 1 if p.vy == "sida" else _ut(p, s)
        hand(p, s, (x + u * (0.52 + 0.16 * v) * L, y - 0.78 * L), a, bage=0.3)
    return rita


def mage(s):
    """Hungrig: håller sig för magen och tittar ner på den."""
    def rita(p: Pose, t: float):
        m = p.sk.matt
        a = _strack(t, 0.14, 0.88)
        r = TAU * t * 3
        _luta(p, 11 * a, 13 * a, 2 * a, ner=2.4 * a)
        h = m.fall - m.topp
        x = m.fram + m.mage * 0.8 - 1 + 1.2 * math.cos(r) if p.vy == "sida" else 2.5 * math.cos(r)
        hand(p, s, p.punkt("kropp", x, m.topp + h * 0.62 - m.hoft_y + 2.2 * math.sin(r)), a, bage=0.2)
    return rita


def prata(s):
    """Berättar något: handen går och huvudet nickar."""
    def rita(p: Pose, t: float):
        a = _strack(t, 0.14, 0.88)
        g = math.sin(TAU * t * 3)
        _luta(p, 2 * a, (3 + 5 * math.sin(TAU * t * 4)) * a, 2 * g * a)
        L = armlangd(p.sk.matt)
        x, y = axel(p, s)
        u = 1 if p.vy == "sida" else _ut(p, s)
        hand(p, s, (x + u * (0.6 + 0.12 * g) * L, y + (0.34 - 0.16 * g) * L), a, bage=0.1)
    return rita


def hoft(s):
    """Handen i sidan och en suck."""
    def rita(p: Pose, t: float):
        m = p.sk.matt
        a = _strack(t, 0.12, 0.9)
        suck = nyckla(t, (0, 0.0), (0.4, 0.0), (0.52, 1.0), (0.7, 0.0), (1.0, 0.0))
        _luta(p, -2 * a + 3 * suck, 2 * a + 5 * suck)
        p.lagg("kropp", 0, 0, -1.2 * suck)
        u = 1 if p.vy == "sida" else _ut(p, s)
        x = -m.bak * 0.15 if p.vy == "sida" else u * (m.hoftbredd * 0.86)
        # Armbågen pekar bakåt, eller rakt ut
        hand(p, s, p.punkt("kropp", x, -m.hoft_y + m.topp + (m.fall - m.topp) * 0.66), a, bage=0.1)
    return rita


# --- med båda händerna ----------------------------------------------------------

def byxor(p: Pose, t: float):
    """Drar upp byxorna: ett rejält tag, ett hopp i knäna och ett till."""
    m = p.sk.matt
    a = _strack(t, 0.16, 0.84)
    drag = nyckla(t, (0, 0.0), (0.22, 0.0), (0.34, 1.0), (0.44, 0.1), (0.56, 1.0), (0.68, 0.0), (1.0, 0.0))
    sta(p, 7, 12 * a * (1 - drag))
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 5 * a - 8 * drag)
        p.vrid("huvud", 9 * a - 6 * drag)
    else:
        p.vrid("rot", 3 * math.sin(TAU * t * 3) * a)
        p.lagg("huvud", 0, 0, 1.6 * a - 2 * drag)
    p.vrid("hatt", -4 * drag)
    y = m.topp + (m.fall - m.topp) * (0.78 - 0.17 * drag) - m.hoft_y
    for s in "FB":
        if p.vy == "sida":
            mal = p.punkt("kropp", m.fram * (0.55 if s == "F" else 0.85), y)
        else:
            mal = p.punkt("kropp", _ut(p, s) * m.hoftbredd * 0.72, y)
        hand(p, s, mal, a, bage=0.15)


def rygg(p: Pose, t: float):
    """Händerna i korsryggen och sträcker på sig."""
    m = p.sk.matt
    a = _strack(t, 0.2, 0.82)
    b = nyckla(t, (0, 0.0), (0.2, 0.0), (0.42, 1.0), (0.68, 1.0), (0.84, 0.0), (1.0, 0.0))
    sta(p, 8, 5 * b)
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 5 * a - 21 * b)
        p.vrid("huvud", -11 * b)
        p.lagg("rot", 0, 2.5 * b, 0)
    else:
        p.lagg("huvud", 0, 0, -2.4 * b)
        p.lagg("kropp", 0, 0, -1.4 * b)
    y = m.topp + (m.fall - m.topp) * 0.64 - m.hoft_y
    for s in "FB":
        mal = p.punkt("kropp", -m.bak * 0.8, y) if p.vy == "sida" else p.punkt("kropp", _ut(p, s) * m.hoftbredd * 0.55, y)
        hand(p, s, mal, a, bage=-0.1 if p.vy == "sida" else 0.3)


def hander(p: Pose, t: float):
    """Blåser i händerna och gnuggar dem."""
    a = _strack(t, 0.15, 0.88)
    gnid = nyckla(t, (0, 0.0), (0.45, 0.0), (0.52, 1.0), (0.88, 1.0), (1.0, 0.0))
    k = math.sin(TAU * t * 8) * gnid
    _luta(p, 4 * a, 10 * a * (1 - 0.6 * gnid), ner=1.6 * a)
    L = armlangd(p.sk.matt)
    for s in "FB":
        d = 1 if s == "F" else -1
        u = 0 if p.vy == "sida" else _ut(p, s)
        mun = pa_huvudet(p, 1.12 if p.vy == "sida" else u * 0.14, 0.62)
        x, y = axel(p, s)
        brost = (x + 0.62 * L, y + 0.34 * L + d * 2.4 * k) if p.vy == "sida" else (u * 1.5, y + 0.5 * L + d * 2.6 * k)
        hand(p, s, (mun[0] + (brost[0] - mun[0]) * gnid, mun[1] + (brost[1] - mun[1]) * gnid), a, bage=0.1)


def kors(p: Pose, t: float):
    """Sur: armarna i kors, tittar ner och trummar med foten."""
    m = p.sk.matt
    a = _strack(t, 0.1, 0.92)
    skak = nyckla(t, (0, 0.0), (0.55, 0.0), (0.6, 1.0), (0.66, -1.0), (0.72, 1.0), (0.78, 0.0), (1.0, 0.0))
    trum = max(0.0, math.sin(TAU * t * 7)) * (0.15 < t < 0.5)
    sta(p, 6)
    if p.vy == "sida":
        p.lagg("benF_u", -9 * trum)
        p.lagg("benF_o", -4 * trum)
        p.vrid("kropp", 1.5 - 3 * a)
        p.vrid("huvud", 9 * a)
        p.skala("huvud", 1 - 0.12 * abs(skak), 1)
    else:
        p.skala("benF_o", 1, 1 - 0.07 * trum)
        p.lagg("huvud", 3 * skak, 2 * skak, 1.8 * a)
    p.vrid("hatt", 5 * a)
    L = armlangd(m)
    for s in "FB":
        if p.vy == "sida":
            x, y = axel(p, s)
            mal = (m.fram * (0.5 if s == "B" else 0.3) + m.mage * 0.5, y + (0.30 if s == "B" else 0.42) * L)
        else:
            mal = p.punkt("kropp", -_ut(p, s) * m.axelbredd * 0.45, m.topp + (m.fall - m.topp) * (0.38 if s == "B" else 0.46) - m.hoft_y)
        hand(p, s, mal, a, bage=0.3)


# --- utan händer -----------------------------------------------------------------

def grus(p: Pose, t: float):
    """Sparkar till en sten i gruset."""
    k = nyckla(t, (0, 0.0), (0.22, 0.0), (0.42, 1.0), (0.52, -1.0), (0.62, -0.8), (0.85, 0.0), (1.0, 0.0))
    a = _strack(t, 0.15, 0.85)
    sta(p, 5)
    if p.vy == "sida":
        p.vrid("benF_o", 5 + 20 * max(0, k) + 34 * min(0, k))
        p.vrid("benF_u", 4 + 32 * max(0, k))
        p.vrid("kropp", 1.5 + 6 * a + 5 * min(0, k))
        p.vrid("huvud", 14 * a)
    else:
        p.skala("benF_o", 1, 1 - 0.2 * max(0, k) + 0.07 * min(0, k))
        p.lagg("huvud", 0, 0, 2 * a)
    p.vrid("hatt", 3 * a)


def vikt(p: Pose, t: float):
    """Flyttar tyngden från det ena benet till det andra och tillbaka."""
    v = nyckla(t, (0, 0.0), (0.16, 1.0), (0.46, 1.0), (0.62, -1.0), (0.88, -1.0), (1.0, 0.0))
    sta(p, 5)
    if p.vy == "sida":
        b, c = ("F", "B") if v > 0 else ("B", "F")
        k = abs(v)
        p.lagg(f"ben{b}_o", -13 * k)
        p.lagg(f"ben{b}_u", 17 * k)
        p.lagg("rot", 0, -2.0 * v, 0)
        p.vrid("kropp", 1.5 + 3 * v)
        p.vrid("huvud", -3 * v)
    else:
        for s in "FB":
            p.skala(f"ben{s}_o", 1, 1 - 0.05 * max(0, v * (1 if s == "F" else -1)))
        p.vrid("rot", 2.4 * v)
        p.vrid("kropp", -1.0 * v)
        p.vrid("huvud", -3 * v)
    p.vrid("hatt", 1.5 * v)


def om_axeln(p: Pose, t: float):
    """Tittar bakom sig."""
    v = nyckla(t, (0, 0.0), (0.16, 0.0), (0.24, 1.0), (0.7, 1.0), (0.78, 0.0), (1.0, 0.0))
    if p.vy == "sida":
        p.vrid("kropp", 1.5 - 3 * v)
        # Huvudet vänder sig: genom det smala läget till den spegelvända profilen
        b = 1 - 2 * v
        p.skala("huvud", b if abs(b) > 0.35 else math.copysign(0.35, b), 1)
        p.vrid("huvud", 3 * v)
    else:
        w = nyckla(t, (0, 0.0), (0.14, 1.0), (0.42, 1.0), (0.58, -1.0), (0.84, -1.0), (1.0, 0.0))
        p.lagg("huvud", 5 * w, 3.2 * w, 0)
        p.vrid("hatt", -3 * w)


def trampa(p: Pose, t: float):
    """Trampar på stället."""
    a = _strack(t, 0.1, 0.9)
    f = TAU * t * 4
    sta(p, 5)
    for s, g in (("F", f), ("B", f + math.pi)):
        l = max(0, math.sin(g)) * a
        if p.vy == "sida":
            p.lagg(f"ben{s}_o", -20 * l)
            p.lagg(f"ben{s}_u", 28 * l)
        else:
            p.skala(f"ben{s}_o", 1, 1 - 0.13 * l)
    p.vrid("rot", 1.8 * math.sin(f) * a)
    p.vrid("huvud", -2.4 * math.sin(f) * a)
    p.vrid("hatt", 2.4 * math.sin(f + 1) * a)
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 2 * a)


def nicka(p: Pose, t: float):
    """Nickar åt den som pratar."""
    a = _strack(t, 0.2, 0.8)
    n = max(0, math.sin(TAU * t * 2.5)) * a
    _luta(p, 2 * a, 11 * n - 3 * a, -3 * n, ner=2.2 * n)


def rycka(p: Pose, t: float):
    """Får ett slag: huvudet bakåt, mössan lättar, knäna viker sig."""
    k = nyckla(t, (0, 0.6), (0.14, 1.0), (0.4, 0.55), (0.7, 0.2), (1.0, 0.0))
    sta(p, 8 + 9 * k, 9 * k)
    if p.vy == "sida":
        p.vrid("kropp", 1.5 - 19 * k)
        p.vrid("huvud", -21 * k)
        p.lagg("rot", 0, -4 * k, 0)
    else:
        p.vrid("rot", 7 * k)
        p.vrid("huvud", 13 * k)
        p.lagg("huvud", 0, 0, -3 * k if p.vy == "fram" else 3 * k)
    p.vrid("hatt", -17 * k)
    p.lagg("hatt", 0, 0, -6 * k)


def rycka_2(p: Pose, t: float):
    """Får ett slag i magen: viker sig framåt."""
    k = nyckla(t, (0, 0.5), (0.16, 1.0), (0.45, 0.7), (1.0, 0.0))
    sta(p, 14 * k + 5, 16 * k)
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 24 * k)
        p.vrid("huvud", 9 * k)
        p.lagg("rot", 0, -5 * k, 0)
    else:
        p.vrid("rot", -6 * k)
        p.lagg("huvud", -10 * k, 0, 5 * k if p.vy == "fram" else -1)
    p.vrid("hatt", 12 * k)
    p.lagg("hatt", 0, 0, -3 * k)


def gester() -> dict[str, Rorelse]:
    ut = {}
    en = {"kli": (kli, 30), "panna": (panna, 28), "mossa": (mossa, 22), "gaspa": (gaspa, 30), "skugga": (skugga, 40), "himmel": (himmel, 40),
          "vinka": (vinka, 26), "mage": (mage, 34), "prata": (prata, 34), "hoft": (hoft, 44)}
    for namn, (rita, n) in en.items():
        for s in "FB":
            bak = s if namn in ("kli", "hoft") else ""
            ut[f"{namn}_{s.lower()}"] = Rorelse(rita(s), n, om=False, ben=(*KROPP, *arm(s)), framfor={"sida": s, "fram": s, "bak": bak},
                                               humor="ledsen" if namn == "mage" else "")
    for namn, (rita, n) in {"byxor": (byxor, 26), "rygg": (rygg, 34), "hander": (hander, 36), "kors": (kors, 60)}.items():
        ut[namn] = Rorelse(rita, n, om=False, ben=(*KROPP, *BEN, *arm("FB")), framfor={"sida": "F", "fram": "FB", "bak": "FB" if namn == "rygg" else ""},
                           humor="ledsen" if namn == "kors" else "")
    for namn, (rita, n) in {"grus": (grus, 22), "vikt": (vikt, 40), "trampa": (trampa, 30)}.items():
        ut[namn] = Rorelse(rita, n, om=False, ben=(*KROPP, *BEN))
    for namn, (rita, n) in {"om_axeln": (om_axeln, 32), "nicka": (nicka, 22), "molnen": (himmel(""), 40)}.items():
        ut[namn] = Rorelse(rita, n, om=False, ben=KROPP)
    ut["rycka"] = Rorelse(rycka, 8, om=False, ben=(*KROPP, *BEN), humor="ledsen")
    ut["rycka_2"] = Rorelse(rycka_2, 9, om=False, ben=(*KROPP, *BEN), humor="ledsen")
    return ut
