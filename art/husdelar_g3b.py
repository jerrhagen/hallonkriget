"""
Delar till husen för odling och djur (steg G3b): stängslen, träcket, kärlen, skördarna och redskapen
som bara de elva husen använder. Allt bygger på kitet; inget här ändrar det.

Marken ritas i samma sneda projektion som husen: `mark(x, y, d, h)` flyttar en punkt d bakåt och h upp.
"""
from __future__ import annotations

import math

from svglib import Point, densify, ellipse_points, rotate, wobble

from kit import Surface, ribbon
from kit.house import KX, KY, _bricks
from kit.props import Pen, prop
from kit.sheet import Sheet
from kit.walls import WALLS, stones

TAU = math.tau
BAST = "#7d5c30"
TRA = ("gratt_tra", "#a39c8b", "#9a8a6c", "#b0a58c")


def mark(x: float, y: float, d: float = 0, h: float = 0) -> Point:
    return (x + KX * d, y + KY * d - h)


def lerp(a: Point, b: Point, t: float) -> Point:
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


# ---------------------------------------------------------------------------
# Stängsel. Alla tar (c, a, b) med punkter på marken, som props.fence_line.


def risflata(c: Sheet, a: Point, b: Point, h: float = 24) -> None:
    """Flätad risgård: störar med grenar i vågor runt dem. Tät nog för en gås."""
    with c.bit("sak", a, b), c.own_rng("ris", *a, *b):
        r = c.rng
        ln = math.dist(a, b)
        n = max(2, round(ln / 11))
        at = lambda t, v: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - v)  # noqa: E731
        c.glaze([at(0, 0), at(1, 0), (b[0] + 8, b[1] + 4), (a[0] + 8, a[1] + 4)], "skugga", opacity=0.35, blur=1.8)
        c.path(densify([at(0.01, 0), at(0.99, 0), at(0.99, h * 0.9), at(0.01, h * 0.9)], True, 4), "#4e3d2a", 0.95)
        tops = [r.uniform(4, 11) for _ in range(n + 1)]
        for i in range(n + 1):
            x, y = at(i / n, 0)
            ribbon(c, [(x, y + 2), (x + r.uniform(-1.5, 1.5), y - h - tops[i])], 3.2, r.choice(("#8a6f4c", "#a08259")), ink=0.8)
        rows = max(4, round(h / 4.4))
        for j in range(rows):
            v = 2 + (h - 3) * j / (rows - 1)
            for i in range(-1, n + 1):
                if (i + j) % 2:
                    continue
                t0, t1 = max(0, (i - 0.15) / n), min(1, (i + 2.15) / n)
                if t1 - t0 < 0.3 / n:
                    continue
                p0, p1 = at(t0, v + r.uniform(-0.7, 0.7)), at(t1, v + r.uniform(-0.7, 0.7))
                m = lerp(p0, p1, 0.5)
                ribbon(c, [p0, (m[0], m[1] + 1.6), p1], 3.5, r.choice(("#a5804f", "#8d6a41", "#b9955f", "#97744a", "#a88f62")), ink=0.55)
        for _ in range(int(ln / 16)):           # kvistar som sticker ut
            t, v = r.random(), r.uniform(h * 0.4, h)
            p = at(t, v)
            c.ink([p, (p[0] + r.uniform(-6, 6), p[1] - r.uniform(5, 9))], width=1.3, color="#7a5d3a", amp=0.4)


def trosgard(c: Sheet, a: Point, b: Point, h: float = 27) -> None:
    """Småländsk gärdsgård: par av störar och långa, sneda slanor mellan dem."""
    with c.bit("sak", a, b), c.own_rng("tro", *a, *b):
        r = c.rng
        ln = math.dist(a, b)
        at = lambda t, v: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - v)  # noqa: E731
        c.glaze([at(0, 0), at(1, 0), (b[0] + 9, b[1] + 4), (a[0] + 9, a[1] + 4)], "skugga", opacity=0.35, blur=1.8)
        n = max(2, round(ln / 27))
        stand = [(i / n, r.uniform(-2, 2), r.uniform(4, 10)) for i in range(n + 1)]
        for t, k, e in stand:
            x, y = at(t, 0)
            ribbon(c, [(x - 2, y - 1), (x - 2 + k, y - h - e)], 2.6, "gratt_tra_mork", ink=0.8)
        reach = min(1.0, 46 / ln)
        k = -reach * 0.75
        while k < 1.0:
            t0, t1 = max(0.0, k), min(1.0, k + reach)
            v = lambda t, k=k: 2 + (h - 1) * (t - k) / reach  # noqa: E731
            if t1 - t0 > reach * 0.2:
                ribbon(c, [at(t0, v(t0)), at(t1, v(t1) + r.uniform(-1.5, 2.5))], 2.9, r.choice(TRA), ink=0.75)
            k += 7.2 / ln * r.uniform(0.8, 1.2)
        for t, k, e in stand:
            x, y = at(t, 0)
            ribbon(c, [(x + 2, y + 2), (x + 2 - k, y - h - e * 0.8)], 2.8, r.choice(TRA), ink=0.9)
            for q in (0.42, 0.8):
                c.ink([(x - 3.5, y - h * q), (x, y - h * q + 1.6), (x + 4, y - h * q)], width=1.7, color=BAST, amp=0.2)


def plankstaket(c: Sheet, a: Point, b: Point, h: float = 25, rows: int = 3) -> None:
    """Kraftigt plank av liggande bräder mellan grova stolpar: håller en gris."""
    white = not c.torpet
    with c.bit("sak", a, b), c.own_rng("plank", *a, *b):
        r = c.rng
        ln = math.dist(a, b)
        at = lambda t, v: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - v)  # noqa: E731
        c.glaze([at(0, 0), at(1, 0), (b[0] + 9, b[1] + 4), (a[0] + 9, a[1] + 4)], "skugga", opacity=0.4, blur=1.8)
        n = max(1, round(ln / 44))
        step = h / rows
        cols = ("vitt_tra", "#f7f3e8", "#e6e2d6") if white else TRA + ("#84705a",)
        for j in range(rows):
            for i in range(n):
                t0, t1 = i / n, (i + 1) / n
                w = 0 if white else 1.7
                v0, v1 = j * step + 2 + r.uniform(-w, w), j * step + 2 + r.uniform(-w, w)
                q = [at(t0, v0), at(t1, v1), at(t1, v1 + step - 1.8), at(t0, v0 + step - 1.8)]
                c.fill(q, r.choice(cols), width=0.95)
                if j == 0:
                    c.tint([at(t0, v0), at(t1, v1), at(t1, v1 + 4), at(lerp((t0, 0), (t1, 0), 0.5)[0], v0 + 6), at(t0, v0 + 3)], "#6d5236", 0.45)
                for _ in range(2):
                    s = r.uniform(t0, t1 - 0.3 / n)
                    c.ink([at(s, v0 + step * 0.4), at(s + 0.25 / n, v1 + step * r.uniform(0.3, 0.6))], width=0.45, opacity=0.5)
        for i in range(n + 1):
            x, y = at(i / n, 0)
            hh = h + (5 if white else r.uniform(3, 9))
            c.fill([(x - 3, y + 2), (x + 3, y + 2), (x + 2.8, y - hh), (x, y - hh - 2), (x - 2.8, y - hh)], "vitt_tra" if white else r.choice(("#7c6a54", "gratt_tra_mork")), width=1.05)


def stangsel(c: Sheet, a: Point, b: Point, kind: str, h: float = 25, rows: int = 3) -> None:
    """Rätt stängsel för hagen och lägret, eller bara stolpar och en ribba när hagen byggs."""
    if c.frame:
        stomstaket(c, a, b, h)
    elif kind == "ris" and c.torpet:
        risflata(c, a, b, h)
    elif kind == "tro" and c.torpet:
        trosgard(c, a, b, h)
    elif kind == "plank":
        plankstaket(c, a, b, h, rows)
    elif kind == "tro":
        ribbstaket(c, a, b, h)
    else:
        spjalstaket(c, a, b, h * 0.8)


def spjalstaket(c: Sheet, a: Point, b: Point, h: float) -> None:
    from kit.props import fence_line
    fence_line(c, a, b, h=h, kind="spjalor")


def ribbstaket(c: Sheet, a: Point, b: Point, h: float = 25) -> None:
    """Storgårdens fårstängsel: vita stolpar, två liggande ribbor och ett kryss i varje fack."""
    with c.bit("sak", a, b), c.own_rng("ribb", *a, *b):
        ln = math.dist(a, b)
        n = max(1, round(ln / 36))
        at = lambda t, v: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - v)  # noqa: E731
        c.glaze([at(0, 0), at(1, 0), (b[0] + 8, b[1] + 4), (a[0] + 8, a[1] + 4)], "skugga", opacity=0.35, blur=1.8)
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            ribbon(c, [at(t0, 4), at(t1, h * 0.9)], 2.5, "vitt_tra", ink=0.7)
            ribbon(c, [at(t0, h * 0.9), at(t1, 4)], 2.5, "vitt_tra", ink=0.7)
        for v in (h * 0.12, h * 0.92):
            ribbon(c, [at(0, v), at(1, v)], 3.4, "vitt_tra", ink=0.85)
        for i in range(n + 1):
            x, y = at(i / n, 0)
            c.fill([(x - 2.8, y + 2), (x + 2.8, y + 2), (x + 2.8, y - h - 2), (x, y - h - 5), (x - 2.8, y - h - 2)], "vitt_tra", width=1.0)


def stomstaket(c: Sheet, a: Point, b: Point, h: float = 25) -> None:
    """Hagen under bygge: nya stolpar, och en ribba som har kommit halvvägs."""
    with c.bit("sak", a, b), c.own_rng("stomstaket", *a, *b):
        r = c.rng
        ln = math.dist(a, b)
        n = max(1, round(ln / 34))
        at = lambda t, v: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - v)  # noqa: E731
        c.glaze([at(0, 0), at(1, 0), (b[0] + 6, b[1] + 3), (a[0] + 6, a[1] + 3)], "skugga", opacity=0.25, blur=1.6)
        ribbon(c, [at(0, h * 0.75), at(r.uniform(0.55, 0.8), h * 0.75 + r.uniform(-2, 2))], 3.4, "nytt_tra", ink=0.85)
        ribbon(c, [at(0, h * 0.3), at(r.uniform(0.3, 0.6), h * 0.3)], 3.2, "nytt_tra_mork", ink=0.8)
        for i in range(n + 1):
            x, y = at(i / n, 0)
            ribbon(c, [(x, y + 2), (x + r.uniform(-1.5, 1.5), y - h - r.uniform(2, 6))], 4.2, r.choice(("nytt_tra", "#e6c48e")), ink=1.0)


