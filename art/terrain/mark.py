"""
Markens akvarelltexturer. Varje bild är fyra rutor bred och går kant i kant. De innehåller bara
pigment och små penseldrag; tuvor, blommor och stenar strös ut av vyn så att inget upprepas.
Formerna, alltså var skogen slutar och sjön börjar, ritas av game/Shaders/mark.gdshader med hjälp
av mark_brus.
"""
from __future__ import annotations

import random

from terrain.rit import Blot, Canvas, blade, pigment, seamless, stroke  # noqa: F401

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
            "mark_grus": grus, "mark_sten": sten, "mark_brus": brus}


def build() -> dict[str, str]:
    return {name: draw() for name, draw in TEXTURES.items()}
