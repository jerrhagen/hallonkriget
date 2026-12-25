"""
Folkets kroppar, kjolar, skor och huvuden snett framifrån och snett bakifrån (f45 och b45). De andra tre vyerna står i
kroppsdelar.py, och därifrån kommer måtten, dräkterna och ansiktena.

Bålen är rund: för varje höjd är den så djup som från sidan och så bred som framifrån (Bal). Kläderna läggs på den i grader runt
kroppen, 0 mitt fram, 90 på figurens högra sida och 180 mitt i ryggen, så att samma förkläde stämmer från båda hållen. Det som
hamnar på baksidan ritas utanför konturen och klipps bort.
"""
from __future__ import annotations

import math

from people import kroppsdelar as K
from people.dockstil import Duk, blanda, lapp, ljusare, lurv, mjuk, morkare, oval
from people.kroppsdelar import HUD, HUDROD, Ansikte, Drakt, Matt
from people.vinklar import AXEL, C, bakifran, bild

# ---------------------------------------------------------------------------
# Kroppen


class Bal:
    """En rundad kropp mellan två konturer: så djup som från sidan (sida) och så bred som framifrån (rakt) på varje höjd."""

    def __init__(self, m: Matt, oppen: bool = False):
        self.sida, self.rakt = mjuk(K._sidkontur(m, oppen)), mjuk(K._framkontur(m, oppen))

    @staticmethod
    def _kanter(pts, y):
        xs = [a[0] + (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) for a, b in zip(pts, pts[1:] + pts[:1]) if (a[1] <= y) != (b[1] <= y)]
        return (min(xs), max(xs)) if xs else (0, 0)

    def snitt(self, y):
        """(mitten framåt, halva djupet, halva bredden) på en höjd."""
        b, f = self._kanter(self.sida, y)
        v, h = self._kanter(self.rakt, y)
        return (b + f) / 2, (f - b) / 2, (h - v) / 2

    def kant(self, y):
        """Vänstra och högra kanten i bilden. Samma framifrån och bakifrån: det är samma kontur."""
        mitt, djup, bredd = self.snitt(y)
        r = C * math.hypot(djup, bredd)
        return C * mitt - r, C * mitt + r

    def punkt(self, vy, grader, y, lut=0.0):
        mitt, djup, bredd = self.snitt(y)
        v = math.radians(grader)
        return bild(vy, mitt + djup * math.cos(v), bredd * math.sin(v), y, lut)

    def pa(self, vy, grader, y, lut=0.0):
        """Som punkt, men det som är på baksidan hamnar strax utanför kanten på sin sida."""
        fran_oss = (grader - (135 if bakifran(vy) else 45) + 180) % 360 - 180
        if abs(fran_oss) <= 90:
            return self.punkt(vy, grader, y, lut)
        v, h = self.kant(y)
        return (v - 5 if fran_oss > 0 else h + 5), y


class Kjol(Bal):
    """Kjolens klocka, från linningen och ner."""

    def __init__(self, m: Matt):
        self.m, self.y0, self.y1 = m, m.fall - 6, m.kjol
        self.vid = 5 if m.namn == "pyssling" else 7

    def snitt(self, y):
        m, t = self.m, max(0.0, min(1.0, (y - self.y0) / (self.y1 - self.y0)))
        vid = self.vid * (0.72 * t + 0.28 * t * t)
        bak, fram = m.bak * 1.06, m.fram * 1.04 + m.mage * 0.8
        return (fram - bak) / 2, (fram + bak) / 2 + vid, m.hoftbredd * 1.04 + vid


