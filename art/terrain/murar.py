"""
Gärdsgården, staketet och råttfällan.

En mur ritas av vyn som en mittbit och en arm åt varje håll där grannrutan också är mur: mur_mitt,
mur_n, mur_o, mur_s och mur_v. Alla bitar har samma mått och samma fotpunkt (rutans mitt), så de
läggs rakt på varandra i ordningen n, mitt, o, v, s. Varje bit finns hel och skadad, i två varianter.
"""
from __future__ import annotations

import math

from svglib import rotate
from terrain.rit import BARK_MORK, Canvas, Sheet, flat, group_wash, rect_points_safe, shadow, stroke, tuft
from terrain.smasaker import GRAS, sten

W, H = 150, 196
CX, CY = 75, 116           # rutans mitt i bilden
DIRS = {"n": (0, -1), "o": (1, 0), "s": (0, 1), "v": (-1, 0)}
TONES = ["#a29c93", "#b0a99d", "#938d85", "#a8a090", "#9b958c"]


def _rad(c: Canvas, spots: list[tuple[float, float]], levels: int, broken: bool) -> None:
    """Stenar på varje plats, i flera skikt. Platserna ska komma bakifrån och fram."""
    r = c.rng
    for x, y in spots:
        n = levels if not broken else r.choice([0, 1, 1, 2])
        for k in range(n - 1, -1, -1):
            size = [11.5, 9.8, 8.2][k] * r.uniform(0.88, 1.14)
            sten(c, x + r.uniform(-2.4, 2.4), y - 5 - k * 11.5 + r.uniform(-1, 1), size, size * 0.74,
                 r.choice([0, 0, 0, 0.5, 0.9]) if k == n - 1 else 0, r.choice(TONES), ink=1.1)


def _arm_spots(d: str) -> list[tuple[float, float]]:
    dx, dy = DIRS[d]
    if dx:
        return [(CX + dx * t, CY + 6) for t in (18, 33, 48, 62)]
    # I djupled syns stenarna ovanifrån, tätare, två i bredd.
    ts = (56, 45, 34, 23, 12) if dy < 0 else (15, 26, 37, 48, 59)
    return [(CX + s, CY + 6 + dy * t + (2 if s > 0 else 0)) for t in ts for s in (-6, 6)]


def _mur(c: Canvas, part: str, broken: bool) -> None:
    if part == "mitt":
        shadow(c, CX + 5, CY + 10, 24, 6, 0.4)
        _rad(c, [(CX - 9, CY + 2), (CX + 9, CY + 2), (CX - 1, CY + 8)], 3, broken)
        tuft(c, CX - 14, CY + 15, 10, GRAS, n=5)
        tuft(c, CX + 12, CY + 16, 9, GRAS, n=5)
        return
    dx, dy = DIRS[part]
    if dx:
        shadow(c, CX + dx * 40 + 4, CY + 11, 32, 5, 0.4)
    else:
        shadow(c, CX + 13, CY + dy * 34 + 6, 9, 32, 0.35)
    spots = _arm_spots(part)
    _rad(c, spots, 3 if dx else 2, broken)
    for _ in range(4):
        x, y = c.rng.choice(spots)
        tuft(c, x + c.rng.uniform(-5, 5) + (0 if dx else c.rng.choice((-15, 15))), y + (9 if dx else 4), c.rng.uniform(8, 12), GRAS, n=5)
    if broken:
        for _ in range(3):
            x, y = c.rng.choice(spots)
            s = c.rng.uniform(5, 8)
            sten(c, x + c.rng.uniform(-6, 6), y + c.rng.uniform(10, 17), s, s * 0.72, 0, c.rng.choice(TONES), ink=0.9)


TRA = ["#a39a88", "#958b78", "#b0a592", "#8b806c"]


def _spjala(c: Canvas, x: float, y: float, w: float, h: float, lean: float) -> None:
    """En grånad spjäla med snedsågad topp och en spik."""
    pts = [(x - w / 2, y), (x - w / 2 + lean, y - h + w * 0.5), (x + lean, y - h - w * 0.25), (x + w / 2 + lean, y - h + w * 0.4), (x + w / 2, y)]
    color = c.rng.choice(TRA)
    c.raw('<path d="M' + " L".join(f"{a:.1f},{b:.1f}" for a, b in pts) + f' Z" fill="{color}"/>')
    group_wash(c, [(pts, color, 0.8)], wet=0.25, grain=1.4, amp=0.3)
    stroke(c, [(x + lean * 0.2, y - 3), (x + lean * 0.8, y - h * 0.75)], 0.6, "#5f5645", 0.6)
    c.ink(pts[:3], width=0.9, opacity=0.8, amp=0.3)
    c.ink(pts[2:], width=1.2, opacity=0.85, amp=0.3)


