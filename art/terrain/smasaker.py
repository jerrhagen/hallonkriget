"""
Småsaker som vyn strör ut efter rutans koordinat: tuvor, blommor, stenar, svampar, ris, vass, bråte.
Det mesta ligger platt på marken. Det som är högt nog att skymma någon (block_N, skrothog_N, karra,
vass_N) sorteras av vyn mot folk och hus.
"""
from __future__ import annotations

import math

from svglib import rect_points, rotate, smooth_path
from terrain import ang
from terrain.rit import (BARK, BARK_LJUS, BARK_MORK, GRAN, GRAN_MELLAN, LAV, MOSSA, MOSSA_MORK, SNITT, STRA, Canvas, Sheet, blade,
                         ellipse_points, flat, group_wash, leaf, shadow, stroke, tuft)

GRAS = ["#7d9149", "#6f8443", "#8a9c50", "#5f7639"]
GRAS_GUL = ["#8a9c50", "#b0a95a", "#c2b566", "#73883f"]
GRANIT = "#a29c93"
ROST = "#9a5a36"
PLAT = "#8b9092"


# --- Stenar ---------------------------------------------------------------


def sten(c: Canvas, x: float, y: float, rx: float, ry: float, moss: float = 0.0, tone: str = GRANIT, ink: float = 1.2) -> None:
    """En gråsten: kantig rundning, ljus ovansida, mörk högersida, lite lav."""
    r = c.rng
    n = 9
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n + r.uniform(-0.16, 0.16)
        k = r.uniform(0.86, 1.08)
        py = math.sin(a) * ry * k
        pts.append((x + math.cos(a) * rx * k, y + (py if py < 0 else py * 0.72)))
    flat(c, pts, tone)
    dark = [(x + rx * 0.15, y + ry * 0.75), (x + rx * 0.35, y - ry * 0.1), (x + rx * 0.95, y - ry * 0.35), (x + rx * 1.0, y + ry * 0.3), (x + rx * 0.6, y + ry * 0.75)]
    light = [(x - rx * 0.8, y - ry * 0.25), (x - rx * 0.35, y - ry * 0.85), (x + rx * 0.35, y - ry * 0.8), (x + rx * 0.2, y - ry * 0.35), (x - rx * 0.4, y - ry * 0.05)]
    group_wash(c, [(pts, tone, 0.9), (dark, "#6f6a64", 0.7), (light, "#cfcabd", 0.75)], wet=0.45, grain=1.4, amp=0.4)
    if moss:
        cap = [(x - rx * 0.9, y - ry * 0.2), (x - rx * 0.6, y - ry * 0.8), (x + rx * 0.1, y - ry * 1.0), (x + rx * 0.5 * moss, y - ry * 0.75), (x, y - ry * 0.45), (x - rx * 0.45, y - ry * 0.1 + ry * 0.4 * moss)]
        flat(c, cap, MOSSA_MORK, 0.7)
        group_wash(c, [(cap, MOSSA, 1.0)], wet=0.9, grain=1.4, amp=1.2)
    if rx > 9:
        for _ in range(3):
            c.dot(x + r.uniform(-0.5, 0.6) * rx, y + r.uniform(-0.4, 0.4) * ry, r.uniform(1.0, 2.2), color=LAV, opacity=0.6)
        stroke(c, [(x + rx * 0.05, y - ry * 0.5), (x + rx * 0.25, y - ry * 0.05), (x + rx * 0.15, y + ry * 0.4)], 0.7, "#4c463f", 0.6)
    c.ink(pts, closed=True, width=ink, opacity=0.82, amp=0.4)


def _block(c: Canvas, w: float, h: float, x: float, foot: float, v: int) -> None:
    """Ett flyttblock, högt nog att gå bakom."""
    r = c.rng
    shapes = [
        [(-.5, -.02), (-.52, -.38), (-.34, -.78), (-.02, -.98), (.26, -.86), (.46, -.50), (.52, -.10), (.36, .04), (-.2, .05)],
        [(-.5, .0), (-.46, -.5), (-.20, -.72), (.08, -.70), (.30, -1.0), (.50, -.55), (.48, -.04), (.1, .06), (-.3, .05)],
        [(-.52, .0), (-.44, -.62), (-.12, -.92), (.34, -.66), (.52, -.22), (.44, .03), (0, .06)],
    ]
    pts = [(x + a * w, foot + b * h) for a, b in shapes[v % 3]]
    flat(c, pts, GRANIT)
    ridge = (x + w * 0.10, foot - h * 0.55)
    cid = c._id("block")
    c.defs.append(f'<clipPath id="{cid}"><path d="{smooth_path(pts, True)}"/></clipPath>')
    c.raw(f'<g clip-path="url(#{cid})">')
    right = [ridge, (x + w * 0.42, foot - h * 0.62), (x + w * 0.5, foot - h * 0.08), (x + w * 0.2, foot + h * 0.03), (x + w * 0.02, foot - h * 0.1)]
    topp = [(x - w * 0.42, foot - h * 0.5), (x - w * 0.24, foot - h * 0.8), (x + w * 0.06, foot - h * 0.92), ridge, (x - w * 0.2, foot - h * 0.42)]
    group_wash(c, [(pts, "#a8a196", 0.95), (right, "#77716a", 0.8), (topp, "#d2ccbe", 0.75)], wet=0.8, grain=1.5, amp=1.0)
    cap = [(x - w * 0.44, foot - h * 0.42), (x - w * 0.3, foot - h * 0.78), (x - w * 0.02, foot - h * 0.98), (x + w * 0.22, foot - h * 0.86), (x + w * 0.05, foot - h * 0.68),
           (x - w * 0.12, foot - h * 0.66), (x - w * 0.22, foot - h * 0.38), (x - w * 0.36, foot - h * 0.24)]
    flat(c, cap, MOSSA_MORK, 0.75)
    group_wash(c, [(cap, MOSSA, 1.0), (ellipse_points(x - w * .2, foot - h * .74, w * .1, h * .06, n=9), "#a3ad5e", 0.9)], wet=1.1, grain=1.5, amp=1.6)
    for _ in range(6):
        c.dot(x + r.uniform(-0.3, 0.42) * w, foot - h * r.uniform(0.1, 0.6), r.uniform(1.4, 3.2), color=LAV, opacity=0.55)
    c.hatch(right, spacing=3.6, angle=-0.9, width=0.7, opacity=0.28)
    c.raw("</g>")
    stroke(c, [(x + w * 0.10, foot - h * 0.86), ridge, (x + w * 0.03, foot - h * 0.08)], 0.9, "#4c463f", 0.6)
    stroke(c, [ridge, (x + w * 0.3, foot - h * 0.42)], 0.8, "#4c463f", 0.5)
    c.ink(pts, closed=True, width=1.6, opacity=0.86, amp=0.7)
    for k in range(6):
        tuft(c, x + (k / 5 - 0.5) * w * 1.02, foot + r.uniform(2, 5), r.uniform(9, 14), GRAS, n=6)


