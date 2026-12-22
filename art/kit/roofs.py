"""
Tak. Varje funktion målar ett takfall på en Surface: u längs nocken, v från takfoten (0) till nocken (h).
`side` är True för fallet som ligger i skugga.

    tegel   lertegel, lappat på Torpet, jämnt skiffergrått på Storgården om man inte säger annat
    span    spån i skift
    brader  bräder längs fallet
    plat    falsad plåt; rostig på Torpet
    halm    halmtak med tjock takfot
    torv    grästak på näver, med mullås
    papp    takpapp med läkt
"""
from __future__ import annotations

import math

from svglib import ellipse_points, wobble

from kit.sheet import Sheet, Surface


def _finish(c: Sheet, s: Surface, side: bool, width: float = 1.6, moss: bool = True) -> None:
    pts = s.full()
    r = c.rng
    with c.clip(pts):
        if side:
            c.shade(pts, opacity=0.36, blur=2)
        else:
            c.shade(s.rect(0, 0, s.w, s.h * 0.16), opacity=0.16, blur=4)
        if moss and c.f.wear > 0.5:
            for _ in range(int(s.w / 26)):
                u = r.uniform(0, s.w)
                v = abs(r.gauss(0, s.h * 0.16))
                c.wash([s.at(u + dx, v + dy) for dx, dy in ellipse_points(0, 0, r.uniform(4, 11), r.uniform(2, 4), n=9)],
                       r.choice(["mossgront", "#8a9648", "mossgront_mork"]), opacity=0.85, wet=0.8, grain=1.3, solid=False)
    c.ink(pts, closed=True, width=width, amp=0.7)


def tegel(c: Sheet, s: Surface, side: bool = False, color: str | None = None) -> None:
    f, r = c.f, c.rng
    orange = color is None and f.wear > 0.5
    base = color or ("tegel" if orange else "skiffer")
    light, dark = ("tegel_ljus", "tegel_mork") if orange else ("skiffer_ljus", "#565e63")
    pts = s.full()
    c.patch_color(pts, base, blots=(light, dark, "#a9542f" if orange else "#7f898c"), n=6, strength=0.35)
    rows = max(4, round(s.h / 8.5))
    rh = s.h / rows
    cols = max(4, round(s.w / 8.0))
    tw = s.w / cols
    with c.clip(pts):
        for j in range(rows):
            v = s.h - (j + 1) * rh
            shift = r.uniform(-1.0, 1.0) * f.wear
            for i in range(-1, cols + 1):
                u = i * tw + shift
                k = r.random()
                if k < 0.42:
                    c.path([s.at(u + a, v + b) for a, b in ((0.5, 0), (tw * 0.5, -1.2), (tw - 0.5, 0), (tw - 0.5, rh), (0.5, rh))],
                           light if k < 0.18 else dark if k < 0.34 else ("#e0b089" if orange else "#8f9a9c"), r.uniform(0.25, 0.6))
            # Pannornas nederkant: en vågig linje
            wave = []
            for i in range(cols * 4 + 1):
                a = i / 4 * tw
                wave.append(s.at(a + shift, v + 1.5 * math.cos(i / 4 * math.tau)))
            c.ink(wave, width=r.uniform(0.9, 1.3), amp=0.25, opacity=0.75, taper=False)
            for i in range(cols + 1):
                if r.random() < 0.75:
                    u = i * tw + shift
                    c.ink([s.at(u, v + 1), s.at(u, v + rh * r.uniform(0.55, 0.95))], width=0.6, amp=0.2, opacity=0.5)
        if f.wear > 0.5:
            # Någon panna har glidit
            for _ in range(max(1, int(s.w * s.h / 11000))):
                u, v = r.uniform(tw, s.w - 2 * tw), r.uniform(rh, s.h - 2 * rh)
                c.path([s.at(a, b) for a, b in ((u, v + rh), (u + tw, v + rh), (u + tw, v), (u, v))], "morker", 0.7)
                d = r.uniform(1.5, 4)
                q = [s.at(a, b) for a, b in ((u + 1, v + rh - d), (u + tw + 2, v + rh - d - 1), (u + tw + 1, v - d - 1), (u, v - d))]
                c.fill(q, light, width=0.9)
    _finish(c, s, side)