def _staket(c: Canvas, part: str, broken: bool) -> None:
    r = c.rng
    fy = CY + 8
    if part == "mitt":
        shadow(c, CX + 5, fy + 1, 9, 3, 0.4)
        _spjala(c, CX, fy + 1, 8.5, 34 if broken else 50, -4 if broken else 0.5)
        tuft(c, CX - 6, fy + 5, 10, GRAS, n=5)
        tuft(c, CX + 7, fy + 5, 9, GRAS, n=5)
        return
    dx, dy = DIRS[part]
    if dx:
        shadow(c, CX + dx * 38 + 3, fy + 1, 30, 3, 0.35)
        for q in (15, 33):
            if broken and q == 33:
                stroke(c, [(CX + dx * 4, fy - q), (CX + dx * 30, fy - 8)], 3.4, TRA[3], 1.0)
                continue
            a, b = (CX, fy - q), (CX + dx * 65, fy - q)
            stroke(c, [a, ((a[0] + b[0]) / 2, a[1] + 0.8), b], 4.0, TRA[3], 1.0, amp=0.3, jitter=0.15)
            c.ink([(a[0], a[1] + 2), ((a[0] + b[0]) / 2, a[1] + 2.8), (b[0], b[1] + 2)], width=0.8, opacity=0.7, amp=0.3)
        for t in (13, 26, 39, 52, 64):
            if broken and r.random() < 0.5:
                continue
            _spjala(c, CX + dx * t, fy + r.uniform(-1, 1), r.uniform(6, 7.4), r.uniform(37, 45), r.uniform(-2.2, 2.2) * (3 if broken else 1))
    else:
        # I djupled ses staketet från kortsidan: smala spjälor bakom varandra.
        ts = (62, 51, 40, 29, 18) if dy < 0 else (12, 23, 34, 45, 56)
        shadow(c, CX + 9, fy + dy * 36, 6, 28, 0.3)
        for q in (15, 33):
            if not broken:
                stroke(c, [(CX - 1.5, fy + dy * 6 - q), (CX - 1.5, fy + dy * 66 - q)], 2.6, TRA[3], 1.0, amp=0.3, jitter=0.15)
        for t in ts:
            if broken and r.random() < 0.5:
                continue
            _spjala(c, CX + 1, fy + dy * t, 4.6, r.uniform(37, 44), r.uniform(-1.5, 1.5) * (3 if broken else 1))
    for _ in range(4):
        t = r.uniform(12, 60)
        tuft(c, CX + dx * t + (0 if dx else r.uniform(-6, 7)), fy + dy * t + 4, r.uniform(8, 12), GRAS, n=5)


def _ruin(c: Canvas, stone: bool) -> None:
    r = c.rng
    if stone:
        spots = sorted([(CX + r.uniform(-48, 48), CY + r.uniform(-26, 30)) for _ in range(13)], key=lambda p: p[1])
        for x, y in spots:
            s = r.uniform(6, 12)
            sten(c, x, y, s, s * 0.72, r.choice([0, 0.6, 1]), r.choice(TONES), ink=1.0)
            if r.random() < 0.6:
                tuft(c, x + r.uniform(-9, 9), y + 9, r.uniform(8, 13), GRAS, n=5)
        return
    _spjala(c, CX - 26, CY + 10, 7, 24, -6)
    _spjala(c, CX + 30, CY + 4, 7, 17, 5)
    for _ in range(7):
        x, y, a = CX + r.uniform(-34, 34), CY + r.uniform(-12, 26), r.uniform(-0.6, 0.6)
        ln, w = r.uniform(30, 48), r.uniform(5.5, 7)
        p = rotate(rect_points_safe(x - ln / 2, y - w / 2, ln, w), x, y, a)
        color = r.choice(TRA)
        flat(c, p, color)
        group_wash(c, [(p, color, 0.8)], wet=0.25, grain=1.4, amp=0.3)
        c.ink(p, closed=True, width=1.0, opacity=0.82, amp=0.3)
    for k in range(7):
        tuft(c, CX + r.uniform(-46, 46), CY + r.uniform(0, 32), r.uniform(9, 14), GRAS, n=6)


