"""
Markens akvarelltexturer. Varje bild är fyra rutor bred och går kant i kant. De innehåller bara
pigment och små penseldrag; tuvor, blommor och stenar strös ut av vyn så att inget upprepas.
Formerna, alltså var skogen slutar och sjön börjar, ritas av game/Shaders/mark.gdshader med hjälp
av mark_brus.
"""
from __future__ import annotations

import math
import random

from svglib import smooth_path
from terrain.rit import LAV, MOSSA, Blot, Canvas, blade, flat, group_wash, pigment, seamless, stroke  # noqa: F401

SIZE = 512


def strokes(seed: int, count: int, draw) -> str:
    """Penseldrag ovanpå pigmentet. Det som korsar kanten ritas om på andra sidan."""
    c = Canvas(SIZE, SIZE, seed=seed, fx=0.6)
    with c.tiled(SIZE, SIZE):
        for _ in range(count):
            draw(c, c.rng.uniform(0, SIZE), c.rng.uniform(0, SIZE))
    return f'<defs>{"".join(c.defs)}</defs>' + "\n".join(c.body)


def _dab(colors, ln, width, opacity, lean=0.25):
    """Små upprätta drag, som gräs på håll."""
    def draw(c, x, y):
        n = c.rng.randint(2, 4)
        for i in range(n):
            blade(c, x + (i - n / 2) * c.rng.uniform(2, 4), y + c.rng.uniform(-1.5, 1.5), c.rng.uniform(*ln),
                  c.rng.uniform(-lean, lean) * 10, width, c.rng.choice(colors), c.rng.uniform(opacity * 0.6, opacity))
    return draw


def dash(colors, ln, width, opacity, tilt=0.0):
    def draw(c, x, y):
        n = c.rng.uniform(*ln)
        a = c.rng.uniform(-tilt, tilt)
        stroke(c, [(x, y), (x + n * 0.5, y - 1 + a * n * 0.5), (x + n, y + a * n)], width * c.rng.uniform(0.7, 1.3),
               c.rng.choice(colors), c.rng.uniform(opacity * 0.5, opacity))
    return draw


def gras() -> str:
    return seamless(SIZE, pigment("#a4b068", [
        Blot(0.006, 3, "#8c9f52", 0.55, cut=0.46, soft=2.6),
        Blot(0.008, 11, "#c3c283", 0.50, cut=0.50, soft=3.0),
        Blot(0.011, 23, "#84984d", 0.22, cut=0.52, soft=7, rim=True, octaves=4),
        Blot(0.030, 31, "#cfc583", 0.16, cut=0.50, soft=3),
    ], grain=0.12), strokes(101, 420, _dab(["#7d9149", "#8a9c50", "#6f8443"], (4, 9), 1.4, 0.38)))


def ang() -> str:
    """Ängen: högre gräs, gulare och frodigare än gläntan."""
    return seamless(SIZE, pigment("#a9ad5c", [
        Blot(0.007, 43, "#84964a", 0.6, cut=0.46, soft=2.6),
        Blot(0.009, 47, "#cdbf72", 0.55, cut=0.50, soft=3.0),
        Blot(0.013, 53, "#758a43", 0.22, cut=0.53, soft=7, rim=True, octaves=4),
    ], grain=0.12), strokes(102, 1100, _dab(["#73883f", "#879a48", "#c2b566", "#5f7639"], (8, 17), 1.6, 0.5)))


def skog() -> str:
    """Skogsbotten: mossa, barr och skugga."""
    return seamless(SIZE, pigment("#6c7443", [
        Blot(0.006, 61, "#4c5831", 0.75, cut=0.46, soft=2.8),
        Blot(0.009, 67, "#8a7447", 0.65, cut=0.50, soft=3.2),
        Blot(0.014, 71, "#8b9a4f", 0.32, cut=0.55, soft=7, rim=True, octaves=4),
        Blot(0.035, 73, "#3f4a2d", 0.25, cut=0.50, soft=3),
    ], grain=0.2), strokes(103, 520, dash(["#a58a55", "#5b4a30", "#94804c", "#414b2b"], (4, 9), 0.9, 0.55, tilt=0.9)))


def myr() -> str:
    return seamless(SIZE, pigment("#8c8450", [
        Blot(0.007, 83, "#66663a", 0.7, cut=0.46, soft=2.8, stretch=1.7),
        Blot(0.009, 89, "#a47c48", 0.6, cut=0.50, soft=3.2, stretch=1.7),
        Blot(0.016, 97, "#a3a45c", 0.30, cut=0.54, soft=7, rim=True, stretch=1.6, octaves=4),
    ], grain=0.18), strokes(104, 620, _dab(["#5f5d31", "#a88d4c", "#7a7a3e", "#c0a65f"], (6, 14), 1.3, 0.55)))