def kropp(c: Duk, m: Matt, d: Drakt, vy: str, hud: str = HUD) -> None:
    t, f = m.topp, m.fall
    h = f - t
    mid = t + h * m.midja
    oppen = d.byxliv and not d.kjol
    slapp = oppen or bool(d.kjol)
    bal = Bal(m, oppen)
    framme = vy == "f45"
    n = C * m.hals[0]
    if m.namn != "pyssling":
        b, hx = m.r * 0.36, C * m.huvud[0]
        c.lank([(hx - b - 1, m.huvud[1] + 4), (n - b - 0.6, t + 2)], [(hx + b - 1, m.huvud[1] + 4), (n + b + 0.6, t + 3)], hud, 1.2, skugga=0.3)
    ner = f + 1 if oppen else f - 1.5
    ys = [t + 1 + (ner - t - 1) * i / 11 for i in range(12)]
    kanter = [bal.kant(y) for y in ys]
    v0, h0 = kanter[-1]
    fall = [((v0 + h0) / 2, f + 4)] if oppen else [(h0, f - 1.2, 1), (h0 * 0.45 + v0 * 0.05, f + 1.4), (v0 * 0.5, f + 1.2), (v0, f - 1.2, 1)]
    pts = mjuk([(n, t), *[(b, y) for (_, b), y in zip(kanter, ys)], *fall, *[(a, y) for (a, _), y in list(zip(kanter, ys))[::-1]]])
    x0, x1 = min(p[0] for p in pts) - 3, max(p[0] for p in pts) + 3
    hel = [(x - 0.5, y + (9 if y > f - 5 else 0.5)) for x, y in pts] if slapp else None
    if oppen:
        c.yta(pts, d.byxor, fyll=hel)
        with c.klipp(pts):
            c.yta([(x0 - 4, t - 8), (x1 + 4, t - 8), (x1 + 4, mid + 6), (x0 - 4, mid + 6)], d.farg)
    else:
        c.yta(pts, d.farg, fyll=hel)
    if d.monster:
        with c.klipp(pts):
            d.monster(c, pts)

    def pa(g, y, lut=0.0):
        return bal.pa(vy, g, y, lut)

    # Det halva varvet som syns, från vänster till höger i bild. Det närmaste ligger lite lägre.
    varv = (135, 90, 45, 0, -45) if framme else (225, 180, 135, 90, 45)

    def runt(y):
        (a, _), (b, _) = pa(varv[0], y), pa(varv[-1], y)
        return [(a - 3, y - 0.4), *[pa(g, y, 0.13) for g in varv], (b + 3, y - 0.4)]

    def falt(poly, farg, monster=None, ink=1.0):
        """Ett tygstycke på kroppen: (grader, höjd) eller (grader, höjd, 1) för ett hörn."""
        q = mjuk([(*pa(g, y), *mer) for g, y, *mer in poly])
        with c.klipp(pts):
            c.yta(q, farg, 0.35, fyll=[(x - 0.4, y + (9 if y > f - 5 else 0)) for x, y in q] if slapp else None)
            if monster:
                with c.klipp(q):
                    monster(c, q)
            c.kontur(q, ink)

    def veck(*streck):
        with c.klipp(pts):
            for s in streck:
                c.strek(s, 0.75, opacity=0.6)

    if d.vast:
        if framme:
            falt([(170, t - 6, 1), (44, t - 6, 1), (16, t + h * 0.4), (20, mid + 5, 1), (170, mid + 3, 1)], d.vast)
            falt([(-100, t - 6, 1), (-50, t - 6, 1), (-14, t + h * 0.4), (-18, mid + 5, 1), (-100, mid + 3, 1)], d.vast)
        else:
            falt([(0, t - 8, 1), (0, mid + 3.6, 1), (135, mid + 5), (270, mid + 3.6, 1), (270, t - 8, 1)], d.vast)
    if oppen:
        q = mjuk([(x0 - 4, mid + 1, 1), (x0 * 0.4, mid + 2.6), (x1 * 0.4, mid + 2), (x1 + 4, mid + 0.4, 1), (x1 + 4, f + 12, 1), (x0 - 4, f + 12, 1)])
        with c.klipp(pts):
            c.yta(q, d.byxor, 0.35, fyll=[(x - 0.4, y + (9 if y > f - 5 else 0)) for x, y in q])
            if d.byxmonster:
                with c.klipp(q):
                    d.byxmonster(c, q)
            c.kontur(q, 1.0)
        g = bal.punkt(vy, 0 if framme else 180, f - 4)[0]
        veck([(g, mid + 3), (g * 0.8, f - 4), (g * 0.35, f + 1)], [(-g * 0.7, f - 2), (-g * 0.1, f - 6)], [(g * 0.2, mid + 3), (g * 0.05, mid + 8)])
    if d.haklapp and framme:
        falt([(42, t + h * 0.27, 1), (-42, t + h * 0.25, 1), (-48, mid + 4, 1), (50, mid + 4, 1)], d.byxor, d.byxmonster)
        falt([(18, t + h * 0.38, 1), (-19, t + h * 0.38, 1), (-17, t + h * 0.55), (16, t + h * 0.55)], ljusare(d.byxor, 0.12), ink=0.7)
    b = bal.kant(t + h * 0.3)[1]
    veck([(-b * 0.15, t + h * 0.22), (b * 0.3, t + h * 0.36)], [(b * 0.95, t + h * 0.26), (b * 0.62, t + h * 0.36)], [(-b * 0.9, mid - 1), (-b * 0.45, mid - 4.5)], [(b * 0.95, mid - 1.5), (b * 0.5, mid - 5)])
    if d.hangslen:
        _hangslen(c, m, d, vy, pts, pa, t, h, mid)
    if d.forklade:
        _forklade(c, m, d, vy, pts, pa, falt, runt, t, h, mid)
    if d.balte:
        with c.klipp(pts):
            y = mid + (3.0 if oppen else 0.6)
            K._rem(c, runt(y), 2.4, d.balte)
            if framme:
                x, y = pa(4, y, 0.13)
                c.form([(x - 2, y - 2, 1), (x + 1.6, y - 2.2, 1), (x + 1.6, y + 1.9, 1), (x - 2, y + 2, 1)], "#c9a24a", 0.8, skugga=0)
    if d.snore:
        y = mid + (2.8 if oppen else -0.6)
        with c.klipp(pts):
            c.band(runt(y), 1.5, "#cdb27a", 0.7)
        if framme:
            x, y = pa(8, y, 0.13)
            x -= 2.5
            for dx, dy in ((-3.4, 6.5), (1.5, 8)):
                c.band([(x, y + 0.6), (x + dx * 0.6, y + dy * 0.5), (x + dx, y + dy)], 1.2, "#cdb27a", 0.6)
            for s in (-1, 1):
                c.strek([(x, y), (x + s * 3.4, y - 3), (x + s * 3.8, y + 0.6), (x, y + 0.6)], 1.2, "#8a6f42")
    if d.knappar and framme:
        for q in (0.18, 0.33, 0.48):
            c.dot(pa(4, t + h * q)[0] - 1.4, t + h * q + 0.8, 1.15, color=d.knappar)
    if d.ficka == "klocka" and framme:
        (a, _), (b, _) = pa(8, mid - 7), pa(46, mid - 7)
        c.strek([(a, mid - 8.6), ((a + b) / 2, mid - 3), (b, mid - 5)], 1.5, "#d6a53a", spets=False)
    if d.lapp:
        x, y = (pa(52, t + h * 0.82)[0], t + h * 0.82) if framme else (pa(150, t + h * 0.78)[0], t + h * 0.78)
        s = 0.8 if m.namn == "pyssling" and m.r <= 14.8 else 1.0
        lapp(c, x, y, 7.2 * s, 7 * s, d.lapp, 0.14 if framme else -0.12)
    if d.rand and not oppen:
        with c.klipp(pts):
            for q in mjuk([(x0, f - 3.6), (0, f - 2), (x1, f - 3.8)], closed=False, step=2.6):
                c.strek([(q[0], q[1] - 0.8), (q[0] - 0.2, q[1] + 5)], 0.65, opacity=0.65, spets=False)
            c.strek([(x0, f - 5.2), (0, f - 3.4), (x1, f - 5.4)], 0.8)
    if d.flott:
        with c.klipp(pts):
            for _ in range(6):
                c.glaze(oval(c.rng.uniform(x0 + 5, x1 - 5), c.rng.uniform(t + 6, f - 3), 4, 3), d.flottfarg, 0.55, 0.9)
    if slapp:
        with c.klipp(pts):
            c.skugga([(x, y + (14 if y > f - 5 else 0)) for x, y in pts], 0.32, dy=0.0)
    else:
        c.skugga(pts, 0.32)
    c.kontur(pts, 1.45 * 0.86, utom=(lambda x, y: y > f + 0.5) if slapp else None)
    if d.krage:
        y = t + 1
        if framme:
            mitt = n + 3.6
            c.form([(n + 8.4, y - 3), (mitt + 0.4, y + 2), (mitt + 2.2, y + 6, 1), (n + 9.6, y + 1.6)], d.krage, 1.1, skugga=0.1)
            c.form([(n - 7, y - 3), (n - 1.6, y + 0.6), (mitt, y + 2), (mitt - 1.4, y + 6.8, 1), (n - 4.6, y + 3.8), (n - 8.2, y + 1)], d.krage, 1.1, skugga=0.1)
        else:
            c.form([(n - 7.4, y - 2.6), (n - 1, y - 3), (n + 6.4, y - 3.4), (n + 9, y + 1.4), (n + 6.4, y + 4, 1), (n + 1, y + 2.6), (n - 7.8, y + 1.4)], d.krage, 1.1, skugga=0.1)
    if d.ficka == "nasduk":
        x, y = pa(100, mid + 6)[0], mid + 6
        c.form([(x - 3, y), (x - 4.5, y + 8, 1), (x - 1, y + 6), (x + 1.5, y + 10, 1), (x + 3, y + 1)], "#b8402f", 0.9, skugga=0.1)
        c.dot(x - 1, y + 3, 0.6, "#fbf3e2")
        c.dot(x + 1, y + 6, 0.6, "#fbf3e2")
    if d.ficka == "tumstock" and framme:
        x, y = pa(2, t + h * 0.45)[0] - 1.5, t + h * 0.45
        c.form([(x - 1.4, y - 9, 1), (x + 1.4, y - 9.4, 1), (x + 1.4, y, 1), (x - 1.2, y, 1)], "#e6bf45", 0.8, skugga=0)
        for i in range(3):
            c.dot(x, y - 7 + i * 2.6, 0.4)
    if d.scarf:
        halsduk(c, m, d.scarf, vy)
    for e in d.extra:
        e(c, m, vy)


