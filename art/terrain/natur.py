"""
Det låga i naturen: hällar, stenrösen, stengärdsgårdar, diken, tät vass, flak av näckrosor, blåbärsris, mossiga stockar,
myrstackar och det som blommar i dikesrenen. Läggs i samma ark som de andra småsakerna (terrang.py).

Det mesta ligger platt på marken (GroundItem): folk går över det, och det får aldrig se ut som ett hinder. Muren finns i två
riktningar, h längs bilden och v upp och ner.
"""
from __future__ import annotations

import math

from svglib import smooth_path
from terrain.rit import (BARK, BARK_LJUS, BARK_MORK, LAV, MOSSA, MOSSA_MORK, Canvas, Sheet, blade, ellipse_points, flat, group_wash, leaf, shadow,
                         stroke, tuft)
from terrain.smasaker import GRANIT, GRAS, GRAS_GUL, _braken, sten

STARR = ["#7a7a3e", "#a88d4c", "#5f5d31", "#8c8a48"]


def _hall(c: Canvas, cx: float, cy: float, rx: float, ry: float) -> None:
    """En häll i dagen: berget går upp genom gräset i en rund, slipad rygg, med lavfläckar, en spricka med gräs i och mossa i kanten."""
    r = c.rng
    n = 16
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        k = 1 + 0.16 * math.sin(a * 2 + cx) + 0.10 * math.sin(a * 5 + cy) + r.uniform(-0.07, 0.07)
        pts.append((cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k * (1.0 if math.sin(a) < 0 else 0.86)))
    # Gräset runt om ligger i skugga på högersidan
    c.glaze([(x + 4, y + 4) for x, y in pts], "#4e5a2c", opacity=0.55, blur=3)
    flat(c, pts, "#a39d92")
    cid = c._id("hall")
    c.defs.append(f'<clipPath id="{cid}"><path d="{smooth_path(pts, True)}"/></clipPath>')
    c.raw(f'<g clip-path="url(#{cid})">')
    ljus = ellipse_points(cx - rx * 0.28, cy - ry * 0.34, rx * 0.62, ry * 0.46, n=14)
    mork = [(cx + rx * 0.2, cy + ry * 1.1), (cx + rx * 0.42, cy + ry * 0.35), (cx + rx * 0.72, cy - ry * 0.25), (cx + rx * 1.2, cy - ry * 0.4), (cx + rx * 1.2, cy + ry * 1.1)]
    rygg = [(cx - rx * 1.1, cy + ry * 0.45), (cx - rx * 0.4, cy + ry * 0.52), (cx + rx * 0.3, cy + ry * 0.66), (cx + rx * 0.2, cy + ry * 1.2), (cx - rx, cy + ry * 1.2)]
    group_wash(c, [(pts, "#a8a296", 0.9), (ljus, "#c9c3b4", 0.9), (mork, "#7d776f", 0.75), (rygg, "#8b857b", 0.6)], wet=1.1, grain=1.7, amp=1.6)
    for _ in range(int(rx * ry / 70)):
        x, y, s = cx + r.uniform(-0.8, 0.8) * rx, cy + r.uniform(-0.7, 0.7) * ry, r.uniform(2.0, 6.0)
        tone = r.choice([LAV, LAV, "#8f978a", "#6d6a62", "#b7a77c"])
        flat(c, [(x + math.cos(k * 0.9) * s * r.uniform(0.6, 1.1), y + math.sin(k * 0.9) * s * 0.55 * r.uniform(0.6, 1.1)) for k in range(7)], tone, 0.55)
    # Sprickorna följer berget på tvären
    for k in range(2):
        x0 = cx + rx * (-0.55 + 0.75 * k + r.uniform(-0.1, 0.1))
        line = [(x0, cy - ry * 1.0), (x0 + rx * 0.10, cy - ry * 0.3), (x0 + rx * 0.05, cy + ry * 0.25), (x0 + rx * 0.20, cy + ry * 1.0)]
        stroke(c, line, 1.5, "#4f4942", 0.75, amp=1.0)
        stroke(c, [(x + 1.3, y) for x, y in line], 0.8, "#d6d0c2", 0.6, amp=1.0)
    c.raw("</g>")
    # Mossan kryper upp från kanten
    for _ in range(4):
        i = r.randrange(n)
        a, b, d = pts[i], pts[(i + 1) % n], pts[(i + 2) % n]
        inne = ((b[0] * 0.72 + cx * 0.28), (b[1] * 0.72 + cy * 0.28))
        flat(c, [a, b, d, inne], MOSSA_MORK, 0.7)
        group_wash(c, [([a, b, d, inne], MOSSA, 0.95)], wet=1.0, grain=1.4, amp=1.8)
    c.ink(pts[1:9], width=1.3, opacity=0.75, amp=0.8)
    c.ink(pts[10:16], width=0.9, opacity=0.55, amp=0.8)
    for i in range(0, n, 1):
        if r.random() < 0.7:
            tuft(c, pts[i][0] + r.uniform(-3, 3), pts[i][1] + (4 if pts[i][1] > cy else 1), r.uniform(7, 13), GRAS + GRAS_GUL, n=5)