def vatten() -> str:
    return seamless(SIZE, pigment("#7c9fb1", [
        Blot(0.006, 107, "#587f96", 0.65, cut=0.46, soft=2.6, stretch=2.0),
        Blot(0.009, 109, "#a6c1ca", 0.45, cut=0.51, soft=3.2, stretch=2.4),
        Blot(0.014, 113, "#6e989c", 0.28, cut=0.53, soft=7, rim=True, stretch=2.4, octaves=4),
    ], grain=0.10), strokes(105, 90, dash(["#c9dade", "#e3ebe6", "#54788c", "#4d7186"], (14, 38), 1.5, 0.55)))


def grus() -> str:
    """Landsvägen: ljust grus med hjulspår (spåren ritas av shadern)."""
    c = Canvas(SIZE, SIZE, seed=106, fx=0.6)
    with c.tiled(SIZE, SIZE):
        for _ in range(420):
            c.dot(c.rng.uniform(0, SIZE), c.rng.uniform(0, SIZE), c.rng.uniform(0.7, 1.9),
                  color=c.rng.choice(["#8d8271", "#a89a82", "#e6d9ba", "#75664f"]), opacity=c.rng.uniform(0.35, 0.75))
    return seamless(SIZE, pigment("#c9b48b", [
        Blot(0.008, 127, "#b1946a", 0.5, cut=0.47, soft=2.8),
        Blot(0.012, 131, "#dfd0aa", 0.5, cut=0.50, soft=3.2),
    ], grain=0.2), f'<defs>{"".join(c.defs)}</defs>' + "\n".join(c.body))


def sten() -> str:
    """Stenig mark: mager lavgrå mark mellan stenarna."""
    return seamless(SIZE, pigment("#a4a07c", [
        Blot(0.008, 137, "#848759", 0.6, cut=0.47, soft=2.8),
        Blot(0.012, 139, "#c0bba4", 0.5, cut=0.50, soft=3.4),
        Blot(0.020, 149, "#8f8b7c", 0.30, cut=0.55, soft=7, rim=True, octaves=4),
    ], grain=0.22), strokes(107, 260, _dab(["#7d8350", "#8c8757", "#6d6d4b"], (4, 8), 1.2, 0.5)))


def _hallar(rng: random.Random, count: int, size: float, stretch: float) -> list[tuple[tuple[float, float], list[tuple[float, float]]]]:
    """
    Delar ytan i oregelbundna hällar: varje punkt hör till den närmaste av count slumpade mittpunkter, och ytan
    upprepas åt alla håll så att hällarna går kant i kant. stretch över 1 gör dem bredare än höga.
    """
    seeds = [(rng.uniform(0, size), rng.uniform(0, size) * stretch) for _ in range(count)]
    out = []
    for i, p in enumerate(seeds):
        big = size * 2
        poly = [(p[0] - big, p[1] - big), (p[0] + big, p[1] - big), (p[0] + big, p[1] + big), (p[0] - big, p[1] + big)]
        for j, q0 in enumerate(seeds):
            for ox in (-size, 0, size):
                for oy in (-size * stretch, 0, size * stretch):
                    if j == i and ox == 0 and oy == 0:
                        continue
                    q = (q0[0] + ox, q0[1] + oy)
                    mx, my = (p[0] + q[0]) / 2, (p[1] + q[1]) / 2
                    nx, ny = q[0] - p[0], q[1] - p[1]
                    inside = [(x - mx) * nx + (y - my) * ny <= 0 for x, y in poly]
                    if all(inside):
                        continue
                    cut = []
                    for k in range(len(poly)):
                        a, b = poly[k], poly[(k + 1) % len(poly)]
                        if inside[k]:
                            cut.append(a)
                        if inside[k] != inside[(k + 1) % len(poly)]:
                            da = (a[0] - mx) * nx + (a[1] - my) * ny
                            db = (b[0] - mx) * nx + (b[1] - my) * ny
                            t = da / (da - db)
                            cut.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
                    poly = cut
        if len(poly) >= 3:
            out.append(((p[0], p[1] / stretch), [(x, y / stretch) for x, y in poly]))
    return out