def grind(c: Sheet, hinge: Point, w: float = 34, h: float = 24, sgn: int = 1) -> None:
    """Öppen grind som svängt ut mot betraktaren. hinge är stolpen, sgn=1 pekar åt höger."""
    f = lambda u, v: (hinge[0] + sgn * u * 0.55, hinge[1] + u * 0.62 - v)  # noqa: E731
    color = "nytt_tra" if c.frame else ("gratt_tra" if c.torpet else "vitt_tra")
    with c.bit("sak", hinge), c.own_rng("grind", *hinge):
        c.glaze([f(0, 0), f(w, 0), (f(w, 0)[0] + 8, f(w, 0)[1] + 3), (hinge[0] + 8, hinge[1] + 3)], "skugga", opacity=0.35, blur=1.6)
        ribbon(c, [f(1, 4), f(w, h * 0.86)], 2.6, color, ink=0.75)
        for v in (0.16, 0.5, 0.88):
            ribbon(c, [f(0, h * v), f(w, h * v + (c.rng.uniform(-1, 2) if c.torpet else 0))], 3.2, color, ink=0.85)
        for u in (2, w - 1):
            ribbon(c, [f(u, 2), f(u, h)], 3.2, color, ink=0.85)


def stolpe(c: Sheet, p: Point, h: float = 34, color: str | None = None) -> None:
    """Grindstolpe, grövre än de andra."""
    color = color or ("nytt_tra" if c.frame else "#8a7a63" if c.torpet else "vitt_tra")
    x, y = p
    with c.bit("sak", p), c.own_rng("stolpe", *p):
        c.glaze(ellipse_points(x + 5, y + 1, 9, 3, n=12), "skugga", opacity=0.4, blur=1.5)
        c.fill([(x - 3.8, y + 2), (x + 3.8, y + 2), (x + 3.4, y - h), (x, y - h - 3), (x - 3.4, y - h)], color, width=1.2)


# ---------------------------------------------------------------------------
# Marken i hagarna


def matta(c: Sheet, pts: list[Point], color: str, opacity: float = 0.6, amp: float = 5, key: str = "m", wet: float = 1.2) -> None:
    with c.bit("mark"), c.own_rng("matta", key):
        q = wobble(pts, c.rng, True, amp=amp, step=8, freq=0.06)
        c.wash(q, color, opacity=opacity, wet=wet, grain=1.3, solid=False)


def gyttja(c: Sheet, x: float, y: float, rx: float, ry: float) -> None:
    """Lerpöl: mörk, blöt gyttja med blank vattenspegel, vallar och klövspår."""
    with c.bit("mark"), c.own_rng("gyttja", x, y):
        r = c.rng
        yttre = wobble(ellipse_points(x, y, rx, ry, n=30), r, True, amp=5, step=8, freq=0.07)
        c.wash(yttre, "jord_mork", opacity=0.8, wet=1.2, grain=1.3, solid=False)
        inre = wobble(ellipse_points(x, y, rx * 0.86, ry * 0.8, n=30), r, True, amp=5, step=8, freq=0.08)
        c.path(inre, "#5a4330", 0.92)
        c.ink(inre, closed=True, width=1.2, amp=1.0, opacity=0.75)
        with c.clip(inre):
            c.shade([(px, py - ry * 0.55) for px, py in inre], opacity=0.35, blur=3)
            spegel = wobble(ellipse_points(x + rx * 0.10, y + ry * 0.16, rx * 0.56, ry * 0.42, n=22), r, True, amp=5, step=7, freq=0.1)
            c.path(spegel, "#6f5a44", 0.95)
            c.shade([(a, b - ry * 0.3) for a, b in spegel], opacity=0.35, blur=3)
            for k, l, m in ((-0.30, 0.02, 0.34), (0.08, 0.22, 0.42), (0.30, -0.02, 0.20), (-0.12, 0.40, 0.24)):
                px, py = x + rx * k, y + ry * l
                blank = wobble(ellipse_points(px + rx * m / 2, py + ry * 0.06, rx * m / 2, ry * 0.055, n=12), r, True, amp=1, step=5)
                c.path(blank, "#b7c3c4", 0.8)
            c.ink(spegel, closed=True, width=0.8, amp=1.0, opacity=0.5)
            for _ in range(5):
                px, py = x + r.uniform(-0.6, 0.6) * rx, y + r.uniform(-0.4, 0.6) * ry
                c.ink([(px - 6, py), (px, py + 1.6), (px + 6, py)], width=1.2, color="#3f2c1b", opacity=0.6)
        for _ in range(int(rx / 2.6)):
            t, q = r.uniform(0, TAU), r.uniform(0.85, 1.12)
            a, b = x + rx * q * math.cos(t), y + ry * q * math.sin(t)
            if r.random() < 0.5:
                c.path(ellipse_points(a, b, r.uniform(2, 5), r.uniform(1.4, 2.6), n=8), r.choice(("#5a4330", "#6d5236")), 0.85)
            else:
                for k in (-1.4, 1.4):
                    c.path(ellipse_points(a + k, b, 1.1, 1.9, n=7), "#4a3626", 0.8)


def tuvor(c: Sheet, pts: list[Point], n: int, key: str, h: float = 7) -> None:
    """Betade grästuvor inom en fyrhörning (FL, FR, BR, BL)."""
    fl, fr, br, bl = pts
    with c.bit("mark"), c.own_rng("tuvor", key):
        r = c.rng
        spots = sorted((lerp(lerp(fl, fr, u), lerp(bl, br, u), v) for u, v in ((r.uniform(0.04, 0.96), r.uniform(0.04, 0.95)) for _ in range(n))), key=lambda p: p[1])
        for x, y in spots:
            for k in (-2.6, -0.8, 1.0, 2.8):
                c.ink([(x + k * 0.4, y), (x + k * 1.2 + r.uniform(-1, 1), y - h * r.uniform(0.6, 1.2))], width=1.1, amp=0.1,
                      color=r.choice(("mossgront", "mossgront_mork", "ang_mork")), opacity=0.9)


def fjadrar(c: Sheet, spots, color: str = "hona_vit") -> None:
    for i, (x, y) in enumerate(spots):
        with c.bit("mark"), c.own_rng("fjader", x, y):
            t = c.rng.uniform(-0.7, 0.7)
            q = rotate([(-4.5, 0.6), (-1, -1.7), (4, -1.3), (6, 0), (3, 1.4), (-1, 1.7)], 0, 0, t)
            c.path([(x + a, y + b) for a, b in q], color, 1.0)
            c.ink([(x + a, y + b) for a, b in q], closed=True, width=0.5, amp=0.2, opacity=0.65)


# ---------------------------------------------------------------------------
# Kärl


@prop
def balja(p: Pen, r=34, h=13, water=True, plank=True):
    """Stor träbalja med vatten: stäverna runt om, två järnband."""
    ry = r * 0.42
    p.shadow(r * 1.12, ry * 1.05, cx=3, cy=-2)
    t_col = "#93795a" if p.torpet else "#b99f78"
    front = [(-r, -h - 0)] + [(r * math.cos(math.pi - math.pi * i / 14) * 0.95, ry * math.sin(math.pi * i / 14) * 0.95) for i in range(15)] + [(r, -h)]
    p.fill(front, t_col, width=1.4)
    for i in range(1, 14):
        a = math.pi * i / 14
        x, y = -r * math.cos(a), ry * math.sin(a)
        p.ink([(x, y - h), (x * 0.95, y * 0.95)], width=0.65, opacity=0.65)
    for v in (0.25, 0.75):
        p.ink([(-r * math.cos(math.pi * i / 12) * (0.95 + 0.05 * v), ry * math.sin(math.pi * i / 12) - h * v) for i in range(13)], width=2.0, color="#55524d", opacity=0.95)
    p.ell(0, -h, r, ry, t_col, width=1.4, n=28)
    p.ell(0, -h + 0.8, r * 0.9, ry * 0.86, "vatten" if water else "#5c4c3a", width=1.0, n=26)
    if water:
        p.flat(ellipse_points(r * 0.1, -h + ry * 0.25, r * 0.62, ry * 0.42, n=16), "vatten_ljus", 0.65)
        p.flat(ellipse_points(-r * 0.25, -h - ry * 0.45, r * 0.5, ry * 0.25, n=16), "vatten_mork", 0.55)
        for a, b, w in ((-0.4, 0.1, 0.3), (0.1, -0.2, 0.34), (0.2, 0.42, 0.26)):
            p.ink([(r * a, -h + ry * b), (r * (a + w / 2), -h + ry * b + 1.4), (r * (a + w), -h + ry * b)], width=0.9, color="papper", opacity=0.9)
    if plank:
        p.fill([(-r * 0.86, -h + 5), (-r * 0.62, -h + 9), (-r * 1.25, 15), (-r * 1.52, 11)], "#b0a58c" if p.torpet else "#c9a878", width=1.1)
        for t in (0.25, 0.5, 0.75):
            p.ink([(-r * (0.86 + 0.66 * t), -h + 5 + (h + 6) * t), (-r * (0.62 + 0.63 * t), -h + 9 + (h + 6) * t)], width=1.3)


@prop
def trag(p: Pen, w=62, feed=True, color=None):
    """Urholkad stock som mattråg, på två klampar."""
    p.shadow(w * 0.56, 5)
    k = color or ("#8b7355" if p.torpet else "#b99f78")
    a = w / 2
    for u in (-a * 0.6, a * 0.55):
        p.fill([(u - 4, 2), (u + 5, 2), (u + 4, -3), (u - 3, -3)], "bark", width=0.8)
    p.fill([(-a, -14), (-a + 6, -20), (a + 6, -20), (a, -14)], "#4b3a2a", width=1.1)
    if feed:                                  # potatisen i tråget är den som finns i inlagret
        q = p.r
        for i in range(5):
            u = -a + 10 + (w - 16) * (i + 0.5) / 5
            with p.c.vara("potatis", "in", i + 1):
                for k in range(4):
                    p.ell(u + (k - 1.5) * 3.4 + q.uniform(-0.8, 0.8), -16.6 - (k % 2) * 2.2, 3.4, 2.6, q.choice(("#b98a55", "#c79a62", "#a87a48")), width=0.7, n=9)
    p.fill([(-a, -14), (a, -14), (a - 2, -3), (a * 0.5, -1), (-a * 0.5, -1), (-a + 2, -3)], k, width=1.3)
    p.fill([(a, -14), (a + 6, -20), (a + 5, -9), (a - 2, -3)], k, width=1.1, dark="#5e4c38")
    for _ in range(4):
        u = p.r.uniform(-a + 4, a * 0.3)
        v = p.r.uniform(-11, -4)
        p.ink([(u, v), (u + p.r.uniform(10, 20), v + p.r.uniform(-1, 1))], width=0.5, opacity=0.55)


