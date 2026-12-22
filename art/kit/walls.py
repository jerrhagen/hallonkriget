"""
Väggar. Varje funktion målar en yta på en Surface: `poly` är väggens form i ytans mått (u längs,
v uppåt), `side` är True för den högra väggen, som ligger i skugga.

    panel   stående, målad träpanel      WALLS["panel"]
    timmer  liggande stockar             WALLS["timmer"]
    sten    murad gråsten                WALLS["sten"]
    gles    omålade plank med glipor     WALLS["gles"]
    puts    kalkad puts över sten        WALLS["puts"]
"""
from __future__ import annotations

from svglib import Point, wobble

from kit.sheet import Sheet, Surface


def _bounds(poly: list[Point]) -> tuple[float, float, float, float]:
    us, vs = [p[0] for p in poly], [p[1] for p in poly]
    return min(us), max(us), min(vs), max(vs)


def _finish(c: Sheet, s: Surface, poly: list[Point], side: bool, width: float = 1.5) -> None:
    """Skugga och kontur, lika för alla väggar."""
    pts = s.path(poly)
    u0, u1, v0, v1 = _bounds(poly)
    if side:
        c.shade(pts, opacity=0.42, blur=1.5)
        c.hatch(pts, spacing=3.6, angle=1.15, opacity=0.30, width=0.6)
    else:
        # Lite mörkare åt höger, som om ljuset kommer uppifrån vänster
        with c.clip(pts):
            c.shade(s.path([(u0 + (u1 - u0) * 0.7, v0), (u1 + 6, v0), (u1 + 6, v1), (u0 + (u1 - u0) * 0.85, v1)]),
                    opacity=0.16, blur=8)
            c.shade(s.path([(u0, v0 - 4), (u1, v0 - 4), (u1, v0 + 5), (u0, v0 + 5)]), opacity=0.30, blur=3)
    c.ink(pts, closed=True, width=width, amp=0.5)


def panel(c: Sheet, s: Surface, poly: list[Point], side: bool = False, color: str | None = None,
          dark: str | None = None) -> None:
    f, r = c.f, c.rng
    pts = s.path(poly)
    u0, u1, v0, v1 = _bounds(poly)
    base = (dark or f.paint_dark) if side else (color or f.paint)
    c.patch_color(pts, base, blots=f.blots if color is None and not side else (), n=5)
    with c.clip(pts):
        u = u0
        while u < u1:
            w = f.board * r.uniform(0.75, 1.3) * (0.7 if side else 1.0)
            k = r.random()
            if k < 0.30:
                c.tint(s.rect(u, v0, w, v1 - v0), f.paint_dark, r.uniform(0.10, 0.26))
            elif k < 0.55:
                c.tint(s.rect(u, v0, w, v1 - v0), f.paint_light, r.uniform(0.15, 0.38))
            elif k < 0.55 + 0.05 * f.wear:
                c.tint(s.rect(u, v0, w, v1 - v0), f.raw, 0.45)      # en bräda som aldrig blev målad
            _board_joint(c, s, u, v0, v1, 0.62 if f.wear > 0.5 else 0.42)
            # Lockläkt: ett andra, tunnare streck
            if r.random() < 0.55 and not side:
                c.ink(s.line((u + 2.3, v0), (u + 2.3 + r.uniform(-0.5, 0.5), v1)), width=0.45, amp=0.5, opacity=0.35)
            if not side:
                for _ in range(2):
                    if r.random() < 0.6:
                        v = r.uniform(v0, v1)
                        uu = u + w * r.uniform(0.35, 0.8)
                        c.ink(s.line((uu, v), (uu + r.uniform(-0.6, 0.6), v + r.uniform(5, 16))), width=0.4, amp=0.6, opacity=0.35)
                if r.random() < 0.12:
                    v = r.uniform(v0 + 12, max(v0 + 14, v1 - 20))
                    c.ink(s.line((u, v), (u + w, v + r.uniform(-1, 1))), width=0.7, opacity=0.55)
                if r.random() < 0.18:
                    x, y = s.at(u + w * 0.6, r.uniform(v0 + 8, v1))
                    c.dot(x, y, 0.8, opacity=0.45)
            # Färgen har gått närmast marken
            if f.wear > 0.5 and r.random() < 0.6:
                hh = r.uniform(3, 15)
                c.tint(s.path([(u + 0.5, v0), (u + w - 0.5, v0), (u + w * 0.7, v0 + hh), (u + w * 0.3, v0 + hh * 0.8)]),
                       f.raw, r.uniform(0.25, 0.55))
            u += w
    _finish(c, s, poly, side)