def _hangslen(c, m, d, vy, pts, pa, t, h, mid):
    axlar = [s * m.axelbredd * 0.55 for s in ((-1,) if d.ett_hangsle else (-1, 1))]
    if d.ett_hangsle and vy == "b45":
        axlar = [-x for x in axlar]         # samma hängsle: det går över ryggen
    with c.klipp(pts):
        for x in axlar:
            topp = bild(vy, 0, x, t - 1.5, AXEL)
            if vy == "f45":
                y, g = t + h * 0.3 if d.haklapp else mid + 3, 34 if x > 0 else -34
                K._rem(c, [topp, pa(g * 1.1, t + h * 0.22), pa(g, y)], 2.1, d.hangslen)
                c.dot(*pa(g, y), 1.2, "#d9c08a")
            else:
                K._rem(c, [topp, pa(180, t + h * 0.42), pa(180 + (32 if x > 0 else -32), mid + 3)], 2.1, d.hangslen)


def _forklade(c, m, d, vy, pts, pa, falt, runt, t, h, mid):
    f, topp = m.fall, t + h * 0.24
    with c.klipp(pts):
        K._rem(c, runt(mid), 1.6, d.forklade)
    if vy == "b45":
        if d.forkladebrost:
            with c.klipp(pts):
                for s in (-1, 1):
                    K._rem(c, [bild(vy, 0, s * m.axelbredd * 0.5, t - 1.5, AXEL), pa(180, t + h * 0.4), pa(180 + s * 34, mid)], 1.5, d.forklade)
        falt([(60, mid - 1, 1), (0, mid - 1, 1), (0, f + 12, 1), (62, f + 12, 1)], d.forklade, d.forklademonster)
        x, y = pa(180, mid, 0.13)
        for s, k in ((-1, 0.8), (1, 1.0)):
            c.form([(x, y), (x + s * 6 * k, y - 4), (x + s * 7.5 * k, y + 1.5), (x + s, y + 1)], d.forklade, 0.9, skugga=0.1)
            c.strek([(x, y + 1), (x + s * 3 * k, y + 10)], 1.4)
        return
    if d.forkladebrost:
        with c.klipp(pts):
            for s in (-1, 1):
                K._rem(c, [bild(vy, 2, s * 6, t - 1), pa(s * 36, topp)], 1.5, d.forklade)
        falt([(62, f + 12, 1), (60, mid, 1), (40, topp, 1), (-40, topp - 1, 1), (-64, mid, 1), (-64, f + 12, 1)], d.forklade, d.forklademonster)
    else:
        falt([(62, f + 12, 1), (60, mid - 2, 1), (-64, mid - 2, 1), (-64, f + 12, 1)], d.forklade, d.forklademonster)


def halsduk(c: Duk, m: Matt, farg: str, vy: str) -> None:
    y, k = m.topp + 1, 0.72 if m.namn == "pyssling" else 1
    x = C * m.hals[0]
    if vy == "f45":
        c.form([(x + 3 * k, y + 4 * k), (x + 5.4 * k, y + 18 * k, 1), (x + 12 * k, y + 16 * k, 1), (x + 9 * k, y + 3 * k)], farg, 1.1)
    c.form([(x - 9 * k, y - 4 * k), (x, y - 1.4 * k), (x + 8.6 * k, y - 4 * k), (x + 10.4 * k, y + 2.2 * k), (x + 1, y + 6.4 * k), (x - 10.8 * k, y + 2 * k)], farg, 1.3)
    c.strek([(x - 8 * k, y), (x, y + 2.3 * k), (x + 7.4 * k, y)], 0.7, opacity=0.6)


def kjol(c: Duk, m: Matt, d: Drakt, vy: str) -> None:
    bal = Kjol(m)
    y0, langd = bal.y0, m.kjol
    ys = [y0 + (langd - 1.2 - y0) * i / 5 for i in range(6)]
    kanter = [bal.kant(y) for y in ys]
    (v0, h0), (v1, h1) = kanter[0], kanter[-1]
    pts = mjuk([(v0, y0, 1), (h0, y0, 1), *[(b, y) for (_, b), y in zip(kanter[1:-1], ys[1:-1])], (h1, langd - 1, 1), (h1 * 0.55 + v1 * 0.1, langd + 2.2), ((v1 + h1) / 2, langd + 0.4), (v1 * 0.5 + h1 * 0.05, langd + 2.1), (v1, langd - 1.4, 1),
                *[(a, y) for (a, _), y in list(zip(kanter[1:-1], ys[1:-1]))[::-1]]])
    c.yta(pts, d.kjol)
    if d.kjolmonster:
        with c.klipp(pts):
            d.kjolmonster(c, pts)
    if d.forklade:
        kant = ((62, -66) if vy == "f45" else (66, 0))
        a, b = (bal.pa(vy, g, langd - 5, 0.10) for g in kant)
        q = mjuk([(bal.pa(vy, kant[0], y0)[0], y0 - 5, 1), (bal.pa(vy, kant[1], y0)[0], y0 - 5, 1), (b[0], langd - 6.4, 1), (b[0] * 0.6 + a[0] * 0.4, langd - 4.2), (b[0] * 0.25 + a[0] * 0.75, langd - 5.6), (a[0], langd - 4.6, 1)])
        with c.klipp(pts):
            c.yta(q, d.forklade, 0.35)
            if d.forklademonster:
                with c.klipp(q):
                    d.forklademonster(c, q)
            c.kontur(q, 1.0)
            for x in (0.3, 0.7) if vy == "f45" else ():
                xx = a[0] + (h1 - a[0]) * x
                c.strek([(xx, langd - 6), (xx - 0.8, y0 + (langd - y0) * 0.35)], 0.7, opacity=0.5)
    c.skugga(pts, 0.3)
    for x, k in ((0.9 * v1, 0.5), (0.55 * v1, 0.3), (0.2 * h1 if vy == "b45" else 0.9 * h1, 0.4)):
        c.strek([(x, langd - 1), (x * 0.86, y0 + (langd - y0) * k)], 0.8, opacity=0.55)
    c.kontur(pts, 1.25, utom=lambda x, y: y < y0 + 1)


# ---------------------------------------------------------------------------
# Fötterna. Tårna pekar snett mot oss eller snett ifrån oss.