@prop
def jattetunna(p: Pen, r=42, d=62):
    """Liggande jättetunna på bock, gaveln mot betraktaren, med tapp och lucka. d är djupet bakåt."""
    c = p.c
    y0 = -r - 11
    bx, by = KX * d, KY * d
    wood, dark = ("#9c7b52", "#775a3a") if p.torpet else ("#c2a074", "#94754c")
    if c.frame:
        wood, dark = "nytt_tra", "nytt_tra_mork"
    p.shadow(r * 1.25, 9, cx=12, cy=-3, opacity=0.5)
    for lag, k0, hog, k1 in ((0, 0.8, 26, 0.86), (26, 0.86, 48, 1.0), (48, 1.0, 66, 1.0), (66, 1.0, 92, 0.66)):
        c.kast(p.x - r * k0, p.x + r * k0, p.y, hog, lag, (p.x - r * k1, p.x + r * k1), djup=d)
    # Bocken
    for dd in (d * 0.72, 4):
        ox, oy = KX * dd, KY * dd
        p.fill([(ox - r * 0.95, oy), (ox - r * 0.85, oy - 17), (ox - r * 0.3, oy - 8), (ox + r * 0.3, oy - 8), (ox + r * 0.85, oy - 17), (ox + r * 0.95, oy)], "#7c6a54" if p.torpet else "#a88a62", width=1.2)
    # Kroppen: från främre till bakre cirkeln, lite bukig på mitten
    ang = [math.pi * 0.894 - math.pi * i / 22 for i in range(23)]          # där skrovet tangerar konturen
    def ring(t, k=1.0):
        rr = r * (1 + 0.10 * math.sin(math.pi * t)) * k
        return lambda a: (bx * t + rr * math.cos(a), y0 + by * t - rr * math.sin(a))
    f0, f1 = ring(0), ring(1)
    body = [f0(a) for a in ang]
    body += [ring(t)(ang[-1]) for t in (0.25, 0.5, 0.75)]
    body += [f1(a) for a in reversed(ang)] + [ring(t)(ang[0]) for t in (0.75, 0.5, 0.25)]
    c.patch_color(p.m(body), wood, wet=0.6, offset=0.5, blots=("#b08e60", "#7f6340", "#c9ab7c") if not c.frame else ())
    with c.clip(p.m(body)):
        for i, a in enumerate(ang):
            line = [ring(t)(a) for t in (0, 0.25, 0.5, 0.75, 1)]
            p.ink(line, width=0.85, opacity=0.65)
            if i % 3 == 0 and i < 22:
                q = line + [ring(t)(ang[i + 1]) for t in (1, 0.75, 0.5, 0.25, 0)]
                c.path(p.m(q), p.r.choice(("#d9bd8c", "#6d5232", "#b99767")), 0.35)
        right = [ring(t)(ang[k]) for t, k in ((0, 13), (0.5, 13), (1, 13), (1, 22), (0.5, 22), (0, 22))]
        c.shade(p.m(right), opacity=0.5, blur=6)
    p.ink(body, width=1.6, closed=True)
    if not c.frame:
        for t in (0.1, 0.36, 0.68, 0.93):
            p.ink([ring(t, 1.01)(a) for a in ang], width=4.2, color="#4d4a47", opacity=0.96)
            p.ink([ring(t, 1.02)(a) for a in ang[3:9]], width=1.0, color="#a9a7a0", opacity=0.8)
    # Gaveln
    p.ell(0, y0, r, r, dark, width=1.7, n=36)
    p.ell(0, y0, r * 0.88, r * 0.88, wood, width=1.1, n=34)
    face = ellipse_points(0, y0, r * 0.88, r * 0.88, n=34)
    with c.clip(p.m(face)):
        u = -r
        while u < r:
            w = p.r.uniform(9, 14)
            c.path(p.m([(u, y0 - r), (u + w, y0 - r), (u + w, y0 + r), (u, y0 + r)]), p.r.choice(("#d9bd8c", "#6d5232", "#b99767", wood)), 0.30)
            p.ink([(u, y0 - r), (u + p.r.uniform(-0.6, 0.6), y0 + r)], width=0.95, opacity=0.75)
            for _ in range(2):
                v = p.r.uniform(y0 - r * 0.7, y0 + r * 0.4)
                p.ink([(u + w * 0.5, v), (u + w * 0.5 + 0.6, v + p.r.uniform(8, 20))], width=0.45, opacity=0.5)
            u += w
        c.shade(p.m([(r * 0.35, y0 - r), (r, y0 - r), (r, y0 + r), (r * 0.1, y0 + r)]), opacity=0.25, blur=7)
        c.shade(p.m(ellipse_points(0, y0 - r * 0.98, r, r * 0.3)), opacity=0.4, blur=3)
    if c.frame:
        return
    p.fill([(-r * 0.80, y0 - 4), (r * 0.80, y0 - 5), (r * 0.80, y0 + 3), (-r * 0.80, y0 + 4)], dark, width=1.0)
    # Tappen
    v = y0 + r * 0.55
    p.fill([(-4, v - 4), (4, v - 4), (4, v + 4), (-4, v + 4)], "#c9a35e", width=1.0)
    p.fill([(-2.2, v), (2.2, v), (2.6, v + 9), (-1.4, v + 9)], "#c9a35e", width=0.9)
    p.stick((-5, v - 6), (5, v - 6), 2.6, "#7d5c30")


@prop
def kar(p: Pen, r=21, h=27, skum=True, paddel=True):
    """Öppet jäskar med skum och en rörpaddel."""
    ry = r * 0.36
    p.shadow(r * 1.2, ry * 0.9, cx=2)
    wood = "#9c7b52" if p.torpet else "#c2a074"
    f = [(-r, -h)] + [(-r * 0.9 * math.cos(math.pi * i / 10), ry * 0.9 * math.sin(math.pi * i / 10)) for i in range(11)] + [(r, -h)]
    p.fill(f, wood, width=1.4)
    for i in range(1, 9):
        a = math.pi * i / 9
        p.ink([(-r * math.cos(a), -h + ry * math.sin(a)), (-r * 0.9 * math.cos(a), ry * 0.9 * math.sin(a))], width=0.65, opacity=0.65)
    for v in (0.2, 0.72):
        k = 0.9 + 0.1 * v
        p.ink([(-r * k * math.cos(math.pi * i / 10), ry * k * math.sin(math.pi * i / 10) - h * v) for i in range(11)], width=2.3, color="#4d4a47", opacity=0.95)
    p.ell(0, -h, r, ry, wood, width=1.3, n=24)
    p.ell(0, -h + 0.5, r * 0.88, ry * 0.82, "#6b4326", width=0.9, n=22)
    if skum:
        for _ in range(16):
            t, q = p.r.uniform(0, TAU), p.r.uniform(0, 0.72)
            p.ell(r * q * math.cos(t), -h + ry * q * math.sin(t) - 1, p.r.uniform(3, 5), p.r.uniform(1.8, 2.8), p.r.choice(("#efe0ba", "#e6d2a2", "#f6ecd2")), width=0.5, n=9)
    if paddel:
        # Skaftet tar slut strax ovanför händerna: ett längre gick över ansiktet på den som rör
        with p.part("paddel", (4, -h), "pendel", "arbete", grader=15, takt=1.7):
            p.stick((4, -h), (r * 0.72, -h - 21), 3.0, "#c79a5c")


@prop
def flaskback(p: Pen, w=26):
    """Trälåda med bruna flaskor."""
    p.shadow(w * 0.6)
    a = w / 2
    for i in range(4):
        u = -a + 5 + i * (w - 5) / 3.4
        p.fill([(u - 2.6, -8), (u - 2.6, -17), (u - 1.1, -21), (u - 1.1, -26), (u + 1.1, -26), (u + 1.1, -21), (u + 2.6, -17), (u + 2.6, -8)], "#6b4326" if i != 2 else "#4f6a4a", width=0.85)
        p.dot(u, -26.5, 1.4, "papper", 1)
    p.fill([(-a, 0), (a, 0), (a, -12), (-a, -12)], "#c4a06c", width=1.1)
    p.ink([(-a, -6), (a, -6)], width=0.8)
    p.fill([(a, 0), (a + 5, -4), (a + 5, -16), (a, -12)], "#8d6f49", width=0.9)


# ---------------------------------------------------------------------------
# Skörd


@prop
def karve(p: Pen, h=34, w=13, lean=0.0):
    """En sädeskärve med band om livet och axen upptill."""
    p.shadow(w * 0.9, 3)
    q = p.r
    tip = lambda u: (u * 1.5 + lean, -h)  # noqa: E731
    p.fill([(-w * 0.62, 0), (-w * 0.28, -h * 0.5), (-w * 0.8 + lean, -h * 0.9), (lean, -h * 1.05), (w * 0.8 + lean, -h * 0.9), (w * 0.28, -h * 0.5), (w * 0.62, 0), (0, 2)], "halmgult", width=1.1)
    for i in range(9):
        u = (-1 + 2 * i / 8) * w * 0.55
        k = u * 0.45
        p.ink([(u, 0), (k, -h * 0.5), (u * 1.3 + lean, -h * 0.95)], width=0.6, color=q.choice(("#8a6d38", "blck_ljus")), opacity=0.75)
    for i in range(9):
        u = (-1 + 2 * i / 8) * w * 0.85 + lean
        b = -h * (0.98 - 0.10 * abs(i - 4) / 4)
        t = 0.28 * (i - 4) / 4
        pts = rotate(ellipse_points(0, -5, 1.9, 5.5, n=9), 0, 0, t)
        p.fill([(u + a, b + v) for a, v in pts], q.choice(("#c99a3e", "#e2be62", "#b98a38")), width=0.6)
        p.ink([(u, b - 8), (u + 6 * t, b - 14)], width=0.5, opacity=0.7)
    p.ink([(-w * 0.32, -h * 0.5), (0, -h * 0.47), (w * 0.34, -h * 0.51)], width=2.8, color="#9c7430", opacity=1)


@prop
def skyl(p: Pen, s2=1.0):
    """Sädesskyl: fem kärvar som lutar mot varandra, en för varje säd i utlagret. De ritas bakifrån, men den i mitten kommer först."""
    for n, a, b, ln in ((3, -12, -6, 7), (2, 12, -7, -7), (5, -16, 1, 9), (4, 16, 1, -9), (1, 0, 3, 0)):
        x, y = p.m([(a, b)])[0]
        with p.c.vara("sad", "ut", n):
            karve(p.c, x, y, s=p.s * s2, h=36, w=12, lean=ln)


@prop
def plog(p: Pen):
    """Hästplog av trä och järn."""
    p.shadow(30, 4)
    wood = "#a57c48" if p.torpet else "#c79a5c"
    p.stick((-34, -13), (12, -12), 4.2, wood)
    p.stick((8, -10), (42, -34), 3.2, wood)
    p.stick((2, -9), (38, -38), 3.2, wood)
    p.stick((22, -21), (24, -26), 2.2, wood)
    p.fill([(-12, -10), (6, -12), (12, -3), (-2, 2), (-18, 3)], "#8e9796", width=1.2)
    p.ink([(-14, 1), (2, -3), (8, -9)], width=0.8, opacity=0.7)
    p.stick((-14, -13), (-17, 0), 2.6, "#4a5154")
    p.ell(-34, -7, 7, 7, "#7b6146", width=1.3)
    p.ell(-34, -7, 1.8, 1.8, "#4a5154", width=0.7, n=8)
    for t in (0.2, 1.25, 2.3):
        p.ink([(-34 + 6 * math.cos(t), -7 + 6 * math.sin(t)), (-34 - 6 * math.cos(t), -7 - 6 * math.sin(t))], width=0.8)