def _bygge(c: Canvas, stone: bool) -> None:
    """Byggplatsen: två pinnar med snöre och det första materialet."""
    for x in (CX - 46, CX + 46):
        stroke(c, [(x, CY + 14), (x + 1, CY - 12)], 3.0, "#b89a6b", 1.0)
        c.ink([(x + 1.5, CY + 14), (x + 2.4, CY - 12)], width=0.8, opacity=0.8)
    stroke(c, [(CX - 45, CY - 7), (CX, CY - 3), (CX + 46, CY - 7)], 0.9, "#efe6d0", 0.95)
    if stone:
        for x, y, s in ((CX - 14, CY + 8, 9), (CX + 5, CY + 10, 11), (CX + 22, CY + 9, 7), (CX - 2, CY + 1, 8)):
            sten(c, x, y, s, s * 0.72, 0, c.rng.choice(TONES), ink=1.0)
    else:
        for k in range(3):
            p = rotate(rect_points_safe(CX - 28, CY + 2 + k * 4, 54, 5.5), CX, CY + 4, -0.06 + k * 0.09)
            flat(c, p, "#c7a878")
            c.ink(p, closed=True, width=0.9, opacity=0.8, amp=0.3)


def _fjader(c: Canvas, x: float, y: float) -> None:
    for k in range(4):
        c.ink([(x + k * 2.6, y - 3.4), (x + 1.3 + k * 2.6, y + 3.4), (x + 2.6 + k * 2.6, y - 3.4)], width=1.0, color="#5a5e5f", opacity=1, amp=0.1)


def _rattfalla(c: Canvas, gillrad: bool) -> None:
    shadow(c, 42, 38, 30, 8, 0.4)
    top = [(10, 24), (62, 18), (70, 32), (17, 39)]
    side = [(17, 39), (70, 32), (70, 36), (17, 43.5)]
    flat(c, side, "#8a6a44")
    flat(c, top, "#cfab74")
    group_wash(c, [(top, "#c79f66", 0.9)], wet=0.4, grain=1.3)
    stroke(c, [(16, 30), (64, 24)], 0.6, BARK_MORK, 0.4)
    c.ink(top, closed=True, width=1.2, opacity=0.88, amp=0.3)
    c.ink(side, closed=True, width=1.0, opacity=0.85, amp=0.3)
    _fjader(c, 36, 28)
    if gillrad:
        stroke(c, [(40, 25), (24, 15), (18, 21), (36, 33)], 1.9, "#777c7e", 1.0, amp=0.2)
        c.ink([(41, 26), (25, 16.4), (19.4, 21.4)], width=0.7, opacity=0.7, amp=0.2)
        ost = [(54, 25), (64, 21), (66, 27), (56, 30)]
        flat(c, [(54, 21), (64, 17), (66, 27), (56, 30)], "#e2b43a")
        flat(c, [(54, 21), (64, 17), (61, 20.4)], "#f2d680")
        for x, y in ((58, 25), (62, 23.6)):
            c.dot(x, y, 1.0, color="#a87a1c")
        c.ink([(54, 21), (64, 17), (66, 27), (56, 30)], closed=True, width=0.9, opacity=0.85, amp=0.2)
    else:
        stroke(c, [(40, 26), (60, 20), (64, 29), (46, 33)], 1.9, "#777c7e", 1.0, amp=0.2)


def sheet() -> Sheet:
    s = Sheet(trim=True)
    for name, draw in (("mur", _mur), ("staket", _staket)):
        for v in range(2):
            for state in ("hel", "skadad"):
                for i, part in enumerate(("mitt", "n", "o", "s", "v")):
                    c = s.new(f"{name}_{part}_{state}_{v}", W, H, (CX, CY), seed=9600 + v * 50 + i * 3 + (20 if state == "skadad" else 0) + (300 if name == "staket" else 0))
                    draw(c, part, state == "skadad")
        for v in range(2):
            c = s.new(f"{name}_ruin_{v}", W, H, (CX, CY), seed=9900 + v + (10 if name == "staket" else 0))
            _ruin(c, name == "mur")
        c = s.new(f"{name}_bygge", W, H, (CX, CY), seed=9920 + (1 if name == "staket" else 0))
        _bygge(c, name == "mur")
    for name, g in (("rattfalla_gillrad", True), ("rattfalla_planerad", False)):
        c = s.new(name, 84, 54, (42, 34), seed=9940)
        _rattfalla(c, g)
    return s