def berg() -> str:
    """
    Berg i dagen: grå gnejs i stora, oregelbundna hällar med sprickor i tusch emellan. Varje häll har en ljus sida
    åt vänster och en mörk åt höger, ett par streck efter skiktningen och lite lav, och i skrevorna står mossa.
    Shadern lägger laveringen över, så att berget har samma ljus som marken omkring.
    """
    c = Canvas(SIZE, SIZE, seed=108, fx=0.6)
    r = c.rng
    tones = ["#a39f97", "#b1ada3", "#96928a", "#aaa69b", "#8f8b84", "#b8b4a8"]
    with c.tiled(SIZE, SIZE):
        for (cx, cy), cell in _hallar(r, 15, SIZE, 1.45):
            gap = r.uniform(3.0, 6.0)
            pts = []
            for x, y in cell:
                d = math.hypot(x - cx, y - cy) or 1
                k = max(0.0, d - gap * r.uniform(0.8, 1.6)) / d
                pts.append((cx + (x - cx) * k, cy + (y - cy) * k))
            w = max(x for x, _ in pts) - min(x for x, _ in pts)
            h = max(y for _, y in pts) - min(y for _, y in pts)
            tone = r.choice(tones)
            flat(c, pts, tone)
            # Allt på hällen klipps till den, så att laveringarna inte rinner ut i skrevorna.
            cid = c._id("hall")
            c.defs.append(f'<clipPath id="{cid}"><path d="{smooth_path(pts, True)}"/></clipPath>')
            c.raw(f'<g clip-path="url(#{cid})">')
            # Ljuset kommer från vänster: en ljus sida uppe till vänster, en mörk till höger, och en kant emellan.
            ridge = r.uniform(0.02, 0.20)
            dark = [(cx + w * ridge, cy - h), (cx + w, cy - h), (cx + w, cy + h), (cx + w * (ridge + r.uniform(0.05, 0.2)), cy + h)]
            light = [(cx - w, cy - h), (cx + w * ridge, cy - h), (cx + w * (ridge - 0.12), cy - h * r.uniform(0.05, 0.25)), (cx - w, cy - h * r.uniform(-0.1, 0.15))]
            group_wash(c, [(pts, tone, 0.9), (dark, "#6c6862", r.uniform(0.40, 0.62)), (light, "#d6d2c5", r.uniform(0.40, 0.62))], wet=0.5, grain=1.5, amp=0.9)
            stroke(c, [(cx + w * ridge, cy - h * 0.5), (cx + w * (ridge + 0.03), cy), (cx + w * (ridge + 0.08), cy + h * 0.5)], 0.8, "#4c463f", 0.4)
            lean = r.uniform(-0.22, 0.12)
            for _ in range(r.randint(2, 4)):            # skiktningen
                t, a, b2 = r.uniform(-0.3, 0.3), r.uniform(-0.38, -0.05), r.uniform(0.05, 0.38)
                stroke(c, [(cx + w * a, cy + h * t + lean * w * a), (cx + w * (a + b2) / 2, cy + h * t + r.uniform(-2, 2)),
                           (cx + w * b2, cy + h * t + lean * w * b2)], r.uniform(0.6, 1.0), "#4c463f", r.uniform(0.35, 0.6))
            if r.random() < 0.6:                        # en spricka tvärs över
                t = r.uniform(-0.25, 0.0)
                stroke(c, [(cx + w * t, cy - h * 0.34), (cx + w * (t + r.uniform(-0.08, 0.08)), cy), (cx + w * (t + r.uniform(-0.14, 0.14)), cy + h * 0.32)],
                       r.uniform(0.8, 1.4), "#3f3a34", 0.6)
            if r.random() < 0.5:                        # mossa i en sänka på hällen
                mx, my = cx + w * r.uniform(-0.3, 0.1), cy + h * r.uniform(-0.3, 0.2)
                cap = [(mx, my), (mx + r.uniform(16, 34), my - r.uniform(1, 5)), (mx + r.uniform(20, 38), my + r.uniform(6, 11)), (mx + r.uniform(4, 12), my + r.uniform(7, 12))]
                group_wash(c, [(cap, MOSSA, 0.7)], wet=0.9, grain=1.4, amp=1.6)
            for _ in range(r.randint(3, 7)):
                c.dot(cx + w * r.uniform(-0.35, 0.35), cy + h * r.uniform(-0.3, 0.3), r.uniform(0.9, 2.2), color=LAV, opacity=0.5)
            c.raw("</g>")
            c.ink(pts, closed=True, width=r.uniform(1.3, 1.9), opacity=0.85, amp=0.8)
    # Skrevorna mellan hällarna är mörka, med jord och mossa i botten.
    return seamless(SIZE, pigment("#575149", [
        Blot(0.010, 151, "#3f3a33", 0.6, cut=0.48, soft=3.0),
        Blot(0.016, 157, "#5f6638", 0.5, cut=0.54, soft=4.0),
    ], grain=0.2), f'<defs>{"".join(c.defs)}</defs>' + "\n".join(c.body))


def brus() -> str:
    """
    Formbruset: tre oberoende brus i rött, grönt och blått. Rött och grönt vickar på gränserna,
    blått river upp kanterna. Vyn räknar med samma bild (se MarkField.cs).
    """
    body = """<feTurbulence type="fractalNoise" baseFrequency="0.0156" numOctaves="2" seed="211" result="a"/>
<feColorMatrix in="a" type="matrix" values="1.9 0 0 0 -0.45  0 1.9 0 0 -0.45  0 0 0 0 0  0 0 0 0 1" result="rg"/>
<feTurbulence type="fractalNoise" baseFrequency="0.0469" numOctaves="4" seed="223" result="b"/>
<feColorMatrix in="b" type="matrix" values="0 0 0 0 0  0 0 0 0 0  1.9 0 0 0 -0.45  0 0 0 0 1" result="bb"/>
<feComposite in="rg" in2="bb" operator="arithmetic" k2="1" k3="1"/>"""
    return seamless(SIZE, body)


TEXTURES = {"mark_gras": gras, "mark_ang": ang, "mark_skog": skog, "mark_myr": myr, "mark_vatten": vatten,
            "mark_grus": grus, "mark_sten": sten, "mark_berg": berg, "mark_brus": brus}


def build() -> dict[str, str]:
    return {name: draw() for name, draw in TEXTURES.items()}