@prop
def skramma(p: Pen, h=74):
    """Fågelskrämma i avlagd rock och hatt, med halm i ärmarna."""
    p.shadow(10, 3)
    coat, hat = ("#6d8ea0", "#5e4a34") if p.torpet else ("#59606a", "#3f3b3a")
    with p.part("skramma", (0, 0), "topp", styrka=1.6):
        p.stick((0, 0), (1, -h + 8), 3.8)
        p.stick((-29, -h + 27), (30, -h + 21), 3.2)
        for sgn, yy in ((-1, -h + 27), (1, -h + 21)):
            for k in (-4, -1, 2, 5):
                p.ink([(26 * sgn, yy), (33 * sgn, yy + k)], width=1.2, color="#c99a3e", opacity=1)
        top = -h + 18
        p.fill([(-6, top), (8, top - 1), (28, top + 0), (28, top + 9), (12, top + 11), (13, top + 40), (7, top + 36), (2, top + 42), (-4, top + 37), (-12, top + 41), (-10, top + 13), (-27, top + 15), (-27, top + 5)], coat, width=1.35)
        p.ink([(1, top + 1), (2, top + 38)], width=0.9)
        for v in (12, 21, 30):
            p.dot(-2, top + v, 1.3)
        p.fill([(5, top + 19), (12, top + 18), (12, top + 26), (6, top + 27)], "mossa_rod" if p.torpet else "#8b8f94", width=0.8)
        p.fill([(-8, top + 1), (0, top + 5), (9, top), (5, top - 5), (-4, top - 5)], "mossa_rod", width=1.0)
        p.ell(1, top - 13, 8, 9, "#dcc69a", width=1.2)
        for u in (-2, 4):
            p.dot(u, top - 14, 1.2)
        p.ink([(-2, top - 8.5), (1, top - 7.5), (5, top - 9)], width=0.9)
        p.fill([(-13, top - 17), (15, top - 19), (13, top - 22), (-11, top - 20)], hat, width=1.1)
        p.fill([(-7, top - 20), (-5, top - 32), (2, top - 30), (8, top - 33), (10, top - 21)], hat, width=1.2)
        p.ink([(-6.5, top - 22), (9.5, top - 23)], width=2.2, color="mossa_rod")


def _ho(p: Pen, pts, n: int, color="#c9b358", lo=0.0):
    """En hömassa: lite grönare än halm, med strån."""
    p.flat(densify(pts, True, 6), color, 1.0)
    p.c.wash(p.m(pts), color, wet=0.8, offset=0.4, solid=False, opacity=0.7)
    q = p.r
    xs, ys = [a for a, _ in pts], [b for _, b in pts]
    with p.c.clip(p.m(pts)):
        for _ in range(n):
            a, b = q.uniform(min(xs), max(xs)), q.uniform(min(ys), max(ys))
            p.ink([(a, b), (a + q.uniform(-5, 5), b + q.uniform(3, 9))], width=q.uniform(0.6, 1.0), amp=0.4,
                  color=q.choice(("#7c7437", "blck_ljus", "#e3d588", "#8f8a3e")), opacity=0.8)
    kant = densify(pts, True, 5)
    m = (min(ys) + max(ys)) / 2
    p.ink([(a + q.uniform(-1, 1), b + q.uniform(-1.2, 1.2)) for a, b in kant], closed=True, width=0.9, amp=1.2, opacity=0.6)
    for a, b in kant:                 # kanten är strån, inte en söm
        ner = 1 if b > m else -0.6
        for _ in range(2):
            p.ink([(a, b - ner), (a + q.uniform(-4, 4), b + ner * q.uniform(2, 7))], width=q.uniform(0.7, 1.2), color=q.choice(("#7c7437", color, "#5e5a2c")), amp=0.3)


@prop
def hassja(p: Pen, w=56, h=50, rows=4):
    """Hässja: störar med slanor där höet hänger på tork, som en lurvig vägg. (x, y) är mitten. Höet är det fjärde och femte i utlagret."""
    q, c = p.r, p.c
    p.shadow(w * 0.62, 5, cx=4)
    a = w / 2
    for u, k in ((-a + 4, -3), (a - 4, 3)):
        p.stick((u + 9, -8), (u + k, -h - 2), 2.4, "#8a7a5c")
    for u, k in ((-a + 4, -3), (1, 1), (a - 4, 3)):
        p.stick((u, 0), (u + k, -h - 9), 3.0, "#a08a66")
    step = (h - 8) / rows
    slanor = [-8 - step * (j + 1) + q.uniform(-1, 1) for j in range(rows)]
    for v in slanor:
        p.stick((-a - 8, v + q.uniform(0, 3)), (a + 8, v - q.uniform(0, 3)), 2.6, "#a08a66")
    # Höet: en enda massa med ojämn överkant, buktande sidor och frans nertill
    n = 8
    topp = [(-a + w * i / n, -h - 1 - 5 * math.sin(math.pi * (0.1 + 0.8 * i / n)) + q.uniform(-1.8, 1.8)) for i in range(n + 1)]
    hoger = [(a + (3.5 if j % 2 else -1.5), -h + 4 + (h - 14) * j / 7) for j in range(1, 7)]
    botten = [(a - w * i / n, -9 + q.uniform(-4, 3)) for i in range(n + 1)]
    vanster = [(-a - (3.5 if j % 2 else -1.5), -h + 4 + (h - 14) * j / 7) for j in range(6, 0, -1)]
    # Den nedre halvan hängs först, och sedan den övre
    m = slanor[1]
    mitt = [(-a - 3 + (w + 6) * i / 7, m - 3 + q.uniform(-2, 2)) for i in range(8)]
    ned = mitt + [x for x in hoger if x[1] > m] + botten + [x for x in vanster if x[1] > m]
    upp = topp + [x for x in hoger if x[1] <= m] + [(x, y + 7) for x, y in reversed(mitt)] + [x for x in vanster if x[1] <= m]
    for n, yta, lager in ((4, ned, slanor[:1]), (5, upp, slanor[1:-1])):
        with c.vara("ho", "ut", n):
            _hassjeho(p, yta, int(w * 0.8), lager, a, w)


def _hassjeho(p: Pen, yta, n: int, slanor, a: float, w: float) -> None:
    q, c = p.r, p.c
    _ho(p, yta, n, "#d2b64f")
    with c.clip(p.m(yta)):
        for v in slanor:                      # varje lager kastar skugga på det under
            kant = [(-a - 5 + (w + 10) * i / 9, v + q.uniform(-1, 4)) for i in range(10)]
            c.shade(p.m(kant + [(x, y + 5) for x, y in reversed(kant)]), opacity=0.6, blur=1.6)
            for x, y in kant:
                for _ in range(3):
                    u = x + q.uniform(-4, 4)
                    p.ink([(u, y - 2), (u + q.uniform(-2, 2), y + q.uniform(4, 9))], width=q.uniform(0.8, 1.4), color=q.choice(("#e6cf78", "#d2b64f", "#8f7a35")), amp=0.3)


@prop
def hotapp(p: Pen, w=20, h=20):
    """En tapp hö som väller ut ur något."""
    pts = [(-w * 0.5, 0), (-w * 0.55, -h * 0.5), (-w * 0.2, -h), (w * 0.25, -h * 0.95), (w * 0.55, -h * 0.45), (w * 0.5, 0), (0, 3)]
    _ho(p, pts, int(w * h / 14))


@prop
def lie(p: Pen, h=58):
    """Stor slåtterlie, stående mot en vägg med bladet upptill."""
    p.shadow(4, 1.6)
    p.stick((0, 0), (7, -h), 2.9, "#c79a5c", ink=0.9)
    p.stick((3.4, -h * 0.48), (-5, -h * 0.52), 2.4, "#c79a5c")
    p.stick((5, -h * 0.74), (12, -h * 0.78), 2.4, "#c79a5c")
    p.fill([(9, -h + 1), (6, -h - 6), (-10, -h - 9), (-26, -h - 3), (-36, -h + 9), (-24, -h + 3), (-9, -h - 2)], "#c3cbca", width=1.15)
    p.ink([(6, -h - 4), (-10, -h - 7), (-25, -h - 1)], width=0.7, opacity=0.7)


@prop
def foderhack(p: Pen, w=46):
    """Foderhäck: spjälor i V-form. Höet i den är det som finns i inlagret."""
    p.shadow(w * 0.55, 5, cx=3)
    a = w / 2
    k = "#a08a66" if p.torpet else "#d8cdb2"
    for u in (-a + 2, a - 2):
        p.stick((u - 8, 0), (u + 7, -30), 3.0, k)
        p.stick((u + 8, 0), (u - 7, -30), 3.0, k)
    for i, upp in enumerate((0.45, 1.0)):
        with p.c.vara("ho", "in", i + 1):
            _ho(p, [(-a, -17), (-a - 5 * upp, -17 - 13 * upp), (-a * 0.5, -17 - 22 * upp), (0, -17 - 19 * upp), (a * 0.5, -17 - 24 * upp), (a + 5 * upp, -17 - 13 * upp), (a, -17), (0, -13)], int(w * 1.4 * upp))
    for i in range(7):
        u = -a + w * i / 6
        p.stick((u * 0.96, -13), (u * 1.12, -31), 1.9, k, ink=0.65)
    p.stick((-a - 5, -30), (a + 5, -31), 2.8, k)
    p.stick((-a, -13), (a, -13), 2.8, k)


@prop
def ulltapp(p: Pen, r=9, color="#e4dccb"):
    """En hög ull."""
    q = p.r
    p.shadow(r * 1.1)
    for a, b, k in ((-0.6, -0.35, 0.6), (0.6, -0.35, 0.6), (0, -0.4, 0.75), (-0.25, -0.95, 0.55), (0.35, -0.9, 0.5)):
        pts = [(a * r + k * r * math.cos(t) * q.uniform(0.88, 1.14), b * r + k * r * 0.85 * math.sin(t) * q.uniform(0.88, 1.14)) for t in [i * TAU / 10 for i in range(10)]]
        p.fill(pts, color, width=0.8)
        p.ink([(a * r - 2, b * r), (a * r, b * r - 2), (a * r + 2, b * r - 0.5)], width=0.55, opacity=0.5)


# ---------------------------------------------------------------------------
# Bak


