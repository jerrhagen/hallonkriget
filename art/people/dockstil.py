"""
Ritandet för klippdockorna: mjuka former, rutigt och randigt tyg, skuggor som håller sig innanför
konturen. Bygger på svglib men i figurens egna mått: origo är fötterna (eller greppet, för verktyg),
y uppåt är negativt, 1 enhet = 1 px i 1×.

En punkt (x, y) ligger på en mjuk kurva. En punkt (x, y, 1) är ett hörn.
"""
from __future__ import annotations

import math
import random

from svglib import Canvas, col, ellipse_points, smooth_path

BLACK = "blck"
RAM = 130  # hälften av dukens sida, i 1×


def blanda(a: str, b: str, t: float) -> str:
    """Färgen mellan a och b."""
    ca, cb = col(a).lstrip("#"), col(b).lstrip("#")
    return "#" + "".join(
        f"{round(int(ca[i:i + 2], 16) * (1 - t) + int(cb[i:i + 2], 16) * t):02x}" for i in (0, 2, 4))


def morkare(f: str, t: float = 0.25) -> str:
    return blanda(f, "#2f2620", t)


def ljusare(f: str, t: float = 0.25) -> str:
    return blanda(f, "#fdf7e6", t)


def _catmull(p0, p1, p2, p3, t):
    t2, t3 = t * t, t * t * t
    return tuple(0.5 * (2 * p1[k] + (p2[k] - p0[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t2
                        + (3 * p1[k] - p0[k] - 3 * p2[k] + p3[k]) * t3) for k in (0, 1))


def mjuk(points, closed: bool = True, step: float = 2.2) -> list[tuple[float, float]]:
    """Tätt samplad kurva genom punkterna, med hörn där punkten har en trea."""
    n = len(points)
    if n < 3:
        return [(p[0], p[1]) for p in points]
    out = []
    corner = [len(p) > 2 and bool(p[2]) for p in points]
    for i in range(n if closed else n - 1):
        p1, p2 = points[i], points[(i + 1) % n]
        p0 = p1 if corner[i] or (not closed and i == 0) else points[(i - 1) % n]
        p3 = p2 if corner[(i + 1) % n] or (not closed and i + 2 >= n) else points[(i + 2) % n]
        k = max(1, int(math.dist(p1[:2], p2[:2]) / step))
        for j in range(k):
            out.append(_catmull(p0, p1, p2, p3, j / k))
    if not closed:
        out.append(tuple(points[-1][:2]))
    return out


def oval(cx, cy, rx, ry, rot=0.0, n=20):
    return ellipse_points(cx, cy, rx, ry, n=n, rot=rot)


def spegla(points):
    return [(-p[0], *p[1:]) for p in points]


class Duk(Canvas):
    """En duk med origo i mitten av nederkanten. Allt ritas i figurens mått."""

    def __init__(self, seed: int, fx: float = 0.42, ner: int = 40):
        """ner är hur långt under origo duken når; verktyg behöver mer än kroppar."""
        super().__init__(RAM * 2, RAM * 2, seed, fx=fx)
        self.ner = ner

    def to_svg(self) -> str:
        return (
            f'<svg xmlns="http://www.w3.org/2000/svg" width="{RAM * 2}" height="{RAM * 2}" '
            f'viewBox="{-RAM} {-RAM * 2 + self.ner} {RAM * 2} {RAM * 2}">\n<defs>{"".join(self.defs)}\n</defs>\n'
            + "\n".join(self.body) + "\n</svg>\n")

    # --- former ---------------------------------------------------------------

    def yta(self, pts, farg: str, wet: float = 0.45) -> None:
        """Akvarell utan kontur. pts är redan samplade."""
        # Botten är halvvägs mot färgen i stället för rent papper: små figurer behöver mättnad mot gräset
        self.raw(f'<path d="{smooth_path(pts, True)}" fill="{blanda("papper", farg, 0.6)}"/>')
        self.wash(pts, farg, wet=wet, grain=0.8, offset=0.9, wobble_amp=0.8, solid=False)

    def form(self, points, farg: str, ink: float = 1.5, monster=None, skugga: float = 0.28, wet: float = 0.45,
             ljus: bool = False):
        """En fylld form: akvarell, mönster, skugga längs vänsterkanten och undersidan, kontur."""
        pts = mjuk(points)
        self.yta(pts, farg, wet)
        if monster:
            with self.klipp(pts):
                monster(self, pts)
        if skugga:
            self.skugga(pts, skugga)
        if ink:
            self.ink(pts, closed=True, width=ink, amp=0.55, jitter=0.4)
        return pts

    def skugga(self, pts, styrka: float = 0.28, dx: float = 0.2, dy: float = -0.14) -> None:
        """Skuggan är formen minus samma form förskjuten mot ljuset."""
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        w, h = max(xs) - min(xs), max(ys) - min(ys)
        fid = self._id("sk")
        blur = max(0.6, min(w, h) * 0.06)
        self.defs.append(f'<filter id="{fid}" x="-30%" y="-30%" width="160%" height="160%">'
                         f'<feGaussianBlur stdDeviation="{blur:.2f}"/></filter>')
        big = smooth_path([(x + w * dx, y + h * dy) for x, y in pts][::-1], True)
        pad = f"M{min(xs) - 9:.1f},{min(ys) - 9:.1f}h{w + 18:.1f}v{h + 18:.1f}h{-w - 18:.1f}Z"
        with self.klipp(pts):
            self.raw(f'<path d="{pad} {big}" fill="{col("skugga")}" fill-rule="evenodd" opacity="{styrka:.2f}" '
                     f'filter="url(#{fid})"/>')

    def klipp(self, pts):
        cid = self._id("cl")
        self.defs.append(f'<clipPath id="{cid}"><path d="{smooth_path(pts, True)}"/></clipPath>')
        return _Klipp(self, cid)

    def strek(self, points, bredd: float = 1.2, farg: str = BLACK, opacity: float = 0.92, spets: bool = True,
              amp: float = 0.45) -> None:
        self.ink(mjuk(points, closed=False), width=bredd, color=farg, taper=spets, opacity=opacity, amp=amp, jitter=0.35)

    def band(self, points, bredd: float, farg: str, ink: float = 1.0) -> None:
        """Ett band (rem, skaft, snöre) med kontur på båda sidor."""
        pts = mjuk(points, closed=False)
        self.ink(pts, width=bredd + ink * 1.7, color=BLACK, taper=False, opacity=1.0, amp=0.3, jitter=0.12)
        self.ink(pts, width=bredd, color=farg, taper=False, opacity=1.0, amp=0.3, jitter=0.1)

    def skaft(self, a, b, bredd: float = 3.0, farg: str = "#b08a5c") -> None:
        """Ett träskaft med ljus sida och en kvist."""
        self.band([a, b], bredd, farg, ink=1.05)
        dx, dy = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(dx, dy) or 1
        nx, ny = -dy / ln * bredd * 0.22, dx / ln * bredd * 0.22
        self.ink([(a[0] + nx + dx * .06, a[1] + ny + dy * .06), (b[0] + nx - dx * .06, b[1] + ny - dy * .06)],
                 width=0.7, color="#7a5a38", opacity=0.6, amp=0.4)

    def lem(self, x, y0, y1, w0, w1, farg, ink=1.5, monster=None, topp=True, botten=False, skugga=0.25) -> None:
        """
        En arm- eller bendel som hänger rakt ner från y0 till y1. Runda ändar som täcker leden;
        konturen ritas bara längs sidorna (och över axeln när topp är sant), så att armbågar och
        knän går ihop.
        """
        r0, r1 = w0 / 2, w1 / 2
        topbow = [(x + r0 * math.cos(a), y0 - r0 * math.sin(a)) for a in [math.pi * i / 8 for i in range(9)]]
        botbow = [(x - r1 * math.cos(a), y1 + r1 * math.sin(a)) for a in [math.pi * i / 8 for i in range(9)]]
        # medurs: höger topp -> vänster topp -> vänster botten -> höger botten
        pts = topbow + botbow
        self.yta(mjuk([(p[0], p[1]) for p in pts], step=3), farg, 0.35)
        if monster:
            with self.klipp(pts):
                monster(self, pts)
        if skugga:
            self.skugga(pts, skugga, dx=0.35, dy=0.0)
        left = [(x - r0, y0), (x - (r0 + r1) / 2, (y0 + y1) / 2), (x - r1, y1)]
        right = [(x + r0, y0), (x + (r0 + r1) / 2, (y0 + y1) / 2), (x + r1, y1)]
        if botten:
            # Armbågen eller knät: syns bara när leden är böjd, annars ligger nästa del över
            self.strek(botbow[::-1], ink, spets=False)
        if topp:
            self.strek(left[::-1] + topbow[::-1][1:-1] + right, ink, spets=False)
        else:
            self.strek(left, ink, spets=False)
            self.strek(right, ink, spets=False)


class _Klipp:
    def __init__(self, duk, cid):
        self.duk, self.cid = duk, cid

    def __enter__(self):
        self.duk.body.append(f'<g clip-path="url(#{self.cid})">')
        return self.duk

    def __exit__(self, *exc):
        self.duk.body.append("</g>")


# ---------------------------------------------------------------------------
# Tyger: funktioner som ritar inom en klippt yta

def _box(pts):
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    return min(xs), min(ys), max(xs), max(ys)


def randigt(farg, avstand=5.0, bredd=1.8, opacity=0.8, lutning=0.0):
    """Lodräta ränder."""
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        x = x0 + avstand * 0.5
        while x < x1 + 4:
            c.ink([(x, y0 - 2), (x + lutning, (y0 + y1) / 2), (x, y1 + 2)], width=bredd, color=farg, opacity=opacity,
                  taper=False, amp=0.5)
            x += avstand
    return rita


def tvarrandigt(farg, avstand=6.0, bredd=3.0, opacity=0.9):
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        y = y0 + avstand * 0.6
        while y < y1 + 3:
            c.ink([(x0 - 2, y), ((x0 + x1) / 2, y + 1.6), (x1 + 2, y)], width=bredd, color=farg, opacity=opacity,
                  taper=False, amp=0.5)
            y += avstand
    return rita


def rutigt(farg, avstand=6.5, bredd=2.4, opacity=0.55):
    def rita(c, pts):
        randigt(farg, avstand, bredd, opacity)(c, pts)
        tvarrandigt(farg, avstand, bredd, opacity)(c, pts)
    return rita


def prickigt(farg, avstand=6.5, r=1.25, opacity=0.95):
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        y, rad = y0 + 2, 0
        while y < y1:
            x = x0 + (avstand / 2 if rad % 2 else 1)
            while x < x1:
                c.dot(x + c.rng.uniform(-.5, .5), y + c.rng.uniform(-.5, .5), r, color=farg, opacity=opacity)
                x += avstand
            y += avstand * 0.8
            rad += 1
    return rita


def stickat(farg=BLACK, opacity=0.35):
    """Små v:n, som maskor."""
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        y = y0
        while y < y1 + 3:
            x = x0
            while x < x1 + 3:
                c.ink([(x, y), (x + 1.4, y + 2.2), (x + 2.8, y)], width=0.6, color=farg, opacity=opacity, amp=0.1)
                x += 3.6
            y += 3.4
    return rita


def flera(*monster):
    def rita(c, pts):
        for m in monster:
            m(c, pts)
    return rita


def lapp(c: Duk, x, y, w, h, farg, rot=0.1) -> None:
    """En påsydd lapp med stygn."""
    ca, sa = math.cos(rot), math.sin(rot)
    q = [(x + (dx * ca - dy * sa), y + (dx * sa + dy * ca), 1)
         for dx, dy in [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]]
    c.form(q, farg, ink=0.8, skugga=0)
    for i in range(4):
        a, b = q[i], q[(i + 1) % 4]
        for t in (0.3, 0.7):
            px, py = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            ox, oy = (px - x) * 0.22, (py - y) * 0.22
            c.strek([(px - ox, py - oy), (px + ox, py + oy)], 0.7, spets=False)