def _board_joint(c: Sheet, s: Surface, u: float, v0: float, v1: float, opacity: float) -> None:
    r = c.rng
    d = r.uniform(-0.7, 0.7)
    if r.random() < 0.25:
        m, g = r.uniform(0.25, 0.75), r.uniform(2, 6)
        vm = v0 + (v1 - v0) * m
        c.ink(s.line((u, v0), (u + d * m, vm)), width=0.8, amp=0.5, opacity=opacity)
        c.ink(s.line((u + d * m, vm + g), (u + d, v1)), width=0.8, amp=0.5, opacity=opacity)
    else:
        c.ink(s.line((u, v0), (u + d, v1)), width=r.uniform(0.65, 1.0), amp=0.6, opacity=opacity)


def timmer(c: Sheet, s: Surface, poly: list[Point], side: bool = False, color: str | None = None,
           dark: str | None = None) -> None:
    f, r = c.f, c.rng
    pts = s.path(poly)
    u0, u1, v0, v1 = _bounds(poly)
    c.patch_color(pts, (dark or f.raw_dark) if side else (color or f.raw),
                  blots=("#a89a80", "#77705f", "#b3a78f") if not side and color is None else (), n=5)
    logs = []
    v = v0
    while v < v1:
        h = r.uniform(9, 12.5)
        logs.append((v, h))
        v += h
    with c.clip(pts):
        for v, h in logs:
            k = r.random()
            c.tint(s.rect(u0 - 2, v, u1 - u0 + 4, h), "#8a7454" if k < 0.4 else "#cfc4ac", r.uniform(0.10, 0.30))
            c.shade(s.rect(u0 - 2, v - 1, u1 - u0 + 4, h * 0.38), opacity=0.34, blur=1.0)
            c.tint(s.rect(u0 - 2, v + h * 0.62, u1 - u0 + 4, h * 0.2), "#efe6d2", 0.25)
            c.ink(s.line((u0 - 2, v), (u1 + 2, v + r.uniform(-0.8, 0.8))), width=r.uniform(1.0, 1.5), amp=0.8, opacity=0.8)
            for _ in range(int((u1 - u0) / 38) + 1):
                a = r.uniform(u0, u1 - 8)
                c.ink(s.line((a, v + h * r.uniform(0.35, 0.75)), (a + r.uniform(8, 26), v + h * r.uniform(0.35, 0.75))),
                      width=0.45, amp=0.7, opacity=0.45)
            if r.random() < 0.5:
                x, y = s.at(r.uniform(u0 + 6, u1 - 6), v + h * 0.5)
                c.dot(x, y, 1.0, opacity=0.5)
    _finish(c, s, poly, side)
    if not side:
        # Knutarna: stockändar som sticker ut i hörnen
        for v, h in logs:
            for u in (u0 - 1.5, u1 + 1.5):
                if v + h > v1 + 2:
                    continue
                e = s.path([(u - 4, v + 1), (u + 4, v + 1), (u + 4.4, v + h - 1), (u - 4.2, v + h - 1.2)], step=5)
                c.fill(e, "#c3ae88", width=1.0)
                c.ink(s.path([(u - 1.6, v + h * 0.35), (u + 1.6, v + h * 0.4), (u + 0.6, v + h * 0.7)], False, 3),
                      width=0.4, opacity=0.5)


STONES = ("granit", "#8f8a86", "#b5aca0", "#9a8f88", "#a8a7a2", "granit_mork")


def stones(c: Sheet, s: Surface, u0: float, u1: float, v0: float, v1: float, size: float = 13.0,
           ink: float = 0.9) -> None:
    """Gråstenar i ojämna skift. Används av stenväggen, grunden och skorstenen."""
    r = c.rng
    v = v0
    while v < v1 - 1:
        h = min(size * r.uniform(0.6, 0.95), v1 - v)
        if v1 - v - h < size * 0.35:
            h = v1 - v
        u = u0 + r.uniform(-size * 0.4, 0)
        while u < u1:
            w = size * r.uniform(0.75, 1.7)
            j = min(1.6, h * 0.18)
            q = [(u + r.uniform(0.3, j + 0.5), v + r.uniform(0.2, j)), (u + w * 0.5, v + r.uniform(-0.3, j * 0.5)),
                 (u + w - r.uniform(0.3, j + 0.5), v + r.uniform(0.2, j)), (u + w - r.uniform(0.2, j), v + h * 0.6),
                 (u + w - r.uniform(0.6, j + 1), v + h - r.uniform(0.3, j)), (u + w * 0.45, v + h - r.uniform(0, j * 0.6)),
                 (u + r.uniform(0.6, j + 1), v + h - r.uniform(0.3, j)), (u + r.uniform(0.2, j), v + h * 0.5)]
            pts = [s.at(a, b) for a, b in q]
            c.path(pts, r.choice(STONES), r.uniform(0.6, 0.95))
            c.tint([s.at(a, b) for a, b in [(u + w * 0.2, v + h * 0.6), (u + w * 0.6, v + h * 0.65), (u + w * 0.5, v + h * 0.85),
                                            (u + w * 0.25, v + h * 0.85)]], "#e6dfd2", 0.35)
            c.ink(pts, closed=True, width=ink, amp=0.3, opacity=0.75)
            u += w
        v += h