def uppradda(p: Pen, platser, y: float, borjar: float, bred: float = 3.2, farg: str = "#c79a5c") -> None:
    """
    Knäckebröd trädda på en stång på höjden y: platser är (u, radie) för vart och ett. De hänger med hålets överkant på stången, och
    stången går in i hålet framifrån och kommer ut bakom, så att den syns över den vänstra halvan av varje kaka och är skymd av den
    högra. Hängde de under stången såg de ut att vara fastklistrade. Själva stången målas före, hela vägen från borjar.
    """
    forst = min(platser)[0]
    for u, r in sorted(platser, reverse=True):
        smal, hal = 0.56, r * 0.27
        cy = y + hal - bred * 0.3
        p.ell(u + r * 0.10, cy + 0.2, r * smal, r, "#8f6233", width=1.0, n=18)          # kakans tjocklek
        p.ell(u, cy, r * smal, r, p.r.choice(("#c08d4c", "#b57f41", "#c99a5a")), width=1.0, n=18)
        p.flat(ellipse_points(u - r * 0.06, cy - r * 0.10, r * 0.80 * smal, r * 0.78, n=14), "#dcb67a", 0.7)
        for i in range(11):
            t = i * TAU / 11 + 0.3
            k = 0.76 if i % 2 else 0.52
            p.dot(u + r * k * smal * math.cos(t), cy + r * k * math.sin(t), 0.55, "#8a5a2c", 0.7)
        p.ell(u, cy, hal * 0.8, hal, "#4a3626", width=0.7, n=11)
        p.stick((borjar if u == forst else u - r * smal - 3, y), (u + hal * 0.3, y), bred, farg)


@prop
def brodstang(p: Pen, w=84, h=42, n=7, r=10.5):
    """Knäckebröden på tork: hålkakor uppträdda på en stång mellan två klykor."""
    p.shadow(w * 0.55, 4)
    a = w / 2
    for u in (-a, a):
        p.stick((u - 5, 1), (u, -h), 3.0)
        p.stick((u + 6, 0), (u, -h), 3.0)
        p.ink([(u, -h + 2), (u - 3, -h - 6)], width=2.4, color="#8f897b", opacity=1)
        p.ink([(u, -h + 2), (u + 4, -h - 6)], width=2.4, color="#8f897b", opacity=1)
    p.stick((-a - 8, -h), (a + 9, -h - 1), 3.2, "#c79a5c")
    platser = [(-a + w * (i + 0.9) / (n + 0.8) + p.r.uniform(-1, 1), r * p.r.uniform(0.92, 1.06)) for i in range(n)]
    # Från höger till vänster, som uppradda: varje kaka ligger lite över den till höger. Den första hänger längst till vänster
    for i in reversed(range(n)):
        u = platser[i][0]
        with p.c.vara("knackebrod", "ut", i + 1), p.part(f"brod_{i}", (u, -h), "hang", styrka=0.5):
            uppradda(p, [platser[i]], -h, u - platser[i][1] * 0.56 - 3)


def murstock(c: Sheet, x: float, y: float, w: float, h: float, mouth: bool = True, w_top: float | None = None, d: float = 44, shoulder: float = 0.42) -> None:
    """
    Bakugnen: en mur utanpå huset med ugnsgap nertill, en axel, och skorstenen rakt upp. (x, y) är
    murens nedre vänstra hörn, w bredden nertill, w_top skorstenens bredd.
    """
    t = c.torpet
    w1 = w_top or w * 0.56
    lean = -7 if t else 0
    hs = h * shoulder
    P = lambda u, v: c.warp(x + u + lean * max(0, v / h) ** 1.5, y - v)  # noqa: E731
    if c.frame:
        d = 14
    dx, dy = KX * d, KY * d
    d1 = 8 if c.frame else 22
    dx1, dy1 = KX * d1, KY * d1
    u0 = (w - w1) * 0.62
    c.kast(x, x + w, y, hs + 10, djup=d)
    c.kast(x + u0, x + u0 + w1, y, h, topp=(x + u0 + lean, x + u0 + w1 + lean), djup=d1)
    with c.own_rng("murstock", x, y):
        full = 1.0 if not c.frame else 0.62
        top = h * full
        c.glaze([(x - 5, y - 3), (x + w + 14, y - 3), (x + w + 14, y + 7), (x - 1, y + 7)], "skugga", opacity=0.42, blur=2.6)
        front = [P(0, 0), P(w, 0), P(w, hs), P(u0 + w1, hs + 17), P(u0 + w1, top), P(u0, top), P(u0, hs + 17), P(0, hs)]
        sida = [P(w, 0), (P(w, 0)[0] + dx, P(w, 0)[1] + dy), (P(w, hs)[0] + dx, P(w, hs)[1] + dy), P(w, hs)]
        axel = [P(u0 + w1, hs + 17), P(w, hs), (P(w, hs)[0] + dx, P(w, hs)[1] + dy), (P(u0 + w1, hs + 17)[0] + dx, P(u0 + w1, hs + 17)[1] + dy)]
        up = [P(u0 + w1, hs + 17), P(u0 + w1, top), (P(u0 + w1, top)[0] + dx1, P(u0 + w1, top)[1] + dy1), (P(u0 + w1, hs + 17)[0] + dx1, P(u0 + w1, hs + 17)[1] + dy1)]
        s = Surface(P, w, h)
        ytor = ((sida, 0.45), (front, 0)) if c.frame else ((sida, 0.45), (up, 0.45), (axel, 0.15), (front, 0))
        for pts, k in ytor:
            c.patch_color(pts, "puts" if not c.frame else "#c9c0ae", wet=0.5, offset=0.4, blots=("#d5c8ab", "#f7f2e6", "#cfc7b8"), n=4)
            if k:
                c.shade(pts, opacity=k, blur=1)
            c.ink(pts, closed=True, width=1.3, amp=0.7)
        with c.clip(front):
            if c.frame:
                stones(c, s, 0, w, 0, h, 12, ink=0.8)
            else:
                stones(c, s, 0, w, 0, 9, 12, ink=0.8)
                _bricks(c, s, 5.5, 11, faint=True)
                r = c.rng
                for a, b, q in ((w * 0.72, hs * 0.86, 12), (u0 + w1 * 0.35, h * 0.72, 9)) if t else ():
                    hole = wobble(ellipse_points(*P(a, b), q, q * 0.7, n=12), r, True, amp=2, step=5)
                    c.path(hole, "#b9684a", 0.9)
                    with c.clip(hole):
                        _bricks(c, Surface(lambda uu, vv, a=a, b=b, q=q: P(a - q + uu, b - q + vv), q * 2, q * 2), 4.5, 8)
                    c.ink(hole, closed=True, width=0.8, amp=0.4, opacity=0.7)
                c.shade([P(w * 0.70, 0), P(w, 0), P(w, hs), P(w * 0.8, hs)], opacity=0.22, blur=5)
        c.ink(front, closed=True, width=1.5, amp=0.7)
        if not c.frame:
            # Kronan
            for a0, a1, v0, v1, cc in ((-3, w1 + 3, top - 9, top - 4, "#b9684a"), (-4.5, w1 + 4.5, top - 4, top + 2, "#a9553a")):
                q = [P(u0 + a0, v0), P(u0 + a1, v0), P(u0 + a1, v1), P(u0 + a0, v1)]
                e = [q[1], (q[1][0] + dx1, q[1][1] + dy1), (q[2][0] + dx1, q[2][1] + dy1), q[2]]
                c.fill(e, cc, width=1.0, dark="#7d4634")
                c.fill(q, cc, width=1.1)
            q = [P(u0 - 4.5, top + 2), P(u0 + w1 + 4.5, top + 2)]
            lid = q + [(q[1][0] + dx1, q[1][1] + dy1), (q[0][0] + dx1, q[0][1] + dy1)]
            c.fill(lid, "#a9654a", width=1.1)
            mx, my = sum(p[0] for p in lid) / 4, sum(p[1] for p in lid) / 4
            c.path(ellipse_points(mx, my, w1 * 0.33, abs(dy1) * 0.28, n=12), "morker", 0.95)
        if not mouth:
            return
        # Ugnsgapet: tegelbåge, sotigt mörker, glöd längst in
        m, r0 = w * 0.48, w * 0.29
        v0 = 19
        arch = lambda k: [P(m - r0 * k, v0)] + [P(m - r0 * k * math.cos(math.pi * i / 10), v0 + 7 + r0 * 0.95 * k * math.sin(math.pi * i / 10)) for i in range(11)] + [P(m + r0 * k, v0)]  # noqa: E731
        if not c.frame:
            c.shade([(a, b - 7) for a, b in arch(1.35)], opacity=0.30, blur=4)          # sot ovanför
        c.fill(arch(1.36), "#b9684a", width=1.1)
        for i in range(11):
            a = math.pi * i / 10
            c.ink([P(m - r0 * math.cos(a), v0 + 7 + r0 * 0.95 * math.sin(a)), P(m - r0 * 1.36 * math.cos(a), v0 + 7 + r0 * 0.95 * 1.36 * math.sin(a))], width=0.8, opacity=0.8)
        c.path(arch(1.0), "morker", 1.0)
        if not c.frame:
            with c.clip(arch(1.0)):
                with c.part("ugnseld", P(m, v0 + 2), "glod", "eld", clip=True):
                    c.path(ellipse_points(*P(m, v0 + 5), r0 * 0.9, 10, n=14), "#a8432a", 0.75)
                    c.path(ellipse_points(*P(m, v0 + 2), r0 * 0.75, 6, n=14), "#c9502a", 0.95)
                    c.path(ellipse_points(*P(m - 1, v0 + 1), r0 * 0.5, 3.6, n=12), "#f0a040", 0.95)
                for k in (-0.5, 0.0, 0.45):
                    ribbon(c, [P(m + r0 * (k - 0.35), v0 + 2), P(m + r0 * (k + 0.3), v0 + 6)], 3.0, "#4a3626", ink=0.7)
        c.ink(arch(1.0), closed=True, width=1.3, amp=0.4)
        # Hällen framför gapet
        a, b = P(m - r0 * 1.7, v0), P(m + r0 * 1.7, v0)
        c.fill([(a[0], a[1] + 5), (b[0], b[1] + 5), (b[0], b[1] - 0), (a[0], a[1] - 0)], "granit_mork", width=1.0)
        c.fill([(a[0], a[1]), (b[0], b[1]), (b[0] + 1, b[1] - 4), (a[0] + 4, a[1] - 4)], "#b9b2a7", width=0.9)


@prop
def grissla(p: Pen, h=70, lean=8, bread=True):
    """Bakspade med långt skaft."""
    p.shadow(4, 1.6)
    p.stick((0, 0), (lean * 0.75, -h * 0.76), 2.6, "#c79a5c", ink=0.85)
    x, y = lean, -h
    p.fill([(x - 9, y + 16), (x - 9.5, y - 3), (x - 4, y - 8), (x + 5, y - 8), (x + 9.5, y - 3), (x + 8, y + 16), (x + 2, y + 21), (x - 5, y + 21)], "#d2a56a", width=1.1)