def vad(c: Duk, m: Matt, d: Drakt, vy: str, hud: str = HUD) -> None:
    """Som kroppsdelar.vad: bara skon är en annan."""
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
            c.lank([(-t * 0.5, 0), (-t * 0.56, ln * 0.3)], [(t * 0.5, 0), (t * 0.56, ln * 0.3)], d.byxor, 1.3, monster=d.byxmonster, botten=1.0)
        _sko(c, m, d, vy, hud)
        return
    _sko(c, m, d, vy, hud)
    kant, fram = ln - h * 0.95, 0.66
    q = c.lank([(-t * 0.5, 0), (-t * 0.46, ln * 0.28), (-t * 0.56, ln * 0.5), (-t * 0.48, ln * 0.64), (-t * 0.62, ln * 0.76), (-t * 0.6, kant)],
               [(t * 0.5, 0), (t * 0.5, ln * 0.2), (t * 0.42, ln * 0.42), (t * 0.54, ln * 0.62), (t * 0.48, ln * 0.7), (t * fram, kant + 0.6)], d.byxor, 1.4, monster=d.byxmonster, rak=True)
    with c.klipp(q):
        c.strek([(-t * 0.6, ln * 0.56), (0, ln * 0.62), (t * 0.35, ln * 0.55)], 0.75, opacity=0.65)
        c.strek([(t * 0.6, ln * 0.7), (0, ln * 0.74)], 0.75, opacity=0.65)
    c.strek([(-t * 0.64, kant), (-t * 0.1, kant + 2.4), (t * fram, kant + 0.6)], 1.1, spets=False)
    if d.knalapp and vy == "f45":
        lapp(c, t * 0.06, 3.4, t * 0.62, 7, d.knalapp, 0.1)


def _sko(c, m, d, vy, hud):
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h = s * 0.34
    b = t * 0.5 if m.namn != "pyssling" else t * 0.6
    framme = vy == "f45"
    if d.skor == "bar":
        b *= 0.9
        if framme:
            c.form([(-b * 0.8, ln - h * 1.1), (b * 0.75, ln - h * 1.1), (s * 0.28, ln - h * 0.55), (s * 0.48, ln - h * 0.36), (s * 0.56, ln + h * 0.06), (s * 0.44, ln + h * 0.42),
                    (s * 0.2, ln + h * 0.42), (-b * 0.4, ln + h * 0.12), (-b * 1.15, ln - h * 0.35)], hud, 1.2, skugga=0.18)
            for x, y in ((0.27, 0.12), (0.37, 0.08), (0.46, -0.06)):
                c.strek([(s * x, ln + h * (y - 0.12)), (s * (x + 0.03), ln + h * (y + 0.24))], 0.75)
        else:
            c.form([(-b * 0.8, ln - h * 1.1), (b * 0.75, ln - h * 1.1), (s * 0.28, ln - h * 0.85), (s * 0.46, ln - h * 0.8), (s * 0.5, ln - h * 0.5), (s * 0.3, ln - h * 0.12),
                    (b * 0.5, ln + h * 0.12), (-b * 0.9, ln + h * 0.1), (-b * 1.25, ln - h * 0.35)], hud, 1.2, skugga=0.18)
        return
    if d.skor == "trasko":
        tra = "#cda269"
        if framme:
            c.form([(-b * 1.1, ln - h * 0.9), (b * 0.6, ln - h * 0.8), (s * 0.28, ln - h * 0.98), (s * 0.46, ln - h * 0.72), (s * 0.63, ln - h * 0.62), (s * 0.6, ln - h * 0.05), (s * 0.44, ln + h * 0.36),
                    (s * 0.2, ln + h * 0.36), (-b * 0.5, ln + h * 0.1, 1), (-b * 1.25, ln - h * 0.2)], tra, 1.3, skugga=0.25)
            c.strek([(s * 0.12, ln - h * 0.3), (s * 0.42, ln - h * 0.2)], 0.6, "#8a6438", 0.8)
        else:
            c.form([(-b * 1.1, ln - h * 0.9), (b * 0.7, ln - h * 0.95), (s * 0.3, ln - h * 1.2), (s * 0.48, ln - h * 1.18), (s * 0.58, ln - h * 1.02), (s * 0.5, ln - h * 0.5), (s * 0.3, ln - h * 0.12),
                    (b * 0.6, ln + h * 0.12, 1), (-b * 1.0, ln + h * 0.12, 1), (-b * 1.3, ln - h * 0.4)], tra, 1.3, skugga=0.25)
        return
    if framme:
        q = c.form([(-b * 1.05, ln - h * 1.45), (b * 0.95, ln - h * 1.45), (b * 1.15, ln - h * 0.95), (s * 0.36, ln - h * 0.62), (s * 0.54, ln - h * 0.32), (s * 0.6, ln + h * 0.1), (s * 0.48, ln + h * 0.42, 1),
                    (s * 0.2, ln + h * 0.42), (-b * 0.9, ln + h * 0.1, 1), (-b * 1.3, ln - h * 0.45)], d.sko, 1.3, skugga=0.25)
        with c.klipp(q):
            c.strek([(-b * 1.2, ln - h * 0.12), (s * 0.22, ln + h * 0.2), (s * 0.6, ln - h * 0.02)], 0.8, opacity=0.7)
        for x, y in ((0.2, 0.86), (0.29, 0.64)):
            c.strek([(s * x, ln - h * y), (s * (x + 0.08), ln - h * (y - 0.14))], 0.7, "#d9c9a8", 0.8)
    else:
        q = c.form([(-b * 1.05, ln - h * 1.45), (b * 0.95, ln - h * 1.45), (b * 1.15, ln - h * 1.05), (s * 0.36, ln - h * 0.98), (s * 0.53, ln - h * 0.86), (s * 0.56, ln - h * 0.46), (s * 0.34, ln - h * 0.1),
                    (b * 0.8, ln + h * 0.14, 1), (-b * 1.0, ln + h * 0.12, 1), (-b * 1.35, ln - h * 0.4)], d.sko, 1.3, skugga=0.25)
        with c.klipp(q):
            c.strek([(-b * 1.3, ln - h * 0.2), (b * 0.8, ln - h * 0.18), (s * 0.5, ln - h * 0.6)], 0.8, opacity=0.7)