# --- Växter ---------------------------------------------------------------


def _blommor(c: Canvas, x: float, y: float, kind: str, n: int, spread: float) -> None:
    draw = {"prastkrage": ang._prastkrage, "smorblomma": ang._smorblomma, "blaklocka": ang._blaklocka, "klover": ang._klover}
    spots = sorted([(x + c.rng.uniform(-spread, spread), y + c.rng.uniform(-spread * 0.55, spread * 0.5)) for _ in range(n)], key=lambda p: p[1])
    tuft(c, x, y + 10, 11, GRAS, n=6)
    for px, py in spots:
        if kind in draw:
            draw[kind](c, px, py)
        elif kind == "hundkex":
            stroke(c, [(px, py + 18), (px + 1, py + 6), (px + 2, py)], 0.9, "#5f7639", 0.9)
            for k in range(-2, 3):
                stroke(c, [(px + 1, py + 6), (px + k * 4 + 1, py - 1 + abs(k))], 0.6, "#5f7639", 0.8, amp=0.2)
                for _ in range(5):
                    c.dot(px + k * 4 + 1 + c.rng.uniform(-2.2, 2.2), py - 2 + abs(k) + c.rng.uniform(-1.3, 1.3), 0.95, color="#fbf6ea", opacity=0.95)
        elif kind == "lupin":
            blade(c, px, py + 14, 14, 1, 1.4, "#5f7639", 0.95)
            for k in range(8):
                c.dot(px + c.rng.uniform(-1.8, 1.8) * (1 - k / 11), py + 5 - k * 2.0, 1.7 * (1 - k / 14), color=c.rng.choice(["#7d86c4", "#9a7fbd", "#6a6fb0"]), opacity=0.95)
        elif kind == "vallmo":
            stroke(c, [(px, py + 11), (px + 1, py + 2)], 0.7, "#5f7639", 0.9)
            for a in (0.4, 2.0, 3.6, 5.2):
                flat(c, ellipse_points(px + math.cos(a) * 1.7, py + math.sin(a) * 1.3, 2.1, 1.7, n=8), "#c8452f", 0.95)
            c.dot(px, py, 0.9, color="#2b2119", opacity=0.9)


def _braken(c: Canvas, x: float, y: float, size: float) -> None:
    for k in range(6):
        a = -math.pi / 2 + (k - 2.5) * 0.46 + c.rng.uniform(-0.1, 0.1)
        ln = size * c.rng.uniform(0.8, 1.05)
        tip = (x + math.cos(a) * ln, y + math.sin(a) * ln * 0.72)
        bow = (x + math.cos(a) * ln * 0.5, y + math.sin(a) * ln * 0.72 * 0.62 - 3)
        color = c.rng.choice(["#6f8a42", "#5b7538", "#87994e"])
        stroke(c, [(x, y), bow, tip], 1.0, "#4e5f2e", 0.9)
        for j in range(1, 9):
            t = j / 9
            px = (1 - t) ** 2 * x + 2 * t * (1 - t) * bow[0] + t * t * tip[0]
            py = (1 - t) ** 2 * y + 2 * t * (1 - t) * bow[1] + t * t * tip[1]
            for s in (-1, 1):
                b = (px + math.cos(a + s * 1.1) * ln * 0.24 * (1.1 - t), py + math.sin(a + s * 1.1) * ln * 0.20 * (1.1 - t))
                flat(c, leaf((px, py), b, 2.6 * (1.2 - t), 0.4), color, 0.95)