@prop
def bakpall(p: Pen, w=25, h=9):
    """Pallen vid ugnen: ett tråg med degen till vänster och en tom korg för det gräddade till höger."""
    a = w / 2
    p.shadow(a + 3, 2.6)
    for u in (-a + 2.5, a - 2.5):
        p.stick((u, 0.5), (u, -h + 1), 2.2, "#a57c48")
    p.fill([(-a - 1, -h + 1.6), (-a + 1, -h - 2.2), (a + 2, -h - 2.2), (a + 0.5, -h + 1.6)], "#dcb67a", width=0.9)
    # Tråget
    for u, v in ((-9.2, -13.6), (-5.4, -14.0)):
        p.ell(u, v, 2.6, 2.0, "#f0e3c4", width=0.7, n=10)
    p.fill([(-a - 0.6, -h - 4), (-1.4, -h - 4), (-2.8, -h + 0.4), (-a + 1, -h + 0.4)], "#c08d4c", width=0.9)
    # Korgen är tom: det gräddade hänger på stången, så många som det finns
    p.fill([(1.2, -h - 4), (2.6, -h - 6), (a - 0.8, -h - 6), (a + 0.4, -h - 4)], "#8a6538", width=0.7)
    p.fill([(1.2, -h - 4), (a + 0.4, -h - 4), (a - 1, -h + 0.4), (2.4, -h + 0.4)], "#cfa463", width=0.9)
    p.ink([(1.8, -h - 1.8), (a - 0.4, -h - 1.8)], width=0.6, opacity=0.6)


# ---------------------------------------------------------------------------
# Bär och fisk


@prop
def barkorg(p: Pen, vara="hallon", w=15, h=14, forst=1, antal=3):
    """Spånkorg för bär. Bären är varor i utlagret, i antal lager: forst är det understa lagret, och utan antal är korgen tom."""
    q = p.r
    p.shadow(w * 1.1)
    p.fill([(-w * 1.02, -h), (-w * 0.7, -h - 3), (w * 0.7, -h - 3), (w * 1.02, -h)], "#8a6538", width=0.8)
    farger = ("hallon", "hallon", "#d0587a", "#8f2038") if vara == "hallon" else ("#9db54a", "#9db54a", "#b9cc6a", "#7a9238")
    for i in range(antal):
        # Varje lager är en smalare rad ovanpå det förra
        k, upp = 1 - 0.26 * i, -h - 1 - i * 4.4
        with p.c.vara(vara, "ut", forst + i):
            p.flat([(-w * 0.94 * k, upp + 3), (-w * 0.80 * k, upp - 2.6), (w * 0.80 * k, upp - 2.6), (w * 0.94 * k, upp + 3)], farger[0], 1.0)
            n = max(3, round(w * 0.62 * k))
            for j in range(2 * n):
                a = -w * 0.86 * k + w * 1.72 * k * ((j % n) + 0.5) / n + q.uniform(-1, 1)
                r = q.uniform(2.3, 3.0)
                b = upp + (1.0 if j >= n else -2.4) + q.uniform(-0.8, 0.8)
                p.ell(a, b, r, r, q.choice(farger), width=0.5, n=8)
                p.dot(a - 0.8, b - 0.8, 0.6, "papper", 0.8)
    p.ink([(-w * 0.9, -h), (-w * 0.7, -h - 17), (0, -h - 23), (w * 0.7, -h - 17), (w * 0.9, -h)], width=2.6, color="#7d5c30", opacity=1)
    p.fill([(-w * 0.78, 0), (-w * 1.06, -h - 1), (w * 1.06, -h - 1), (w * 0.78, 0)], "#cfa866", width=1.2)
    for i in range(1, 6):
        u = -w + 2 * w * i / 6
        p.ink([(u * 0.8, 0), (u * 1.05, -h)], width=0.7, opacity=0.7)
    for v in (-h * 0.35, -h * 0.75):
        p.ink([(-w * 0.95, v), (0, v + 1.4), (w * 0.95, v)], width=0.8, opacity=0.75)


@prop
def kont(p: Pen, h=30, w=20):
    """Näverkont: flätad ryggkorg med bärremmar."""
    a = w / 2
    p.ink([(-a * 0.6, -h), (-a * 1.5, -h * 0.55), (-a * 0.8, -2)], width=2.0, color=BAST, opacity=1)
    p.ink([(a * 0.6, -h), (a * 1.5, -h * 0.55), (a * 0.8, -2)], width=2.0, color=BAST, opacity=1)
    pts = [(-a * 0.86, 0), (-a, -h * 0.8), (-a * 0.7, -h), (a * 0.7, -h), (a, -h * 0.8), (a * 0.86, 0)]
    p.fill(pts, "#d3b27c", width=1.2)
    with p.c.clip(p.m(pts)):
        k = -w
        while k < w * 1.6:
            p.ink([(k, 0), (k + h * 0.8, -h)], width=0.75, opacity=0.65)
            p.ink([(k + h * 0.8, 0), (k, -h)], width=0.75, opacity=0.65)
            k += 5.6
    p.fill([(-a * 0.96, -h * 0.78), (a * 0.96, -h * 0.78), (a * 0.8, -h * 0.6), (0, -h * 0.48), (-a * 0.8, -h * 0.6)], "#c19a5e", width=1.0)
    p.dot(0, -h * 0.55, 1.4)


@prop
def nat(p: Pen, w=44, h=46, sag=9):
    """Nät på tork mellan två störar, med korkflöten upptill. (x, y) är vänstra störens fot."""
    c = p.c
    for u in (0, w):
        p.shadow(4, 1.5, cx=u)
        p.stick((u, 1), (u + p.r.uniform(-2, 2), -h - 5), 3.2)
        p.ink([(u, -h - 3), (u + 5, -h - 9)], width=2.2, color="#8f897b", opacity=1)
    if c.frame:
        return
    tp = lambda t: (w * t, -h + sag * 4 * t * (1 - t))  # noqa: E731
    bt = lambda t: (w * t + 2, -9 + 4 * math.sin(t * 7) - sag * 0.3 * math.sin(math.pi * t))  # noqa: E731
    body = [tp(i / 8) for i in range(9)] + [bt(i / 8) for i in range(8, -1, -1)]
    with p.part("nat", (w / 2, -h), "hang", styrka=0.9):
        p.flat(body, "#8a7f5c", 0.42)
        with c.clip(p.m(body)):
            for i in range(-9, 18):
                u = i * w / 9
                p.ink([(u, -h - 4), (u + h * 0.62, 0)], width=0.75, color="#4b4632", amp=0.5, opacity=0.9)
                p.ink([(u + h * 0.62, -h - 4), (u, 0)], width=0.75, color="#4b4632", amp=0.5, opacity=0.9)
        p.ink([tp(i / 10) for i in range(11)], width=1.5, color="#6b5a3c", opacity=1)
        p.ink([bt(i / 8) for i in range(9)], width=1.1, color="#6b5a3c", opacity=1)
        for i in range(6):
            a, b = tp((i + 0.5) / 6)
            p.ell(a, b, 3.4, 2.5, ("#c9854a", "mossa_rod")[i % 2] if p.torpet else ("#f1ece0", "bla_farg")[i % 2], width=0.8, n=9)


@prop
def aror(p: Pen, h=66):
    """Två åror lutade mot väggen."""
    p.shadow(7, 2)
    for u, k in ((0, 5), (8, 12)):
        p.stick((u, 0), (u + k * 0.7, -h * 0.72), 2.4, "#c79a5c")
        x, y = u + k, -h
        p.fill([(x - 4, y + 22), (x - 4.4, y + 3), (x, y), (x + 4.4, y + 3), (x + 2.4, y + 22)], "#d2a56a" if p.torpet else "vitt_tra", width=0.95)
        p.fill([(x - 4.3, y + 9), (x - 4.4, y + 3), (x, y), (x + 4.4, y + 3), (x + 3.8, y + 9)], "mossa_rod" if p.torpet else "bla_farg", width=0.7)


@prop
def fisklada(p: Pen, w=30):
    """Lådan för abborrarna: varje fisk är en vara i utlagret."""
    p.shadow(w * 0.6)
    a = w / 2
    p.fill([(-a, -9), (-a + 5, -15), (a + 5, -15), (a, -9)], "#6d7c84", width=0.9)
    for i in range(5):
        u, v = ((-a + 6, -12), (-a + 17, -12), (-a + 9, -15.6), (-a + 20, -15.4), (-a + 14, -19.0))[i]
        with p.c.vara("abborre", "ut", i + 1):
            p.fill([(u - 7, v), (u - 1, v - 4.2), (u + 6, v - 1), (u + 11, v - 4.6), (u + 10.4, v + 2.2), (u + 5, v + 0.8), (u - 1, v + 3.0)], ("#7f8f5c", "#96a56c", "#8a9a62")[i % 3], width=0.8)
            p.fill([(u - 2, v + 2.4), (u + 1, v + 5.0), (u + 3, v + 1.6)], "#d0553a", width=0.5)
            p.dot(u - 4.4, v - 0.6, 0.8)
            for k in (-1, 1.8, 4.6):
                p.ink([(u + k, v - 3.0), (u + k, v + 1.4)], width=0.7, opacity=0.75)
    p.fill([(-a, 0), (a, 0), (a, -9), (-a, -9)], "#c4a06c", width=1.1)
    p.ink([(-a, -4.5), (a, -4.5)], width=0.8)
    p.fill([(a, 0), (a + 5, -5), (a + 5, -15), (a, -9)], "#8d6f49", width=0.9)