def span(c: Sheet, s: Surface, side: bool = False, color: str | None = None) -> None:
    f, r = c.f, c.rng
    base = color or (f.raw_dark if side else f.raw)
    pts = s.full()
    c.patch_color(pts, base, blots=("#a99c82", "#6d675a", "#b8af9c"), n=6, strength=0.35)
    rows = max(4, round(s.h / 9))
    rh = s.h / rows
    with c.clip(pts):
        for j in range(rows):
            v = s.h - (j + 1) * rh
            u = -r.uniform(0, 6)
            edge = []
            while u < s.w:
                w = r.uniform(4.5, 9.5)
                drop = r.uniform(-1.6, 1.4) * (0.4 + 0.6 * f.wear)
                k = r.random()
                if k < 0.6:
                    c.path([s.at(a, b) for a, b in ((u, v + drop), (u + w, v + drop), (u + w, v + rh + 1), (u, v + rh + 1))],
                           ("#c5baa2", "#5f594d", "#a08a68", "#d3ccbb")[int(k * 6.6)], r.uniform(0.18, 0.45))
                edge += [s.at(u, v + drop), s.at(u + w - 0.6, v + drop)]
                c.ink([s.at(u, v + drop), s.at(u + r.uniform(-0.5, 0.5), v + rh)], width=0.65, amp=0.25, opacity=0.6)
                u += w
            c.ink(edge, width=r.uniform(0.9, 1.3), amp=0.2, opacity=0.75, taper=False)
    _finish(c, s, side)


def brader(c: Sheet, s: Surface, side: bool = False, color: str | None = None) -> None:
    f, r = c.f, c.rng
    pts = s.full()
    c.patch_color(pts, color or (f.raw_dark if side else f.raw), blots=("#a99c82", "#6d675a"), n=5, strength=0.3)
    with c.clip(pts):
        u = 0.0
        while u < s.w:
            w = r.uniform(7, 12)
            k = r.random()
            c.tint(s.rect(u, -2, w, s.h + 4), ("#c5baa2", "#5f594d", "#a08a68", "#d3ccbb")[int(k * 4)], r.uniform(0.08, 0.32))
            c.ink(s.line((u, 0), (u + r.uniform(-1, 1), s.h)), width=0.9, amp=0.5, opacity=0.7)
            for _ in range(2):
                v = r.uniform(0, s.h * 0.8)
                a = u + w * r.uniform(0.3, 0.8)
                c.ink(s.line((a, v), (a, v + r.uniform(6, 18))), width=0.4, amp=0.6, opacity=0.4)
            if r.random() < 0.25:
                v = r.uniform(s.h * 0.2, s.h * 0.8)
                c.ink(s.line((u, v), (u + w, v)), width=0.8, opacity=0.6)
            u += w
    _finish(c, s, side)


def plat(c: Sheet, s: Surface, side: bool = False, color: str | None = None) -> None:
    f, r = c.f, c.rng
    pts = s.full()
    c.patch_color(pts, color or "plat", blots=("#c9d0cc", "#8a9390", "#b4bcb9"), n=6, strength=0.4)
    n = max(2, round(s.w / 19))
    w = s.w / n
    with c.clip(pts):
        for i in range(n):
            u = i * w
            if r.random() < 0.5:
                c.tint(s.rect(u, 0, w, s.h), r.choice(["#dfe5e2", "#87918f"]), r.uniform(0.15, 0.35))
            c.tint(s.rect(u + w * 0.2, 0, w * 0.16, s.h), "#f1f4f1", 0.35)
            c.ink(s.line((u, 0), (u, s.h)), width=1.2, amp=0.4, opacity=0.8, taper=False)
            c.ink(s.line((u + 2, 0), (u + 2, s.h)), width=0.5, amp=0.4, opacity=0.45)
            v = s.h * r.uniform(0.35, 0.65)
            c.ink(s.line((u, v), (u + w, v)), width=0.7, amp=0.3, opacity=0.55)
            if f.wear > 0.5:
                for _ in range(2):
                    a, b = u + r.uniform(1, w - 5), r.uniform(0, s.h * 0.7)
                    hh = r.uniform(10, 30)
                    c.wash(s.path([(a, b + hh), (a + 4, b + hh), (a + 6, b + 2), (a - 1, b)], step=6), "rost",
                           opacity=r.uniform(0.45, 0.85), wet=0.7, grain=1.4, solid=False)
    _finish(c, s, side, moss=False)