def _rose(c: Canvas, cx: float, foot: float, w: float, h: float) -> None:
    """Ett odlingsröse: allt som plogen har stött på i tvåhundra år, lagt i en hög i kanten."""
    r = c.rng
    shadow(c, cx + 8, foot, w * 0.52, 8, 0.42)
    rows = 4
    stones = []
    for k in range(rows):
        t = k / (rows - 1)
        half = w / 2 * (1 - 0.52 * t)
        n = max(2, round(half * 2 / 13))
        for i in range(n):
            u = (i + 0.5) / n * 2 - 1
            stones.append((cx + u * half + r.uniform(-5, 5) - t * w * 0.05, foot - 4 - t * h * 0.70 - (1 - u * u) * 4 + r.uniform(-3, 3), r.uniform(6.5, 11.5) * (1.08 - 0.25 * t), k))
    for x, y, s, k in sorted(stones, key=lambda q: -q[3]):
        sten(c, x, y, s, s * r.uniform(0.66, 0.82), r.choice([0, 0, 0.5, 0.9]), r.choice([GRANIT, "#aaa297", "#97928b", "#a89a8c", "#8f8d8b"]), ink=1.0)
    for x in (-0.52, -0.3, 0.1, 0.44, 0.55):
        tuft(c, cx + x * w, foot + r.uniform(1, 4), r.uniform(10, 16), GRAS + GRAS_GUL, n=6)


def _murbit(c: Canvas, x0: float, x1: float, foot: float, h: float, topp: bool = True) -> None:
    """En bit stengärdsgård längs bilden: grova stenar nertill, mindre upptill, låg nog att kliva över."""
    r = c.rng
    c.glaze([(x0, foot - 2), (x1, foot - 3), (x1 + 5, foot + 5), (x0 + 6, foot + 6)], "#3b3a22", opacity=0.42, blur=2.6)
    x = x0 + 4
    while x < x1 - 3:
        s = r.uniform(7.5, 11.5)
        sten(c, x + s * 0.8, foot - s * 0.45 + r.uniform(-1.5, 1), s, s * r.uniform(0.70, 0.85), r.choice([0, 0.4, 0.8, 1]), r.choice([GRANIT, "#aaa297", "#97928b", "#a09686"]), ink=1.0)
        x += s * 1.62
    if topp:
        x = x0 + r.uniform(4, 9)
        while x < x1 - 8:
            s = r.uniform(5.5, 9)
            if r.random() < 0.86:
                sten(c, x + s * 0.8, foot - h + r.uniform(-2, 2), s, s * r.uniform(0.66, 0.8), r.choice([0, 0.5, 1, 1]), r.choice([GRANIT, "#b0a99d", "#97928b"]), ink=1.0)
            x += s * r.uniform(1.6, 2.0)
    for _ in range(4):
        tuft(c, r.uniform(x0, x1), foot + r.uniform(2, 5), r.uniform(8, 13), GRAS + GRAS_GUL, n=5)


def _murbit_v(c: Canvas, cx: float, y0: float, y1: float) -> None:
    """En bit mur som går uppåt i bilden: man ser krönet, sten för sten."""
    r = c.rng
    c.glaze([(cx - 7, y0), (cx + 13, y0 + 2), (cx + 16, y1 + 2), (cx - 5, y1 + 3)], "#3b3a22", opacity=0.42, blur=2.6)
    y, k = y0 + 5, 0
    while y < y1:
        s = r.uniform(7.5, 11)
        side = -1 if k % 2 else 1
        sten(c, cx + side * r.uniform(2, 5.5), y, s, s * r.uniform(0.70, 0.84), r.choice([0, 0.4, 0.8, 1]), r.choice([GRANIT, "#aaa297", "#97928b", "#b0a99d"]), ink=1.0)
        y += s * r.uniform(0.80, 1.05)
        k += 1
    for _ in range(4):
        s = r.choice((-1, 1))
        tuft(c, cx + s * r.uniform(10, 14), r.uniform(y0 + 8, y1 + 4), r.uniform(8, 12), GRAS + GRAS_GUL, n=5)