def _stovel(c, m, d, vy):
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h, y = s * 0.34, ln * 0.2
    skaft = [(-t * 0.61, y, 1), (0, y + 1.6), (t * 0.61, y - 0.3, 1), (t * 0.5, ln * 0.5)]
    if vy == "f45":
        q = c.form([*skaft, (t * 0.58, ln - h * 1.15), (s * 0.4, ln - h * 0.7), (s * 0.6, ln - h * 0.3), (s * 0.63, ln + h * 0.16), (s * 0.5, ln + h * 0.42, 1), (s * 0.22, ln + h * 0.42),
                    (-t * 0.52, ln + h * 0.1, 1), (-t * 0.64, ln - h * 0.5), (-t * 0.46, ln * 0.6), (-t * 0.56, ln * 0.42)], d.sko, 1.4, skugga=0.25)
        with c.klipp(q):
            c.strek([(-t * 0.5, ln * 0.64), (t * 0.1, ln * 0.71), (t * 0.5, ln * 0.65)], 0.8, ljusare(d.sko, 0.3), 0.8)
            c.strek([(-t * 0.6, ln - h * 0.12), (s * 0.24, ln + h * 0.2), (s * 0.6, ln - h * 0.02)], 0.8, ljusare(d.sko, 0.25), 0.8)
    else:
        q = c.form([*skaft, (t * 0.58, ln - h * 1.2), (s * 0.38, ln - h * 0.98), (s * 0.56, ln - h * 0.86), (s * 0.58, ln - h * 0.46), (s * 0.36, ln - h * 0.1),
                    (t * 0.4, ln + h * 0.14, 1), (-t * 0.56, ln + h * 0.12, 1), (-t * 0.7, ln - h * 0.4), (-t * 0.46, ln * 0.6), (-t * 0.56, ln * 0.42)], d.sko, 1.4, skugga=0.25)
        with c.klipp(q):
            c.strek([(-t * 0.6, ln - h * 0.22), (t * 0.4, ln - h * 0.2), (s * 0.5, ln - h * 0.6)], 0.8, ljusare(d.sko, 0.25), 0.8)
    c.strek([(-t * 0.2, ln * 0.3), (-t * 0.17, ln * 0.56)], 1.35, ljusare(d.sko, 0.4), 0.6)


# ---------------------------------------------------------------------------
# Huvudena. Figurens högra kind är närmast oss: örat sitter till vänster i bilden och näsan pekar snett åt höger.


def huvud(c: Duk, a: Ansikte, vy: str, humor: str = "glad") -> None:
    if a.pyssling:
        (_pyssling_fram if vy == "f45" else _pyssling_bak)(c, a, humor)
    else:
        (_huvud_fram if vy == "f45" else _huvud_bak)(c, a, humor)


def _flata(c, x, y0, y1, har, bredd=3.0, lutar=0.0):
    """En fläta med röd rosett."""
    ln = y1 - y0
    c.form([(x - bredd * 0.6, y0), (x + bredd * 0.7, y0 + ln * 0.05), (x + bredd + lutar * 0.4, y0 + ln * 0.35), (x + bredd * 0.9 + lutar * 0.8, y0 + ln * 0.75), (x + lutar, y1), (x - bredd * 0.9 + lutar * 0.8, y0 + ln * 0.75),
            (x - bredd + lutar * 0.4, y0 + ln * 0.35)], har, 1.15)
    for q in (0.3, 0.48, 0.64) if ln > 22 else ():
        c.strek([(x - bredd * 0.8 + lutar * q, y0 + ln * q), (x + bredd * 0.8 + lutar * q, y0 + ln * q + 1.8)], 0.8, opacity=0.7)
    c.strek([(x - bredd * 0.8 + lutar * 0.85, y0 + ln * 0.82), (x + bredd * 0.8 + lutar * 0.85, y0 + ln * 0.8)], 1.8, "mossa_rod", spets=False)


def _glasogon(c, nara, borta, tinning):
    """Två glas, det bortre smalare, och skalmen mot örat."""
    (x, y, rx, ry), (u, v, ru, rv) = nara, borta
    c.ink(oval(x, y, rx, ry, n=12), closed=True, width=0.95)
    c.ink(oval(u, v, ru, rv, n=12), closed=True, width=0.95)
    c.strek([(x + rx, y - 0.6), (u - ru, v - 0.4)], 0.95)
    c.strek([(x - rx, y - 0.8), tinning], 0.9)


def _pyssling_fram(c, a, humor):
    har = a.har or "#c4ab74"
    if a.harform == "flator":
        _flata(c, 13.6, 7, 24.6, har, 2.5, 1.0)
    K._tuss(c, a, [(-7, -13), (-14.8, -8), (-15.4, 2), (-11.6, 9), (-5, 8), (-5, -7)], 3.0)
    # Det bortre örat tittar fram bakom kinden
    c.form([(10.6, 1), (11.6, -5), (14.6, -8.4), (17.4, -7.2), (17.6, -3), (15.2, 1), (12, 2.6)], morkare(a.hud, 0.1), 1.1, skugga=0.2)
    f = mjuk([(0, -16.5), (8.8, -14), (12.7, -7.6), (12.7, -1.4), (13.5, 4), (11.8, 9.8), (6.6, 14.6), (1, 15.4), (-5.8, 13.6), (-11.2, 8.6), (-13.7, 1.4), (-13.4, -7), (-9, -14)])
    c.yta(f, a.hud)
    c.skugga(f, 0.17, streck=False)
    c.kontur(f, 1.25)
    with c.klipp(f):
        c.glaze(oval(-2.6, 6.2, 4.4, 3.6), HUDROD, 0.8, 1.2)
        c.glaze(oval(11.4, 6, 2.4, 3.2), HUDROD, 0.7, 1.1)
    K._oron(c, [(-8, 1.6), (-8.6, -5), (-12.6, -9.4), (-18.6, -9), (-21.4, -4.2), (-19, 2), (-12.8, 4.6)], (-15, -3.0, 4, 3.4), a.hud)
    c.strek([(-10.2, -1), (-14, -4), (-17.2, -3.4)], 0.7, opacity=0.6)
    K._tuss(c, a, [(-10, -14), (-9.8, -7), (-7, 0.6), (-4.8, -5), (-3.6, -13)], 1.9, 0.95)
    if a.harform == "flator":
        _flata(c, -12.2, 6, 25, har, 2.8, -0.6)
    y = 9.9
    if humor == "ledsen":
        c.strek([(-0.6, y + 1.8), (3.6, y), (8, y + 1.2)], 1.0)
    elif humor == "arg":
        c.strek([(-1, y + 0.7), (8.6, y)], 1.2)
    elif humor == "lycklig":
        c.form([(-3, y - 2.4), (9.8, y - 1.8), (7.4, y + 3), (0.8, y + 2.8)], "#7a3226", 1.0, skugga=0)
    else:
        c.strek([(-2.4, y - 2.1), (2.6, y + 1.1), (9.4, y - 0.8)], 1.05)
        c.strek([(-3.2, y - 2.8), (-2.2, y - 1.4)], 0.8)
    k = a.naslangd
    c.form([(3.8, -2.4), (8.2, -2.4), (12.2 * k, -0.9), (15.4 * k, 1.8), (14.8 * k, 5), (10.6 * k, 6.8), (5.4, 6), (3.2, 2.8)], blanda(a.hud, HUDROD, 0.3), 1.2, skugga=0.12,
           utom=lambda x, y: x < 7 and y < 3.4)
    c.strek([(8.8, 0.2), (10.6, 1.4)], 0.65, opacity=0.55)
    K._runt_oga(c, 0.4, -3.3, humor, 1)
    _bortre_oga(c, 10.0, -3.5, humor)
    K._latta_bryn(c, 0, -9, 1, humor, morkare(har, 0.35), a.bryn)
    _bortre_bryn(c, 10.2, -9, humor, morkare(har, 0.35), a.bryn)
    if a.frakn:
        for x, y in ((-5, 3.6), (-2.6, 5.4), (-0.6, 3.2), (-4, 7), (11.4, 6.2)):
            c.dot(x, y, 0.65, "#a8623c", 0.8)
    if a.glasogon:
        _glasogon(c, (0.5, -3.2, 5.0, 4.9), (10.2, -3.4, 3.4, 4.8), (-10.6, -3.0))