def _ris(c: Canvas, x: float, y: float, w: float, berry: str) -> None:
    """Blåbärs- och lingonris."""
    r = c.rng
    c.glaze(ellipse_points(x, y - 3, w * 0.5, w * 0.2, n=12), "#3f4f28", opacity=0.55, blur=2.5)
    for _ in range(int(w * 1.1)):
        px, py = x + r.uniform(-0.5, 0.5) * w, y - r.uniform(0, 0.42) * w * 0.7
        a = -math.pi / 2 + r.uniform(-1.1, 1.1)
        flat(c, leaf((px, py), (px + math.cos(a) * 5, py + math.sin(a) * 4.5), 2.9), r.choice(["#6d8a3c", "#567033", "#8aa04e", "#4b612f"]), 0.95)
    for _ in range(int(w / 7)):
        c.dot(x + r.uniform(-0.42, 0.42) * w, y - r.uniform(0.02, 0.26) * w, 1.5, color=berry, opacity=0.95)


def _svamp(c: Canvas, x: float, y: float, kind: str, s: float = 1.0) -> None:
    stem = [(x - 2.0 * s, y), (x - 1.5 * s, y - 7 * s), (x + 1.5 * s, y - 7 * s), (x + 2.3 * s, y)]
    if kind == "kantarell":
        pts = [(x - 1.4 * s, y), (x - 2.2 * s, y - 4 * s), (x - 6 * s, y - 8 * s), (x - 2 * s, y - 9.5 * s), (x + 2 * s, y - 9 * s), (x + 6 * s, y - 8.5 * s), (x + 2.4 * s, y - 4 * s), (x + 1.6 * s, y)]
        flat(c, pts, "#e0a530")
        group_wash(c, [(pts, "#d99526", 0.8)], wet=0.3)
        for k in (-1, 0, 1):
            stroke(c, [(x + k * 1.2 * s, y - 2 * s), (x + k * 3 * s, y - 7.5 * s)], 0.5, "#a86a1c", 0.7, amp=0.1)
        c.ink(pts, closed=True, width=0.7, opacity=0.8, amp=0.2)
        return
    flat(c, stem, "#efe6d0")
    c.ink(stem, width=0.7, opacity=0.8, amp=0.2)
    top = {"flug": "#c1402c", "karljohan": "#8f5f36"}[kind]
    cap = [(x - 7 * s, y - 6 * s), (x - 5.5 * s, y - 10.5 * s), (x, y - 13 * s), (x + 5.5 * s, y - 10.5 * s), (x + 7 * s, y - 6 * s), (x, y - 4.8 * s)]
    flat(c, cap, top)
    group_wash(c, [(cap, top, 0.9), (ellipse_points(x - 2.4 * s, y - 10 * s, 2.6 * s, 1.6 * s, n=8), "#e2927a" if kind == "flug" else "#b98a59", 0.8)], wet=0.3)
    if kind == "flug":
        for dx, dy in ((-4, -7.6), (-1, -10.8), (2.8, -9.6), (0.6, -7), (4.6, -7)):
            c.dot(x + dx * s, y + dy * s, 0.95 * s, color="#fbf6ea", opacity=1)
    c.ink(cap, closed=True, width=0.9, opacity=0.85, amp=0.2)


def _vass(c: Canvas, x: float, y: float, w: float, h: float, kavel: int) -> None:
    r = c.rng
    for _ in range(int(w / 2.6)):
        px = x + r.uniform(-0.5, 0.5) * w
        blade(c, px, y + r.uniform(-4, 4), h * r.uniform(0.55, 1.0), (px - x) * 0.25 + r.uniform(-7, 7), 2.3, r.choice(["#7c8f45", "#94a052", "#667a3a", "#b0a75c"]), 0.95)
    for _ in range(kavel):
        px = x + r.uniform(-0.36, 0.36) * w
        top = y - h * r.uniform(0.85, 1.08)
        stroke(c, [(px, y), (px + 1.5, top)], 1.2, "#6b7a3c", 0.95)
        p = [(px + 0, top + 13), (px - 0.6, top + 2), (px + 1.5, top - 1), (px + 3.4, top + 2), (px + 3.2, top + 13)]
        flat(c, p, "#6e472b")
        c.ink(p, closed=True, width=0.7, opacity=0.8, amp=0.2)


def _nackros(c: Canvas, x: float, y: float, blom: bool) -> None:
    r = c.rng
    for dx, dy, rx in ((-9, 1, 8.5), (7, -3, 7.0), (4, 6, 6.0)):
        a0 = r.uniform(0, 6)
        pts = [(x + dx, y + dy)] + [(x + dx + math.cos(a0 + t * 0.56) * rx, y + dy + math.sin(a0 + t * 0.56) * rx * 0.5) for t in range(11)]
        flat(c, pts, "#6d8a4a")
        group_wash(c, [(pts, "#7f9a52", 0.9)], wet=0.3)
        c.ink(pts, closed=True, width=0.8, opacity=0.75, amp=0.2)
    if blom:
        for k in range(7):
            a = math.pi + k * math.pi / 6
            flat(c, leaf((x - 8, y), (x - 8 + math.cos(a) * 6.5, y - 1 + math.sin(a) * 6), 3.4), "#fbf6ea")
        c.ink([(x - 14.5, y - 1), (x - 11, y - 6), (x - 8, y - 7.5), (x - 5, y - 6), (x - 1.5, y - 1)], width=0.6, opacity=0.6)
        c.dot(x - 8, y - 1.6, 1.7, color="#f0c93a")