def _dike(c: Canvas, line: list, wide: float, vatten: bool) -> None:
    """Ett grävt dike: en mörk, fuktig fåra, ibland med en strimma vatten. Vyn vrider bitarna efter vägen och strör ut starren."""
    r = c.rng
    n = 9
    pts = []
    for i in range(n):
        t = i / (n - 1) * (len(line) - 1)
        k = min(int(t), len(line) - 2)
        f = t - k
        pts.append((line[k][0] + (line[k + 1][0] - line[k][0]) * f + r.uniform(-1, 1), line[k][1] + (line[k + 1][1] - line[k][1]) * f + r.uniform(-1, 1)))
    dx, dy = line[-1][0] - line[0][0], line[-1][1] - line[0][1]
    ln = math.hypot(dx, dy)
    nx, ny = -dy / ln, dx / ln

    def band(w0: float, off: float = 0.0):
        up, down = [], []
        for i, (x, y) in enumerate(pts):
            w = w0 / 2 * r.uniform(0.85, 1.12)
            up.append((x + nx * (off + w), y + ny * (off + w)))
            down.append((x + nx * (off - w), y + ny * (off - w)))
        return up + down[::-1]

    # Fårans båda slänter: den vänstra tar ljuset, den andra ligger i skugga. Ändarna är öppna, så att nästa bit tar vid
    group_wash(c, [(band(wide * 1.3), "#84884a", 0.42), (band(wide * 0.8), "#757041", 0.55), (band(wide * 0.36, wide * 0.05), "#5a5535", 0.72)], wet=1.2, grain=1.3, amp=1.8)
    if vatten:
        group_wash(c, [(band(wide * 0.26, wide * 0.05), "#4a5a54", 0.9)], wet=0.6, amp=1.0)
        for _ in range(3):
            i = r.randrange(1, n - 2)
            stroke(c, [(pts[i][0] - nx * 1.2, pts[i][1] - ny * 1.2), (pts[i + 1][0] - nx * 1.2, pts[i + 1][1] - ny * 1.2)], 1.5, "#93acaa", 0.75, amp=0.6)
    kant = band(wide * 0.9)
    c.ink(kant[1:n - 2], width=0.8, opacity=0.24, amp=1.2)


def _kabbleka(c: Canvas, x: float, y: float, n: int) -> None:
    """Kabbleka: runda, blanka blad och tunga gula blommor, där det är blött."""
    r = c.rng
    for _ in range(9):
        px, py = x + r.uniform(-14, 14), y + r.uniform(-6, 4)
        p = ellipse_points(px, py, r.uniform(3.4, 5), r.uniform(2.4, 3.4), n=9)
        flat(c, p, r.choice(["#5b7a38", "#6f8f42", "#4c6730"]), 0.97)
        c.ink(p[2:7], width=0.6, color="#2f3320", opacity=0.6, amp=0.2)
    for _ in range(n):
        px, py = x + r.uniform(-12, 12), y - r.uniform(3, 11)
        stroke(c, [(px * 0.7 + x * 0.3, y), (px, py)], 0.8, "#5f7639", 0.9)
        for a in range(5):
            q = a * 1.257 + r.uniform(-0.2, 0.2)
            flat(c, ellipse_points(px + math.cos(q) * 2.2, py + math.sin(q) * 1.6, 1.9, 1.5, n=7), "#f2c230", 0.98)
        c.dot(px, py, 0.9, color="#c58a1c", opacity=0.95)


def _algort(c: Canvas, x: float, y: float, n: int) -> None:
    """Älgört i dikesrenen: höga stjälkar med gräddvita vippor."""
    r = c.rng
    tuft(c, x, y, 16, ["#5f7639", "#4e6330", "#6f8443"], n=9, spread=0.5, width=2.2)
    for k in range(n):
        px = x + (k - (n - 1) / 2) * 7 + r.uniform(-2, 2)
        top = y - r.uniform(27, 38)
        stroke(c, [(px * 0.6 + x * 0.4, y), (px, top + 8), (px + 1, top)], 0.9, "#6b6a3c", 0.95)
        for _ in range(3):
            q = r.uniform(0.25, 0.7)
            a = (px * 0.8 + x * 0.2, y + (top - y) * q)
            flat(c, leaf(a, (a[0] + r.choice((-1, 1)) * r.uniform(5, 9), a[1] + r.uniform(-3, 2)), 3.4), "#5f7639", 0.95)
        for _ in range(26):
            c.dot(px + 1 + r.gauss(0, 3.0), top + r.uniform(-4, 6) + abs(r.gauss(0, 1.4)), r.uniform(0.8, 1.4), color=r.choice(["#f6efd8", "#efe4c2", "#fbf6ea"]), opacity=0.92)