def halm(c: Sheet, s: Surface, side: bool = False, color: str | None = None) -> None:
    f, r = c.f, c.rng
    pts = s.full()
    # Tjock takfot som sticker ner och är lite fransig
    eave = [s.at(u, 0) for u in _steps(0, s.w, 7)]
    fringe = [(x, y + 7 + r.uniform(-1.5, 2)) for x, y in eave]
    band = eave + fringe[::-1]
    c.wash(band, "halm_gra", wet=0.6, offset=0.4)
    c.shade(band, opacity=0.45, blur=1)
    for (x, y), (x2, y2) in zip(eave, fringe):
        for _ in range(3):
            d = r.uniform(-3, 3)
            c.ink([(x + d, y), (x2 + d + r.uniform(-1, 1), y2 + r.uniform(-1, 1.5))], width=0.6, amp=0.2, opacity=0.6)
    c.ink(fringe, width=1.3, amp=0.8)
    c.patch_color(pts, color or "halmgult", blots=("halm_gra", "halmgult_ljus", "#a88b52", "#c4a65c"), n=9, strength=0.5)
    with c.clip(pts):
        rows = max(3, round(s.h / 13))
        rh = s.h / rows
        for j in range(rows):
            v = j * rh
            c.shade(s.rect(-3, v - 1, s.w + 6, rh * 0.32), opacity=0.26, blur=1.8)
        for _ in range(int(s.w * s.h / 34)):
            u, v = r.uniform(-4, s.w + 4), r.uniform(-4, s.h)
            ln = r.uniform(6, 15)
            c.ink([s.at(u, v), s.at(u + r.uniform(-2, 2), v + ln)], width=r.uniform(0.4, 0.8), amp=0.3,
                  color=r.choice(["blck", "blck_ljus", "#8a6d38", "#f0dfa4"]), opacity=r.uniform(0.3, 0.6))
    _finish(c, s, side)


def torv(c: Sheet, s: Surface, side: bool = False, color: str | None = None) -> None:
    f, r = c.f, c.rng
    pts = s.full()
    c.patch_color(pts, color or ("ang_mork" if side else "#8fa152"), blots=("ang_ljus", "mossgront", "#a98d4c", "ang_mork"), n=9, strength=0.5)
    with c.clip(pts):
        for _ in range(int(s.w * s.h / 60)):
            x, y = s.at(r.uniform(0, s.w), r.uniform(0, s.h))
            for d in (-2, 0, 2.2):
                c.ink([(x + d * 0.3, y), (x + d, y - r.uniform(3, 7))], width=0.6, amp=0.2,
                      color=r.choice(["mossgront_mork", "blck", "mossgront"]), opacity=0.55)
        if not side:
            for _ in range(int(s.w / 16)):
                x, y = s.at(r.uniform(4, s.w - 4), r.uniform(4, s.h - 4))
                c.dot(x, y, 1.5, color=r.choice(["prastkrage", "smorblomma", "klover"]))
    _finish(c, s, side, moss=False)
    # Grästuvor över nocken och mullåsen vid takfoten
    for u in _steps(4, s.w - 4, 9):
        x, y = s.at(u, s.h)
        for d in (-3, 0, 3):
            c.ink([(x + d * 0.4, y + 1), (x + d + r.uniform(-1, 1), y - r.uniform(4, 9))], width=0.8, amp=0.2, color="mossgront_mork")
    birch = [s.at(u, -1) for u in _steps(0, s.w, 10)]
    q = birch + [(x, y + 6) for x, y in birch[::-1]]
    c.fill(q, "bjorkvitt", width=1.1)
    for u in _steps(3, s.w - 3, 7):
        x, y = s.at(u, -1)
        c.ink([(x, y + r.uniform(1, 3)), (x + r.uniform(1, 4), y + r.uniform(1, 4))], width=0.8, amp=0.1, opacity=0.8)


def papp(c: Sheet, s: Surface, side: bool = False, color: str | None = None) -> None:
    r = c.rng
    pts = s.full()
    c.patch_color(pts, color or "takpapp", blots=("#6a6460", "#3c3835", "#78706a"), n=6, strength=0.4)
    with c.clip(pts):
        n = max(2, round(s.w / 24))
        for i in range(n + 1):
            u = i * s.w / n
            q = s.rect(u - 1.4, 0, 2.8, s.h)
            c.path(q, "#8f857a", 0.8)
            c.ink(q, closed=True, width=0.6, amp=0.3, opacity=0.7)
        for _ in range(6):
            u, v = r.uniform(0, s.w), r.uniform(0, s.h)
            c.ink(s.line((u, v), (u + r.uniform(6, 16), v + r.uniform(-2, 2))), width=0.5, opacity=0.5)
    _finish(c, s, side)


def _steps(a: float, b: float, step: float) -> list[float]:
    n = max(1, int((b - a) / step))
    return [a + (b - a) * i / n for i in range(n + 1)]


ROOFS = {"tegel": tegel, "span": span, "brader": brader, "plat": plat, "halm": halm, "torv": torv, "papp": papp}

RIDGE = {"tegel": ("tegel_mork", "#5d666b"), "span": ("gratt_tra_mork", "#8b867b"), "brader": ("gratt_tra", "#a39d90"),
         "plat": ("#8a8f8a", "#8d9795"), "halm": ("halm_gra", "halm_gra"), "torv": ("mossgront", "mossgront"),
         "papp": ("takpapp", "takpapp")}