def _bortre_oga(c, x, y, humor):
    """Pysslingens andra öga: lite smalare, eftersom ansiktet viker undan där."""
    if humor == "ledsen":
        c.form(oval(x, y + 0.6, 1.8, 2.3), "#2f241c", 0.6, skugga=0)
        c.dot(x + 0.5, y - 0.1, 0.65, "#ffffff", 1)
        c.strek([(x - 2.4, y - 0.6), (x, y - 1.8), (x + 2.2, y - 0.2)], 1.0)
    elif humor == "lycklig":
        c.strek([(x - 2.4, y + 1.6), (x + 0.2, y - 1.8), (x + 2.2, y + 1.6)], 1.7, spets=False)
    else:
        c.form(oval(x, y, 1.9, 2.8), "#2f241c", 0.7, skugga=0)
        c.dot(x + 0.5, y - 1.2, 0.85, "#ffffff", 1)
        if humor == "arg":
            c.strek([(x - 2.2, y - 1.8), (x + 2.4, y - 3.6)], 1.3)


def _bortre_bryn(c, x, y, humor, farg, tjock):
    lut = {"glad": -0.6, "ledsen": -2.0, "arg": 1.8, "lycklig": -0.6}[humor]
    y -= 1.6 if humor == "lycklig" else 0
    c.strek([(x - 2.2, y + lut * 0.7 + 0.4), (x, y - 0.8), (x + 2.1, y - lut * 0.7 + 1)], 1.6 * tjock, farg, 0.95)


def _pyssling_bak(c, a, humor):
    har = a.har or "#c4ab74"
    c.form([(-9.6, 2.6), (-10.4, -4.4), (-14.4, -8.8), (-19.6, -8.2), (-21.8, -3.4), (-19, 2.2), (-13, 4.2)], a.hud, 1.2, skugga=0.22)
    # Näsan och kinden skymtar på andra sidan
    c.form([(11, -2), (14.8, -1.2), (17.2, 1.4), (16.2, 4.4), (11.4, 5)], blanda(a.hud, HUDROD, 0.3), 1.15, skugga=0.12)
    f = mjuk([(0, -16.5), (9, -14), (12.9, -7), (13.6, 1), (13, 6.4), (9.6, 12), (3, 14.2), (-5, 13), (-11, 8.4), (-13.6, 1), (-13, -7), (-9, -14)])
    c.yta(f, a.hud)
    c.skugga(f, 0.2, streck=False)
    c.kontur(f, 1.25)
    with c.klipp(f):
        c.glaze(oval(11.6, 6.4, 2.6, 3.4), HUDROD, 0.8, 1.2)
    if a.glasogon:
        c.strek([(9, -4.2), (13.4, -4.8)], 0.9)
    c.form(lurv([(0, -16.5), (8.4, -14.4), (9.4, -7), (7, 1), (6.4, 7), (2, 12.4), (-4.6, 13.2), (-10.6, 9.4), (-13.6, 2), (-13, -7), (-9, -14)], 2.8, c.rng), har, 1.2)
    K._harstreck(c, [[(x, -2), (x * 1.1 - 0.4, 8)] for x in (-9, -5.4, -1.6, 2.6)], har)
    c.form([(5.8, 2.8), (5, -4), (6.8, -9.4), (10.6, -9.2), (12, -3.6), (9.6, 2.8)], a.hud, 1.15, skugga=0.2)
    c.strek([(7.4, -6.4), (8, -1.4)], 0.65, opacity=0.55)
    if a.harform == "flator":
        _flata(c, -11.4, 5, 24.6, har, 2.8, -0.8)
        _flata(c, 5.8, 5, 25, har, 2.8, 0.6)