def _mjolkort(c: Canvas, x: float, y: float, n: int) -> None:
    """Mjölkört på hygget och i brynet: rosa ljus som tänds nerifrån."""
    r = c.rng
    for k in sorted(range(n), key=lambda _: r.random()):
        px = x + (k - (n - 1) / 2) * 8 + r.uniform(-3, 3)
        ln = r.uniform(38, 56)
        lean = r.uniform(-4, 4)
        stroke(c, [(px, y), (px + lean * 0.4, y - ln * 0.5), (px + lean, y - ln)], 1.2, "#7c5a4a", 0.95)
        for i in range(9):
            t = 0.12 + i * 0.055
            a = (px + lean * t, y - ln * t)
            s = 1 if i % 2 else -1
            flat(c, leaf(a, (a[0] + s * r.uniform(7, 10), a[1] - r.uniform(1, 4)), 2.3, 0.35), r.choice(["#6f8a42", "#5b7538", "#87994e"]), 0.95)
        for i in range(17):
            t = 0.60 + i * 0.024
            wide = 3.6 * (1.12 - (t - 0.6) * 2.3)
            c.dot(px + lean * t + r.uniform(-1, 1) * wide, y - ln * t, 1.9 * (1.3 - t * 0.6), color=r.choice(["#b9578f", "#c86fa0", "#a64a80", "#d58bb2"]), opacity=0.95)
    tuft(c, x, y + 3, 10, GRAS, n=6)


def _blabar(c: Canvas, cx: float, foot: float, w: float, h: float, berry: str) -> None:
    """Ett helt fält av blåbärsris, som en låg matta med ojämn kant."""
    r = c.rng
    c.glaze(ellipse_points(cx, foot - h * 0.40, w * 0.46, h * 0.40, n=16), "#364824", opacity=0.75, blur=3.5)
    leaves = []
    for _ in range(int(w * h / 13)):
        a, d = r.uniform(0, 2 * math.pi), r.random() ** 0.6
        px, py = cx + math.cos(a) * w * 0.5 * d, foot - h * 0.42 + math.sin(a) * h * 0.42 * d
        up = -math.pi / 2 + r.uniform(-1.2, 1.2)
        sun = -(px - cx) / w - (py - foot + h * 0.4) / h * 1.2 + r.uniform(-0.5, 0.5)
        leaves.append((leaf((px, py), (px + math.cos(up) * 5.2, py + math.sin(up) * 4.8), 3.1), "#93a854" if sun > 0.6 else "#6d8a3c" if sun > 0 else "#4b642e", py))
    leaves.sort(key=lambda q: q[2])
    for p, color, _ in leaves:
        flat(c, p, color, 0.95)
    group_wash(c, [(p, q, 0.75) for p, q, _ in leaves], wet=0.35, grain=1.3, amp=0.3)
    for p, _, _ in leaves:
        if r.random() < 0.2:
            c.ink(p[1:4], width=0.6, color="#26301a", opacity=0.55, amp=0.2)
    for _ in range(int(w / 5)):
        px, py = cx + r.uniform(-0.42, 0.42) * w, foot - h * r.uniform(0.1, 0.75)
        c.dot(px, py, 1.7, color=berry, opacity=0.97)
        c.dot(px - 0.5, py - 0.6, 0.5, color="#aeb8d4" if berry != "#b8324a" else "#f0b9b2", opacity=0.85)