def batskrov(c: Sheet, x0: float, x1: float, y: float, h: float, d: float) -> None:
    """
    En uppochnervänd eka som tak: relingen är takfoten, kölen är nocken. x0–x1 är relingen, y dess höjd
    i bilden, h skrovets höjd och d husets djup.
    """
    W = c.warp
    w = x1 - x0
    dx, dy = KX * d, KY * d
    n = 14
    reling = [W(x0 + w * i / n, y + 7 * (1 - math.sin(math.pi * (0.10 + 0.88 * i / n)) ** 0.8) - 1) for i in range(n + 1)]
    # Kölen, med stäven som svänger ner i fören till vänster
    ky = y + dy * 0.5 - h
    kol = [W(x0 + w * 0.02, y + 1), W(x0 + w * 0.035, y - h * 0.42), W(x0 + w * 0.10, ky + h * 0.42), W(x0 + w * 0.22, ky + 8)]
    kol += [W(x0 + dx * 0.5 + w * t, ky + 5 * (2 * t - 1) ** 2 - 2) for t in (0.32, 0.45, 0.6, 0.75, 0.9, 1.0)]
    a, b = reling[-1], kol[-1]
    back = W(x1 + dx, y + dy)
    spegel = [a, W(x1 + dx * 0.12, y - h * 0.62), b, W(x1 + dx * 0.86, y + dy - h * 0.60), back]
    skrov = reling + kol[::-1]
    with c.own_rng("skrov", x0, y):
        r = c.rng
        if c.frame:
            m = len(kol) - 1
            for i in range(0, 9):
                t = 0.08 + 0.92 * i / 8
                p0 = W(x0 + w * t, y + 1)
                q = kol[min(m, 2 + round(t * (m - 2)))]
                mid = (p0[0] * 0.62 + q[0] * 0.38 - 3, p0[1] * 0.38 + q[1] * 0.62)
                ribbon(c, [p0, mid, q], 4.2, r.choice(("nytt_tra", "#e6c48e")), ink=0.95)
            ribbon(c, [a, spegel[1], b], 4.4, "nytt_tra", ink=0.95)
            ribbon(c, [b, spegel[3], back], 4.0, "nytt_tra_mork", ink=0.9)
            ribbon(c, reling, 4.6, "nytt_tra", ink=1.0)
            ribbon(c, kol, 5.0, "nytt_tra", ink=1.05)
            return
        tar, light, dark, rand = ("#6f4f38", "#8f6a4a", "#4a3527", "gron_farg") if c.torpet else ("vitt_tra", "#fbf8f0", "vitt_tra_skugga", "bla_farg")
        c.shade([(px, py + 6) for px, py in reling] + [(px, py - 6) for px, py in reversed(reling)], opacity=0.5, blur=3)
        c.wash(spegel, dark, wet=0.6, offset=0.4)
        c.shade(spegel, opacity=0.3, blur=1.5)
        for t in (0.3, 0.55, 0.8):
            c.ink([lerp(a, b, t), lerp(back, b, t)], width=0.9, opacity=0.7)
        c.ink(spegel, closed=True, width=1.5, amp=0.5)
        c.patch_color(skrov, tar, wet=0.6, offset=0.5, blots=(light, dark, "#7f8a5a" if c.torpet else "#d6dad8"), n=7, strength=0.4)
        rows = 6
        def at(i, t):                 # i längs relingen 0–1, t upp mot kölen
            j = i * (len(kol) - 1)
            k0 = kol[int(j)]
            k1 = kol[min(len(kol) - 1, int(j) + 1)]
            q = lerp(k0, k1, j - int(j))
            g = i * n
            g0 = lerp(reling[int(g)], reling[min(n, int(g) + 1)], g - int(g))
            return lerp(g0, q, t)
        with c.clip(skrov):
            for j in range(rows):
                t0, t1 = j / rows, (j + 1) / rows
                bord = [at(i / 12, t0) for i in range(13)] + [at(i / 12, t1) for i in range(12, -1, -1)]
                if j == 0:
                    c.path(bord, rand, 0.95)
                elif r.random() < 0.7:
                    c.path(bord, r.choice((light, dark)), r.uniform(0.15, 0.35))
                c.shade([at(i / 12, t0) for i in range(13)] + [at(i / 12, t0 + 0.05) for i in range(12, -1, -1)], opacity=0.5, blur=0.8)
                c.ink([at(i / 14, t0) for i in range(15)], width=1.25, amp=0.5, opacity=0.85)
                for i in range(16):
                    if r.random() < 0.7:
                        c.dot(*at((i + 0.5) / 16, t0 + 0.05), 0.75, opacity=0.6)
            c.shade([at(0.7, 0), at(1, 0), at(1, 1), at(0.8, 1)], opacity=0.22, blur=7)
        c.ink(skrov, closed=True, width=1.6, amp=0.6)
        ribbon(c, kol, 4.4, dark if c.torpet else "#c6cfce", ink=1.05)
        if c.torpet:
            for i, t, ww, hh, cc in ((0.62, 0.52, 11, 8, "rost"), (0.30, 0.42, 9, 7, "takpapp")):
                px, py = at(i, t)
                c.fill(rotate([(px - ww, py - hh), (px + ww, py - hh + 1), (px + ww - 1, py + hh), (px - ww, py + hh - 1)], px, py, 0.09), cc, width=1.0)
                for e, g in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    c.dot(px + e * ww * 0.78, py + g * hh * 0.7, 0.8)


# ---------------------------------------------------------------------------
# Kvarnen


def kvarnvingar(c: Sheet, x: float, y: float, r: float, vinkel: float = 0.35, bredd: float = 25, skugga: bool = True) -> None:
    """Fyra vingar runt axeln i (x, y): stång, spjälor och segel av det som fanns hemma. Vingar som snurrar får sin skugga av spelet."""
    t = c.torpet
    with c.own_rng("vingar", x, y):
        q = c.rng
        if not c.frame and skugga:
            c.shade([p for i in range(4) for p in [(x + 6 + math.cos(vinkel + i * TAU / 4 + e) * r * k, y + 9 + math.sin(vinkel + i * TAU / 4 + e) * r * k) for e, k in ((-0.05, 0.12), (0.02, 1), (0.28, 1), (0.6, 0.14))]], opacity=0.28, blur=4)
        segel = ("#efe6d2", "#c9d3d2", "#e3cfa4", "#e8dcc0") if t else ("#f4f0e4",) * 4
        for i in range(4):
            a = vinkel + i * TAU / 4
            ca, sa = math.cos(a), math.sin(a)
            f = lambda u, v: (x + ca * u - sa * v, y + sa * u + ca * v)  # noqa: E731
            wood = "nytt_tra" if c.frame else ("#a08a66" if t else "#d8cdb2")
            r0, b = r * 0.20, bredd
            naken = t and i == 2
            for k in range(8):                 # spjälorna
                u = r0 + (r * 0.96 - r0) * k / 7
                ribbon(c, [f(u, -3), f(u + (q.uniform(-1.5, 1.5) if t else 0), b + 1)], 2.1, wood, ink=0.7)
            for v in (b * 0.5, b):
                ribbon(c, [f(r0, v), f(r * 0.97, v)], 2.2, wood, ink=0.7)
            if not c.frame:
                u1 = r * (0.93 if not naken else 0.50)
                duk = [f(r0 + 2, 1), f((r0 + u1) / 2, 2), f(u1, 1), f(u1 + (q.uniform(-3, 3) if t else 0), b * 0.5), f(u1 - 1, b - 1), f((r0 + u1) / 2, b - 2.5), f(r0 + 3, b - 2)]
                c.fill(duk, segel[i], width=1.1, opacity=0.95)
                with c.clip(duk):
                    if t and i == 1:            # den rutiga duken från köket
                        for k in range(16):
                            c.ink([f(r0 + k * 6, -2), f(r0 + k * 6, b + 2)], width=2.0, color="mossa_rod", amp=0.2, opacity=0.65)
                        for k in range(5):
                            c.ink([f(r0, k * 6), f(r, k * 6)], width=2.0, color="mossa_rod", amp=0.2, opacity=0.65)
                    elif t and i == 3:          # randigt bolstervar
                        for k in range(5):
                            c.ink([f(r0, 3 + k * 5.4), f(r, 3 + k * 5.4)], width=1.7, color="bla_farg", amp=0.2, opacity=0.85)
                    for k in range(1, 7):       # spjälorna syns genom duken
                        u = r0 + (r * 0.96 - r0) * k / 7
                        c.ink([f(u, 0), f(u, b)], width=0.7, opacity=0.35)
                c.ink(duk, closed=True, width=1.1, amp=0.7)
                if t and i in (0, 3):
                    u = r * (0.62 if i else 0.70)
                    lapp = [f(u - 8, b * 0.25), f(u + 8, b * 0.22), f(u + 8, b * 0.78), f(u - 7, b * 0.75)]
                    c.fill(lapp, ("#b9684a", "#c7cfb0")[i == 3], width=0.9)
                    for (ax, ay), (bx, by) in zip(lapp, lapp[1:] + lapp[:1]):
                        for k in (0.25, 0.5, 0.75):
                            c.dot(ax + (bx - ax) * k, ay + (by - ay) * k, 0.8)
            ribbon(c, [f(-6, 0), f(r, 0)], 5.0, "nytt_tra" if c.frame else ("#8a6f4c" if t else "#a3abab"), ink=1.15)
        c.fill(ellipse_points(x, y, 9.5, 9.5, n=16), "#7b6146" if t else "skiffer", width=1.4)
        c.fill(ellipse_points(x, y, 4, 4, n=10), "#4a5154", width=0.9)


# ---------------------------------------------------------------------------
# Ladugården


def sten_och_panel(c: Sheet, s: Surface, poly: list[Point], side: bool = False, color=None, dark=None) -> None:
    """Mur av sten nertill för djuren, träpanel på logen ovanför."""
    k = 0.52 * s.h
    ovan = [(u, max(v, k)) for u, v in poly]
    WALLS["panel"](c, s, ovan, side=side, color=color, dark=dark)
    us = [u for u, _ in poly]
    WALLS["sten" if c.torpet else "puts"](c, s, [(min(us), 0), (max(us), 0), (max(us), k), (min(us), k)], side=side)
    if not side:
        ribbon(c, s.line((min(us) - 1, k), (max(us) + 1, k)), 4.4, c.f.trim, ink=0.9)


WALLS["g3b_sten_och_panel"] = sten_och_panel


def timmer_gavel(c: Sheet, s: Surface, poly: list[Point], side: bool = False, color=None, dark=None) -> None:
    """Kitets timmervägg på en gavel, men med knutarna bara upp till takfoten."""
    if side:
        WALLS["timmer"](c, s, poly, side=True, color=color, dark=dark)
        return
    w, h = s.w, s.h
    topp = max(v for _, v in poly)
    with c.clip(s.path([(-8, -9), (w + 8, -9), (w + 8, h - 3), (w + 1, h), (w / 2, topp + 2), (-1, h), (-8, h - 3)])):
        WALLS["timmer"](c, s, poly, side=False, color=color, dark=dark)


WALLS["g3b_timmer"] = timmer_gavel