def _angsull(c: Canvas, x: float, y: float, n: int) -> None:
    tuft(c, x, y, 13, ["#7a7a3e", "#a88d4c", "#5f5d31"], n=8)
    for k in range(n):
        px = x + (k - n / 2) * 5 + c.rng.uniform(-2, 2)
        top = y - c.rng.uniform(15, 25)
        stroke(c, [(px * 0.6 + x * 0.4, y), (px, top)], 0.7, "#7a7a3e", 0.9)
        flat(c, ellipse_points(px + 1, top + 1, 3.0, 3.6, n=9), "#f5efe0", 0.95)
        c.ink([(px - 1.5, top + 3.5), (px + 1, top + 5), (px + 3.5, top + 3)], width=0.5, opacity=0.5)


def _gungfly(c: Canvas, x: float, y: float, rx: float, ry: float) -> None:
    """En svart myrpöl med ljus himmel i."""
    pts = [(x + math.cos(i / 14 * 6.283) * rx * c.rng.uniform(0.8, 1.1), y + math.sin(i / 14 * 6.283) * ry * c.rng.uniform(0.8, 1.1)) for i in range(14)]
    flat(c, [(px, py + 1.5) for px, py in pts], "#4b4527", 0.7)
    flat(c, pts, "#54666a")
    group_wash(c, [(pts, "#4b5f66", 0.9), (ellipse_points(x - rx * .2, y - ry * .2, rx * .45, ry * .3, n=10), "#9db4b6", 0.8)], wet=0.8, amp=1.2)
    c.ink(pts[7:14], width=1.0, opacity=0.6)
    for k in range(9):
        i = c.rng.randrange(14)
        tuft(c, pts[i][0], pts[i][1] + 2, c.rng.uniform(8, 13), ["#7a7a3e", "#a88d4c", "#5f5d31", "#8c8a48"], n=6)


# --- Bråte ----------------------------------------------------------------


def _plank(c: Canvas, x: float, y: float, w: float, h: float, a: float, color: str) -> None:
    pts = rotate(rect_points(x - w / 2, y - h / 2, w, h), x, y, a)
    flat(c, pts, color)
    group_wash(c, [(pts, color, 0.9)], wet=0.3)
    stroke(c, [rotate([(x - w * .4, y)], x, y, a)[0], rotate([(x + w * .35, y + 0.5)], x, y, a)[0]], 0.6, BARK_MORK, 0.5)
    c.ink(pts, closed=True, width=1.0, opacity=0.82, amp=0.3)


def _hjul(c: Canvas, x: float, y: float, r0: float, squash: float = 1.0, ekrar: int = 8, color: str = BARK) -> None:
    c.ink(ellipse_points(x, y, r0, r0 * squash, n=22), closed=True, width=r0 * 0.24, color=color, opacity=1, amp=0.4, jitter=0.1)
    c.ink(ellipse_points(x, y, r0 * 1.12, r0 * 1.12 * squash, n=22), closed=True, width=0.9, opacity=0.85, amp=0.3)
    c.ink(ellipse_points(x, y, r0 * 0.86, r0 * 0.86 * squash, n=20), closed=True, width=0.7, opacity=0.7, amp=0.3)
    for k in range(ekrar):
        a = k * 2 * math.pi / ekrar + 0.2
        stroke(c, [(x, y), (x + math.cos(a) * r0 * 0.88, y + math.sin(a) * r0 * 0.88 * squash)], max(1.0, r0 * 0.11), color, 1.0, amp=0.2)
    flat(c, ellipse_points(x, y, r0 * 0.22, r0 * 0.22 * squash, n=10), BARK_MORK)


def _hink(c: Canvas, x: float, y: float, s: float, color: str, tipped: bool = False) -> None:
    def p(pts):
        return rotate(pts, x, y, 1.35) if tipped else pts
    body = p([(x - 9 * s, y - 20 * s), (x + 9 * s, y - 20 * s), (x + 7 * s, y), (x, y + 1.6 * s), (x - 7 * s, y)])
    flat(c, body, color)
    group_wash(c, [(body, color, 0.9), (p([(x + 3 * s, y - 19 * s), (x + 9 * s, y - 20 * s), (x + 7 * s, y), (x + 2 * s, y)]), "#4f5355", 0.45)], wet=0.35)
    rim = p(ellipse_points(x, y - 20 * s, 9 * s, 3 * s, n=14))
    flat(c, rim, "#3f4143")
    c.ink(rim, closed=True, width=1.1, opacity=0.9, amp=0.2)
    c.ink(body, closed=True, width=1.2, opacity=0.85, amp=0.3)
    c.ink(p([(x - 8.5 * s, y - 13 * s), (x, y - 11.5 * s), (x + 8.4 * s, y - 13 * s)]), width=0.7, opacity=0.6)
    c.ink(p([(x - 9 * s, y - 19 * s), (x - 11 * s, y - 10 * s), (x - 2 * s, y - 6 * s), (x + 7 * s, y - 8 * s)]), width=0.9, opacity=0.75)


def _mjolkkanna(c: Canvas, x: float, y: float) -> None:
    pts = [(x - 9, y - 1), (x - 9.5, y - 20), (x - 5, y - 27), (x - 5, y - 32), (x + 5, y - 32), (x + 5, y - 27), (x + 9.5, y - 20), (x + 9, y - 1), (x, y + 1.5)]
    flat(c, pts, "#a9adab")
    group_wash(c, [(pts, "#9aa09f", 0.9), ([(x + 2, y - 26), (x + 9, y - 20), (x + 9, y - 1), (x + 3, y)], "#5d6263", 0.6), (ellipse_points(x - 5, y - 12, 2, 8, n=8), "#e3e5df", 0.8)], wet=0.4)
    lid = ellipse_points(x, y - 33, 6.4, 2.6, n=12)
    flat(c, lid, "#c3c6c2")
    c.ink(lid, closed=True, width=1.0, opacity=0.85)
    c.ink(pts, closed=True, width=1.3, opacity=0.86, amp=0.3)
    stroke(c, [(x - 9, y - 21), (x - 13, y - 17), (x - 9.5, y - 12)], 1.3, "#5d6263", 0.95)
    c.ink([(x - 9, y - 6), (x, y - 4), (x + 9, y - 6)], width=0.7, opacity=0.6)