def _vasstat(c: Canvas, cx: float, foot: float, w: float, h: float, kavel: int, ljus: bool) -> None:
    """En tät vassrugg: stråna står i flera led, de bakre mörkare, med bruna vippor."""
    r = c.rng
    leds = 3
    for led in range(leds):
        t = led / (leds - 1)
        tones = [["#5c6d38", "#667a3a", "#77803f"], ["#7c8f45", "#8a9548", "#a09a50"], ["#94a052", "#a9ad5f", "#b9b069", "#7c8f45"]][led]
        y = foot - (1 - t) * 13
        half = w / 2 * (0.86 + 0.14 * t)
        for _ in range(int(w / 3.0)):
            u = r.uniform(-1, 1)
            tall = h * (1 - 0.34 * abs(u) ** 2.2) * r.uniform(0.70, 1.0) * (0.92 + 0.08 * t)
            blade(c, cx + u * half, y + r.uniform(-3, 3), tall, u * 6 + r.uniform(-5, 7), r.uniform(1.9, 2.8), r.choice(tones), 0.96)
        # Vipporna
        for _ in range(int(w / 13)):
            u = r.uniform(-0.85, 0.85)
            px, top = cx + u * half, y - h * (1 - 0.34 * abs(u) ** 2.2) * r.uniform(0.92, 1.08)
            stroke(c, [(px, y), (px + 1, top)], 0.9, "#7f8246", 0.9)
            for k in range(4):
                flat(c, leaf((px + 1, top + 4 - k * 2), (px + 5 + k * 0.8, top + 8 - k * 4), 2.4), r.choice(["#8a6a48", "#9d7d58", "#75573b"] if not ljus else ["#b39a6b", "#9d7d58"]), 0.95)
    for _ in range(kavel):
        px = cx + r.uniform(-0.40, 0.40) * w
        top = foot - h * r.uniform(0.80, 1.02)
        stroke(c, [(px, foot), (px + 1.5, top)], 1.2, "#6b7a3c", 0.95)
        p = [(px, top + 14), (px - 0.7, top + 2), (px + 1.5, top - 1), (px + 3.6, top + 2), (px + 3.3, top + 14)]
        flat(c, p, "#6e472b")
        c.ink(p, closed=True, width=0.7, opacity=0.8, amp=0.2)
    # Speglingen: några mörka streck där stråna går ner i vattnet
    for _ in range(int(w / 7)):
        px = cx + r.uniform(-0.48, 0.48) * w
        stroke(c, [(px, foot + r.uniform(1, 3)), (px + r.uniform(3, 9), foot + r.uniform(2, 5))], 0.9, "#3f5a5e", 0.45, amp=0.3)


def _flak(c: Canvas, cx: float, cy: float, rx: float, ry: float, blad: int, vita: int, gula: int) -> None:
    """Ett flak av näckrosor: blad i alla storlekar med jack i, några som vikt upp kanten, och blommor."""
    r = c.rng
    spots: list[tuple[float, float, float]] = []
    for _ in range(400):
        if len(spots) >= blad:
            break
        a, d = r.uniform(0, 2 * math.pi), r.random() ** 0.6
        x, y, s = cx + math.cos(a) * rx * d, cy + math.sin(a) * ry * d, r.uniform(5.0, 9.5)
        if all(math.hypot(x - q[0], (y - q[1]) * 2) > (s + q[2]) * 0.86 for q in spots):
            spots.append((x, y, s))
    spots.sort(key=lambda q: q[1])
    c.glaze(ellipse_points(cx + 2, cy + 3, rx * 0.95, ry * 0.9, n=14), "#2f4c55", opacity=0.30, blur=4)
    for x, y, s in spots:
        a0 = r.uniform(0, 6.28)
        pts = [(x, y)] + [(x + math.cos(a0 + t * 0.57) * s, y + math.sin(a0 + t * 0.57) * s * 0.5) for t in range(11)]
        flat(c, pts, r.choice(["#6d8a4a", "#7a9550", "#5e7c45", "#8b9a52"]))
        group_wash(c, [(pts, "#7f9a52", 0.8), (ellipse_points(x - s * 0.25, y - s * 0.14, s * 0.45, s * 0.2, n=8), "#a7bb74", 0.8)], wet=0.3, amp=0.3)
        c.ink(pts, closed=True, width=0.8, opacity=0.72, amp=0.2)
        if r.random() < 0.18:
            c.ink([(x + s * 0.5, y + s * 0.32), (x + s * 0.95, y + s * 0.05), (x + s * 0.8, y - s * 0.28)], width=2.0, color="#a8674e", opacity=0.8, amp=0.2)
    where = [q for q in spots if q[2] > 6]
    r.shuffle(where)
    for x, y, s in where[:vita]:
        x += s * 0.5
        for ring, size in ((9, 6.4), (6, 4.2)):
            for k in range(ring):
                a = math.pi + k * math.pi / (ring - 1)
                p = leaf((x, y), (x + math.cos(a) * size, y - 1 + math.sin(a) * size * 0.95), 3.2)
                flat(c, p, "#fbf6ea" if ring == 9 else "#fffdf6", 1)
                if ring == 9:
                    c.ink(p[2:6], width=0.45, opacity=0.4, amp=0.1)
        c.dot(x, y - 1.8, 1.7, color="#f0c93a")
    for x, y, s in where[vita:vita + gula]:
        stroke(c, [(x + s * 0.6, y + 1), (x + s * 0.8, y - 5)], 1.2, "#6d8a4a", 0.95)
        p = ellipse_points(x + s * 0.8, y - 6.6, 2.7, 2.5, n=9)
        flat(c, p, "#ecbd33")
        c.ink(p, closed=True, width=0.7, opacity=0.7, amp=0.2)