def silo(c: Sheet, x: float, y: float, w: float = 58, h: float = 150) -> None:
    """Tornsilo av stående stav med järnband och spånklädd strut."""
    t = c.torpet
    ry = w * 0.17
    r_ = w / 2
    lean = 5 if t else 0
    P = lambda u, v: c.warp(x + u + lean * v / h, y - v)  # noqa: E731
    bage = lambda v, k=1.0, n=12: [(P(-r_ * k * math.cos(math.pi * i / n), v)[0], P(-r_ * k * math.cos(math.pi * i / n), v)[1] + ry * k * math.sin(math.pi * i / n)) for i in range(n + 1)]  # noqa: E731
    c.kast(x - r_, x + r_, y + ry, h, topp=(x - r_ + lean, x + r_ + lean), djup=w * 0.7)
    c.kast(x - r_ + lean, x + r_ + lean, y, h + 36, h, (x + lean - 3, x + lean + 3), djup=w * 0.4)
    with c.own_rng("silo", x, y):
        r = c.rng
        c.glaze([(x - r_, y), (x + r_ + 24, y - 12), (x + r_ + 26, y + 2), (x + r_ * 0.5, y + ry + 6), (x - r_ * 0.6, y + ry + 5)], "skugga", opacity=0.42, blur=3.5)
        if c.frame:
            c.wash(ellipse_points(x, y, r_, ry, n=20), "jord", wet=0.8, opacity=0.85)
            for a in [math.pi * k / 6 for k in range(7)]:
                u, dy = -r_ * math.cos(a), ry * math.sin(a)
                for sgn in (-1, 1):
                    p0, p1 = P(u, 0), P(u, h * (0.94 if sgn < 0 else 1))
                    ribbon(c, [(p0[0], p0[1] + sgn * dy), (p1[0], p1[1] + sgn * dy)], 3.6, "nytt_tra" if sgn > 0 else "nytt_tra_mork", ink=0.9)
            for v in (h * 0.05, h * 0.36, h * 0.68, h):
                ribbon(c, bage(v), 3.4, "nytt_tra", ink=0.9)
            top = P(0, h + 44)
            for a in (0, 0.25, 0.5, 0.75, 1):
                q = bage(h, 1.08)[round(a * 12)]
                ribbon(c, [q, top], 3.4, "nytt_tra", ink=0.9)
            return
        body = bage(0) + bage(h)[::-1]
        c.patch_color(body, "#9c8a6c" if t else "vitt_tra", wet=0.6, offset=0.5, blots=("#b3a07c", "#7c6a50", "#a8937") [:2] if t else ("#d6dad8", "#e8e0cc"), n=6)
        with c.clip(body):
            n = 15
            for i in range(n + 1):
                u = -r_ * math.cos(math.pi * i / n)
                dy = ry * math.sin(math.pi * i / n)
                p0, p1 = P(u, 0), P(u, h)
                c.ink([(p0[0], p0[1] + dy), lerp((p0[0], p0[1] + dy), (p1[0], p1[1] + dy), 0.5), (p1[0], p1[1] + dy)], width=0.8, opacity=0.6 if t else 0.4)
                if r.random() < 0.4:
                    u2 = -r_ * math.cos(math.pi * (i + 1) / n)
                    c.path([(p0[0], p0[1] + dy), (P(u2, 0)[0], p0[1] + dy), (P(u2, h)[0], p1[1] + dy), (p1[0], p1[1] + dy)], r.choice(("#6d5a40", "#c9b48c")) if t else "#c6cac8", 0.3)
            c.shade([P(r_ * 0.35, -ry * 1.5), P(r_ + 4, -ry), P(r_ + 4, h), P(r_ * 0.45, h)], opacity=0.5, blur=6)
            c.shade([(a, b + 10) for a, b in bage(h)] + [(a, b - 6) for a, b in reversed(bage(h))], opacity=0.55, blur=3)
        c.ink(body, closed=True, width=1.6, amp=0.6)
        for v in (h * 0.08, h * 0.30, h * 0.52, h * 0.74, h * 0.92):
            c.ink(bage(v, 1.01), width=3.0, color="#55524d", opacity=0.95)
        # Luckorna, den ena ovanför den andra, och ensilaget som sipprar
        for v in (h * 0.36, h * 0.60, h * 0.80):
            a = P(-4, v)
            c.fill([(a[0] - 8, a[1] + ry), (a[0] + 8, a[1] + ry), (a[0] + 8, a[1] + ry - 14), (a[0] - 8, a[1] + ry - 14)], c.f.door, width=1.1)
            c.ink([(a[0] - 7, a[1] + ry - 7), (a[0] + 7, a[1] + ry - 7)], width=1.4)
        # Struten
        fot = bage(h, 1.16, 16)
        topp = P(0, h + 46)
        strut = [topp] + fot
        c.patch_color(strut, "#8f897b" if t else "skiffer", wet=0.6, offset=0.5, blots=("#a39c8b", "#6b6558") if t else ("#8f9a9c", "#565e63"), n=5)
        with c.clip(strut):
            for j in range(1, 7):
                k = j / 7
                c.ink([lerp(topp, q, k) for q in fot], width=1.0, amp=0.8, opacity=0.75)
                for i in range(17):
                    if r.random() < 0.8:
                        a = fot[i] if i < len(fot) else fot[-1]
                        c.ink([lerp(topp, a, k - 0.13), lerp(topp, a, k)], width=0.65, opacity=0.6)
            c.shade([topp, fot[10], fot[-1]], opacity=0.42, blur=4)
        c.ink(strut, closed=True, width=1.6, amp=0.7)
        c.ink([topp, (topp[0] + 0.5, topp[1] - 9)], width=2.0)


@prop
def godselstack(p: Pen, w=66):
    """Gödselstack med en planka upp och en grep i toppen."""
    a = w / 2
    p.shadow(a * 1.15, 7, cx=3)
    pts = [(-a, 1), (-a * 0.85, -11), (-a * 0.45, -24), (a * 0.05, -30), (a * 0.5, -25), (a * 0.85, -11), (a, 1), (a * 0.4, 5), (-a * 0.4, 5)]
    p.c.wash(p.m(pts), "#6b4d30", wet=0.8, offset=0.4)
    q = p.r
    with p.c.clip(p.m(pts)):
        for _ in range(int(w * 1.3)):
            u, v = q.uniform(-a, a), q.uniform(-30, 4)
            p.ink([(u, v), (u + q.uniform(-7, 7), v + q.uniform(-2, 3))], width=q.uniform(0.8, 1.6), color=q.choice(("#c9a24a", "#8a6d38", "#3f2c1b", "#a88a45")), opacity=0.8, amp=0.3)
        p.c.shade(p.m([(a * 0.2, -30), (a, -20), (a, 6), (0, 6)]), opacity=0.35, blur=5)
    p.ink(pts, closed=True, width=1.4, amp=1.5)
    p.stick((a * 0.1, -26), (a * 0.36, -64), 2.8, "#c79a5c")
    p.fill([(-a * 1.62, 7), (-a * 1.50, 11), (-a * 0.10, -26), (-a * 0.20, -29.5)], "#b99767", width=1.1)
    for t in (0.2, 0.4, 0.6, 0.8):
        p.ink([(-a * (1.62 - 1.42 * t), 7 - 36.5 * t), (-a * (1.50 - 1.40 * t), 11 - 37 * t)], width=1.2)


@prop
def mjolkpall(p: Pen, w=62, cans=5):
    """Mjölkpallen: ett bord av plank med kannor som väntar på bäraren. Varje kanna är en mjölk i utlagret."""
    a = w / 2
    k = None if p.torpet else "#d8cdb2"
    p.shadow(w * 0.55, 5)
    for u in (-a + 4, a - 5):
        p.stick((u + 6, -5), (u + 6, -20), 3.2, k)
        p.stick((u, 0), (u, -16), 3.8, k)
    p.fill([(-a, -16), (-a + 8, -25), (a + 8, -25), (a, -16)], k or "gratt_tra", width=1.2)
    p.ink([(-a + 4, -20.5), (a + 4, -20.5)], width=0.7, opacity=0.7)
    p.fill([(-a, -16), (a, -16), (a, -12.5), (-a, -12.5)], k or "gratt_tra", width=0.9)
    from kit.props import milk_can
    for i in range(cans):
        x, y = p.m([(-a + 12 + i * (w - 18) / max(1, cans - 1) * 0.9, -19)])[0]
        with p.c.vara("mjolk", "ut", i + 1):
            milk_can(p.c, x, y, s=p.s * 0.95)


@prop
def vattenho(p: Pen, w=60):
    """Ho av huggen sten med vatten."""
    a = w / 2
    p.shadow(w * 0.55, 5)
    p.fill([(-a, 0), (a, 0), (a, -15), (-a, -15)], "granit", width=1.3)
    p.fill([(a, 0), (a + 8, -8), (a + 8, -23), (a, -15)], "granit_mork", width=1.1)
    p.fill([(-a, -15), (-a + 8, -23), (a + 8, -23), (a, -15)], "#b9b2a7", width=1.2)
    p.fill([(-a + 6, -16.5), (-a + 11, -21), (a + 2, -21), (a - 3, -16.5)], "vatten", width=0.9)
    p.ink([(-a + 14, -19), (0, -19.6)], width=1.0, color="papper", opacity=0.9)
    for _ in range(9):
        p.dot(p.r.uniform(-a + 3, a - 3), p.r.uniform(-13, -2), 0.9, opacity=0.45)


def huv(c: Sheet, p: Point, s: float = 1.0) -> None:
    """Ventilationshuv på nocken, med eget litet tak."""
    x, y = p
    with c.own_rng("huv", *p):
        k = lambda q: [(x + a * s, y + b * s) for a, b in q]  # noqa: E731
        col_ = "nytt_tra" if c.frame else c.f.paint
        c.fill(k([(9, 5), (16, -3), (16, -21), (9, -18)]), c.f.paint_dark if not c.frame else "nytt_tra_mork", width=1.0)
        c.fill(k([(-9, 5), (9, 5), (9, -18), (-9, -18)]), col_, width=1.2)
        for v in (-13, -8, -3):
            c.ink(k([(-6, v), (6, v + 0.5)]), width=1.8)
        c.fill(k([(2, -31), (14, -36), (23, -19), (12, -15)]), "skiffer" if not c.torpet else "#7f7868", width=1.1)
        c.fill(k([(-13, -15), (2, -31), (13, -15)]), "skiffer_ljus" if not c.torpet else "gratt_tra", width=1.2)


@prop
def kvarnsten(p: Pen, r=17):
    """Uttjänt kvarnsten som lutar mot något, med hackade fåror."""
    p.shadow(r * 0.95, 4)
    p.ell(4, -r, r * 0.92, r, "granit_mork", width=1.2, n=22)
    p.ell(0, -r, r * 0.92, r, "#b5aca0", width=1.4, n=22)
    for i in range(10):
        t = i * TAU / 10
        p.ink([(r * 0.28 * math.cos(t), -r + r * 0.28 * math.sin(t)), (r * 0.82 * math.cos(t + 0.3), -r + r * 0.86 * math.sin(t + 0.3))], width=0.9, opacity=0.65)
    p.ell(0, -r, r * 0.22, r * 0.22, "morker", width=0.9, n=10)


@prop
def ullkorg(p: Pen, w=17, h=15):
    """Vid korg för nyklippt ull. Varje tapp är en ull i utlagret."""
    p.shadow(w * 1.1)
    p.fill([(-w * 1.04, -h), (-w * 0.75, -h - 4), (w * 0.75, -h - 4), (w * 1.04, -h)], "#7d5c30", width=0.9)
    x, y = p.m([(0, -h + 1)])[0]
    for i, (a, b, color) in enumerate(((-8, 0, "#efe8d8"), (8.5, 0, "#e4dccb"), (0, -5, "#f4eee0"), (-6, -11, "#e9e1cf"), (6, -11.5, "#f4eee0"))):
        with p.c.vara("ull", "ut", i + 1):
            ulltapp(p.c, x + a * p.s, y + b * p.s, s=p.s * 0.8, r=11, color=color)
    p.fill([(-w * 0.8, 0), (-w * 1.06, -h), (w * 1.06, -h), (w * 0.8, 0)], "#c39a58", width=1.2)
    for v in (0.25, 0.5, 0.75):
        p.ink([(-w * (0.8 + 0.26 * v), -h * v), (0, -h * v + 1.4), (w * (0.8 + 0.26 * v), -h * v)], width=0.75)
    for i in range(1, 8):
        u = -w + 2 * w * i / 8
        p.ink([(u * 0.8, -0.5), (u * 1.05, -h)], width=0.65, opacity=0.8)