def _karra(c: Canvas, x: float, y: float) -> None:
    """En skottkärra som tappat hjulet och blivit stående i gräset."""
    stroke(c, [(x - 44, y - 25), (x - 6, y - 10), (x + 34, y - 3)], 4.0, "#8f7556", 1.0)
    c.ink([(x - 44, y - 23), (x - 6, y - 8), (x + 34, y - 1)], width=1.0, opacity=0.8)
    stroke(c, [(x - 16, y - 12), (x - 18, y + 1)], 3.4, "#7d6549", 1.0)
    bak = [(x - 24, y - 32), (x + 22, y - 25), (x + 27, y - 38), (x - 22, y - 45)]
    fram = [(x - 24, y - 32), (x + 22, y - 25), (x + 15, y - 6), (x - 15, y - 12)]
    flat(c, bak, "#6d5a42")
    flat(c, fram, "#a2875f")
    group_wash(c, [(bak, "#5e4d39", 0.9), (fram, "#9c8360", 0.95), ([(x + 4, y - 27), (x + 22, y - 25), (x + 15, y - 6), (x + 2, y - 9)], "#6d5a42", 0.5)], wet=0.5)
    for t in (0.33, 0.66):
        stroke(c, [(x - 24 + 9 * t, y - 32 + 20 * t), (x + 22 - 7 * t, y - 25 + 19 * t)], 0.8, BARK_MORK, 0.7)
    c.ink(bak, closed=True, width=1.2, opacity=0.85)
    c.ink(fram, closed=True, width=1.4, opacity=0.88)
    for k in range(7):
        blade(c, x - 14 + k * 5, y - 29 + k * 0.8, c.rng.uniform(9, 16), c.rng.uniform(-5, 5), 2.0, c.rng.choice(GRAS), 0.95)
    _hjul(c, x + 47, y - 1, 12, 0.45, 6, "#8a6d4d")
    for k in (-30, -12, 8, 26, 48):
        tuft(c, x + k, y + 5, 12, GRAS, n=6)


def _cykel(c: Canvas, x: float, y: float) -> None:
    """En damcykel utan framhjul, lutad i gräset."""
    _hjul(c, x - 20, y - 17, 15.5, 0.98, 12, "#4a4a48")
    svart = "#39524f"
    fr = (x + 22, y - 30)
    vev = (x + 2, y - 15)
    sadel = (x - 7, y - 40)
    for a, b, w in (((x - 20, y - 17), vev, 2.0), (vev, sadel, 2.4), (vev, fr, 2.4), ((x - 20, y - 17), (x - 5, y - 32), 1.6), ((x - 4, y - 26), (x + 20, y - 33), 2.2), (fr, (x + 27, y - 6), 2.2), (fr, (x + 19, y - 45), 2.0)):
        stroke(c, [a, b], w, svart, 1.0, amp=0.4)
        c.ink([(a[0] + 0.8, a[1] + 0.8), (b[0] + 0.8, b[1] + 0.8)], width=0.6, opacity=0.7, amp=0.3)
    flat(c, [(x - 14, y - 41), (x - 4, y - 44), (x + 1, y - 41), (x - 6, y - 38)], "#7a4a2c")
    c.ink([(x - 14, y - 41), (x - 4, y - 44), (x + 1, y - 41), (x - 6, y - 38)], closed=True, width=1.0)
    stroke(c, [(x + 19, y - 45), (x + 10, y - 49), (x + 6, y - 46)], 1.8, "#8b9092", 1.0)
    c.ink(ellipse_points(*vev, 4, 4, n=10), closed=True, width=1.2)
    for k in (-34, -20, -6, 8, 24):
        tuft(c, x + k, y + 4, 12, GRAS, n=6)