def _laga(c: Canvas, x0: float, y0: float, x1: float, y1: float, w: float) -> None:
    """En låga: ett träd som föll för länge sedan, med mossan som ett täcke och ormbunkar vid roten."""
    r = c.rng
    c.glaze([(x0, y0 + w * 0.4), (x1, y1 + w * 0.4), (x1 + 4, y1 + w), (x0 + 6, y0 + w)], "#2f3320", opacity=0.5, blur=2.5)
    dx, dy = x1 - x0, y1 - y0
    ln = math.hypot(dx, dy)
    nx, ny = -dy / ln, dx / ln
    up, down = [], []
    for i in range(9):
        t = i / 8
        ww = w * (1 - 0.35 * t) * 0.5 * r.uniform(0.92, 1.1)
        x, y = x0 + dx * t, y0 + dy * t + math.sin(t * 3) * 2
        up.append((x - nx * ww, y - ny * ww))
        down.append((x + nx * ww, y + ny * ww))
    shape = up + down[::-1]
    flat(c, shape, "#6a5442")
    moss = up + [(u[0] * 0.55 + d[0] * 0.45, u[1] * 0.55 + d[1] * 0.45 + r.uniform(-2, 2)) for u, d in zip(up, down)][::-1]
    group_wash(c, [(shape, "#735c48", 0.95), (down + [((u[0] + d[0]) / 2, (u[1] + d[1]) / 2) for u, d in zip(up, down)][::-1], "#46362a", 0.7)], wet=0.6, amp=0.6)
    flat(c, moss, MOSSA_MORK, 0.8)
    group_wash(c, [(moss, MOSSA, 1.0)], wet=0.9, grain=1.5, amp=1.5)
    for _ in range(5):
        i = r.randrange(1, 7)
        stroke(c, [down[i], (down[i + 1][0], down[i + 1][1] - 1.5)], 0.8, BARK_MORK, 0.6)
    end = ellipse_points(x0, y0, w * 0.26, w * 0.54, n=12)
    flat(c, end, "#a38761")
    for k in (0.65, 0.3):
        c.ink(ellipse_points(x0, y0, w * 0.26 * k, w * 0.54 * k, n=10), closed=True, width=0.6, color=BARK, opacity=0.65, amp=0.3)
    c.ink(end, closed=True, width=1.1, opacity=0.85, amp=0.4)
    c.ink(up, width=0.9, opacity=0.6, amp=0.6)
    c.ink(down, width=1.4, opacity=0.85, amp=0.6)
    stroke(c, [(x0 + dx * 0.6, y0 + dy * 0.6 - w * 0.3), (x0 + dx * 0.68, y0 + dy * 0.6 - w * 1.1)], 2.2, BARK, 1.0)
    for t in (0.1, 0.42, 0.8):
        tuft(c, x0 + dx * t, y0 + dy * t + w * 0.75, r.uniform(8, 12), GRAS, n=5)