def _huvud_fram(c, a, humor):
    ln, hk, kd = a.lang, a.haka, a.kind
    har = a.har or "#8a6a4c"
    bryn = morkare(har, 0.25) if a.har else "#6b4a30"
    if a.harform == "flator":
        _flata(c, 12.4, 9, 32, har, 2.8, 0.8)
    if a.harform == "knut":
        c.form(lurv([(-9, -4), (-15.6, -5), (-18, 0.6), (-15, 6.4), (-9, 5)], 1.3, c.rng), har, 1.2)
    if a.har and a.harform in ("kort", "rufs"):
        c.form(lurv([(-9, -12), (-14.8, -5), (-14.8, 5), (-11, 10.6), (-6, 6), (-6, -9)], 3.0 if a.harform == "rufs" else 1.5, c.rng), har, 1.15)
    face = c.form([(0, -16.5), (8, -14.4), (12.2, -9.4), (11.8, -4.6), (13 + kd, 1), (11.8 + kd, 6.8), (10.6 + hk * 0.4, 12 + ln * 0.6), (8.8 + hk * 1.8, 17 + ln), (4 + hk * 1.4, 19.6 + ln),
                   (-2, 18.4 + ln * 0.8 + kd * 0.6), (-8.4, 13 + ln * 0.5 + kd * 1.4), (-12.2, 5.6), (-13.6, -3), (-12.4, -10.6), (-8, -15.2)], a.hud, 0, skugga=0)
    c.skugga(face, 0.22, streck=not a.kvinna and a.rynkor > 0)
    c.kontur(face, 1.25)
    with c.klipp(face):
        c.glaze(oval(-2.4, 7, 4.2, 3.0), HUDROD, a.rod, 1.4)
        c.glaze(oval(11, 6.4, 2.2, 2.6), HUDROD, a.rod, 1.2)
        if a.rynkor:
            c.strek([(2.4, 6), (0.6, 9), (1.4, 11.6)], 0.7, opacity=0.6)
        if a.rynkor > 1:
            c.strek([(-3.4, -4), (-5.8, -5)], 0.6, opacity=0.6)
            c.strek([(-3.4, -2.6), (-5.8, -2.2)], 0.6, opacity=0.6)
    if a.skaggform == "stubb":
        for _ in range(26):
            x, y = c.rng.uniform(-6.4, 11.4), c.rng.uniform(9, 18 + ln)
            if abs(x - 3.4) + (y - 9) * 0.6 < 10.4:
                c.strek([(x, y), (x + 0.2, y + 1.0)], 0.6, morkare(har, 0.3), 0.7)
    c.form([(-8.4, -4.4), (-12.4, -5.8), (-15.4, -1.8), (-14, 3.6), (-10.4, 5.8), (-8.2, 2.8)], blanda(a.hud, HUDROD, 0.2), 1.15, skugga=0.12)
    c.strek([(-9.8, -2.6), (-12.8, -1.6), (-11, 1.8)], 0.7, opacity=0.7)
    if a.kvinna:
        # Mittbenan: håret stryks bakåt över tinningarna
        c.form([(7.4, -15), (11.6, -12), (13.4, -5), (12.4, 0.6), (11, -5.4), (7.4, -11)], har, 1.05)
        c.form([(8, -15.4), (0, -17), (-9, -14.6), (-13.8, -7), (-13.2, 1), (-9, -3.6), (-3.6, -6.4), (3, -9.6), (7.4, -12)], har, 1.15)
        K._harstreck(c, [[(-10, -4.6), (-4, -9.4), (4, -13)], [(-11.4, -8.6), (-4, -13.4)]], har)
    elif a.har and a.harform in ("kort", "rufs", "flint"):
        c.form(lurv([(-9.2, -12), (-9.4, -5.4), (-7, 1.4), (-4.6, -3), (-4.2, -12)], 0.8, c.rng), har, 0.9, skugga=0.1)
    if a.harform == "flator":
        _flata(c, -11.6, 8, 32, har, 3.0, -0.8)
    if a.penna:
        c.band([(-16, -4.2), (-1.4, -9)], 1.7, "#d9a22e", 0.8)
        c.dot(-0.8, -9.2, 0.9)
    y = 12 + ln * 0.5
    _skagg_fram(c, a, humor, y)
    # Näsan: sidans linje, sedd snett, och näsvingen mot oss
    k = a.naslangd * 0.72 * (0.8 if a.kvinna else 1)
    s = 0.92 if a.kvinna else 1.02
    sida = [(5.4 + (x - 10) * k, y * s + 0.4) for x, y in K.NASOR_SIDA[a.nasa]]
    c.form([*sida[:-2], (8.4, 10.2 * s), (4.6, 9 * s), (3.8, 5.4), (4.6, 0)], blanda(a.hud, HUDROD, 0.34), 1.3, skugga=0.12, utom=lambda x, y: x < 6.6 and y < 5.4)
    c.strek([(7.4, 8.2 * s), (8.8, 7.4 * s), (9.6, 8.6 * s)], 0.8, opacity=0.75)
    if a.plaster:
        c.form([(-6.4, 3.4, 1), (0.6, 1.8, 1), (1.4, 5, 1), (-5.6, 6.6, 1)], "#f4e3c8", 0.8, skugga=0)
        c.dot(-2.4, 4.2, 0.5, "#a8623c", 0.7)
    _mustasch_fram(c, a)
    K._oga(c, 1.6, -3.4, humor, 1, a.rynkor)
    if a.kvinna and humor != "ledsen":
        c.strek([(-0.9, -4.6), (-2.8, -5.8)], 0.8)
    x, y = 10.2, -3.6
    if humor == "ledsen":
        c.strek([(x - 1.7, y + 0.2), (x, y + 1.3), (x + 1.7, y + 0.1)], 1.2, spets=False)
    elif humor == "lycklig":
        c.strek([(x - 1.9, y + 1.2), (x, y - 1.3), (x + 1.8, y + 1.1)], 1.5, spets=False)
    else:
        c.dot(x, y, 1.35, opacity=1.0)
        lut = 1.0 if humor == "arg" else -0.3
        c.strek([(x - 1.9, y - 1.8 + lut), (x, y - 2.3), (x + 1.8, y - 1.5 - lut)], 0.85)
    K._bryn(c, 1.4, -8, 1, humor, bryn, a.bryn)
    lut = {"glad": -0.4, "ledsen": -2.0, "arg": 2.2, "lycklig": -0.4}[humor]
    for i in range(4):
        u = i / 3 * 2 - 1
        px, py = 10 + u * 2.3, -8.3 - lut * u * 0.7 + 0.7 * u * u
        c.strek([(px + 1.0, py + 0.9), (px - 0.6, py - 1.1 * a.bryn)], 1.1 * a.bryn, bryn, 0.95)
    if a.frakn:
        for x, y in ((-3.6, 3), (-1, 4.6), (1, 2.8), (-2.4, 6), (11.2, 4)):
            c.dot(x, y, 0.6, "#a8623c", 0.8)
    if a.glasogon:
        _glasogon(c, (1.7, -3.0, 4.4, 4.0), (10.2, -3.2, 2.9, 3.9), (-8.8, -2.6))


def _mun_fram(c, y, humor):
    if humor == "ledsen":
        c.strek([(0, y + 2), (4, y), (8.4, y + 1)], 1.0)
    elif humor == "arg":
        c.strek([(-0.6, y + 0.8), (8.8, y)], 1.2)
    elif humor == "lycklig":
        c.form([(-1.6, y - 1.8), (9.4, y - 1.2), (6.6, y + 2.8), (1.4, y + 2.8)], "#7a3226", 1.0, skugga=0)
    else:
        c.strek([(-1.2, y - 1.2), (3.6, y + 1), (8.8, y - 0.4)], 1.0)


def _skagg_fram(c, a, humor, y):
    k, ln, hk = a.skagg, a.lang, a.haka
    if a.skaggform == "stort":
        c.form(lurv([(-9.4, 1), (-12.6, 9), (-11.4, 19 + ln), (-5, 29 + ln), (4, 33 + ln), (11, 28 + ln), (15.2, 18 + ln), (13.8, 8), (10.6, 8.6), (4, 9.4), (-3, 6)], 2.4, c.rng), k, 1.2, skugga=0.2)
        K._harstreck(c, [[(-7, 11), (-6.6, 19), (-3, 26 + ln)], [(-1, 15), (0.6, 22), (2, 29 + ln)], [(6, 15), (7, 22), (7, 28 + ln)], [(-9.6, 6), (-9.8, 14)], [(11, 13), (12, 20)]], k)
        return
    if a.skaggform in ("kort", "krans"):
        kort = a.skaggform == "kort"
        ner, ovan = (21.6, 11) if kort else (24, 16.4)
        c.form(lurv([(-9.6, 0), (-10.6, 9), (-6, 17.6 + ln), (0, ner - 0.6 + ln), (6 + hk, ner + ln), (11 + hk, 17 + ln), (13.4, 9), (12.8, 1), (11.4, 6), (9.6, ovan + 2.4), (4.4, ovan + 4), (-1.6, ovan + 2), (-6, 7.6), (-7.4, 1)],
                    1.5 if kort else 2.0, c.rng), k, 1.1, skugga=0.15)
        K._harstreck(c, [[(-7.6, 9), (-5, 15)], [(0, 17), (1.6, 20.6 + ln)], [(8, 16), (8.6, 20 + ln)]], k)
    elif a.skaggform == "get":
        c.form(lurv([(0.6, 16 + ln), (5, 15.4 + ln), (9.8 + hk * 2, 15.4 + ln), (10 + hk * 1.6, 23 + ln), (7.4, 31 + ln), (3, 24 + ln)], 1.3, c.rng), k, 1.1, skugga=0.12)
    elif a.skaggform == "polis":
        c.form(lurv([(12.4, -4.6), (14.2, 4), (12.6, 11.4), (10.4, 11), (11.6, 4)], 1.4, c.rng), k, 1.0, skugga=0.12)
        c.form(lurv([(-9.4, -4), (-11, 5), (-8, 13), (-1.4, 14.4), (-0.4, 9.6), (-4.6, 5.6), (-5.6, -4)], 2.0, c.rng), k, 1.1, skugga=0.12)
    if a.skaggform not in ("valross", "borst", "vax"):
        _mun_fram(c, y, humor)