def sten(c: Sheet, s: Surface, poly: list[Point], side: bool = False, color: str | None = None,
         dark: str | None = None) -> None:
    pts = s.path(poly)
    u0, u1, v0, v1 = _bounds(poly)
    c.patch_color(pts, "#c9c0ae" if not side else "#a49c90", blots=("#b9b0a0",), n=3)
    with c.clip(pts):
        stones(c, s, u0, u1, v0, v1, 15 if not side else 11)
        if c.f.wear > 0.5:
            for _ in range(3):
                a = c.rng.uniform(u0, u1)
                c.tint(s.rect(a, v0, c.rng.uniform(8, 20), c.rng.uniform(4, 12)), "mossgront", 0.35, amp=2)
    _finish(c, s, poly, side)


def gles(c: Sheet, s: Surface, poly: list[Point], side: bool = False, color: str | None = None,
         dark: str | None = None) -> None:
    """Plank med glipor: mörkret bakom syns mellan bräderna."""
    f, r = c.f, c.rng
    pts = s.path(poly)
    u0, u1, v0, v1 = _bounds(poly)
    c.wash(pts, "morker", wet=0.5, offset=0.4)
    with c.clip(pts):
        u = u0 - 1
        while u < u1:
            w = r.uniform(8, 13) * (0.65 if side else 1)
            gap = r.uniform(0.8, 2.4) if f.wear > 0.5 else 1.0
            top = v1 + 4
            bot = v0 + (r.uniform(-2, 5) if f.wear > 0.5 else 0)
            col_ = (dark or f.raw_dark) if side else (color or f.raw)
            q = s.path([(u, bot), (u + w, bot + r.uniform(-1, 1)), (u + w + r.uniform(-0.8, 0.8), top), (u + r.uniform(-0.8, 0.8), top)])
            c.path(q, "papper")
            c.path(q, col_, 0.88)
            c.tint(q, r.choice(["#b9ad92", "#77705f", "#a48f6c", "#c9c0aa"]), r.uniform(0.1, 0.35))
            c.ink(q, closed=True, width=0.8, amp=0.5, opacity=0.75)
            for _ in range(3):
                v = r.uniform(v0, v1)
                a = u + w * r.uniform(0.25, 0.8)
                c.ink(s.line((a, v), (a + r.uniform(-0.8, 0.8), v + r.uniform(6, 22))), width=0.4, amp=0.7, opacity=0.4)
            for v in (v0 + 7, v0 + (v1 - v0) * 0.72):
                x, y = s.at(u + w * 0.5, v)
                c.dot(x, y, 0.7, opacity=0.6)
            u += w + gap
    _finish(c, s, poly, side)


def puts(c: Sheet, s: Surface, poly: list[Point], side: bool = False, color: str | None = None,
         dark: str | None = None) -> None:
    """Kalkad vägg. På Torpet har putsen släppt här och var så att stenen syns."""
    f, r = c.f, c.rng
    pts = s.path(poly)
    u0, u1, v0, v1 = _bounds(poly)
    c.patch_color(pts, (dark or "#b9b2a4") if side else (color or "puts"), blots=("#d5c8ab", "#f7f2e6", "#cfc7b8"), n=6)
    with c.clip(pts):
        for _ in range(int((3 + (u1 - u0) / 45) * (0.3 + f.wear))):
            a, b = r.uniform(u0, u1 - 10), r.uniform(v0, v0 + (v1 - v0) * 0.8)
            w, h = r.uniform(12, 26), r.uniform(8, 16)
            hole = wobble(s.path([(a, b), (a + w * 0.6, b - 2), (a + w, b + h * 0.4), (a + w * 0.7, b + h), (a + 2, b + h * 0.8)],
                                 step=5), r, True, amp=2, step=5)
            if f.wear > 0.5 and r.random() < 0.7:
                c.path(hole, "#a89f90", 0.9)
                with c.clip(hole):
                    stones(c, s, a - 4, a + w + 4, b - 4, b + h + 4, 9, ink=0.6)
                c.ink(hole, closed=True, width=0.8, amp=0.4, opacity=0.7)
        for _ in range(int((u1 - u0) / 9)):
            x, y = r.uniform(u0, u1), r.uniform(v0, v1)
            c.ink(s.line((x, y), (x + r.uniform(2, 8), y + r.uniform(-1.5, 1.5))), width=0.45, amp=0.8, opacity=0.28)
        if f.wear > 0.5:
            a = r.uniform(u0 + 10, u1 - 10)
            c.ink(s.path([(a, v1), (a + 4, v1 - 10), (a - 1, v1 - 19), (a + 3, v1 - 30)], False, 5), width=0.7, opacity=0.5)
    _finish(c, s, poly, side)


WALLS = {"panel": panel, "timmer": timmer, "sten": sten, "gles": gles, "puts": puts}
