"""
Penseln för ikoner och symboler: samma bläck och akvarell som i svglib, men med grövre drag.

En ikon ritas i 128 px och visas i 24-64 px. Därför är konturen dubbelt så bred som på
husen, färgen tätare och skuggan ett enda andra lager med hård kant och några bläckstreck.
Ljuset kommer uppifrån vänster.
"""
from __future__ import annotations

import math
import re

from svglib import Canvas, Point, col, densify, ellipse_points, smooth_path, wobble

SIZE = 128
KONTUR = 3.5      # ytterkonturen, en knapp pixel i 32 px
STRECK = 2.1      # inre streck, syns i 48-64 px


def blanda(a: str, b: str, t: float) -> str:
    """Färgen t av vägen från a till b."""
    x, y = col(a).lstrip("#"), col(b).lstrip("#")
    return "#" + "".join(f"{round(int(x[i:i+2], 16) * (1 - t) + int(y[i:i+2], 16) * t):02x}" for i in (0, 2, 4))


def mork(farg: str, t: float = 0.4) -> str:
    return blanda(farg, "#33241f", t)


def ljus(farg: str, t: float = 0.4) -> str:
    return blanda(farg, "#fbf5e6", t)


_TOKEN = re.compile(r"([MLHVCSQTZmlhvcsqtz])|(-?\d*\.?\d+)")


def bana(d: str, steg: int = 9) -> list[Point]:
    """Punkterna längs en SVG-bana (M L H V C S Q T Z, små bokstäver är relativa)."""
    tok = [(m.group(1), m.group(2)) for m in _TOKEN.finditer(d)]
    i, cmd = 0, ""
    x = y = 0.0
    px = py = 0.0        # förra kontrollpunkten, för S och T
    pts: list[Point] = []

    def tal() -> float:
        nonlocal i
        v = float(tok[i][1])
        i += 1
        return v

    while i < len(tok):
        if tok[i][0]:
            cmd = tok[i][0]
            i += 1
            if cmd in "Zz":
                continue
        rel, k = cmd.islower(), cmd.upper()
        ox, oy = (x, y) if rel else (0.0, 0.0)
        if k in "ML":
            x, y = tal() + ox, tal() + oy
            pts.append((x, y))
            px, py = x, y
            if k == "M":
                cmd = "l" if rel else "L"
        elif k == "H":
            x = tal() + ox
            pts.append((x, y))
            px, py = x, y
        elif k == "V":
            y = tal() + oy
            pts.append((x, y))
            px, py = x, y
        elif k in "CS":
            c1 = (tal() + ox, tal() + oy) if k == "C" else (2 * x - px, 2 * y - py)
            c2 = (tal() + ox, tal() + oy)
            e = (tal() + ox, tal() + oy)
            for s in range(1, steg + 1):
                t = s / steg
                u = 1 - t
                pts.append(tuple(u**3 * a + 3 * u * u * t * b + 3 * u * t * t * c + t**3 * g
                                 for a, b, c, g in zip((x, y), c1, c2, e)))
            (x, y), (px, py) = e, c2
        elif k in "QT":
            c1 = (tal() + ox, tal() + oy) if k == "Q" else (2 * x - px, 2 * y - py)
            e = (tal() + ox, tal() + oy)
            for s in range(1, steg + 1):
                t = s / steg
                u = 1 - t
                pts.append(tuple(u * u * a + 2 * u * t * b + t * t * g for a, b, g in zip((x, y), c1, e)))
            (x, y), (px, py) = e, c1
    if len(pts) > 2 and math.dist(pts[0], pts[-1]) < 0.5:
        pts.pop()
    return pts


def oval(cx: float, cy: float, rx: float, ry: float | None = None, rot: float = 0.0, n: int = 26) -> list[Point]:
    return ellipse_points(cx, cy, rx, rx if ry is None else ry, n=n, rot=math.radians(rot))


def stav(a: Point, b: Point, bredd: float, bredd2: float | None = None) -> list[Point]:
    """En rak stång mellan två punkter."""
    b2 = bredd if bredd2 is None else bredd2
    ln = math.dist(a, b) or 1.0
    nx, ny = -(b[1] - a[1]) / ln, (b[0] - a[0]) / ln
    return [(a[0] + nx * bredd / 2, a[1] + ny * bredd / 2), (b[0] + nx * b2 / 2, b[1] + ny * b2 / 2),
            (b[0] - nx * b2 / 2, b[1] - ny * b2 / 2), (a[0] - nx * bredd / 2, a[1] - ny * bredd / 2)]


def flytta(pts: list[Point], dx: float = 0, dy: float = 0, s: float = 1.0, rot: float = 0.0,
           kring: Point = (64, 64)) -> list[Point]:
    """Skalar och vrider kring en punkt och flyttar sedan."""
    c, q = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    ut = []
    for x, y in pts:
        x, y = (x - kring[0]) * s, (y - kring[1]) * s
        ut.append((kring[0] + x * c - y * q + dx, kring[1] + x * q + y * c + dy))
    return ut