def _myrstack(c: Canvas, cx: float, foot: float, w: float, h: float) -> None:
    """En myrstack av barr."""
    r = c.rng
    shadow(c, cx + 6, foot, w * 0.5, 6, 0.4)
    pts = [(cx - w * 0.5, foot), (cx - w * 0.36, foot - h * 0.45), (cx - w * 0.14, foot - h * 0.90), (cx + w * 0.06, foot - h), (cx + w * 0.24, foot - h * 0.74), (cx + w * 0.40, foot - h * 0.32), (cx + w * 0.52, foot + 1), (cx, foot + 4)]
    flat(c, pts, "#7a5638")
    group_wash(c, [(pts, "#855f3d", 0.95), ([(cx + w * 0.05, foot - h), (cx + w * 0.4, foot - h * 0.32), (cx + w * 0.52, foot), (cx + w * 0.1, foot + 2)], "#533a27", 0.7), (ellipse_points(cx - w * 0.16, foot - h * 0.55, w * 0.13, h * 0.26, n=10), "#ab8355", 0.8)], wet=1.0, grain=1.7, amp=1.6)
    for _ in range(46):
        t = r.random()
        x, y = cx + r.uniform(-0.46, 0.46) * w * (1 - t * 0.8), foot - h * t * 0.95
        a = r.uniform(0, math.pi)
        stroke(c, [(x, y), (x + math.cos(a) * 4, y + math.sin(a) * 2.6)], 0.7, r.choice(["#c49a63", "#4b3524", "#a5793f", "#5f7639"]), 0.75, amp=0.1)
    c.ink(pts[:7], width=1.0, opacity=0.55, amp=0.9)
    for x in (-0.5, -0.2, 0.35, 0.55):
        tuft(c, cx + x * w, foot + 4, r.uniform(8, 12), GRAS, n=5)


def _ojamn(r, cx, cy, rx, ry, n) -> list:
    """En rund fläck med ojämn kant."""
    return [(cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k) for a, k in ((math.tau * i / n, r.uniform(0.78, 1.04)) for i in range(n))]


def _trampat(c, cx, cy, rx, ry, i) -> None:
    """Gräs som många har gått över: strån som ligger ner åt höger, ljusare än det som står. Vyn vrider bilden dit de gick."""
    r = c.rng
    # Mjuka kanter, så att fläckarna bredvid varandra flyter ihop till en gata
    c.glaze(_ojamn(r, cx, cy, rx * 0.74, ry * 0.70, 14), "#b9ad68", opacity=0.42, blur=10)
    c.glaze(_ojamn(r, cx + r.uniform(-8, 8), cy + 2, rx * 0.46, ry * 0.42, 10), "#8f7b4b", opacity=0.30, blur=8)
    for _ in range(58):
        x, y = cx + max(-1, min(1, r.gauss(0, 0.42))) * rx, cy + max(-1, min(1, r.gauss(0, 0.42))) * ry
        ut = math.hypot((x - cx) / rx, (y - cy) / ry)
        l, lean = r.uniform(7, 15), r.gauss(0, 0.42)
        farg = r.choice(["#c9c17c", "#d6cd8b", "#a9a55c", "#6d7840", "#57643a"])
        stroke(c, [(x - l / 2, y - math.sin(lean) * l / 2), (x, y - 1.0), (x + l / 2, y + math.sin(lean) * l / 2)], r.uniform(0.7, 1.3), farg, max(0.12, 0.72 * (1 - ut * 0.75)), amp=0.3)
    for _ in range(5):
        x, y = cx + r.uniform(-0.45, 0.45) * rx, cy + r.uniform(-0.4, 0.4) * ry
        stroke(c, [(x - 4, y), (x + 5, y + r.uniform(-2, 2))], 0.9, "#4a4a2c", 0.36, amp=0.4)


def _dack(c, x0, x1, y, w, klackar) -> None:
    """Ett stycke hjulspår, 32 långt med lite till för skarven: nedtryckt jord med märken efter däcket."""
    r = c.rng
    group_wash(c, [([(x0, y - w), (x1, y - w), (x1, y + w), (x0, y + w)], "#7b6440", 0.62)], wet=1.1, grain=1.2, amp=0.5)
    if klackar:
        for k in range(5):
            x = x0 + 3 + k * 6.4
            c.ink([(x, y - w + 0.6), (x + 2.6, y), (x, y + w - 0.6)], width=1.3, opacity=0.42, amp=0.25)
    else:
        for s in (-1, 1):
            c.ink([(x0 + 1, y + s * w * 0.8), (x1 - 1, y + s * w * 0.8)], width=0.7, opacity=0.34, amp=0.4)
    for _ in range(4):
        x = r.uniform(x0 + 3, x1 - 5)
        stroke(c, [(x, y + r.choice([-1, 1]) * (w + 0.8)), (x + r.uniform(3, 6), y + r.choice([-1, 1]) * (w + 1.6))], 0.8, r.choice(["#a7a65a", "#6f7b3f"]), 0.6, amp=0.2)