def _mustasch_fram(c, a):
    if a.skaggform not in ("stort", "valross", "borst", "vax"):
        return
    k = ljusare(a.skagg, 0.12)
    if a.skaggform in ("stort", "valross"):
        c.form(lurv([(7.6, 9), (11.4, 8.6), (14.2, 11.4), (14.6, 17), (12, 17), (9.6, 14), (7.4, 13.6)], 1.2, c.rng), k, 1.05, skugga=0.12)
        c.form(lurv([(8.6, 8.6), (3, 8), (-2, 11), (-4.6, 17.4), (-0.6, 18), (3.6, 14.4), (8.4, 14)], 1.3, c.rng), k, 1.1, skugga=0.12)
        K._harstreck(c, [[(5, 10), (0.6, 12.4), (-1.8, 16)], [(7, 10.6), (5, 13)]], k)
    elif a.skaggform == "borst":
        c.form(lurv([(13, 9.6), (8, 9), (2.6, 9.8), (-0.6, 13), (5, 14.2), (12.4, 13)], 1.0, c.rng), k, 1.1, skugga=0.1)
    else:
        c.form([(7.8, 9.6), (11, 9.4), (13.4, 10.6), (16.6, 6.8, 1), (14.4, 13), (10.6, 13), (7.8, 12.4)], k, 1.0, skugga=0.1)
        c.form([(8.4, 9.4), (3, 9.6), (-2.4, 11.4), (-7, 7.2, 1), (-3, 13.8), (3.2, 13.6), (8.4, 12.6)], k, 1.05, skugga=0.1)


def _huvud_bak(c, a, humor):
    ln, kd = a.lang, a.kind
    har = a.har or "#8a6a4c"
    if a.skaggform in ("stort", "krans", "get"):
        # Skägget sticker fram under och bakom käken
        ner = {"stort": 24, "krans": 15, "get": 20}[a.skaggform] + ln
        v = 1 if a.skaggform != "get" else 7
        c.form(lurv([(v + 5, 5), (14, 7), (15.4 if a.skaggform == "stort" else 13, ner * 0.7), (10.6, ner + 1), (v + 2, ner - 1), (v, 12)], 2.0, c.rng), a.skagg, 1.1, skugga=0.2)
    c.form([(-9.4, -4.4), (-13, -6), (-16.2, -2), (-14.6, 3.4), (-10.4, 5)], blanda(a.hud, HUDROD, 0.2), 1.1, skugga=0.16)
    # Näsans tipp och mustaschen skymtar bakom kinden
    k = a.naslangd * (0.92 if a.kvinna else 1)
    c.form([(10.6, -3.6), (13.6, 0.4), (16.8 * k, 5.4), (16.2 * k, 8.4), (11, 9)], blanda(a.hud, HUDROD, 0.34), 1.2, skugga=0.12)
    if a.skaggform in ("borst", "valross", "stort"):
        lagt = 12.6 if a.skaggform == "borst" else 15.6
        c.form(lurv([(9.4, 8.6), (13.4, 9), (14.4, 11.4), (13.4, lagt), (9.6, lagt)], 0.9, c.rng), ljusare(a.skagg, 0.12), 1.0, skugga=0.1)
    elif a.skaggform == "vax":
        c.form([(9.6, 9.4), (13.4, 10), (17.4, 6.4, 1), (15, 12.6), (9.6, 12.6)], ljusare(a.skagg, 0.12), 1.0, skugga=0.1)
    c.form([(0, -16.5), (9.2, -14), (12.6, -7), (12.8 + kd, 1), (11.6 + kd, 8), (8.4, 14.4 + ln * 0.6), (3, 16.6 + ln * 0.5), (-3, 14.6), (-9.6, 9), (-12.8, 1), (-12.6, -7), (-9, -14)], a.hud, 1.35, skugga=0.22)
    if a.skaggform in ("stort", "krans", "kort", "polis"):
        # Från örat ner längs käken
        ner = {"stort": 21, "krans": 18, "kort": 16.6, "polis": 11}[a.skaggform] + ln * 0.6
        c.form(lurv([(8.6, 1), (12.6 + kd, 1), (12.6 + kd, 8), (10, ner * 0.86), (4.4, ner), (3.4, ner * 0.78), (7.4, 9)], 1.4, c.rng), a.skagg, 1.0, skugga=0.12)
    if a.glasogon:
        c.strek([(8.6, -3.6), (13.4, -4.4)], 0.9)
    if a.har:
        topp = [(0, -17), (7.4, -15), (8.4, -7)] if a.harform != "flint" else [(-2, 1), (6, -2), (7.4, -1)]
        if a.kvinna:
            topp = [(0, -17), (9.4, -14.6), (12.4, -7), (9, -5)]
        c.form(lurv([*topp, (6, 1), (4.4, 7.6), (-1, 10), (-7.6, 9), (-12.4, 3), (-13.4, -5), (-9.6, -14)], 2.6 if a.harform == "rufs" else 1.2, c.rng), har, 1.2)
        K._harstreck(c, [[(x, 0), (x * 1.06, 6.4)] for x in (-9.6, -5.4, -1, 3)], har)
    c.form([(5, 3.4), (4.2, -2.6), (6.2, -6), (9.4, -5), (9.8, 0), (7.6, 4.6)], blanda(a.hud, HUDROD, 0.2), 1.1, skugga=0.16)
    c.strek([(6.6, -3.6), (7, 1)], 0.65, opacity=0.6)
    if a.penna:
        c.band([(1.6, -3), (13, -7.4)], 1.7, "#d9a22e", 0.8)
    if a.harform == "knut":
        c.form(lurv([(-14, 0), (-9.6, -3.6), (-4, -1), (-3.6, 6), (-8.6, 9.4), (-14, 7)], 1.2, c.rng), har, 1.2)
        c.strek([(-11.4, 2), (-8, 4.6), (-5.6, 1.6)], 0.7, opacity=0.6)
    if a.harform == "flator":
        _flata(c, -9.8, 6, 31, har, 3.0, -0.8)
        _flata(c, 3.4, 7, 31.6, har, 3.0, 0.4)