class Ikon(Canvas):
    def __init__(self, seed: int, w: int = SIZE, h: int = SIZE, fx: float = 1.25):
        super().__init__(w, h, seed, fx=fx)
        self.penna = 1.0        # konturens bredd, höjs när något ritas förminskat

    @staticmethod
    def _pts(form) -> list[Point]:
        return bana(form) if isinstance(form, str) else form

    def klipp(self, form) -> str:
        cid = self._id("k")
        self.defs.append(f'<clipPath id="{cid}"><path d="{smooth_path(densify(self._pts(form), True, 6), True)}"/></clipPath>')
        return cid

    def form(self, form, farg: str, kontur: float = KONTUR, skugga: Point | None = (-6, -7), djup: float = 0.34,
             ton: float = 0.55, wet: float = 0.7) -> list[Point]:
        """En sak: tät grundfärg, flammig akvarell, en skugga med hård kant nere till höger och kontur."""
        pts = self._pts(form)
        self.body.append(f'<path d="{smooth_path(densify(pts, True, 6), True)}" fill="{ljus(farg, 0.5)}"/>')
        # Färgen ligger lite åt sydost, så att papperet lyser fram i kanten mot ljuset.
        self.wash([(x + 1.3, y + 1.5) for x, y in pts], blanda(farg, "#2b2119", .04), wet=wet, grain=1.0, offset=0.5,
                  wobble_amp=1.1, solid=False)
        if skugga:
            self.skugga(pts, farg, skugga, djup, ton)
        if kontur:
            self.streck(pts, kontur, slut=True)
        return pts

    def skugga(self, form, farg: str, flytt: Point = (-6, -7), djup: float = 0.34, ton: float = 0.55,
               strecka: bool = True) -> None:
        """Den del av formen som inte täcks av formen själv, flyttad mot ljuset."""
        pts = self._pts(form)
        cid = self.klipp(pts)
        inre = wobble([(x + flytt[0], y + flytt[1]) for x, y in pts], self.rng, closed=True, amp=1.6, step=7)
        manen = f"M-90,-90H300V300H-90Z {smooth_path(inre, True)}"
        self.body.append(f'<path clip-path="url(#{cid})" d="{manen}" fill="{mork(farg, 0.55)}" fill-rule="evenodd" '
                         f'opacity="{ton * djup / 0.34 * .8:.2f}"/>')
        if strecka and math.hypot(*flytt) >= 7:
            mid = self._id("m")
            self.defs.append(f'<clipPath id="{mid}"><path d="{manen}" clip-rule="evenodd"/></clipPath>')
            self.body.append(f'<g clip-path="url(#{mid})">')
            self.hatch(pts, spacing=5.2, angle=-0.95, width=1.25, opacity=0.5, length_jitter=0.05)
            self.body.append("</g>")

    def fargfalt(self, form, farg: str, opacity: float = 1.0, inom=None) -> None:
        """En fläck färg utan kontur, eventuellt klippt till en annan form."""
        pts = wobble(self._pts(form), self.rng, closed=True, amp=0.8, step=6)
        klipp = f' clip-path="url(#{self.klipp(inom)})"' if inom is not None else ""
        self.body.append(f'<path{klipp} d="{smooth_path(pts, True)}" fill="{col(farg)}" opacity="{opacity:.2f}"/>')

    def streck(self, form, bredd: float = STRECK, farg: str = "blck", slut: bool = False, opacity: float = 0.95,
               amp: float = 0.7, spets: bool = True) -> None:
        """Ett bläckstreck."""
        self.ink(self._pts(form), closed=slut, width=bredd * self.penna, color=farg, amp=amp, taper=spets, opacity=opacity,
                 jitter=0.5)

    def prick(self, x: float, y: float, r: float, farg: str = "blck") -> None:
        self.dot(x, y, r, farg, opacity=0.95)

    def lada(self, p: Point, a: Point, d: Point, h: float, farg: str, kontur: float = KONTUR, gavel: str | None = None,
             gavel_vid_start: bool = False) -> None:
        """Ett rätblock: p nedre främre hörnet, a längden, d djupet, h höjden. Topp, långsida och gavel."""
        (x, y), (ax, ay), (dx, dy) = p, a, d
        q = [(x, y), (x + ax, y + ay), (x + ax + dx, y + ay + dy), (x + dx, y + dy)]
        upp = [(u, v - h) for u, v in q]
        self.form(upp, ljus(farg, 0.22), 0, skugga=None)
        self.form([q[0], q[1], upp[1], upp[0]], farg, 0, skugga=None)
        if gavel_vid_start:
            g = [q[3], q[0], upp[0], upp[3]]
        else:
            g = [q[1], q[2], upp[2], upp[1]]
        self.form(g, gavel or mork(farg, 0.3), 0, skugga=None)
        for s in ([upp[0], upp[1]], [upp[0], q[0]] if gavel_vid_start else [upp[1], q[1]]):
            self.streck(s, STRECK, spets=False)
        ytter = ([q[3], q[0], q[1], upp[1], upp[2], upp[3]] if gavel_vid_start
                 else [q[0], q[1], q[2], upp[2], upp[3], upp[0]])
        self.streck(ytter, kontur, slut=True)