def sheet() -> Sheet:
    s = Sheet(1400)
    for i, (rx, ry) in enumerate([(58, 24), (42, 19), (72, 31), (34, 14), (52, 27)]):
        c = s.new(f"hall_{i}", int(rx * 2.5 + 30), int(ry * 2.5 + 34), (rx * 1.25 + 15, ry * 1.25 + 17), seed=9300 + i)
        _hall(c, rx * 1.25 + 15, ry * 1.25 + 17, rx, ry)
    for i, (w, h) in enumerate([(84, 40), (66, 34), (102, 46)]):
        c = s.new(f"rose_{i}", w + 44, h + 38, (w / 2 + 20, h + 26), seed=9310 + i)
        _rose(c, w / 2 + 20, h + 26, w, h)
    # Muren: bitarna är lite längre än de ligger isär, så att de går i varandra
    for i in range(4):
        c = s.new(f"murbit_h_{i}", 92, 46, (46, 32), seed=9320 + i)
        _murbit(c, 6, 84, 32, 13, topp=i != 3)
    for i in range(4):
        c = s.new(f"murbit_v_{i}", 60, 96, (30, 86), seed=9330 + i)
        _murbit_v(c, 28, 12, 84)
    for i in range(3):
        c = s.new(f"dike_{i}", 116, 46, (58, 23), seed=9340 + i)
        _dike(c, [(5, 23), (38, 22 + i), (76, 25 - i), (111, 23)], 23, i != 1)
    for i in range(2):
        c = s.new(f"kabbleka_{i}", 50, 40, (25, 30), seed=9360 + i)
        _kabbleka(c, 25, 30, 4 + i * 2)
    for i in range(3):
        c = s.new(f"algort_{i}", 56, 58, (28, 50), seed=9365 + i)
        _algort(c, 28, 50, 3 + i)
    for i in range(3):
        c = s.new(f"mjolkort_{i}", 72, 76, (36, 66), seed=9370 + i)
        _mjolkort(c, 36, 66, 3 + i)
    for i, (w, h, berry) in enumerate([(96, 38, "#4c5a86"), (74, 32, "#4c5a86"), (108, 42, "#3f4c78"), (80, 34, "#b8324a")]):
        c = s.new(f"blabar_{i}", w + 24, h + 24, (w / 2 + 12, h + 14), seed=9375 + i)
        _blabar(c, w / 2 + 12, h + 14, w, h, berry)
    for i, (w, h, k) in enumerate([(96, 74, 3), (124, 82, 5), (78, 66, 0), (108, 70, 2)]):
        c = s.new(f"vassrugg_{i}", w + 36, h + 34, (w / 2 + 18, h + 22), seed=9380 + i)
        _vasstat(c, w / 2 + 18, h + 22, w, h, k, i == 2)
    for i, (rx, ry, blad, vita, gula) in enumerate([(44, 19, 13, 3, 0), (56, 22, 18, 2, 3), (34, 15, 9, 1, 0), (50, 20, 15, 0, 4)]):
        c = s.new(f"nackrosflak_{i}", rx * 2 + 34, ry * 2 + 36, (rx + 17, ry + 20), seed=9390 + i)
        _flak(c, rx + 17, ry + 20, rx, ry, blad, vita, gula)
    for i, (x0, y0, x1, y1, w) in enumerate([(16, 40, 118, 22, 17), (16, 22, 108, 40, 14)]):
        c = s.new(f"laga_{i}", 134, 66, (66, 44), seed=9400 + i)
        _laga(c, x0, y0, x1, y1, w)
        _braken(c, 24 if i == 0 else 100, 54, 17)
    for i, (w, h) in enumerate([(62, 38), (48, 30)]):
        c = s.new(f"myrstack_{i}", w + 34, h + 26, (w / 2 + 15, h + 14), seed=9405 + i)
        _myrstack(c, w / 2 + 15, h + 14, w, h)
    # Spåren efter det som har hänt (game/View/Traces.cs)
    for i, (rx, ry) in enumerate([(66, 40), (60, 44), (70, 37), (62, 41)]):
        c = s.new(f"trampat_{i}", rx * 2 + 26, ry * 2 + 24, (rx + 13, ry + 12), seed=9420 + i)
        _trampat(c, rx + 13, ry + 12, rx, ry, i)
    for i in range(3):
        c = s.new(f"dack_{i}", 40, 18, (20, 9), seed=9430 + i)
        _dack(c, 3, 37, 9, 3.6, True)
    for i in range(3):
        c = s.new(f"dack_smal_{i}", 40, 14, (20, 7), seed=9435 + i)
        _dack(c, 3, 37, 7, 2.2, False)
    return s