def _skrothog(c: Canvas, x: float, foot: float, v: int) -> None:
    """En skrothög: spis, sängbotten, plåt, hjul och burkar i en röra som gräset växer in i."""
    r = c.rng
    botten = [(x - 58, foot - 2), (x - 48, foot - 22), (x - 18, foot - 36), (x + 18, foot - 34), (x + 46, foot - 20), (x + 58, foot - 1), (x, foot + 8)]
    flat(c, botten, "#5d5142", 0.95)
    group_wash(c, [(botten, "#6d5c47", 0.95), (ellipse_points(x - 20, foot - 10, 24, 10, n=12), ROST, 0.7)], wet=1.2, amp=2)
    if v in (0, 2):  # vedspisen
        sx, sy = (x - 22, foot - 10) if v == 0 else (x + 20, foot - 14)
        box = [(sx - 17, sy - 30), (sx + 15, sy - 32), (sx + 16, sy), (sx - 16, sy + 2)]
        flat(c, box, "#4b4a49")
        group_wash(c, [(box, "#565554", 0.95), (rect_points(sx - 6, sy - 27, 18, 9), ROST, 0.6)], wet=0.5)
        c.ink(box, closed=True, width=1.5, opacity=0.9)
        for lucka in (rect_points(sx - 12, sy - 24, 12, 9), rect_points(sx + 2, sy - 24, 10, 9), rect_points(sx - 12, sy - 11, 24, 8)):
            c.ink(lucka, closed=True, width=1.0, opacity=0.9)
        flat(c, ellipse_points(sx - 1, sy - 31.5, 16.5, 4, n=14), "#6a6968")
        c.ink(ellipse_points(sx - 1, sy - 31.5, 16.5, 4, n=14), closed=True, width=1.1)
        ror = [(sx + 6, sy - 32), (sx + 5, sy - 50), (sx + 12, sy - 52), (sx + 13, sy - 33)]
        flat(c, ror, "#77706a")
        c.ink(ror, closed=True, width=1.1)
    if v in (1, 3):  # sängbotten med resårer
        for i in range(6):
            stroke(c, [(x - 44 + i * 13, foot - 12 - i), (x - 34 + i * 13, foot - 50 - i * 1.5)], 1.3, "#6e6a66", 1.0, amp=0.4)
        for t in (0.0, 0.5, 1.0):
            stroke(c, [(x - 44 + 10 * t, foot - 12 - 38 * t), (x + 22 + 10 * t, foot - 17 - 41 * t)], 2.4 if t != 0.5 else 1.3, ROST, 1.0, amp=0.5)
        for i in range(10):
            sx, sy = x - 36 + (i % 5) * 13 + (i // 5) * 5, foot - 24 - (i // 5) * 17 - (i % 5)
            c.ink(ellipse_points(sx, sy, 3.2, 2.2, n=9), closed=True, width=0.8, color="#54504c")
    if v == 0:
        _hjul(c, x + 26, foot - 20, 16, 0.92, 8, "#7d6549")
        _plank(c, x + 4, foot - 38, 44, 6, -0.32, "#94846b")
    if v == 1:
        _hink(c, x + 34, foot - 4, 1.05, "#5d7ea6", tipped=True)
        _hjul(c, x + 14, foot - 14, 13, 0.7, 10, "#5b5a57")
    if v == 2:
        _mjolkkanna(c, x - 32, foot - 6)
        plat = [(x - 24, foot - 26), (x - 2, foot - 44), (x + 8, foot - 30), (x - 12, foot - 14)]
        flat(c, plat, PLAT)
        group_wash(c, [(plat, "#a0a5a4", 0.9), (ellipse_points(x - 6, foot - 30, 8, 6, n=9), ROST, 0.8)], wet=0.6)
        for k in range(4):
            stroke(c, [(x - 20 + k * 5, foot - 24 + k * 2.2), (x + 0 + k * 2.6, foot - 41 + k * 3.6)], 0.8, "#5a5e5f", 0.7)
        c.ink(plat, closed=True, width=1.2)
    if v == 3:
        tunna = [(x + 14, foot - 40), (x + 40, foot - 38), (x + 41, foot - 6), (x + 27, foot - 1), (x + 13, foot - 7)]
        flat(c, tunna, "#8a5a3c")
        group_wash(c, [(tunna, "#7f6b4c", 0.9), ([(x + 28, foot - 39), (x + 40, foot - 38), (x + 41, foot - 6), (x + 30, foot - 2)], "#4d3f30", 0.6)], wet=0.6)
        lock = ellipse_points(x + 27, foot - 39, 13, 4.4, n=14)
        flat(c, lock, "#3f362b")
        c.ink(lock, closed=True, width=1.2)
        c.ink(tunna, closed=True, width=1.4)
        for q in (30, 13):
            stroke(c, [(x + 13.5, foot - q), (x + 27, foot - q + 5), (x + 41, foot - q + 1)], 2.0, "#5d5a56", 0.95)
    # Lösa burkar, skruvar och en stövel i kanten
    for _ in range(6):
        bx, by = x + r.uniform(-54, 54), foot + r.uniform(-7, 5)
        w, h = r.uniform(4, 6), r.uniform(6, 9)
        p = rotate(rect_points(bx - w / 2, by - h, w, h), bx, by, r.uniform(-1.2, 1.2))
        flat(c, p, r.choice([ROST, "#a9adab", "#5d7ea6", "#8b9092", "#b4473a"]))
        c.ink(p, closed=True, width=0.8, opacity=0.85, amp=0.2)
    for k in range(9):
        tuft(c, x + (k / 8 - 0.5) * 124, foot + 6 + r.uniform(-4, 2), r.uniform(10, 17), GRAS + ["#8a8a4c"], n=7)


def sheet() -> Sheet:
    s = Sheet(1400)
    # Markskuggor: läggs under träd, buskar och block.
    for i, (rx, ry) in enumerate([(56, 20), (30, 11), (78, 26)]):
        c = s.new(f"skugga_{i}", int(rx * 2.6), int(ry * 3), (rx * 1.3, ry * 1.5), seed=9000 + i)
        shadow(c, rx * 1.3, ry * 1.5, rx, ry, 0.42)

    # Tuvor och gräs
    for i in range(6):
        c = s.new(f"tuva_{i}", 40, 30, (20, 25), seed=9010 + i)
        for k in range(1 + i % 3):
            tuft(c, 20 + (k - (i % 3) / 2) * 9, 25 - (k % 2) * 3, c.rng.uniform(9, 14), GRAS, n=c.rng.randint(4, 7), width=1.5)
    for i in range(4):
        c = s.new(f"hogt_gras_{i}", 60, 50, (30, 44), seed=9020 + i)
        for k in range(3):
            tuft(c, 16 + k * 14, 44 - (k % 2) * 4, c.rng.uniform(17, 26), GRAS_GUL, n=8, spread=0.42, width=1.7)
        for k in range(5):
            x, ln = 12 + k * 9, c.rng.uniform(22, 34)
            lean = c.rng.uniform(-5, 6)
            blade(c, x, 43, ln, lean, 1.0, "#a89a58", 0.95)
            flat(c, leaf((x + lean * 0.8, 43 - ln * 0.8), (x + lean * 1.1, 43 - ln * 1.08), 2.6), "#c4b06a", 0.95)
    # Blommor
    for kind, count in (("prastkrage", 3), ("smorblomma", 3), ("blaklocka", 2), ("klover", 2), ("hundkex", 3), ("lupin", 2), ("vallmo", 1)):
        for i in range(count):
            tall = kind in ("hundkex", "lupin")
            c = s.new(f"{kind}_{i}", 54, 50, (27, 42), seed=9040 + len(s.sprites))
            _blommor(c, 27, 22 if tall else 28, kind, (3, 5, 2)[i], 16)
    # Stenar i gräset
    for i, (rx, ry, moss) in enumerate([(6, 4.4, 0), (8, 5.6, .5), (10, 7, 0), (13, 9, .8), (15, 11, 0), (18, 13, 1), (11, 9, .6), (21, 14, .9)]):
        c = s.new(f"sten_{i}", int(rx * 2 + 22), int(ry * 2 + 18), (rx + 11, ry * 1.5 + 9), seed=9080 + i)
        shadow(c, rx + 14, ry * 1.5 + 9, rx * 1.05, ry * 0.5, 0.4)
        sten(c, rx + 11, ry + 8, rx, ry, moss, c.rng.choice([GRANIT, "#aaa297", "#97928b"]), ink=1.0 if rx < 12 else 1.3)
        if rx > 9:
            tuft(c, 11, ry * 1.5 + 11, 9, GRAS, n=5)
            tuft(c, rx * 2 + 9, ry * 1.5 + 10, 8, GRAS, n=4)
    for i, (w, h) in enumerate([(74, 54), (90, 62), (60, 48), (104, 78), (68, 40)]):
        c = s.new(f"block_{i}", w + 34, h + 26, (w / 2 + 17, h + 16), seed=9100 + i)
        _block(c, w, h, w / 2 + 17, h + 16, i)
    # Skogens golv
    for i in range(3):
        c = s.new(f"braken_{i}", 76, 54, (38, 46), seed=9120 + i)
        _braken(c, 38, 46, [30, 26, 34][i])
    for i, berry in enumerate(["#4c5a86", "#4c5a86", "#b8324a"]):
        c = s.new(f"ris_{i}", 60, 34, (30, 27), seed=9130 + i)
        _ris(c, 30, 27, [40, 32, 38][i], berry)
    for i, (kind, n) in enumerate([("kantarell", 4), ("flug", 2), ("karljohan", 2), ("flug", 1), ("kantarell", 2)]):
        c = s.new(f"svamp_{i}", 46, 30, (23, 25), seed=9140 + i)
        tuft(c, 12, 26, 8, GRAS, n=4)
        for k in range(n):
            _svamp(c, 23 + (k - (n - 1) / 2) * 9.5, 25 - (k % 2) * 3, kind, [1.0, 0.72, 0.85, 1.1][k % 4])
        tuft(c, 35, 27, 7, GRAS, n=4)
    for i in range(3):
        c = s.new(f"gren_{i}", 64, 26, (32, 15), seed=9150 + i)
        a = [-0.15, 0.2, 0.05][i]
        x0, y0, x1, y1 = 8, 13 - a * 24, 56, 13 + a * 24
        stroke(c, [(x0, y0), (32, 12), (x1, y1)], 3.2, BARK, 1.0)
        stroke(c, [(x0, y0 - 0.8), (32, 11), (x1, y1 - 0.6)], 0.9, BARK_LJUS, 0.8)
        stroke(c, [(30, 12), (42, 4 + i * 2)], 1.8, BARK, 1.0)
        c.ink([(x0, y0 + 1.6), (32, 13.6), (x1, y1 + 0.8)], width=0.9, opacity=0.75)
    for i in range(2):
        c = s.new(f"kotte_{i}", 34, 20, (17, 13), seed=9160 + i)
        for k in range(2 + i):
            x, y = 9 + k * 8, 9 + (k % 2) * 4
            p = ellipse_points(x, y, 4.6, 2.1, n=10, rot=c.rng.uniform(-0.8, 0.8))
            flat(c, p, "#8d6238")
            c.hatch(p, spacing=1.4, angle=0.9, width=0.4, opacity=0.6)
            c.ink(p, closed=True, width=0.6, opacity=0.8, amp=0.2)
    # Vatten och myr
    for i, (w, h, k) in enumerate([(46, 50, 2), (60, 42, 0), (36, 58, 3), (54, 36, 1)]):
        c = s.new(f"vass_{i}", w + 30, h + 22, (w / 2 + 15, h + 14), seed=9170 + i)
        _vass(c, w / 2 + 15, h + 14, w, h, k)
    for i in range(3):
        c = s.new(f"nackros_{i}", 50, 32, (25, 18), seed=9180 + i)
        _nackros(c, 26, 17, i != 1)
    for i in range(2):
        c = s.new(f"angsull_{i}", 50, 40, (25, 34), seed=9190 + i)
        _angsull(c, 25, 34, 4 + i * 2)
    for i, (rx, ry) in enumerate([(30, 12), (40, 15), (22, 9)]):
        c = s.new(f"pol_{i}", int(rx * 2 + 30), int(ry * 2 + 32), (rx + 15, ry + 18), seed=9200 + i)
        _gungfly(c, rx + 15, ry + 18, rx, ry)
    for i in range(3):
        c = s.new(f"starr_{i}", 50, 40, (25, 34), seed=9210 + i)
        c.glaze(ellipse_points(25, 33, 15, 5, n=12), "#5f5d31", opacity=0.6, blur=2)
        for k in range(3):
            tuft(c, 15 + k * 10, 34 - (k % 2) * 3, c.rng.uniform(15, 24), ["#7a7a3e", "#a88d4c", "#5f5d31", "#c0a65f"], n=9, spread=0.5)
    # Bråte som någon har glömt
    c = s.new("hink", 44, 40, (22, 32), seed=9220)
    shadow(c, 26, 32, 12, 4, 0.4)
    _hink(c, 21, 32, 1.0, PLAT)
    c = s.new("hink_valt", 50, 36, (25, 28), seed=9221)
    shadow(c, 30, 27, 14, 4, 0.4)
    _hink(c, 14, 25, 0.95, "#5d7ea6", tipped=True)
    c = s.new("mjolkkanna", 40, 48, (20, 41), seed=9222)
    shadow(c, 24, 41, 12, 4, 0.4)
    _mjolkkanna(c, 20, 41)
    c = s.new("karra", 142, 70, (68, 58), seed=9223)
    shadow(c, 74, 58, 48, 8, 0.4)
    _karra(c, 64, 58)
    c = s.new("cykel", 92, 74, (44, 64), seed=9224)
    shadow(c, 50, 64, 34, 6, 0.4)
    _cykel(c, 44, 64)
    c = s.new("vagnshjul", 60, 44, (30, 30), seed=9225)
    shadow(c, 33, 28, 23, 10, 0.4)
    _hjul(c, 30, 24, 20, 0.52, 8, "#8a6d4d")
    for x in (10, 30, 48):
        tuft(c, x, 36, 10, GRAS, n=5)
    c = s.new("raefsa", 92, 34, (46, 20), seed=9226)
    stroke(c, [(6, 26), (74, 10)], 2.6, "#b09468", 1.0)
    c.ink([(6, 27.4), (74, 11.4)], width=0.8, opacity=0.7)
    stroke(c, [(70, 1), (79, 20)], 3.2, "#a3865b", 1.0)
    for k in range(6):
        stroke(c, [(70.5 + k * 1.7, 2 + k * 3.6), (77 + k * 1.7, -0.5 + k * 3.6)], 1.2, BARK, 1.0, amp=0.1)
    c.ink([(71.4, 1), (80.4, 20)], width=0.9, opacity=0.75)
    c = s.new("vedklabb", 56, 34, (28, 26), seed=9227)
    shadow(c, 31, 26, 20, 4, 0.4)
    for x, y in ((18, 22), (34, 23), (26, 13)):
        p = ellipse_points(x, y, 7.2, 6.2, n=12)
        flat(c, p, SNITT)
        group_wash(c, [(p, "#cfa971", 0.9)], wet=0.3)
        c.ink(ellipse_points(x, y, 3.6, 3.0, n=10), closed=True, width=0.5, color=BARK, opacity=0.7)
        c.ink(p, closed=True, width=1.6, color=BARK_MORK, opacity=0.95, amp=0.3)
    c = s.new("stovel", 40, 38, (20, 31), seed=9228)
    shadow(c, 23, 31, 13, 3.6, 0.4)
    p = [(12, 6), (22, 5), (23, 19), (33, 25), (33, 31), (12, 31), (13, 18)]
    flat(c, p, "#40463c")
    group_wash(c, [(p, "#4e564a", 0.9), ([(14, 8), (16, 8), (17, 20), (14, 22)], "#7f8a74", 0.8)], wet=0.3)
    c.ink(p, closed=True, width=1.3, opacity=0.9, amp=0.3)
    c.ink([(12, 28.6), (22, 28.4), (33, 28.6)], width=0.8, opacity=0.7)
    for i in range(4):
        c = s.new(f"skrothog_{i}", 150, 84, (75, 66), seed=9230 + i)
        shadow(c, 82, 66, 62, 10, 0.4)
        _skrothog(c, 75, 66, i)
    # Pinnen som visar var en stig ska trampas upp
    for i in range(2):
        c = s.new(f"pinne_{i}", 28, 40, (12, 34), seed=9240 + i)
        shadow(c, 15, 34, 6, 2, 0.4)
        stroke(c, [(12 - i, 34), (11 + i, 9)], 3.0, "#b89a6b", 1.0)
        c.ink([(13.5 - i, 34), (12.5 + i, 9)], width=0.9, opacity=0.8)
        band = [(12 + i, 11), (23, 13), (18, 16), (24, 19), (12 + i, 18)]
        flat(c, band, "#f1e9d6")
        c.ink(band, closed=True, width=0.8, opacity=0.8, amp=0.2)
    return s
